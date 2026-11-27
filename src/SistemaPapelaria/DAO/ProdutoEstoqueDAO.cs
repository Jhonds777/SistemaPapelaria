using System.Text;
using MySql.Data.MySqlClient;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.DAO
{
    public class ProdutoDAO : DaoBase
    {
        /// <summary>
        /// Pesquisa produtos (com estoque e promoção vigente) por nome/código, categoria e/ou estoque baixo.
        /// Todos os filtros são opcionais e todos os valores são parametrizados.
        /// </summary>
        public List<Produto> Listar(string busca = "", int? categoriaId = null,
                                    bool somenteEstoqueBaixo = false, bool somenteAtivos = false)
        {
            var sql = new StringBuilder(
                @"SELECT id, codigo, nome, descricao, categoria_id, categoria, preco_custo, preco_venda,
                         ativo, quantidade, estoque_minimo, percentual_promocao
                    FROM vw_produtos_estoque
                   WHERE (nome LIKE @b OR codigo LIKE @b OR descricao LIKE @b)");

            if (categoriaId.HasValue && categoriaId.Value > 0) sql.Append(" AND categoria_id = @cat");
            if (somenteEstoqueBaixo) sql.Append(" AND quantidade <= estoque_minimo");
            if (somenteAtivos) sql.Append(" AND ativo = 1");
            sql.Append(" ORDER BY nome");

            var lista = new List<Produto>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn, sql.ToString(), ("@b", "%" + busca + "%")))
            {
                if (categoriaId.HasValue && categoriaId.Value > 0)
                    cmd.Parameters.AddWithValue("@cat", categoriaId.Value);

                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        lista.Add(new Produto
                        {
                            Id = rd.Int("id"),
                            Codigo = rd.Str("codigo"),
                            Nome = rd.Str("nome"),
                            Descricao = rd.Str("descricao"),
                            CategoriaId = rd.Int("categoria_id"),
                            Categoria = rd.Str("categoria"),
                            PrecoCusto = rd.Dec("preco_custo"),
                            PrecoVenda = rd.Dec("preco_venda"),
                            Ativo = rd.Bool("ativo"),
                            Quantidade = rd.Int("quantidade"),
                            EstoqueMinimo = rd.Int("estoque_minimo"),
                            PercentualPromocao = rd.Dec("percentual_promocao")
                        });
                }
            }
            return lista;
        }

        /// <summary>Insere o produto e já cria a linha de estoque (quantidade 0) na mesma transação.</summary>
        public int Inserir(Produto p)
        {
            return EmTransacao((conn, tx) =>
            {
                int id;
                using (var cmd = Comando(conn, tx,
                    @"INSERT INTO produtos (codigo, nome, descricao, categoria_id, preco_custo, preco_venda, ativo)
                      VALUES (@cod, @n, @d, @cat, @custo, @venda, @a)",
                    ("@cod", p.Codigo), ("@n", p.Nome), ("@d", p.Descricao), ("@cat", p.CategoriaId),
                    ("@custo", p.PrecoCusto), ("@venda", p.PrecoVenda), ("@a", p.Ativo)))
                {
                    cmd.ExecuteNonQuery();
                    id = (int)cmd.LastInsertedId;
                }

                using (var cmd = Comando(conn, tx,
                    "INSERT INTO estoque (produto_id, quantidade, estoque_minimo) VALUES (@id, 0, @min)",
                    ("@id", id), ("@min", p.EstoqueMinimo)))
                    cmd.ExecuteNonQuery();

                return id;
            });
        }

        public void Atualizar(Produto p)
        {
            ExecutarTransacao((conn, tx) =>
            {
                using (var cmd = Comando(conn, tx,
                    @"UPDATE produtos SET codigo=@cod, nome=@n, descricao=@d, categoria_id=@cat,
                             preco_custo=@custo, preco_venda=@venda, ativo=@a WHERE id=@id",
                    ("@cod", p.Codigo), ("@n", p.Nome), ("@d", p.Descricao), ("@cat", p.CategoriaId),
                    ("@custo", p.PrecoCusto), ("@venda", p.PrecoVenda), ("@a", p.Ativo), ("@id", p.Id)))
                    cmd.ExecuteNonQuery();

                using (var cmd = Comando(conn, tx,
                    "UPDATE estoque SET estoque_minimo=@min WHERE produto_id=@id",
                    ("@min", p.EstoqueMinimo), ("@id", p.Id)))
                    cmd.ExecuteNonQuery();
            });
        }

        public string Excluir(int id) => ExcluirOuInativar("produtos", id, true);
    }

    public class EstoqueDAO : DaoBase
    {
        /// <summary>
        /// Aplica uma movimentação (ENTRADA ou SAIDA) dentro de uma transação já aberta:
        /// trava a linha do estoque, valida saldo, atualiza a quantidade e grava o histórico.
        /// É reutilizada por venda, cancelamento de venda, recebimento de compra e ajuste manual.
        /// </summary>
        public static void AplicarMovimentacao(MySqlConnection conn, MySqlTransaction tx, int produtoId, string tipo,
            int quantidade, string motivo, int usuarioId, int? vendaId, int? pedidoCompraId, string rotuloProduto = null)
        {
            if (quantidade <= 0)
                throw new NegocioException("A quantidade deve ser maior que zero.");
            if (tipo != "ENTRADA" && tipo != "SAIDA")
                throw new NegocioException("Tipo de movimentação inválido: " + tipo);

            int atual;
            using (var cmd = Comando(conn, tx, "SELECT quantidade FROM estoque WHERE produto_id = @p FOR UPDATE", ("@p", produtoId)))
            {
                object r = cmd.ExecuteScalar();
                if (r == null)
                    throw new NegocioException("O produto não possui registro de estoque.");
                atual = Convert.ToInt32(r);
            }

            int novo = tipo == "ENTRADA" ? atual + quantidade : atual - quantidade;
            if (novo < 0)
                throw new NegocioException("Estoque insuficiente" + (rotuloProduto != null ? " para \"" + rotuloProduto + "\"" : "")
                                           + " (disponível: " + atual + ", solicitado: " + quantidade + ").");

            using (var cmd = Comando(conn, tx, "UPDATE estoque SET quantidade = @q WHERE produto_id = @p",
                ("@q", novo), ("@p", produtoId)))
                cmd.ExecuteNonQuery();

            using (var cmd = Comando(conn, tx,
                @"INSERT INTO movimentacoes_estoque (produto_id, tipo, quantidade, motivo, usuario_id, venda_id, pedido_compra_id)
                  VALUES (@p, @t, @q, @m, @u, @v, @pc)",
                ("@p", produtoId), ("@t", tipo), ("@q", quantidade), ("@m", motivo),
                ("@u", usuarioId), ("@v", vendaId), ("@pc", pedidoCompraId)))
                cmd.ExecuteNonQuery();
        }

        /// <summary>Movimentação manual (entrada/saída) feita pela tela de estoque.</summary>
        public void Movimentar(int produtoId, string tipo, int quantidade, string motivo, int usuarioId)
        {
            ExecutarTransacao((conn, tx) =>
            {
                AplicarMovimentacao(conn, tx, produtoId, tipo, quantidade, motivo, usuarioId, null, null);
                AuditoriaDAO.Registrar(conn, tx, "MOVIMENTACAO", "estoque", produtoId,
                    tipo + " de " + quantidade + " un. - " + motivo);
            });
        }

        public List<MovimentacaoEstoque> ListarMovimentacoes(int? produtoId = null, int limite = 200)
        {
            string sql = @"SELECT m.id, m.data_hora, p.codigo, p.nome AS produto, m.tipo, m.quantidade, m.motivo, u.nome AS usuario
                             FROM movimentacoes_estoque m
                             JOIN produtos p ON p.id = m.produto_id
                             JOIN usuarios u ON u.id = m.usuario_id"
                         + (produtoId.HasValue ? " WHERE m.produto_id = @p" : "")
                         + " ORDER BY m.data_hora DESC, m.id DESC LIMIT @lim";

            var lista = new List<MovimentacaoEstoque>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn, sql, ("@lim", Math.Max(1, limite))))
            {
                if (produtoId.HasValue) cmd.Parameters.AddWithValue("@p", produtoId.Value);
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        lista.Add(new MovimentacaoEstoque
                        {
                            Id = rd.Int("id"),
                            DataHora = rd.Data("data_hora"),
                            Codigo = rd.Str("codigo"),
                            Produto = rd.Str("produto"),
                            Tipo = rd.Str("tipo"),
                            Quantidade = rd.Int("quantidade"),
                            Motivo = rd.Str("motivo"),
                            Usuario = rd.Str("usuario")
                        });
                }
            }
            return lista;
        }
    }
}
