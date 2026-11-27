using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>CRUD de fornecedores.</summary>
    public class FrmFornecedores : FrmCrudBase
    {
        private readonly FornecedorDAO _dao = new FornecedorDAO();
        private TextBox txtRazao, txtCnpj, txtEmail, txtTelefone, txtContato;
        private CheckBox chkAtivo;

        protected override string Titulo => "Cadastro de Fornecedores";
        protected override string NomeTabela => "fornecedores";

        protected override void ConstruirCampos()
        {
            txtRazao = AddTexto("Razão social *", 120);
            txtCnpj = AddTexto("CNPJ * (somente números)", 18);
            txtEmail = AddTexto("E-mail", 100);
            txtTelefone = AddTexto("Telefone", 20);
            txtContato = AddTexto("Pessoa de contato", 80);
            chkAtivo = AddCheck("Fornecedor ativo");
        }

        protected override void CarregarGrid(string busca)
        {
            PopularGrid(_dao.Listar(busca));
        }

        protected override void PreencherCampos(object item)
        {
            var f = (Fornecedor)item;
            IdAtual = f.Id;
            txtRazao.Text = f.RazaoSocial;
            txtCnpj.Text = f.Cnpj;
            txtEmail.Text = f.Email;
            txtTelefone.Text = f.Telefone;
            txtContato.Text = f.Contato;
            chkAtivo.Checked = f.Ativo;
        }

        protected override void LimparCamposEspecificos()
        {
            foreach (TextBox t in new[] { txtRazao, txtCnpj, txtEmail, txtTelefone, txtContato })
                t.Clear();
            chkAtivo.Checked = true;
            txtRazao.Focus();
        }

        protected override string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtRazao.Text)) return "Informe a razão social.";
            if (string.IsNullOrWhiteSpace(txtCnpj.Text)) return "Informe o CNPJ.";
            if (!Validador.CnpjValido(txtCnpj.Text)) return "CNPJ inválido.";
            if (!string.IsNullOrWhiteSpace(txtEmail.Text) && !Validador.EmailValido(txtEmail.Text.Trim())) return "E-mail inválido.";
            return null;
        }

        protected override int SalvarRegistro(out bool novo)
        {
            var f = new Fornecedor
            {
                Id = IdAtual,
                RazaoSocial = txtRazao.Text.Trim(),
                Cnpj = Validador.SomenteDigitos(txtCnpj.Text),
                Email = NuloSeVazio(txtEmail.Text),
                Telefone = NuloSeVazio(txtTelefone.Text),
                Contato = NuloSeVazio(txtContato.Text),
                Ativo = chkAtivo.Checked
            };
            novo = IdAtual == 0;
            if (novo) return _dao.Inserir(f);
            _dao.Atualizar(f);
            return f.Id;
        }

        protected override string ExcluirRegistro() => _dao.Excluir(IdAtual);
        protected override string DescricaoAuditoria() => txtRazao.Text.Trim();
    }
}
