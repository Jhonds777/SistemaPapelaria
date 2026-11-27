using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;

namespace SistemaPapelaria.Forms
{
    /// <summary>CRUD de categorias de produtos.</summary>
    public class FrmCategorias : FrmCrudBase
    {
        private readonly CategoriaDAO _dao = new CategoriaDAO();
        private TextBox txtNome, txtDescricao;

        protected override string Titulo => "Cadastro de Categorias";
        protected override string NomeTabela => "categorias";

        protected override void ConstruirCampos()
        {
            txtNome = AddTexto("Nome *", 60);
            txtDescricao = AddTexto("Descrição", 150);
        }

        protected override void CarregarGrid(string busca)
        {
            PopularGrid(_dao.Listar(busca));
        }

        protected override void PreencherCampos(object item)
        {
            var c = (Categoria)item;
            IdAtual = c.Id;
            txtNome.Text = c.Nome;
            txtDescricao.Text = c.Descricao;
        }

        protected override void LimparCamposEspecificos()
        {
            txtNome.Clear();
            txtDescricao.Clear();
            txtNome.Focus();
        }

        protected override string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text)) return "Informe o nome da categoria.";
            return null;
        }

        protected override int SalvarRegistro(out bool novo)
        {
            var c = new Categoria { Id = IdAtual, Nome = txtNome.Text.Trim(), Descricao = NuloSeVazio(txtDescricao.Text) };
            novo = IdAtual == 0;
            if (novo) return _dao.Inserir(c);
            _dao.Atualizar(c);
            return c.Id;
        }

        protected override string ExcluirRegistro() => _dao.Excluir(IdAtual);
        protected override string DescricaoAuditoria() => txtNome.Text.Trim();
    }
}
