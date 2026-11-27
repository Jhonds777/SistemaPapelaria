using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;
using SistemaPapelaria.Models;

namespace SistemaPapelaria.Util
{
    /// <summary>Exceção para violações de regra de negócio (mensagem pode ser exibida ao usuário).</summary>
    public class NegocioException : Exception
    {
        public NegocioException(string mensagem) : base(mensagem) { }
    }

    /// <summary>Hash de senha com PBKDF2-HMAC-SHA256 + salt individual por usuário.</summary>
    public static class Seguranca
    {
        private const int Iteracoes = 100000;

        public static string GerarSalt()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(); // 32 caracteres
        }

        public static string HashSenha(string senha, string saltHex)
        {
            byte[] salt = Convert.FromHexString(saltHex);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, 32);
            return Convert.ToHexString(hash).ToLowerInvariant(); // 64 caracteres
        }
    }

    /// <summary>Validações reutilizadas pelos formulários.</summary>
    public static class Validador
    {
        public static string SomenteDigitos(string texto)
        {
            return string.IsNullOrEmpty(texto) ? "" : Regex.Replace(texto, "[^0-9]", "");
        }

        public static bool EmailValido(string email)
        {
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        public static bool CpfValido(string cpf)
        {
            cpf = SomenteDigitos(cpf);
            if (cpf.Length != 11 || cpf.Distinct().Count() == 1) return false;
            for (int n = 9; n <= 10; n++)
            {
                int soma = 0;
                for (int i = 0; i < n; i++) soma += (cpf[i] - '0') * (n + 1 - i);
                int dv = (soma * 10 % 11) % 10;
                if (cpf[n] - '0' != dv) return false;
            }
            return true;
        }

        public static bool CnpjValido(string cnpj)
        {
            cnpj = SomenteDigitos(cnpj);
            if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1) return false;
            int[] p1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] p2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            for (int etapa = 0; etapa < 2; etapa++)
            {
                int[] pesos = etapa == 0 ? p1 : p2;
                int soma = 0;
                for (int i = 0; i < pesos.Length; i++) soma += (cnpj[i] - '0') * pesos[i];
                int r = soma % 11;
                int dv = r < 2 ? 0 : 11 - r;
                if (cnpj[pesos.Length] - '0' != dv) return false;
            }
            return true;
        }
    }

    /// <summary>Usuário logado e permissões por perfil.</summary>
    public static class Sessao
    {
        public static Usuario Atual { get; set; }

        /// <summary>Verifica se o perfil do usuário logado pode acessar a funcionalidade.</summary>
        public static bool Pode(string permissao)
        {
            if (Atual == null) return false;
            switch (Atual.PerfilNome)
            {
                case "Administrador":
                    return true;
                case "Vendedor":
                    return permissao == "clientes" || permissao == "produtos" || permissao == "vendas"
                        || permissao == "historico" || permissao == "relatorios";
                case "Estoquista":
                    return permissao == "produtos" || permissao == "produtos_editar" || permissao == "categorias"
                        || permissao == "fornecedores" || permissao == "estoque" || permissao == "compras";
                default:
                    return false;
            }
        }
    }

    /// <summary>Atalhos para caixas de mensagem padronizadas.</summary>
    public static class Mensagens
    {
        private const string Titulo = "Sistema Papelaria";

        public static void Info(string texto) =>
            MessageBox.Show(texto, Titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Aviso(string texto) =>
            MessageBox.Show(texto, Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Erro(string texto) =>
            MessageBox.Show(texto, Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static bool Confirmar(string texto) =>
            MessageBox.Show(texto, Titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    /// <summary>Padronização visual e formatação das grades (DataGridView).</summary>
    public static class GridHelper
    {
        public static void Configurar(DataGridView g)
        {
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.RowHeadersVisible = false;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

            // grade moderna: só linhas horizontais suaves, cabeçalho claro e linhas mais altas
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Color.FromArgb(238, 241, 246);
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 40;
            g.RowTemplate.Height = 34;

            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Tema.TextoSuave;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 250, 252);
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Tema.TextoSuave;
            g.ColumnHeadersDefaultCellStyle.Font = new Font(g.Font, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

            g.DefaultCellStyle.ForeColor = Tema.Texto;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 231, 255);
            g.DefaultCellStyle.SelectionForeColor = Tema.Texto;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
        }

        /// <summary>Mostra somente as colunas indicadas (pelo nome da propriedade). Chamar após definir o DataSource.</summary>
        public static void MostrarApenas(DataGridView g, params string[] propriedades)
        {
            foreach (DataGridViewColumn c in g.Columns)
                c.Visible = propriedades.Contains(c.DataPropertyName);
        }

        /// <summary>Aplica formato de números e datas. Chamar após definir o DataSource.</summary>
        public static void Formatar(DataGridView g)
        {
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.ValueType == typeof(decimal) || c.ValueType == typeof(double))
                {
                    c.DefaultCellStyle.Format = "N2";
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (c.ValueType == typeof(DateTime))
                {
                    c.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                }
            }
        }
    }

    /// <summary>Leitura tipada e tolerante a NULL do MySqlDataReader.</summary>
    public static class ReaderExtensions
    {
        public static int Int(this MySqlDataReader r, string coluna)
        {
            object v = r[coluna];
            return v == DBNull.Value ? 0 : Convert.ToInt32(v);
        }

        public static int? IntN(this MySqlDataReader r, string coluna)
        {
            object v = r[coluna];
            return v == DBNull.Value ? (int?)null : Convert.ToInt32(v);
        }

        public static string Str(this MySqlDataReader r, string coluna)
        {
            object v = r[coluna];
            return v == DBNull.Value ? null : Convert.ToString(v);
        }

        public static decimal Dec(this MySqlDataReader r, string coluna)
        {
            object v = r[coluna];
            return v == DBNull.Value ? 0m : Convert.ToDecimal(v);
        }

        public static bool Bool(this MySqlDataReader r, string coluna)
        {
            object v = r[coluna];
            return v != DBNull.Value && Convert.ToBoolean(v);
        }

        public static DateTime Data(this MySqlDataReader r, string coluna)
        {
            object v = r[coluna];
            return v == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(v);
        }
    }

    /// <summary>Exportação de relatórios para CSV (abre direto no Excel, com separador ponto e vírgula).</summary>
    public static class Exportador
    {
        public static void ParaCsv(DataTable tabela, string caminho)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", tabela.Columns.Cast<DataColumn>().Select(c => Escapar(c.ColumnName))));
            foreach (DataRow linha in tabela.Rows)
            {
                sb.AppendLine(string.Join(";", linha.ItemArray.Select(v =>
                    Escapar(Convert.ToString(v, CultureInfo.CurrentCulture)))));
            }
            File.WriteAllText(caminho, sb.ToString(), new UTF8Encoding(true)); // BOM para o Excel reconhecer acentos
        }

        private static string Escapar(string s)
        {
            if (s == null) s = "";
            if (s.Contains(';') || s.Contains('"') || s.Contains('\n'))
                s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }
}
