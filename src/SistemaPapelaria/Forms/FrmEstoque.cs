using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>
    /// Controle de estoque: posição atual (com filtro por categoria e estoque baixo),
    /// movimentação manual (entrada/saída) e histórico de movimentações do produto selecionado.
    /// </summary>
    public class FrmEstoque : Form
    {
        private readonly ProdutoDAO _produtoDao = new ProdutoDAO();
        private readonly CategoriaDAO _categoriaDao = new CategoriaDAO();
        private readonly EstoqueDAO _estoqueDao = new EstoqueDAO();

        private readonly TextBox txtBusca = new TextBox();
        private readonly ComboBox cboCategoria = new ComboBox();
        private readonly CheckBox chkBaixo = new CheckBox();
        private readonly DataGridView gridProdutos = new DataGridView();
        private readonly DataGridView gridMov = new DataGridView();

        private readonly Label lblProduto = new Label();
        private readonly ComboBox cboTipo = new ComboBox();
        private readonly NumericUpDown nudQtd = new NumericUpDown();
        private readonly TextBox txtMotivo = new TextBox();

        public FrmEstoque()
        {
            Text = "Controle de Estoque";
            Size = new Size(1180, 700);
            MinimumSize = new Size(1000, 580);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);

            // ---------- filtros ----------
            var pnlFiltros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 8, 0) };
            pnlFiltros.Controls.Add(new Label { Text = "Pesquisar:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            txtBusca.Width = 220;
            txtBusca.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Carregar(); } };
            pnlFiltros.Controls.Add(txtBusca);
            cboCategoria.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCategoria.Width = 200;
            cboCategoria.SelectionChangeCommitted += (s, e) => Carregar();
            pnlFiltros.Controls.Add(cboCategoria);
            chkBaixo.Text = "Somente estoque baixo";
            chkBaixo.AutoSize = true;
            chkBaixo.Margin = new Padding(8, 6, 0, 0);
            chkBaixo.CheckedChanged += (s, e) => Carregar();
            pnlFiltros.Controls.Add(chkBaixo);
            var btnBuscar = new Button { Text = "Buscar" };
            btnBuscar.Click += (s, e) => Carregar();
            pnlFiltros.Controls.Add(btnBuscar);

            // ---------- painel de movimentação (direita) ----------
            var pnlMov = new Panel { Dock = DockStyle.Right, Width = 340, Padding = new Padding(12), BackColor = Color.FromArgb(240, 243, 246) };
            var fluxo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            fluxo.Controls.Add(new Label { Text = "Movimentar estoque", Font = new Font(Font, FontStyle.Bold), AutoSize = true });
            fluxo.Controls.Add(new Label { Text = "Produto selecionado:", AutoSize = true, Margin = new Padding(3, 12, 3, 2) });
            lblProduto.AutoSize = false;
            lblProduto.Width = 300;
            lblProduto.Height = 40;
            lblProduto.Text = "(selecione um produto na grade)";
            fluxo.Controls.Add(lblProduto);
            fluxo.Controls.Add(new Label { Text = "Tipo:", AutoSize = true, Margin = new Padding(3, 8, 3, 2) });
            cboTipo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboTipo.Items.AddRange(new object[] { "ENTRADA", "SAIDA" });
            cboTipo.SelectedIndex = 0;
            cboTipo.Width = 300;
            fluxo.Controls.Add(cboTipo);
            fluxo.Controls.Add(new Label { Text = "Quantidade:", AutoSize = true, Margin = new Padding(3, 8, 3, 2) });
            nudQtd.Minimum = 1;
            nudQtd.Maximum = 100000;
            nudQtd.Value = 1;
            nudQtd.Width = 300;
            fluxo.Controls.Add(nudQtd);
            fluxo.Controls.Add(new Label { Text = "Motivo *", AutoSize = true, Margin = new Padding(3, 8, 3, 2) });
            txtMotivo.Width = 300;
            txtMotivo.MaxLength = 100;
            fluxo.Controls.Add(txtMotivo);
            var btnRegistrar = new Button { Text = "Registrar movimentação", Width = 300, Height = 36, Margin = new Padding(3, 16, 3, 3) };
            btnRegistrar.Click += (s, e) => Registrar();
            fluxo.Controls.Add(btnRegistrar);
            pnlMov.Controls.Add(fluxo);

            // ---------- grades ----------
            GridHelper.Configurar(gridProdutos);
            gridProdutos.Dock = DockStyle.Fill;
            gridProdutos.SelectionChanged += (s, e) => ProdutoSelecionado();

            GridHelper.Configurar(gridMov);
            gridMov.Dock = DockStyle.Fill;
            var pnlHistorico = new Panel { Dock = DockStyle.Bottom, Height = 240 };
            pnlHistorico.Controls.Add(gridMov);
            pnlHistorico.Controls.Add(new Label
            {
                Text = "Histórico de movimentações (produto selecionado; sem seleção, mostra as últimas 200)",
                Dock = DockStyle.Top,
                Height = 26,
                Padding = new Padding(4, 5, 0, 0),
                Font = new Font(Font, FontStyle.Bold)
            });

            Controls.Add(gridProdutos);
            Controls.Add(pnlHistorico);
            Controls.Add(pnlMov);
            Controls.Add(pnlFiltros);

            Tema.Aplicar(this);
            Load += (s, e) => Inicializar();
        }

        private void Inicializar()
        {
            try
            {
                var categorias = new List<Categoria> { new Categoria { Id = 0, Nome = "(Todas as categorias)" } };
                categorias.AddRange(_categoriaDao.Listar());
                cboCategoria.DataSource = categorias;
                Carregar();
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao carregar o estoque: " + ex.Message); }
        }

        private void Carregar()
        {
            try
            {
                int? categoriaId = (cboCategoria.SelectedItem as Categoria)?.Id;
                gridProdutos.DataSource = _produtoDao.Listar(txtBusca.Text.Trim(), categoriaId, chkBaixo.Checked, false);
                GridHelper.Formatar(gridProdutos);
                GridHelper.MostrarApenas(gridProdutos, "Codigo", "Nome", "Categoria", "Quantidade", "EstoqueMinimo", "PrecoCusto", "PrecoVenda");

                foreach (DataGridViewRow linha in gridProdutos.Rows)
                {
                    var p = linha.DataBoundItem as Produto;
                    if (p != null && p.EstoqueBaixo && p.Ativo)
                        linha.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                }
                ProdutoSelecionado();
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao consultar o estoque: " + ex.Message); }
        }

        private Produto ProdutoAtual => gridProdutos.CurrentRow?.DataBoundItem as Produto;

        private void ProdutoSelecionado()
        {
            var p = ProdutoAtual;
            lblProduto.Text = p == null ? "(selecione um produto na grade)" : p.Codigo + " - " + p.Nome + "\nEm estoque: " + p.Quantidade;
            CarregarMovimentacoes(p?.Id);
        }

        private void CarregarMovimentacoes(int? produtoId)
        {
            try
            {
                gridMov.DataSource = _estoqueDao.ListarMovimentacoes(produtoId);
                GridHelper.Formatar(gridMov);
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao carregar o histórico: " + ex.Message); }
        }

        private void Registrar()
        {
            var p = ProdutoAtual;
            if (p == null) { Mensagens.Aviso("Selecione um produto."); return; }
            if (string.IsNullOrWhiteSpace(txtMotivo.Text)) { Mensagens.Aviso("Informe o motivo da movimentação."); return; }

            string tipo = (string)cboTipo.SelectedItem;
            int quantidade = (int)nudQtd.Value;

            if (!Mensagens.Confirmar("Registrar " + tipo + " de " + quantidade + " unidade(s) de \"" + p.Nome + "\"?"))
                return;

            try
            {
                _estoqueDao.Movimentar(p.Id, tipo, quantidade, txtMotivo.Text.Trim(), Sessao.Atual.Id);
                Mensagens.Info("Movimentação registrada.");
                txtMotivo.Clear();
                nudQtd.Value = 1;

                int idSelecionado = p.Id;
                Carregar();
                foreach (DataGridViewRow linha in gridProdutos.Rows)
                {
                    if (((Produto)linha.DataBoundItem).Id == idSelecionado)
                    {
                        gridProdutos.CurrentCell = linha.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                        break;
                    }
                }
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao movimentar o estoque: " + ex.Message); }
        }
    }
}
