using MySql.Data.MySqlClient;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.DAO
{
    // =====================================================================
    //  DAOs dos cadastros básicos: Usuário, Cliente, Categoria, Fornecedor,
    //  Forma de pagamento e Auditoria.
    // =====================================================================

    public class AuditoriaDAO : DaoBase
    {
        /// <summary>Registra uma operação dentro de uma transação já aberta.</summary>
        public static void Registrar(MySqlConnection conn, MySqlTransaction tx, string acao, string tabela, int? registroId, string detalhes)
        {
            using (var cmd = Comando(conn, tx,
                "INSERT INTO auditoria (usuario_id, acao, tabela, registro_id, detalhes) VALUES (@u, @a, @t, @r, @d)",
                ("@u", Sessao.Atual?.Id), ("@a", acao), ("@t", tabela), ("@r", registroId), ("@d", Resumir(detalhes))))
            {
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Registra uma operação isolada. Falha de auditoria nunca interrompe a operação principal.</summary>
        public static void Registrar(string acao, string tabela, int? registroId, string detalhes)
        {
            try
            {
                using (MySqlConnection conn = Abrir())
                    Registrar(conn, null, acao, tabela, registroId, detalhes);
            }
            catch
            {
                // intencionalmente ignorado
            }
        }

        private static string Resumir(string t) => t != null && t.Length > 250 ? t.Substring(0, 250) : t;
    }

    public class FormaPagamentoDAO : DaoBase
    {
        public List<FormaPagamento> Listar()
        {
            var lista = new List<FormaPagamento>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn, "SELECT id, nome FROM formas_pagamento ORDER BY id"))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new FormaPagamento { Id = rd.Int("id"), Nome = rd.Str("nome") });
            }
            return lista;
        }
    }

    public class PerfilDAO : DaoBase
    {
        public List<Perfil> Listar()
        {
            var lista = new List<Perfil>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn, "SELECT id, nome FROM perfis ORDER BY id"))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new Perfil { Id = rd.Int("id"), Nome = rd.Str("nome") });
            }
            return lista;
        }
    }

    public class UsuarioDAO : DaoBase
    {
        /// <summary>Valida login e senha. Retorna o usuário autenticado ou null.</summary>
        public Usuario Autenticar(string login, string senha)
        {
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT u.id, u.nome, u.login, u.senha_hash, u.senha_salt, u.perfil_id, p.nome AS perfil, u.ativo
                    FROM usuarios u JOIN perfis p ON p.id = u.perfil_id
                   WHERE u.login = @login AND u.ativo = 1", ("@login", login)))
            using (var rd = cmd.ExecuteReader())
            {
                if (!rd.Read()) return null;

                string hashEsperado = rd.Str("senha_hash");
                string hashInformado = Seguranca.HashSenha(senha, rd.Str("senha_salt"));
                if (!string.Equals(hashEsperado, hashInformado, StringComparison.OrdinalIgnoreCase))
                    return null;

                return new Usuario
                {
                    Id = rd.Int("id"),
                    Nome = rd.Str("nome"),
                    Login = rd.Str("login"),
                    PerfilId = rd.Int("perfil_id"),
                    PerfilNome = rd.Str("perfil"),
                    Ativo = true
                };
            }
        }

        public List<Usuario> Listar(string busca = "")
        {
            var lista = new List<Usuario>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                @"SELECT u.id, u.nome, u.login, u.perfil_id, p.nome AS perfil, u.ativo
                    FROM usuarios u JOIN perfis p ON p.id = u.perfil_id
                   WHERE u.nome LIKE @b OR u.login LIKE @b
                   ORDER BY u.nome", ("@b", "%" + busca + "%")))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new Usuario
                    {
                        Id = rd.Int("id"),
                        Nome = rd.Str("nome"),
                        Login = rd.Str("login"),
                        PerfilId = rd.Int("perfil_id"),
                        PerfilNome = rd.Str("perfil"),
                        Ativo = rd.Bool("ativo")
                    });
            }
            return lista;
        }

        public int Inserir(Usuario u, string senhaPlano)
        {
            string salt = Seguranca.GerarSalt();
            string hash = Seguranca.HashSenha(senhaPlano, salt);
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn,
                    @"INSERT INTO usuarios (nome, login, senha_hash, senha_salt, perfil_id, ativo)
                      VALUES (@n, @l, @h, @s, @p, @a)",
                    ("@n", u.Nome), ("@l", u.Login), ("@h", hash), ("@s", salt), ("@p", u.PerfilId), ("@a", u.Ativo)))
                {
                    cmd.ExecuteNonQuery();
                    return (int)cmd.LastInsertedId;
                }
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        /// <summary>Atualiza o usuário em transação. Se novaSenha for vazia, a senha atual é mantida.</summary>
        public void Atualizar(Usuario u, string novaSenha)
        {
            ExecutarTransacao((conn, tx) =>
            {
                using (var cmd = Comando(conn, tx,
                    "UPDATE usuarios SET nome=@n, login=@l, perfil_id=@p, ativo=@a WHERE id=@id",
                    ("@n", u.Nome), ("@l", u.Login), ("@p", u.PerfilId), ("@a", u.Ativo), ("@id", u.Id)))
                    cmd.ExecuteNonQuery();

                if (!string.IsNullOrEmpty(novaSenha))
                {
                    string salt = Seguranca.GerarSalt();
                    using (var cmd = Comando(conn, tx,
                        "UPDATE usuarios SET senha_hash=@h, senha_salt=@s WHERE id=@id",
                        ("@h", Seguranca.HashSenha(novaSenha, salt)), ("@s", salt), ("@id", u.Id)))
                        cmd.ExecuteNonQuery();
                }
            });
        }

        public string Excluir(int id) => ExcluirOuInativar("usuarios", id, true);
    }

    public class ClienteDAO : DaoBase
    {
        public List<Cliente> Listar(string busca = "", bool somenteAtivos = false)
        {
            var lista = new List<Cliente>();
            string sql = @"SELECT id, nome, cpf, email, telefone, endereco, cidade, uf, ativo
                             FROM clientes
                            WHERE (nome LIKE @b OR cpf LIKE @b OR email LIKE @b OR telefone LIKE @b)"
                         + (somenteAtivos ? " AND ativo = 1" : "") + " ORDER BY nome";
            using (var conn = Abrir())
            using (var cmd = Comando(conn, sql, ("@b", "%" + busca + "%")))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new Cliente
                    {
                        Id = rd.Int("id"),
                        Nome = rd.Str("nome"),
                        Cpf = rd.Str("cpf"),
                        Email = rd.Str("email"),
                        Telefone = rd.Str("telefone"),
                        Endereco = rd.Str("endereco"),
                        Cidade = rd.Str("cidade"),
                        Uf = rd.Str("uf"),
                        Ativo = rd.Bool("ativo")
                    });
            }
            return lista;
        }

        public int Inserir(Cliente c)
        {
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn,
                    @"INSERT INTO clientes (nome, cpf, email, telefone, endereco, cidade, uf, ativo)
                      VALUES (@n, @cpf, @e, @t, @end, @c, @uf, @a)",
                    ("@n", c.Nome), ("@cpf", c.Cpf), ("@e", c.Email), ("@t", c.Telefone),
                    ("@end", c.Endereco), ("@c", c.Cidade), ("@uf", c.Uf), ("@a", c.Ativo)))
                {
                    cmd.ExecuteNonQuery();
                    return (int)cmd.LastInsertedId;
                }
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        public void Atualizar(Cliente c)
        {
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn,
                    @"UPDATE clientes SET nome=@n, cpf=@cpf, email=@e, telefone=@t, endereco=@end,
                             cidade=@c, uf=@uf, ativo=@a WHERE id=@id",
                    ("@n", c.Nome), ("@cpf", c.Cpf), ("@e", c.Email), ("@t", c.Telefone),
                    ("@end", c.Endereco), ("@c", c.Cidade), ("@uf", c.Uf), ("@a", c.Ativo), ("@id", c.Id)))
                    cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        public string Excluir(int id) => ExcluirOuInativar("clientes", id, true);
    }

    public class CategoriaDAO : DaoBase
    {
        public List<Categoria> Listar(string busca = "")
        {
            var lista = new List<Categoria>();
            using (var conn = Abrir())
            using (var cmd = Comando(conn,
                "SELECT id, nome, descricao FROM categorias WHERE nome LIKE @b OR descricao LIKE @b ORDER BY nome",
                ("@b", "%" + busca + "%")))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new Categoria { Id = rd.Int("id"), Nome = rd.Str("nome"), Descricao = rd.Str("descricao") });
            }
            return lista;
        }

        public int Inserir(Categoria c)
        {
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn, "INSERT INTO categorias (nome, descricao) VALUES (@n, @d)",
                    ("@n", c.Nome), ("@d", c.Descricao)))
                {
                    cmd.ExecuteNonQuery();
                    return (int)cmd.LastInsertedId;
                }
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        public void Atualizar(Categoria c)
        {
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn, "UPDATE categorias SET nome=@n, descricao=@d WHERE id=@id",
                    ("@n", c.Nome), ("@d", c.Descricao), ("@id", c.Id)))
                    cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        public string Excluir(int id) => ExcluirOuInativar("categorias", id, false);
    }

    public class FornecedorDAO : DaoBase
    {
        public List<Fornecedor> Listar(string busca = "", bool somenteAtivos = false)
        {
            var lista = new List<Fornecedor>();
            string sql = @"SELECT id, razao_social, cnpj, email, telefone, contato, ativo
                             FROM fornecedores
                            WHERE (razao_social LIKE @b OR cnpj LIKE @b OR contato LIKE @b)"
                         + (somenteAtivos ? " AND ativo = 1" : "") + " ORDER BY razao_social";
            using (var conn = Abrir())
            using (var cmd = Comando(conn, sql, ("@b", "%" + busca + "%")))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                    lista.Add(new Fornecedor
                    {
                        Id = rd.Int("id"),
                        RazaoSocial = rd.Str("razao_social"),
                        Cnpj = rd.Str("cnpj"),
                        Email = rd.Str("email"),
                        Telefone = rd.Str("telefone"),
                        Contato = rd.Str("contato"),
                        Ativo = rd.Bool("ativo")
                    });
            }
            return lista;
        }

        public int Inserir(Fornecedor f)
        {
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn,
                    @"INSERT INTO fornecedores (razao_social, cnpj, email, telefone, contato, ativo)
                      VALUES (@r, @c, @e, @t, @ct, @a)",
                    ("@r", f.RazaoSocial), ("@c", f.Cnpj), ("@e", f.Email), ("@t", f.Telefone),
                    ("@ct", f.Contato), ("@a", f.Ativo)))
                {
                    cmd.ExecuteNonQuery();
                    return (int)cmd.LastInsertedId;
                }
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        public void Atualizar(Fornecedor f)
        {
            try
            {
                using (var conn = Abrir())
                using (var cmd = Comando(conn,
                    @"UPDATE fornecedores SET razao_social=@r, cnpj=@c, email=@e, telefone=@t,
                             contato=@ct, ativo=@a WHERE id=@id",
                    ("@r", f.RazaoSocial), ("@c", f.Cnpj), ("@e", f.Email), ("@t", f.Telefone),
                    ("@ct", f.Contato), ("@a", f.Ativo), ("@id", f.Id)))
                    cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex) { throw Traduzir(ex); }
        }

        public string Excluir(int id) => ExcluirOuInativar("fornecedores", id, true);
    }
}
