using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>Histórico de vendas com filtros (período, cliente, status), detalhe dos itens e cancelamento.</summary>
    public class FrmHistoricoVendas : Form
    {
        private readonly VendaDAO _dao = new VendaDAO();

        private readonly DateTimePicker dtInicio = new DateTimePicker();
        private readonly DateTimePicker dtFim = new DateTimePicker();
        private readonly TextBox txtCliente = new TextBox();
        private readonly ComboBox cboStatus = new ComboBox();
        private readonly DataGridView gridVendas = new DataGridView();
        private readonly DataGridView gridItens = new DataGridView();
        private readonly Label lblResumo = new Label();

        public FrmHistoricoVendas()
        {
            Text = "Histórico de Vendas";
            Size = new Size(1150, 690);
            MinimumSize = new Size(950, 560);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);

            var pnlFiltros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 8, 0) };
            pnlFiltros.Controls.Add(new Label { Text = "De:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            dtInicio.Format = DateTimePickerFormat.Short;
            dtInicio.Width = 110;
            dtInicio.Value = DateTime.Today.AddDays(-30);
            pnlFiltros.Controls.Add(dtInicio);
            pnlFiltros.Controls.Add(new Label { Text = "Até:", AutoSize = true, Margin = new Padding(10, 7, 4, 0) });
            dtFim.Format = DateTimePickerFormat.Short;
            dtFim.Width = 110;
            dtFim.Value = DateTime.Today;
            pnlFiltros.Controls.Add(dtFim);
            pnlFiltros.Controls.Add(new Label { Text = "Cliente:", AutoSize = true, Margin = new Padding(10, 7, 4, 0) });
            txtCliente.Width = 170;
            txtCliente.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Carregar(); } };
            pnlFiltros.Controls.Add(txtCliente);
            cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cboStatus.Items.AddRange(new object[] { "(Todos)", "CONCLUIDA", "CANCELADA" });
            cboStatus.SelectedIndex = 0;
            cboStatus.Width = 120;
            pnlFiltros.Controls.Add(cboStatus);
            var btnBuscar = new Button { Text = "Pesquisar", Width = 90 };
            btnBuscar.Click += (s, e) => Carregar();
            pnlFiltros.Controls.Add(btnBuscar);
            var btnCancelar = new Button { Text = "Cancelar venda selecionada", Width = 190 };
            btnCancelar.Click += (s, e) => CancelarVenda();
            if (!Sessao.Pode("cancelar_venda")) btnCancelar.Visible = false;
            pnlFiltros.Controls.Add(btnCancelar);

            GridHelper.Configurar(gridVendas);
            gridVendas.Dock = DockStyle.Fill;
            gridVendas.SelectionChanged += (s, e) => CarregarItens();

            GridHelper.Configurar(gridItens);
            gridItens.Dock = DockStyle.Fill;
            var pnlItens = new Panel { Dock = DockStyle.Bottom, Height = 220 };
            pnlItens.Controls.Add(gridItens);
            pnlItens.Controls.Add(new Label { Text = "Itens da venda selecionada", Dock = DockStyle.Top, Height = 26, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(4, 5, 0, 0) });

            lblResumo.Dock = DockStyle.Bottom;
            lblResumo.Height = 30;
            lblResumo.Padding = new Padding(8, 6, 0, 0);
            lblResumo.Font = new Font(Font, FontStyle.Bold);

            Controls.Add(gridVendas);
            Controls.Add(lblResumo);
            Controls.Add(pnlItens);
            Controls.Add(pnlFiltros);

            Tema.Aplicar(this);
            Load += (s, e) => Carregar();
        }

        private Venda VendaAtual => gridVendas.CurrentRow?.DataBoundItem as Venda;

        private void Carregar()
        {
            try
            {
                if (dtInicio.Value.Date > dtFim.Value.Date)
                {
                    Mensagens.Aviso("A data inicial não pode ser maior que a data final.");
                    return;
                }
                string status = cboStatus.SelectedIndex <= 0 ? "" : (string)cboStatus.SelectedItem;
                List<Venda> vendas = _dao.Historico(dtInicio.Value, dtFim.Value, txtCliente.Text.Trim(), status);
                gridVendas.DataSource = vendas;
                GridHelper.Formatar(gridVendas);

                foreach (DataGridViewRow linha in gridVendas.Rows)
                    if (((Venda)linha.DataBoundItem).Status == "CANCELADA")
                        linha.DefaultCellStyle.ForeColor = Color.Gray;

                var validas = vendas.Where(v => v.Status == "CONCLUIDA").ToList();
                lblResumo.Text = vendas.Count + " venda(s) listada(s)  |  Concluídas: " + validas.Count +
                                 "  |  Total concluído: " + validas.Sum(v => v.ValorTotal).ToString("C2");
                CarregarItens();
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao consultar o histórico: " + ex.Message); }
        }

        private void CarregarItens()
        {
            try
            {
                var venda = VendaAtual;
                gridItens.DataSource = venda == null ? new List<ItemVenda>() : _dao.ItensDaVenda(venda.Id);
                GridHelper.Formatar(gridItens);
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao carregar os itens da venda: " + ex.Message); }
        }

        private void CancelarVenda()
        {
            var venda = VendaAtual;
            if (venda == null) { Mensagens.Aviso("Selecione uma venda."); return; }
            if (venda.Status == "CANCELADA") { Mensagens.Aviso("Esta venda já está cancelada."); return; }
            if (!Mensagens.Confirmar("Cancelar a venda #" + venda.Id + "? Os itens voltarão ao estoque.")) return;

            try
            {
                _dao.Cancelar(venda.Id, Sessao.Atual.Id);
                Mensagens.Info("Venda cancelada e estoque estornado.");
                Carregar();
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao cancelar a venda: " + ex.Message); }
        }
    }
}
