using System.ComponentModel;
using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>
    /// Registro de venda: escolhe cliente e forma de pagamento, pesquisa produtos (por nome/código e categoria),
    /// monta o carrinho, calcula automaticamente subtotal/total e finaliza (transação + baixa de estoque no DAO).
    /// </summary>
    public class FrmVenda : Form
    {
        private readonly ClienteDAO _clienteDao = new ClienteDAO();
        private readonly ProdutoDAO _produtoDao = new ProdutoDAO();
        private readonly CategoriaDAO _categoriaDao = new CategoriaDAO();
        private readonly FormaPagamentoDAO _formaDao = new FormaPagamentoDAO();
        private readonly VendaDAO _vendaDao = new VendaDAO();

        private readonly BindingList<ItemVenda> _itens = new BindingList<ItemVenda>();
        private bool _atualizando;

        private readonly TextBox txtBuscaCliente = new TextBox();
        private readonly ComboBox cboCliente = new ComboBox();
        private readonly ComboBox cboForma = new ComboBox();

        private readonly TextBox txtBuscaProduto = new TextBox();
        private readonly ComboBox cboCategoria = new ComboBox();
        private readonly DataGridView gridProdutos = new DataGridView();
        private readonly NumericUpDown nudQtd = new NumericUpDown();

        private readonly DataGridView gridCarrinho = new DataGridView();
        private readonly NumericUpDown nudDesconto = new NumericUpDown();
        private readonly Label lblSubtotal = new Label();
        private readonly Label lblTotal = new Label();

        public FrmVenda()
        {
            Text = "Nova Venda";
            Size = new Size(1200, 700);
            MinimumSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);

            // ---------------- topo: cliente e pagamento ----------------
            var pnlTopo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(8, 10, 8, 0) };
            pnlTopo.Controls.Add(new Label { Text = "Buscar cliente:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            txtBuscaCliente.Width = 150;
            txtBuscaCliente.TextChanged += (s, e) => CarregarClientes();
            pnlTopo.Controls.Add(txtBuscaCliente);
            pnlTopo.Controls.Add(new Label { Text = "Cliente:", AutoSize = true, Margin = new Padding(14, 6, 4, 0) });
            cboCliente.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCliente.Width = 260;
            pnlTopo.Controls.Add(cboCliente);
            pnlTopo.Controls.Add(new Label { Text = "Pagamento:", AutoSize = true, Margin = new Padding(14, 6, 4, 0) });
            cboForma.DropDownStyle = ComboBoxStyle.DropDownList;
            cboForma.Width = 170;
            pnlTopo.Controls.Add(cboForma);

            // ---------------- lado esquerdo: produtos ----------------
            var pnlProdutos = new Panel { Dock = DockStyle.Fill };
            GridHelper.Configurar(gridProdutos);
            gridProdutos.Dock = DockStyle.Fill;
            gridProdutos.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) AdicionarItem(); };

            var pnlBuscaProduto = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(4, 6, 4, 0) };
            pnlBuscaProduto.Controls.Add(new Label { Text = "Produto:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            txtBuscaProduto.Width = 170;
            txtBuscaProduto.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BuscarProdutos(); }
            };
            pnlBuscaProduto.Controls.Add(txtBuscaProduto);
            cboCategoria.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCategoria.Width = 170;
            cboCategoria.SelectionChangeCommitted += (s, e) => BuscarProdutos();
            pnlBuscaProduto.Controls.Add(cboCategoria);
            var btnBuscar = new Button { Text = "Buscar", Width = 80 };
            btnBuscar.Click += (s, e) => BuscarProdutos();
            pnlBuscaProduto.Controls.Add(btnBuscar);

            var pnlAdicionar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(4, 8, 4, 0) };
            pnlAdicionar.Controls.Add(new Label { Text = "Quantidade:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            nudQtd.Minimum = 1;
            nudQtd.Maximum = 10000;
            nudQtd.Value = 1;
            nudQtd.Width = 70;
            pnlAdicionar.Controls.Add(nudQtd);
            var btnAdicionar = new Button { Text = "Adicionar ao carrinho  ▶", Width = 190, Height = 30 };
            btnAdicionar.Click += (s, e) => AdicionarItem();
            pnlAdicionar.Controls.Add(btnAdicionar);

            pnlProdutos.Controls.Add(gridProdutos);
            pnlProdutos.Controls.Add(pnlBuscaProduto);
            pnlProdutos.Controls.Add(pnlAdicionar);

            // ---------------- lado direito: carrinho ----------------
            var pnlCarrinho = new Panel { Dock = DockStyle.Fill };
            GridHelper.Configurar(gridCarrinho);
            gridCarrinho.Dock = DockStyle.Fill;
            gridCarrinho.DataSource = _itens;
            var tituloCarrinho = new Label
            {
                Text = "Itens da venda",
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(4, 8, 0, 0),
                Font = new Font(Font, FontStyle.Bold)
            };
            pnlCarrinho.Controls.Add(gridCarrinho);
            pnlCarrinho.Controls.Add(tituloCarrinho);

            var corpo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(6) };
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            corpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            corpo.Controls.Add(pnlProdutos, 0, 0);
            corpo.Controls.Add(pnlCarrinho, 1, 0);

            // ---------------- rodapé: totais e ações ----------------
            var pnlRodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 74, Padding = new Padding(8, 12, 8, 0), BackColor = Color.FromArgb(236, 240, 243) };
            var btnRemover = new Button { Text = "Remover item", Width = 120, Height = 36 };
            btnRemover.Click += (s, e) => RemoverItem();
            var btnLimpar = new Button { Text = "Limpar venda", Width = 120, Height = 36 };
            btnLimpar.Click += (s, e) => LimparVenda();

            lblSubtotal.AutoSize = true;
            lblSubtotal.Margin = new Padding(24, 10, 4, 0);
            lblSubtotal.Font = new Font(Font.FontFamily, 11f, FontStyle.Bold);

            var lblDesc = new Label { Text = "Desconto (R$):", AutoSize = true, Margin = new Padding(16, 10, 4, 0) };
            nudDesconto.DecimalPlaces = 2;
            nudDesconto.Minimum = 0;
            nudDesconto.Maximum = 0;
            nudDesconto.Width = 100;
            nudDesconto.Margin = new Padding(0, 7, 0, 0);
            nudDesconto.ValueChanged += (s, e) => AtualizarTotais();

            lblTotal.AutoSize = true;
            lblTotal.Margin = new Padding(24, 4, 4, 0);
            lblTotal.Font = new Font(Font.FontFamily, 16f, FontStyle.Bold);
            lblTotal.ForeColor = Color.FromArgb(39, 174, 96);

            var btnFinalizar = new Button { Text = "Finalizar venda", Width = 150, Height = 40, Margin = new Padding(24, 0, 0, 0) };
            btnFinalizar.BackColor = Color.FromArgb(39, 174, 96);
            btnFinalizar.ForeColor = Color.White;
            btnFinalizar.FlatStyle = FlatStyle.Flat;
            btnFinalizar.Click += (s, e) => FinalizarVenda();

            pnlRodape.Controls.AddRange(new Control[] { btnRemover, btnLimpar, lblSubtotal, lblDesc, nudDesconto, lblTotal, btnFinalizar });

            Controls.Add(corpo);
            Controls.Add(pnlTopo);
            Controls.Add(pnlRodape);

            Tema.Aplicar(this);
            Load += (s, e) => Inicializar();
        }

        private void Inicializar()
        {
            try
            {
                CarregarClientes();

                var formas = _formaDao.Listar();
                cboForma.DataSource = formas;
                if (formas.Count > 0) cboForma.SelectedIndex = 0;

                var categorias = new List<Categoria> { new Categoria { Id = 0, Nome = "(Todas as categorias)" } };
                categorias.AddRange(_categoriaDao.Listar());
                cboCategoria.DataSource = categorias;

                BuscarProdutos();
                OcultarColunasCarrinho();
                AtualizarTotais();
            }
            catch (Exception ex)
            {
                Mensagens.Erro("Erro ao carregar a tela de vendas: " + ex.Message);
            }
        }

        private void CarregarClientes()
        {
            try
            {
                var lista = new List<Cliente> { new Cliente { Id = 0, Nome = "Consumidor final" } };
                lista.AddRange(_clienteDao.Listar(txtBuscaCliente.Text.Trim(), true));
                cboCliente.DataSource = lista;
                cboCliente.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                Mensagens.Erro("Erro ao pesquisar clientes: " + ex.Message);
            }
        }

        private void BuscarProdutos()
        {
            try
            {
                int? categoriaId = (cboCategoria.SelectedItem as Categoria)?.Id;
                gridProdutos.DataSource = _produtoDao.Listar(txtBuscaProduto.Text.Trim(), categoriaId, false, true);
                GridHelper.Formatar(gridProdutos);
                GridHelper.MostrarApenas(gridProdutos, "Codigo", "Nome", "Categoria", "PrecoVenda", "PercentualPromocao", "PrecoFinal", "Quantidade");
            }
            catch (Exception ex)
            {
                Mensagens.Erro("Erro ao pesquisar produtos: " + ex.Message);
            }
        }

        private void OcultarColunasCarrinho()
        {
            GridHelper.Formatar(gridCarrinho);
        }

        private void AdicionarItem()
        {
            var produto = gridProdutos.CurrentRow?.DataBoundItem as Produto;
            if (produto == null)
            {
                Mensagens.Aviso("Selecione um produto na lista.");
                return;
            }

            int quantidade = (int)nudQtd.Value;
            ItemVenda existente = _itens.FirstOrDefault(i => i.ProdutoId == produto.Id);
            int jaNoCarrinho = existente != null ? existente.Quantidade : 0;

            if (jaNoCarrinho + quantidade > produto.Quantidade)
            {
                Mensagens.Aviso("Estoque insuficiente para \"" + produto.Nome + "\".\n" +
                                "Disponível: " + produto.Quantidade + " | Já no carrinho: " + jaNoCarrinho);
                return;
            }

            if (existente != null)
            {
                existente.Quantidade += quantidade;
                _itens.ResetBindings();
            }
            else
            {
                _itens.Add(new ItemVenda
                {
                    ProdutoId = produto.Id,
                    Codigo = produto.Codigo,
                    Produto = produto.Nome,
                    Quantidade = quantidade,
                    PrecoUnitario = produto.PrecoVenda,
                    DescontoPercentual = produto.PercentualPromocao // promoção vigente aplicada automaticamente
                });
            }

            nudQtd.Value = 1;
            GridHelper.Formatar(gridCarrinho);
            AtualizarTotais();
        }

        private void RemoverItem()
        {
            var item = gridCarrinho.CurrentRow?.DataBoundItem as ItemVenda;
            if (item == null)
            {
                Mensagens.Aviso("Selecione um item do carrinho para remover.");
                return;
            }
            _itens.Remove(item);
            AtualizarTotais();
        }

        private void LimparVenda()
        {
            if (_itens.Count > 0 && !Mensagens.Confirmar("Deseja descartar todos os itens da venda?"))
                return;
            _itens.Clear();
            nudDesconto.Value = 0;
            AtualizarTotais();
        }

        /// <summary>Cálculo automático do valor total: subtotal dos itens (com promoções) menos o desconto informado.</summary>
        private void AtualizarTotais()
        {
            if (_atualizando) return;
            _atualizando = true;
            try
            {
                decimal subtotal = _itens.Sum(i => i.Subtotal);
                nudDesconto.Maximum = subtotal; // o desconto nunca pode passar do subtotal
                lblSubtotal.Text = "Subtotal: " + subtotal.ToString("C2");
                lblTotal.Text = "TOTAL: " + (subtotal - nudDesconto.Value).ToString("C2");
            }
            finally { _atualizando = false; }
        }

        private void FinalizarVenda()
        {
            if (_itens.Count == 0)
            {
                Mensagens.Aviso("Adicione ao menos um produto à venda.");
                return;
            }
            var forma = cboForma.SelectedItem as FormaPagamento;
            if (forma == null)
            {
                Mensagens.Aviso("Selecione a forma de pagamento.");
                return;
            }

            var cliente = cboCliente.SelectedItem as Cliente;
            var venda = new Venda
            {
                ClienteId = (cliente != null && cliente.Id > 0) ? cliente.Id : (int?)null,
                UsuarioId = Sessao.Atual.Id,
                FormaPagamentoId = forma.Id,
                Desconto = nudDesconto.Value,
                Itens = _itens.ToList()
            };

            try
            {
                int numero = _vendaDao.Registrar(venda);
                Mensagens.Info("Venda #" + numero + " registrada com sucesso!\nTotal: " + venda.ValorTotal.ToString("C2"));

                _itens.Clear();
                nudDesconto.Value = 0;
                AtualizarTotais();
                BuscarProdutos(); // atualiza o estoque exibido
            }
            catch (NegocioException ex)
            {
                Mensagens.Aviso(ex.Message);
                BuscarProdutos();
            }
            catch (Exception ex)
            {
                Mensagens.Erro("Não foi possível registrar a venda: " + ex.Message);
            }
        }
    }
}
