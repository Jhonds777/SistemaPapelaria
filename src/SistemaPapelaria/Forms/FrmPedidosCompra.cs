using System.ComponentModel;
using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>
    /// Pedidos de compra a fornecedores. Ao RECEBER um pedido, os itens entram automaticamente no estoque.
    /// </summary>
    public class FrmPedidosCompra : Form
    {
        private readonly PedidoCompraDAO _dao = new PedidoCompraDAO();
        private readonly FornecedorDAO _fornecedorDao = new FornecedorDAO();
        private readonly ProdutoDAO _produtoDao = new ProdutoDAO();

        private readonly DataGridView gridPedidos = new DataGridView();
        private readonly DataGridView gridItensPedido = new DataGridView();

        // novo pedido
        private readonly ComboBox cboFornecedor = new ComboBox();
        private readonly ComboBox cboProduto = new ComboBox();
        private readonly NumericUpDown nudQtd = new NumericUpDown();
        private readonly NumericUpDown nudPreco = new NumericUpDown();
        private readonly DataGridView gridNovo = new DataGridView();
        private readonly BindingList<ItemPedidoCompra> _novosItens = new BindingList<ItemPedidoCompra>();
        private readonly Label lblTotalNovo = new Label();

        public FrmPedidosCompra()
        {
            Text = "Pedidos de Compra";
            Size = new Size(1220, 720);
            MinimumSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);

            // ---------- metade superior: pedidos existentes ----------
            GridHelper.Configurar(gridPedidos);
            gridPedidos.Dock = DockStyle.Fill;
            gridPedidos.SelectionChanged += (s, e) => CarregarItensDoPedido();

            GridHelper.Configurar(gridItensPedido);
            gridItensPedido.Dock = DockStyle.Fill;

            var pnlBotoesPedido = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(4, 6, 4, 0) };
            var btnReceber = new Button { Text = "Receber pedido (dar entrada no estoque)", Width = 280, Height = 32 };
            btnReceber.Click += (s, e) => Receber();
            var btnCancelar = new Button { Text = "Cancelar pedido", Width = 140, Height = 32 };
            btnCancelar.Click += (s, e) => Cancelar();
            pnlBotoesPedido.Controls.AddRange(new Control[] { btnReceber, btnCancelar });

            var pnlPedidos = new Panel { Dock = DockStyle.Fill };
            pnlPedidos.Controls.Add(gridPedidos);
            pnlPedidos.Controls.Add(pnlBotoesPedido);
            pnlPedidos.Controls.Add(new Label { Text = "Pedidos", Dock = DockStyle.Top, Height = 26, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(4, 5, 0, 0) });

            var pnlItens = new Panel { Dock = DockStyle.Right, Width = 430 };
            pnlItens.Controls.Add(gridItensPedido);
            pnlItens.Controls.Add(new Label { Text = "Itens do pedido selecionado", Dock = DockStyle.Top, Height = 26, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(4, 5, 0, 0) });

            var pnlSuperior = new Panel { Dock = DockStyle.Fill };
            pnlSuperior.Controls.Add(pnlPedidos);
            pnlSuperior.Controls.Add(pnlItens);

            // ---------- metade inferior: novo pedido ----------
            var pnlNovo = new Panel { Dock = DockStyle.Bottom, Height = 270, BackColor = Color.FromArgb(240, 243, 246), Padding = new Padding(8) };
            var linha1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
            linha1.Controls.Add(new Label { Text = "NOVO PEDIDO  |  Fornecedor:", AutoSize = true, Margin = new Padding(0, 7, 4, 0), Font = new Font(Font, FontStyle.Bold) });
            cboFornecedor.DropDownStyle = ComboBoxStyle.DropDownList;
            cboFornecedor.Width = 260;
            linha1.Controls.Add(cboFornecedor);
            linha1.Controls.Add(new Label { Text = "Produto:", AutoSize = true, Margin = new Padding(12, 7, 4, 0) });
            cboProduto.DropDownStyle = ComboBoxStyle.DropDownList;
            cboProduto.Width = 280;
            cboProduto.SelectionChangeCommitted += (s, e) =>
            {
                if (cboProduto.SelectedItem is Produto p) nudPreco.Value = Math.Min(p.PrecoCusto, nudPreco.Maximum);
            };
            linha1.Controls.Add(cboProduto);
            linha1.Controls.Add(new Label { Text = "Qtd:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
            nudQtd.Minimum = 1; nudQtd.Maximum = 100000; nudQtd.Value = 1; nudQtd.Width = 70;
            linha1.Controls.Add(nudQtd);
            linha1.Controls.Add(new Label { Text = "Preço un.:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
            nudPreco.DecimalPlaces = 2; nudPreco.Maximum = 999999.99m; nudPreco.Width = 90;
            linha1.Controls.Add(nudPreco);
            var btnAdd = new Button { Text = "Adicionar item", Width = 110 };
            btnAdd.Click += (s, e) => AdicionarItem();
            linha1.Controls.Add(btnAdd);

            GridHelper.Configurar(gridNovo);
            gridNovo.Dock = DockStyle.Fill;
            gridNovo.DataSource = _novosItens;

            var rodapeNovo = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 6, 0, 0) };
            var btnRemover = new Button { Text = "Remover item", Width = 120, Height = 32 };
            btnRemover.Click += (s, e) =>
            {
                if (gridNovo.CurrentRow?.DataBoundItem is ItemPedidoCompra it) { _novosItens.Remove(it); AtualizarTotalNovo(); }
            };
            lblTotalNovo.AutoSize = true;
            lblTotalNovo.Margin = new Padding(20, 8, 20, 0);
            lblTotalNovo.Font = new Font(Font, FontStyle.Bold);
            var btnCriar = new Button { Text = "Criar pedido de compra", Width = 190, Height = 32 };
            btnCriar.Click += (s, e) => CriarPedido();
            rodapeNovo.Controls.AddRange(new Control[] { btnRemover, lblTotalNovo, btnCriar });

            pnlNovo.Controls.Add(gridNovo);
            pnlNovo.Controls.Add(rodapeNovo);
            pnlNovo.Controls.Add(linha1);

            Controls.Add(pnlSuperior);
            Controls.Add(pnlNovo);

            Tema.Aplicar(this);
            Load += (s, e) => Inicializar();
        }

        private void Inicializar()
        {
            try
            {
                cboFornecedor.DataSource = _fornecedorDao.Listar("", true);
                cboProduto.DataSource = _produtoDao.Listar("", null, false, true);
                cboProduto.DisplayMember = "Nome";
                if (cboProduto.SelectedItem is Produto p) nudPreco.Value = Math.Min(p.PrecoCusto, nudPreco.Maximum);
                CarregarPedidos();
                AtualizarTotalNovo();
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao carregar os pedidos de compra: " + ex.Message); }
        }

        private PedidoCompra PedidoAtual => gridPedidos.CurrentRow?.DataBoundItem as PedidoCompra;

        private void CarregarPedidos()
        {
            gridPedidos.DataSource = _dao.Listar();
            GridHelper.Formatar(gridPedidos);
            CarregarItensDoPedido();
        }

        private void CarregarItensDoPedido()
        {
            try
            {
                var pedido = PedidoAtual;
                gridItensPedido.DataSource = pedido == null ? new List<ItemPedidoCompra>() : _dao.Itens(pedido.Id);
                GridHelper.Formatar(gridItensPedido);
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao carregar os itens do pedido: " + ex.Message); }
        }

        private void AdicionarItem()
        {
            var produto = cboProduto.SelectedItem as Produto;
            if (produto == null) { Mensagens.Aviso("Selecione um produto."); return; }
            if (nudPreco.Value <= 0) { Mensagens.Aviso("Informe o preço unitário de compra."); return; }
            if (_novosItens.Any(i => i.ProdutoId == produto.Id)) { Mensagens.Aviso("Este produto já está no pedido."); return; }

            _novosItens.Add(new ItemPedidoCompra
            {
                ProdutoId = produto.Id,
                Codigo = produto.Codigo,
                Produto = produto.Nome,
                Quantidade = (int)nudQtd.Value,
                PrecoUnitario = nudPreco.Value
            });
            GridHelper.Formatar(gridNovo);
            AtualizarTotalNovo();
        }

        private void AtualizarTotalNovo()
        {
            lblTotalNovo.Text = "Total do pedido: " + _novosItens.Sum(i => i.Subtotal).ToString("C2");
        }

        private void CriarPedido()
        {
            var fornecedor = cboFornecedor.SelectedItem as Fornecedor;
            if (fornecedor == null) { Mensagens.Aviso("Selecione o fornecedor."); return; }
            if (_novosItens.Count == 0) { Mensagens.Aviso("Adicione ao menos um item ao pedido."); return; }

            try
            {
                int numero = _dao.Criar(new PedidoCompra
                {
                    FornecedorId = fornecedor.Id,
                    UsuarioId = Sessao.Atual.Id,
                    Itens = _novosItens.ToList()
                });
                Mensagens.Info("Pedido #" + numero + " criado com sucesso (status ABERTO).");
                _novosItens.Clear();
                AtualizarTotalNovo();
                CarregarPedidos();
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao criar o pedido: " + ex.Message); }
        }

        private void Receber()
        {
            var pedido = PedidoAtual;
            if (pedido == null) { Mensagens.Aviso("Selecione um pedido."); return; }
            if (!Mensagens.Confirmar("Confirmar o recebimento do pedido #" + pedido.Id + "? O estoque será atualizado.")) return;

            try
            {
                _dao.Receber(pedido.Id, Sessao.Atual.Id);
                Mensagens.Info("Pedido recebido e estoque atualizado.");
                CarregarPedidos();
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao receber o pedido: " + ex.Message); }
        }

        private void Cancelar()
        {
            var pedido = PedidoAtual;
            if (pedido == null) { Mensagens.Aviso("Selecione um pedido."); return; }
            if (!Mensagens.Confirmar("Cancelar o pedido #" + pedido.Id + "?")) return;

            try
            {
                _dao.Cancelar(pedido.Id);
                Mensagens.Info("Pedido cancelado com sucesso.");
                CarregarPedidos();
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao cancelar o pedido: " + ex.Message); }
        }
    }
}
