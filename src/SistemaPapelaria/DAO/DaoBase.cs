using MySql.Data.MySqlClient;
using SistemaPapelaria.Config;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.DAO
{
    /// <summary>
    /// Classe base de todos os DAOs. Reúne o que se repete na camada de acesso a dados:
    /// abrir conexão, montar comandos parametrizados, transações e tradução de erros do MySQL.
    /// </summary>
    public abstract class DaoBase
    {
        protected static MySqlConnection Abrir()
        {
            MySqlConnection conn = Conexao.Criar();
            conn.Open();
            return conn;
        }

        /// <summary>Cria um comando SQL SEMPRE parametrizado (evita SQL Injection).</summary>
        protected static MySqlCommand Comando(MySqlConnection conn, string sql, params (string nome, object valor)[] parametros)
        {
            return Comando(conn, null, sql, parametros);
        }

        protected static MySqlCommand Comando(MySqlConnection conn, MySqlTransaction tx, string sql, params (string nome, object valor)[] parametros)
        {
            var cmd = new MySqlCommand(sql, conn, tx);
            foreach (var p in parametros)
                cmd.Parameters.AddWithValue(p.nome, p.valor ?? DBNull.Value);
            return cmd;
        }

        /// <summary>Executa várias instruções como uma unidade: Commit se tudo der certo, Rollback em qualquer erro.</summary>
        protected static T EmTransacao<T>(Func<MySqlConnection, MySqlTransaction, T> acao)
        {
            using (MySqlConnection conn = Abrir())
            using (MySqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    T resultado = acao(conn, tx);
                    tx.Commit();
                    return resultado;
                }
                catch (MySqlException ex)
                {
                    tx.Rollback();
                    throw Traduzir(ex);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        protected static void ExecutarTransacao(Action<MySqlConnection, MySqlTransaction> acao)
        {
            EmTransacao<bool>((c, t) => { acao(c, t); return true; });
        }

        /// <summary>Converte erros técnicos do MySQL em mensagens compreensíveis.</summary>
        protected static Exception Traduzir(MySqlException ex)
        {
            switch (ex.Number)
            {
                case 1062: return new NegocioException("Já existe um registro com esse valor único (código, CPF, CNPJ, login ou nome).");
                case 1451: return new NegocioException("Este registro está vinculado a outros dados e não pode ser removido.");
                case 1452: return new NegocioException("Um dos vínculos informados não existe (chave estrangeira inválida).");
                case 3819: return new NegocioException("Algum valor informado viola uma regra do banco de dados (CHECK).");
                default: return ex;
            }
        }

        /// <summary>
        /// Tenta excluir; se o registro já tiver histórico (FK), apenas o inativa quando a tabela possui a coluna "ativo".
        /// O nome da tabela é sempre uma constante do código (nunca vem do usuário); os valores são parametrizados.
        /// </summary>
        protected static string ExcluirOuInativar(string tabela, int id, bool temAtivo)
        {
            using (MySqlConnection conn = Abrir())
            {
                try
                {
                    using (var cmd = Comando(conn, "DELETE FROM " + tabela + " WHERE id = @id", ("@id", id)))
                        cmd.ExecuteNonQuery();
                    return "excluído";
                }
                catch (MySqlException ex) when (ex.Number == 1451)
                {
                    if (!temAtivo)
                        throw new NegocioException("Este registro está em uso (possui vínculos) e não pode ser excluído.");

                    using (var cmd = Comando(conn, "UPDATE " + tabela + " SET ativo = 0 WHERE id = @id", ("@id", id)))
                        cmd.ExecuteNonQuery();
                    return "inativado (possui histórico vinculado)";
                }
            }
        }
    }
}
