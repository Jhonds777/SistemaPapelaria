using System.Text.Json;
using MySql.Data.MySqlClient;

namespace SistemaPapelaria.Config
{
    /// <summary>
    /// Classe de conexão: centraliza a leitura da string de conexão (appsettings.Local.json / appsettings.json)
    /// e a criação de conexões MySQL. Nenhuma outra camada conhece usuário/senha do banco.
    /// </summary>
    public static class Conexao
    {
        private static readonly Lazy<string> _stringConexao =
            new Lazy<string>(Carregar, isThreadSafe: true);

        /// <summary>String de conexão lida do arquivo de configuração (carregada uma única vez).</summary>
        public static string StringConexao => _stringConexao.Value;

        private static string Carregar()
        {
            string pastaAplicacao = AppContext.BaseDirectory;
            string caminhoLocal = Path.Combine(pastaAplicacao, "appsettings.Local.json");
            string caminhoPadrao = Path.Combine(pastaAplicacao, "appsettings.json");
            string caminho = File.Exists(caminhoLocal) ? caminhoLocal : caminhoPadrao;

            if (!File.Exists(caminho))
            {
                throw new FileNotFoundException(
                    "Arquivo de configuração não encontrado. Crie appsettings.Local.json " +
                    "ou mantenha appsettings.json na pasta do aplicativo.", caminho);
            }

            JsonDocument documento;
            try
            {
                documento = JsonDocument.Parse(File.ReadAllText(caminho));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException(
                    $"O arquivo '{Path.GetFileName(caminho)}' contém JSON inválido.", ex);
            }

            using (documento)
            {
                JsonElement raiz = documento.RootElement;
                if (raiz.ValueKind != JsonValueKind.Object ||
                    !raiz.TryGetProperty("ConnectionStrings", out JsonElement connectionStrings) ||
                    connectionStrings.ValueKind != JsonValueKind.Object ||
                    !connectionStrings.TryGetProperty("Papelaria", out JsonElement papelaria) ||
                    papelaria.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException(
                        "A configuração deve conter ConnectionStrings:Papelaria como texto.");
                }

                string valor = papelaria.GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(valor) ||
                    valor.Contains("SUA_SENHA_AQUI", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        "String de conexão não configurada. Crie appsettings.Local.json com os dados do seu MySQL.");
                }

                try
                {
                    var construtor = new MySqlConnectionStringBuilder(valor);
                    if (string.IsNullOrWhiteSpace(construtor.Server) ||
                        string.IsNullOrWhiteSpace(construtor.Database))
                    {
                        throw new InvalidDataException(
                            "A conexão precisa informar o servidor e o banco de dados.");
                    }

                    return construtor.ConnectionString;
                }
                catch (ArgumentException ex)
                {
                    throw new InvalidDataException(
                        "A string de conexão do MySQL possui formato inválido.", ex);
                }
            }
        }

        /// <summary>Cria uma nova conexão (ainda fechada). Quem chama é responsável por abrir e descartar.</summary>
        public static MySqlConnection Criar()
        {
            return new MySqlConnection(StringConexao);
        }
    }
}
