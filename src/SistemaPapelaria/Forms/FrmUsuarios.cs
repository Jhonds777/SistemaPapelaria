using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>CRUD de usuários do sistema (somente administrador).</summary>
    public class FrmUsuarios : FrmCrudBase
    {
        private readonly UsuarioDAO _dao = new UsuarioDAO();
        private readonly PerfilDAO _perfilDao = new PerfilDAO();
        private TextBox txtNome, txtLogin, txtSenha;
        private ComboBox cboPerfil;
        private CheckBox chkAtivo;

        protected override string Titulo => "Cadastro de Usuários";
        protected override string NomeTabela => "usuarios";

        protected override void ConstruirCampos()
        {
            txtNome = AddTexto("Nome *", 100);
            txtLogin = AddTexto("Login *", 30);
            txtSenha = AddTexto("Senha * (ao editar, deixe em branco para manter)", 50, true);
            cboPerfil = AddCombo("Perfil de acesso *");
            cboPerfil.DisplayMember = "Nome";
            cboPerfil.ValueMember = "Id";
            cboPerfil.DataSource = _perfilDao.Listar();
            chkAtivo = AddCheck("Usuário ativo");
        }

        protected override void CarregarGrid(string busca)
        {
            PopularGrid(_dao.Listar(busca));
        }

        protected override void PreencherCampos(object item)
        {
            var u = (Usuario)item;
            IdAtual = u.Id;
            txtNome.Text = u.Nome;
            txtLogin.Text = u.Login;
            txtSenha.Clear();
            cboPerfil.SelectedValue = u.PerfilId;
            chkAtivo.Checked = u.Ativo;
        }

        protected override void LimparCamposEspecificos()
        {
            txtNome.Clear();
            txtLogin.Clear();
            txtSenha.Clear();
            cboPerfil.SelectedIndex = -1;
            chkAtivo.Checked = true;
            txtNome.Focus();
        }

        protected override string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text)) return "Informe o nome do usuário.";
            if (txtLogin.Text.Trim().Length < 3 || txtLogin.Text.Contains(' ')) return "O login deve ter ao menos 3 caracteres e não pode ter espaços.";
            if (cboPerfil.SelectedValue == null) return "Selecione o perfil de acesso.";
            if (IdAtual == 0 && txtSenha.Text.Length == 0) return "Informe a senha do novo usuário.";
            if (txtSenha.Text.Length > 0 && txtSenha.Text.Length < 6) return "A senha deve ter pelo menos 6 caracteres.";
            if (Sessao.Atual != null && IdAtual == Sessao.Atual.Id && !chkAtivo.Checked)
                return "Você não pode inativar o seu próprio usuário.";
            return null;
        }

        protected override int SalvarRegistro(out bool novo)
        {
            var u = new Usuario
            {
                Id = IdAtual,
                Nome = txtNome.Text.Trim(),
                Login = txtLogin.Text.Trim(),
                PerfilId = (int)cboPerfil.SelectedValue,
                Ativo = chkAtivo.Checked
            };
            novo = IdAtual == 0;
            if (novo) return _dao.Inserir(u, txtSenha.Text);
            _dao.Atualizar(u, txtSenha.Text);
            return u.Id;
        }

        protected override string ExcluirRegistro()
        {
            if (Sessao.Atual != null && IdAtual == Sessao.Atual.Id)
                throw new NegocioException("Você não pode excluir o usuário que está logado.");
            return _dao.Excluir(IdAtual);
        }

        protected override string DescricaoAuditoria() => txtLogin.Text.Trim();
    }
}
