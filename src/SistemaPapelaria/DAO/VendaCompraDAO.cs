using System.Data;
using MySql.Data.MySqlClient;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.DAO
{
    public class VendaDAO : DaoBase
    {
        /// <summary>
        /// Registra uma venda COMPLETA em uma única transação:
        /// cabeçalho da venda + itens + baixa no estoque + histórico de movimentação + auditoria.
        /// Se qualquer passo falhar (ex.: estoque insuficiente), tudo é desfeito (Rollback).
        /// </summary>
        public int Registrar(Venda venda)
        {
            if (venda.Itens == null || venda.Itens.Count == 0)
                throw new NegocioException("A venda precisa ter pelo menos um item.");

            venda.CalcularTotais(); // recalcula no servidor da aplicação: nunca confia no valor da tela
            if (venda.Desconto < 0 || venda.Desconto > venda.Subtotal)
                throw new NegocioException("O desconto deve estar entre zero e o subtotal da venda.");

            using (MySqlConnection conn = Abrir())
            using (MySqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int vendaId;
                    using (var cmd = Comando(conn, tx,
                        @"INSERT INTO vendas (cliente_id, usuario_id, forma_pagamento_id, subtotal, desconto, valor_total, status)
                          VALUES (@cli, @usr, @fp, @sub, @desc, @total, 'CONCLUIDA')",
                        ("@cli", venda.ClienteId), ("@usr", venda.UsuarioId), ("@fp", venda.FormaPagamentoId),
                        ("@sub", venda.Subtotal), ("@desc", venda.Desconto), ("@total", venda.ValorTotal)))
                    {
                        cmd.ExecuteNonQuery();
                        vendaId = (int)cmd.LastInsertedId;
                    }

                    foreach (ItemVenda item in venda.Itens)
                    {
                        // 1) baixa no estoque (valida saldo e trava a linha para evitar venda simultânea do mesmo item)
                        EstoqueDAO.AplicarMovimentacao(conn, tx, item.ProdutoId, "SAIDA", item.Quantidade,
                            "Venda #" + vendaId, venda.UsuarioId, vendaId, null, item.Produto);

                        // 2) grava o item da venda
                        using (var cmd = Comando(conn, tx,
                            @"INSERT INTO itens_venda (venda_id, produto_id, quantidade, preco_unitario, desconto_percentual, subtotal)
                              VALUES (@v, @p, @q, @preco, @pct, @sub)",
                            ("@v", vendaId), ("@p", item.ProdutoId), ("@q", item.Quantidade),
                            ("@preco", item.PrecoUnitario), ("@pct", item.DescontoPercentual), ("@sub", item.Subtotal)))
                            cmd.ExecuteNonQuery();
                    }

                    AuditoriaDAO.Registrar(conn, tx, "INSERT", "vendas", vendaId,
                        "Venda de R$ " + venda.ValorTotal.ToString("N2") + " com " + venda.Itens.Count + " item(ns)");

                    tx.Commit();
                    return vendaId;
                }
                catch (MySqlException ex)
                {
                    tx.Rollback();
                    throw Traduzir(ex);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        /// <summary>Cancela a venda e devolve os itens ao estoque (também em transação).</summary>
        public void Cancelar(int vendaId, int usuarioId)
        {
            ExecutarTransacao((conn, tx) =>
            {
                string status;
                using (var cmd = Comando(conn, tx, "SELECT status FROM vendas WHERE id = @id FOR UPDATE", ("@id", vendaId)))
                {
                    object r = cmd.ExecuteScalar();
                    if (r == null) throw new NegocioException("Venda não encontrada.");
                    status = Convert.ToString(r);
                }
                if (status == "CANCELADA")
                    throw new NegocioException("Esta venda já está cancelada.");

                var itens = new List<(int produtoId, int qtd)>();
                using (var cmd = Comando(conn, tx, "SELECT produto_id, quantidade FROM itens_venda WHERE venda_id = @id", ("@id", vendaId)))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) itens.Add((rd.Int("produto_id"), rd.Int("quantidade")));
                }

                foreach (var it in itens)
                    EstoqueDAO.AplicarMovimentacao(conn, tx, it.produtoId, "ENTRADA", it.qtd,
                        "Cancelamento da venda #" + vendaId, usuarioId, vendaId, null);

                using (var cmd = Comando(conn, tx, "UPDATE vendas SET status = 'CANCELADA' WHERE id = @id", ("@id", vendaId)))
                    cmd.ExecuteNonQuery();

                AuditoriaDAO.Registrar(conn, tx, "UPDATE", "vendas", vendaId, "Venda cancelada e estoque estornado");
            });
        }

        /// <summary>Histórico de vendas com filtros por período, cliente e status.</summary>
        public List<Venda> Historico(DateTime inicio, DateTime fim, string cliente = "", string status = "")
        {
            string sql = @"SELECT id, data_venda, cliente_id, cliente, usuario_id, vendedor, forma_pagamento_id,
                                  forma_pagamento, subtotal, desconto, valor_total, status
                             FROM vw_vendas_detalhadas
                            WHERE data_venda >= @ini AND data_venda < @fim AND cliente LIKE @cli"
                         + (string.IsNullOrEmpty(status) ? "" : " AND status = @st")
                         + " ORDER BY data_venda DESC";

            var lista = new List<Venda>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn, sql,
                ("@ini", inicio.Date), ("@fim", fim.Date.AddDays(1)), ("@cli", "%" + cliente + "%")))
            {
                if (!string.IsNullOrEmpty(status)) cmd.Parameters.AddWithValue("@st", status);
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        lista.Add(new Venda
                        {
                            Id = rd.Int("id"),
                            DataVenda = rd.Data("data_venda"),
                            ClienteId = rd.IntN("cliente_id"),
                            Cliente = rd.Str("cliente"),
                            UsuarioId = rd.Int("usuario_id"),
                            Vendedor = rd.Str("vendedor"),
                            FormaPagamentoId = rd.Int("forma_pagamento_id"),
                            FormaPagamento = rd.Str("forma_pagamento"),
                            Subtotal = rd.Dec("subtotal"),
                            Desconto = rd.Dec("desconto"),
                            ValorTotal = rd.Dec("valor_total"),
                            Status = rd.Str("status")
                        });
                }
            }
            return lista;
        }

        public List<ItemVenda> ItensDaVenda(int vendaId)
        {
            var lista = new List<ItemVenda>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT i.produto_id, p.codigo, p.nome, i.quantidade, i.preco_unitario, i.desconto_percentual
                    FROM itens_venda i JOIN produtos p ON p.id = i.produto_id
                   WHERE i.venda_id = @id ORDER BY p.nome", ("@id", vendaId)))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new ItemVenda
                    {
                        ProdutoId = rd.Int("produto_id"),
                        Codigo = rd.Str("codigo"),
                        Produto = rd.Str("nome"),
                        Quantidade = rd.Int("quantidade"),
                        PrecoUnitario = rd.Dec("preco_unitario"),
                        DescontoPercentual = rd.Dec("desconto_percentual")
                    });
            }
            return lista;
        }

        // ------------------------- RELATÓRIOS -------------------------

        public ResumoVendas Resumo(DateTime inicio, DateTime fim)
        {
            var resumo = new ResumoVendas();
            using (var conn = Abrir())
            {
                using (var cmd = Comando(conn,
                    @"SELECT COUNT(*) AS qtd, COALESCE(SUM(valor_total), 0) AS total
                        FROM vendas
                       WHERE status = 'CONCLUIDA' AND data_venda >= @ini AND data_venda < @fim",
                    ("@ini", inicio.Date), ("@fim", fim.Date.AddDays(1))))
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        resumo.Quantidade = rd.Int("qtd");
                        resumo.Total = rd.Dec("total");
                    }
                }

                using (var cmd = Comando(conn,
                    @"SELECT COALESCE(SUM(i.quantidade), 0)
                        FROM itens_venda i JOIN vendas v ON v.id = i.venda_id
                       WHERE v.status = 'CONCLUIDA' AND v.data_venda >= @ini AND v.data_venda < @fim",
                    ("@ini", inicio.Date), ("@fim", fim.Date.AddDays(1))))
                    resumo.ItensVendidos = Convert.ToInt32(cmd.ExecuteScalar());
            }
            return resumo;
        }

        public DataTable VendasPorDia(DateTime inicio, DateTime fim)
        {
            return Consultar(
                @"SELECT DATE_FORMAT(MIN(v.data_venda), '%d/%m/%Y') AS Dia,
                         COUNT(*) AS Vendas,
                         SUM(v.valor_total) AS Total
                    FROM vendas v
                   WHERE v.status = 'CONCLUIDA' AND v.data_venda >= @ini AND v.data_venda < @fim
                   GROUP BY DATE(v.data_venda)
                   ORDER BY MIN(v.data_venda)",
                ("@ini", inicio.Date), ("@fim", fim.Date.AddDays(1)));
        }

        public DataTable ProdutosMaisVendidos(DateTime inicio, DateTime fim)
        {
            return Consultar(
                @"SELECT p.codigo AS Codigo, p.nome AS Produto, c.nome AS Categoria,
                         SUM(i.quantidade) AS Quantidade, SUM(i.subtotal) AS Total
                    FROM itens_venda i
                    JOIN vendas v ON v.id = i.venda_id
                    JOIN produtos p ON p.id = i.produto_id
                    JOIN categorias c ON c.id = p.categoria_id
                   WHERE v.status = 'CONCLUIDA' AND v.data_venda >= @ini AND v.data_venda < @fim
                   GROUP BY p.id, p.codigo, p.nome, c.nome
                   ORDER BY Quantidade DESC, Total DESC
                   LIMIT 20",
                ("@ini", inicio.Date), ("@fim", fim.Date.AddDays(1)));
        }

        private static DataTable Consultar(string sql, params (string nome, object valor)[] parametros)
        {
            var tabela = new DataTable();
            using (var conn = Abrir())
            using (var cmd = Comando(conn, sql, parametros))
            using (var da = new MySqlDataAdapter(cmd))
            {
                da.Fill(tabela);
            }
            return tabela;
        }

        // ------------------------- DASHBOARD -------------------------

        public Indicadores ObterIndicadores()
        {
            var ind = new Indicadores();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT
                    (SELECT COALESCE(SUM(valor_total), 0) FROM vendas WHERE status = 'CONCLUIDA' AND DATE(data_venda) = CURDATE()) AS vendas_hoje,
                    (SELECT COUNT(*) FROM vendas WHERE status = 'CONCLUIDA' AND DATE(data_venda) = CURDATE()) AS qtd_hoje,
                    (SELECT COALESCE(SUM(valor_total), 0) FROM vendas WHERE status = 'CONCLUIDA'
                        AND YEAR(data_venda) = YEAR(CURDATE()) AND MONTH(data_venda) = MONTH(CURDATE())) AS vendas_mes,
                    (SELECT COUNT(*) FROM vw_estoque_baixo) AS estoque_baixo,
                    (SELECT COUNT(*) FROM clientes WHERE ativo = 1) AS clientes,
                    (SELECT COUNT(*) FROM produtos WHERE ativo = 1) AS produtos"))
            using (var rd = cmd.ExecuteReader())
            {
                if (rd.Read())
                {
                    ind.VendasHoje = rd.Dec("vendas_hoje");
                    ind.QuantidadeVendasHoje = rd.Int("qtd_hoje");
                    ind.VendasMes = rd.Dec("vendas_mes");
                    ind.EstoqueBaixo = rd.Int("estoque_baixo");
                    ind.TotalClientes = rd.Int("clientes");
                    ind.TotalProdutos = rd.Int("produtos");
                }
            }
            return ind;
        }

        /// <summary>Total vendido por dia nos últimos N dias (dias sem venda aparecem com zero) - alimenta o gráfico.</summary>
        public List<KeyValuePair<string, decimal>> VendasUltimosDias(int dias)
        {
            var porDia = new Dictionary<DateTime, decimal>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT DATE(data_venda) AS dia, SUM(valor_total) AS total
                    FROM vendas
                   WHERE status = 'CONCLUIDA' AND data_venda >= @ini
                   GROUP BY DATE(data_venda)", ("@ini", DateTime.Today.AddDays(-(dias - 1)))))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    porDia[rd.Data("dia").Date] = rd.Dec("total");
            }

            var resultado = new List<KeyValuePair<string, decimal>>();
            for (int i = dias - 1; i >= 0; i--)
            {
                DateTime dia = DateTime.Today.AddDays(-i);
                decimal valor = porDia.ContainsKey(dia) ? porDia[dia] : 0m;
                resultado.Add(new KeyValuePair<string, decimal>(dia.ToString("dd/MM"), valor));
            }
            return resultado;
        }
    }

    public class PedidoCompraDAO : DaoBase
    {
        /// <summary>
        /// Registra o pedido de compra (status ABERTO) com seus itens e atualiza o vínculo N:N
        /// Fornecedor x Produto (preço de compra), tudo na mesma transação.
        /// </summary>
        public int Criar(PedidoCompra pedido)
        {
            if (pedido.Itens == null || pedido.Itens.Count == 0)
                throw new NegocioException("O pedido precisa ter pelo menos um item.");

            return EmTransacao((conn, tx) =>
            {
                pedido.ValorTotal = pedido.Itens.Sum(i => i.Subtotal);
                int id;
                using (var cmd = Comando(conn, tx,
                    "INSERT INTO pedidos_compra (fornecedor_id, usuario_id, valor_total) VALUES (@f, @u, @v)",
                    ("@f", pedido.FornecedorId), ("@u", pedido.UsuarioId), ("@v", pedido.ValorTotal)))
                {
                    cmd.ExecuteNonQuery();
                    id = (int)cmd.LastInsertedId;
                }

                foreach (ItemPedidoCompra item in pedido.Itens)
                {
                    using (var cmd = Comando(conn, tx,
                        "INSERT INTO itens_pedido_compra (pedido_id, produto_id, quantidade, preco_unitario) VALUES (@pd, @p, @q, @pr)",
                        ("@pd", id), ("@p", item.ProdutoId), ("@q", item.Quantidade), ("@pr", item.PrecoUnitario)))
                        cmd.ExecuteNonQuery();

                    using (var cmd = Comando(conn, tx,
                        @"INSERT INTO produto_fornecedor (produto_id, fornecedor_id, preco_compra) VALUES (@p, @f, @pr)
                          ON DUPLICATE KEY UPDATE preco_compra = VALUES(preco_compra)",
                        ("@p", item.ProdutoId), ("@f", pedido.FornecedorId), ("@pr", item.PrecoUnitario)))
                        cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar(conn, tx, "INSERT", "pedidos_compra", id,
                    "Pedido de R$ " + pedido.ValorTotal.ToString("N2"));
                return id;
            });
        }

        /// <summary>Recebe o pedido: dá entrada de todos os itens no estoque e marca como RECEBIDO.</summary>
        public void Receber(int pedidoId, int usuarioId)
        {
            ExecutarTransacao((conn, tx) =>
            {
                string status;
                using (var cmd = Comando(conn, tx, "SELECT status FROM pedidos_compra WHERE id = @id FOR UPDATE", ("@id", pedidoId)))
                {
                    object r = cmd.ExecuteScalar();
                    if (r == null) throw new NegocioException("Pedido não encontrado.");
                    status = Convert.ToString(r);
                }
                if (status != "ABERTO")
                    throw new NegocioException("Somente pedidos ABERTOS podem ser recebidos (status atual: " + status + ").");

                var itens = new List<(int produtoId, int qtd)>();
                using (var cmd = Comando(conn, tx, "SELECT produto_id, quantidade FROM itens_pedido_compra WHERE pedido_id = @id", ("@id", pedidoId)))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) itens.Add((rd.Int("produto_id"), rd.Int("quantidade")));
                }

                foreach (var it in itens)
                    EstoqueDAO.AplicarMovimentacao(conn, tx, it.produtoId, "ENTRADA", it.qtd,
                        "Recebimento do pedido de compra #" + pedidoId, usuarioId, null, pedidoId);

                using (var cmd = Comando(conn, tx,
                    "UPDATE pedidos_compra SET status = 'RECEBIDO', data_recebimento = NOW() WHERE id = @id", ("@id", pedidoId)))
                    cmd.ExecuteNonQuery();

                AuditoriaDAO.Registrar(conn, tx, "UPDATE", "pedidos_compra", pedidoId, "Pedido recebido e estoque atualizado");
            });
        }

        public void Cancelar(int pedidoId)
        {
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                "UPDATE pedidos_compra SET status = 'CANCELADO' WHERE id = @id AND status = 'ABERTO'", ("@id", pedidoId)))
            {
                if (cmd.ExecuteNonQuery() == 0)
                    throw new NegocioException("Somente pedidos ABERTOS podem ser cancelados.");
            }
            AuditoriaDAO.Registrar("UPDATE", "pedidos_compra", pedidoId, "Pedido cancelado");
        }

        public List<PedidoCompra> Listar()
        {
            var lista = new List<PedidoCompra>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT pc.id, pc.data_pedido, pc.fornecedor_id, f.razao_social, pc.usuario_id, pc.status, pc.valor_total
                    FROM pedidos_compra pc JOIN fornecedores f ON f.id = pc.fornecedor_id
                   ORDER BY pc.data_pedido DESC, pc.id DESC"))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new PedidoCompra
                    {
                        Id = rd.Int("id"),
                        DataPedido = rd.Data("data_pedido"),
                        FornecedorId = rd.Int("fornecedor_id"),
                        Fornecedor = rd.Str("razao_social"),
                        UsuarioId = rd.Int("usuario_id"),
                        Status = rd.Str("status"),
                        ValorTotal = rd.Dec("valor_total")
                    });
            }
            return lista;
        }

        public List<ItemPedidoCompra> Itens(int pedidoId)
        {
            var lista = new List<ItemPedidoCompra>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT i.produto_id, p.codigo, p.nome, i.quantidade, i.preco_unitario
                    FROM itens_pedido_compra i JOIN produtos p ON p.id = i.produto_id
                   WHERE i.pedido_id = @id ORDER BY p.nome", ("@id", pedidoId)))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new ItemPedidoCompra
                    {
                        ProdutoId = rd.Int("produto_id"),
                        Codigo = rd.Str("codigo"),
                        Produto = rd.Str("nome"),
                        Quantidade = rd.Int("quantidade"),
                        PrecoUnitario = rd.Dec("preco_unitario")
                    });
            }
            return lista;
        }
    }
}
