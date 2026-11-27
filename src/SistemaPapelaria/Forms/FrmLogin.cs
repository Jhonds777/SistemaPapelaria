using System.Drawing.Drawing2D;
using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>Tela de login. Retorna DialogResult.OK e preenche Sessao.Atual quando as credenciais são válidas.</summary>
    public class FrmLogin : Form
    {
        private readonly TextBox txtLogin = new TextBox();
        private readonly TextBox txtSenha = new TextBox();
        private readonly Button btnEntrar = new Button();
        private readonly Button btnSair = new Button();
        private readonly UsuarioDAO _dao = new UsuarioDAO();

        public FrmLogin()
        {
            Text = "Papelaria - Login";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(780, 470);
            Font = new Font("Segoe UI", 10f);

            // ---------- lado esquerdo: identidade visual (degradê) ----------
            var lateral = new Panel { Dock = DockStyle.Left, Width = 330 };
            lateral.Paint += (s, e) =>
            {
                if (lateral.Width <= 0 || lateral.Height <= 0) return;
                using (var degrade = new LinearGradientBrush(lateral.ClientRectangle,
                    Tema.Primaria, Color.FromArgb(124, 58, 237), 60f))
                    e.Graphics.FillRectangle(degrade, lateral.ClientRectangle);
            };
            lateral.Controls.Add(new Label
            {
                Text = "Papelaria",
                AutoSize = true,
                Location = new Point(36, 150),
                Font = new Font("Segoe UI", 32f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            });
            lateral.Controls.Add(new Label
            {
                Text = "Estoque, vendas e compras\r\nem um só lugar.",
                AutoSize = true,
                Location = new Point(40, 224),
                Font = new Font("Segoe UI", 12f),
                ForeColor = Color.FromArgb(224, 231, 255),
                BackColor = Color.Transparent
            });
            lateral.Controls.Add(new Label
            {
                Text = "C# Windows Forms  +  MySQL",
                AutoSize = true,
                Location = new Point(40, 420),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(199, 210, 254),
                BackColor = Color.Transparent
            });

            // ---------- lado direito: formulário ----------
            var lblBemVindo = new Label
            {
                Text = "Bem-vindo de volta",
                AutoSize = true,
                Location = new Point(386, 64),
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = Tema.Texto
            };
            var lblSub = new Label
            {
                Text = "Entre com seu usuário e senha para continuar.",
                AutoSize = true,
                Location = new Point(389, 112),
                ForeColor = Tema.TextoSuave
            };

            var lblLogin = new Label { Text = "Usuário", Left = 389, Top = 168, AutoSize = true, ForeColor = Tema.Texto };
            txtLogin.Font = new Font("Segoe UI", 11f);
            txtLogin.SetBounds(389, 194, 340, 32);
            txtLogin.MaxLength = 30;
            txtLogin.PlaceholderText = "Digite seu usuário";

            var lblSenha = new Label { Text = "Senha", Left = 389, Top = 244, AutoSize = true, ForeColor = Tema.Texto };
            txtSenha.Font = new Font("Segoe UI", 11f);
            txtSenha.SetBounds(389, 270, 340, 32);
            txtSenha.UseSystemPasswordChar = true;
            txtSenha.MaxLength = 50;
            txtSenha.PlaceholderText = "Digite sua senha";

            btnEntrar.Text = "Entrar";
            btnEntrar.SetBounds(389, 332, 340, 46);
            btnEntrar.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnEntrar.Click += (s, e) => Entrar();

            btnSair.Text = "Sair";
            btnSair.SetBounds(389, 388, 340, 38);
            btnSair.DialogResult = DialogResult.Cancel;

            var lblDica = new Label
            {
                Text = "Demonstração: admin / admin123",
                AutoSize = true,
                Location = new Point(389, 438),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Tema.TextoSuave
            };

            Controls.Add(lateral);
            Controls.AddRange(new Control[] { lblBemVindo, lblSub, lblLogin, txtLogin, lblSenha, txtSenha, btnEntrar, btnSair, lblDica });
            AcceptButton = btnEntrar;
            CancelButton = btnSair;

            Tema.Aplicar(this);
            BackColor = Color.White; // lado do formulário em branco (o tema usa cinza claro nas demais telas)
        }

        private void Entrar()
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || txtSenha.Text.Length == 0)
            {
                Mensagens.Aviso("Informe o usuário e a senha.");
                return;
            }

            try
            {
                Usuario usuario = _dao.Autenticar(txtLogin.Text.Trim(), txtSenha.Text);
                if (usuario == null)
                {
                    Mensagens.Aviso("Usuário ou senha inválidos.");
                    txtSenha.Clear();
                    txtSenha.Focus();
                    return;
                }

                Sessao.Atual = usuario;
                AuditoriaDAO.Registrar("LOGIN", "usuarios", usuario.Id, "Login realizado com sucesso");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Mensagens.Erro("Não foi possível acessar o banco de dados.\n\n" +
                               "Verifique se o MySQL está em execução e se a string de conexão do arquivo " +
                               "appsettings.Local.json (ou appsettings.json) está correta.\n\nDetalhe: " + ex.Message);
            }
        }
    }
}
