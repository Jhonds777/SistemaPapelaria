using System.ComponentModel;

namespace SistemaPapelaria.Models
{
    // Observação: [DisplayName] define o cabeçalho da coluna e [Browsable(false)] esconde a coluna
    // quando o objeto é exibido em um DataGridView.

    public class Perfil
    {
        [Browsable(false)] public int Id { get; set; }
        public string Nome { get; set; }
        public override string ToString() => Nome;
    }

    public class Usuario
    {
        [DisplayName("Código")] public int Id { get; set; }
        public string Nome { get; set; }
        public string Login { get; set; }
        [Browsable(false)] public string SenhaHash { get; set; }
        [Browsable(false)] public string SenhaSalt { get; set; }
        [Browsable(false)] public int PerfilId { get; set; }
        public string PerfilNome { get; set; }
        public bool Ativo { get; set; } = true;
        public override string ToString() => Nome;
    }

    public class Cliente
    {
        [DisplayName("Código")] public int Id { get; set; }
        public string Nome { get; set; }
        public string Cpf { get; set; }
        [DisplayName("E-mail")] public string Email { get; set; }
        public string Telefone { get; set; }
        [DisplayName("Endereço")] public string Endereco { get; set; }
        public string Cidade { get; set; }
        public string Uf { get; set; }
        public bool Ativo { get; set; } = true;
        public override string ToString() => Nome;
    }

    public class Categoria
    {
        [DisplayName("Código")] public int Id { get; set; }
        public string Nome { get; set; }
        [DisplayName("Descrição")] public string Descricao { get; set; }
        public override string ToString() => Nome;
    }

    public class Fornecedor
    {
        [DisplayName("Código")] public int Id { get; set; }
        [DisplayName("Razão Social")] public string RazaoSocial { get; set; }
        public string Cnpj { get; set; }
        [DisplayName("E-mail")] public string Email { get; set; }
        public string Telefone { get; set; }
        public string Contato { get; set; }
        public bool Ativo { get; set; } = true;
        public override string ToString() => RazaoSocial;
    }

    public class FormaPagamento
    {
        [Browsable(false)] public int Id { get; set; }
        public string Nome { get; set; }
        public override string ToString() => Nome;
    }

    /// <summary>Produto + posição de estoque + promoção vigente (vem da view vw_produtos_estoque).</summary>
    public class Produto
    {
        [DisplayName("Código")] public int Id { get; set; }
        [DisplayName("Cód. Barras/SKU")] public string Codigo { get; set; }
        public string Nome { get; set; }
        [DisplayName("Descrição")] public string Descricao { get; set; }
        [Browsable(false)] public int CategoriaId { get; set; }
        public string Categoria { get; set; }
        [DisplayName("Preço Custo")] public decimal PrecoCusto { get; set; }
        [DisplayName("Preço Venda")] public decimal PrecoVenda { get; set; }
        [DisplayName("Promoção %")] public decimal PercentualPromocao { get; set; }
        [DisplayName("Estoque")] public int Quantidade { get; set; }
        [DisplayName("Est. Mínimo")] public int EstoqueMinimo { get; set; }
        public bool Ativo { get; set; } = true;

        [DisplayName("Preço Final")]
        public decimal PrecoFinal => Math.Round(PrecoVenda * (1 - PercentualPromocao / 100m), 2);

        [Browsable(false)]
        public bool EstoqueBaixo => Quantidade <= EstoqueMinimo;

        public override string ToString() => Codigo + " - " + Nome;
    }
}
