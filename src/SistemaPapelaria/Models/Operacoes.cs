using System.ComponentModel;

namespace SistemaPapelaria.Models
{
    /// <summary>Item de uma venda (associação N:N entre Venda e Produto).</summary>
    public class ItemVenda
    {
        [Browsable(false)] public int ProdutoId { get; set; }
        [DisplayName("Código")] public string Codigo { get; set; }
        public string Produto { get; set; }
        public int Quantidade { get; set; }
        [DisplayName("Preço Unit.")] public decimal PrecoUnitario { get; set; }
        [DisplayName("Desc. %")] public decimal DescontoPercentual { get; set; }

        public decimal Subtotal =>
            Math.Round(Quantidade * PrecoUnitario * (1 - DescontoPercentual / 100m), 2);
    }

    public class Venda
    {
        [DisplayName("Nº Venda")] public int Id { get; set; }
        [DisplayName("Data")] public DateTime DataVenda { get; set; }
        [Browsable(false)] public int? ClienteId { get; set; }
        public string Cliente { get; set; }
        [Browsable(false)] public int UsuarioId { get; set; }
        public string Vendedor { get; set; }
        [Browsable(false)] public int FormaPagamentoId { get; set; }
        [DisplayName("Pagamento")] public string FormaPagamento { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Desconto { get; set; }
        [DisplayName("Valor Total")] public decimal ValorTotal { get; set; }
        public string Status { get; set; }
        [Browsable(false)] public List<ItemVenda> Itens { get; set; } = new List<ItemVenda>();

        /// <summary>Calcula automaticamente o subtotal e o valor total da venda.</summary>
        public void CalcularTotais()
        {
            Subtotal = Itens.Sum(i => i.Subtotal);
            ValorTotal = Subtotal - Desconto;
        }
    }

    public class ResumoVendas
    {
        public int Quantidade { get; set; }
        public decimal Total { get; set; }
        public int ItensVendidos { get; set; }
        public decimal TicketMedio => Quantidade == 0 ? 0 : Math.Round(Total / Quantidade, 2);
    }

    public class Indicadores
    {
        public decimal VendasHoje { get; set; }
        public int QuantidadeVendasHoje { get; set; }
        public decimal VendasMes { get; set; }
        public int EstoqueBaixo { get; set; }
        public int TotalClientes { get; set; }
        public int TotalProdutos { get; set; }
    }

    public class MovimentacaoEstoque
    {
        [Browsable(false)] public int Id { get; set; }
        [DisplayName("Data/Hora")] public DateTime DataHora { get; set; }
        [DisplayName("Código")] public string Codigo { get; set; }
        public string Produto { get; set; }
        public string Tipo { get; set; }
        public int Quantidade { get; set; }
        public string Motivo { get; set; }
        [DisplayName("Usuário")] public string Usuario { get; set; }
    }

    /// <summary>Item de pedido de compra (associação N:N entre PedidoCompra e Produto).</summary>
    public class ItemPedidoCompra
    {
        [Browsable(false)] public int ProdutoId { get; set; }
        [DisplayName("Código")] public string Codigo { get; set; }
        public string Produto { get; set; }
        public int Quantidade { get; set; }
        [DisplayName("Preço Unit.")] public decimal PrecoUnitario { get; set; }
        public decimal Subtotal => Math.Round(Quantidade * PrecoUnitario, 2);
    }

    public class PedidoCompra
    {
        [DisplayName("Nº Pedido")] public int Id { get; set; }
        [DisplayName("Data")] public DateTime DataPedido { get; set; }
        [Browsable(false)] public int FornecedorId { get; set; }
        public string Fornecedor { get; set; }
        [Browsable(false)] public int UsuarioId { get; set; }
        public string Status { get; set; }
        [DisplayName("Valor Total")] public decimal ValorTotal { get; set; }
        [Browsable(false)] public List<ItemPedidoCompra> Itens { get; set; } = new List<ItemPedidoCompra>();
    }
}
