using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>
    /// CRUD de produtos com pesquisa (nome/código), filtro por categoria e consulta de estoque baixo.
    /// Perfis sem permissão de edição (ex.: Vendedor) usam a tela apenas para consulta.
    /// </summary>
    public class FrmProdutos : FrmCrudBase
    {
        private readonly ProdutoDAO _dao = new ProdutoDAO();
        private readonly CategoriaDAO _categoriaDao = new CategoriaDAO();

        // filtros
        private ComboBox cboFiltroCategoria;
        private CheckBox chkSomenteBaixo;

        // campos de edição
        private TextBox txtCodigo, txtNome, txtDescricao;
        private ComboBox cboCategoria;
        private NumericUpDown nudCusto, nudVenda, nudMinimo;
        private Label lblEstoqueAtual;
        private CheckBox chkAtivo;

        protected override string Titulo => "Cadastro de Produtos";
        protected override string NomeTabela => "produtos";

        protected override void ConstruirCampos()
        {
            // ----- filtros na barra superior -----
            PnlFiltros.Controls.Add(new Label { Text = "Categoria:", AutoSize = true, Margin = new Padding(16, 7, 4, 0) });
            cboFiltroCategoria = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            var todasCategorias = _categoriaDao.Listar();
            var categoriasFiltro = new List<Categoria> { new Categoria { Id = 0, Nome = "(Todas as categorias)" } };
            categoriasFiltro.AddRange(todasCategorias);
            cboFiltroCategoria.DataSource = categoriasFiltro;
            cboFiltroCategoria.SelectionChangeCommitted += (s, e) => Buscar();
            PnlFiltros.Controls.Add(cboFiltroCategoria);

            chkSomenteBaixo = new CheckBox { Text = "Somente estoque baixo", AutoSize = true, Margin = new Padding(12, 6, 0, 0) };
            chkSomenteBaixo.CheckedChanged += (s, e) => Buscar();
            PnlFiltros.Controls.Add(chkSomenteBaixo);

            // ----- campos de edição -----
            txtCodigo = AddTexto("Código / SKU *", 20);
            txtNome = AddTexto("Nome *", 120);
            txtDescricao = AddTexto("Descrição", 255);

            cboCategoria = AddCombo("Categoria *");
            cboCategoria.DisplayMember = "Nome";
            cboCategoria.ValueMember = "Id";
            cboCategoria.DataSource = new List<Categoria>(todasCategorias);

            nudCusto = AddNumero("Preço de custo (R$)", 2, 999999.99m);
            nudVenda = AddNumero("Preço de venda (R$) *", 2, 999999.99m);
            nudMinimo = AddNumero("Estoque mínimo (alerta de estoque baixo)", 0, 100000);
            lblEstoqueAtual = AddInfo("Estoque atual (altere em Estoque > Movimentação)");
            chkAtivo = AddCheck("Produto ativo");

            if (!Sessao.Pode("produtos_editar"))
                ModoConsulta();
        }

        protected override void CarregarGrid(string busca)
        {
            int? categoriaId = (cboFiltroCategoria.SelectedItem as Categoria)?.Id;
            PopularGrid(_dao.Listar(busca, categoriaId, chkSomenteBaixo.Checked));
        }

        protected override void AposPopularGrid()
        {
            // destaca em vermelho claro os produtos ativos com estoque baixo e em cinza os inativos
            foreach (DataGridViewRow linha in Grid.Rows)
            {
                var p = linha.DataBoundItem as Produto;
                if (p == null) continue;
                if (!p.Ativo) linha.DefaultCellStyle.ForeColor = Color.Gray;
                else if (p.EstoqueBaixo) linha.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
            }
        }

        protected override void PreencherCampos(object item)
        {
            var p = (Produto)item;
            IdAtual = p.Id;
            txtCodigo.Text = p.Codigo;
            txtNome.Text = p.Nome;
            txtDescricao.Text = p.Descricao;
            cboCategoria.SelectedValue = p.CategoriaId;
            nudCusto.Value = Math.Min(p.PrecoCusto, nudCusto.Maximum);
            nudVenda.Value = Math.Min(p.PrecoVenda, nudVenda.Maximum);
            nudMinimo.Value = Math.Min(p.EstoqueMinimo, (int)nudMinimo.Maximum);
            lblEstoqueAtual.Text = p.Quantidade.ToString();
            chkAtivo.Checked = p.Ativo;
        }

        protected override void LimparCamposEspecificos()
        {
            txtCodigo.Clear();
            txtNome.Clear();
            txtDescricao.Clear();
            cboCategoria.SelectedIndex = -1;
            nudCusto.Value = 0;
            nudVenda.Value = 0;
            nudMinimo.Value = 5;
            lblEstoqueAtual.Text = "0";
            chkAtivo.Checked = true;
            txtCodigo.Focus();
        }

        protected override string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtCodigo.Text)) return "Informe o código do produto.";
            if (string.IsNullOrWhiteSpace(txtNome.Text)) return "Informe o nome do produto.";
            if (cboCategoria.SelectedValue == null) return "Selecione a categoria.";
            if (nudVenda.Value <= 0) return "O preço de venda deve ser maior que zero.";
            return null;
        }

        protected override int SalvarRegistro(out bool novo)
        {
            var p = new Produto
            {
                Id = IdAtual,
                Codigo = txtCodigo.Text.Trim(),
                Nome = txtNome.Text.Trim(),
                Descricao = NuloSeVazio(txtDescricao.Text),
                CategoriaId = (int)cboCategoria.SelectedValue,
                PrecoCusto = nudCusto.Value,
                PrecoVenda = nudVenda.Value,
                EstoqueMinimo = (int)nudMinimo.Value,
                Ativo = chkAtivo.Checked
            };
            novo = IdAtual == 0;
            if (novo) return _dao.Inserir(p);
            _dao.Atualizar(p);
            return p.Id;
        }

        protected override string ExcluirRegistro() => _dao.Excluir(IdAtual);
        protected override string DescricaoAuditoria() => txtCodigo.Text.Trim() + " - " + txtNome.Text.Trim();
    }
}
