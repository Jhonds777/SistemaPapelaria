using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>CRUD de clientes, com pesquisa por nome, CPF, e-mail ou telefone.</summary>
    public class FrmClientes : FrmCrudBase
    {
        private readonly ClienteDAO _dao = new ClienteDAO();
        private TextBox txtNome, txtCpf, txtEmail, txtTelefone, txtEndereco, txtCidade, txtUf;
        private CheckBox chkAtivo;

        protected override string Titulo => "Cadastro de Clientes";
        protected override string NomeTabela => "clientes";

        protected override void ConstruirCampos()
        {
            txtNome = AddTexto("Nome *", 100);
            txtCpf = AddTexto("CPF (somente números)", 14);
            txtEmail = AddTexto("E-mail", 100);
            txtTelefone = AddTexto("Telefone", 20);
            txtEndereco = AddTexto("Endereço", 150);
            txtCidade = AddTexto("Cidade", 60);
            txtUf = AddTexto("UF", 2);
            txtUf.CharacterCasing = CharacterCasing.Upper;
            chkAtivo = AddCheck("Cliente ativo");
        }

        protected override void CarregarGrid(string busca)
        {
            PopularGrid(_dao.Listar(busca));
        }

        protected override void PreencherCampos(object item)
        {
            var c = (Cliente)item;
            IdAtual = c.Id;
            txtNome.Text = c.Nome;
            txtCpf.Text = c.Cpf;
            txtEmail.Text = c.Email;
            txtTelefone.Text = c.Telefone;
            txtEndereco.Text = c.Endereco;
            txtCidade.Text = c.Cidade;
            txtUf.Text = c.Uf;
            chkAtivo.Checked = c.Ativo;
        }

        protected override void LimparCamposEspecificos()
        {
            foreach (TextBox t in new[] { txtNome, txtCpf, txtEmail, txtTelefone, txtEndereco, txtCidade, txtUf })
                t.Clear();
            chkAtivo.Checked = true;
            txtNome.Focus();
        }

        protected override string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text)) return "Informe o nome do cliente.";
            if (!string.IsNullOrWhiteSpace(txtCpf.Text) && !Validador.CpfValido(txtCpf.Text)) return "CPF inválido.";
            if (!string.IsNullOrWhiteSpace(txtEmail.Text) && !Validador.EmailValido(txtEmail.Text.Trim())) return "E-mail inválido.";
            if (!string.IsNullOrWhiteSpace(txtUf.Text) && txtUf.Text.Trim().Length != 2) return "A UF deve ter 2 letras.";
            return null;
        }

        protected override int SalvarRegistro(out bool novo)
        {
            var c = new Cliente
            {
                Id = IdAtual,
                Nome = txtNome.Text.Trim(),
                Cpf = NuloSeVazio(Validador.SomenteDigitos(txtCpf.Text)),
                Email = NuloSeVazio(txtEmail.Text),
                Telefone = NuloSeVazio(txtTelefone.Text),
                Endereco = NuloSeVazio(txtEndereco.Text),
                Cidade = NuloSeVazio(txtCidade.Text),
                Uf = NuloSeVazio(txtUf.Text),
                Ativo = chkAtivo.Checked
            };

            novo = IdAtual == 0;
            if (novo) return _dao.Inserir(c);
            _dao.Atualizar(c);
            return c.Id;
        }

        protected override string ExcluirRegistro() => _dao.Excluir(IdAtual);
        protected override string DescricaoAuditoria() => txtNome.Text.Trim();
    }
}
