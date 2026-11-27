using System.Data;
using SistemaPapelaria.Componentes;
using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>Relatório de vendas por período: resumo, vendas por dia (com gráfico), mais vendidos e exportação para CSV/Excel.</summary>
    public class FrmRelatorioVendas : Form
    {
        private readonly VendaDAO _dao = new VendaDAO();

        private readonly DateTimePicker dtInicio = new DateTimePicker();
        private readonly DateTimePicker dtFim = new DateTimePicker();
        private readonly Label lblResumo = new Label();
        private readonly DataGridView gridDia = new DataGridView();
        private readonly DataGridView gridProdutos = new DataGridView();
        private readonly GraficoBarras grafico = new GraficoBarras { Titulo = "Total vendido por dia (R$)", Dock = DockStyle.Fill };

        private DataTable _tabelaDia = new DataTable();
        private DataTable _tabelaProdutos = new DataTable();

        public FrmRelatorioVendas()
        {
            Text = "Relatório de Vendas";
            Size = new Size(1180, 720);
            MinimumSize = new Size(980, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);

            var pnlFiltros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 8, 0) };
            pnlFiltros.Controls.Add(new Label { Text = "Período de:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            dtInicio.Format = DateTimePickerFormat.Short;
            dtInicio.Width = 110;
            dtInicio.Value = DateTime.Today.AddDays(-30);
            pnlFiltros.Controls.Add(dtInicio);
            pnlFiltros.Controls.Add(new Label { Text = "até:", AutoSize = true, Margin = new Padding(10, 7, 4, 0) });
            dtFim.Format = DateTimePickerFormat.Short;
            dtFim.Width = 110;
            dtFim.Value = DateTime.Today;
            pnlFiltros.Controls.Add(dtFim);
            var btnGerar = new Button { Text = "Gerar relatório", Width = 120 };
            btnGerar.Click += (s, e) => Gerar();
            pnlFiltros.Controls.Add(btnGerar);
            var btnExportar = new Button { Text = "Exportar para Excel (CSV)", Width = 190 };
            btnExportar.Click += (s, e) => Exportar();
            pnlFiltros.Controls.Add(btnExportar);

            lblResumo.Dock = DockStyle.Top;
            lblResumo.Height = 40;
            lblResumo.Padding = new Padding(10, 10, 0, 0);
            lblResumo.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            lblResumo.BackColor = Color.FromArgb(236, 240, 243);

            // gráfico e vendas por dia lado a lado, mais vendidos embaixo
            GridHelper.Configurar(gridDia);
            gridDia.Dock = DockStyle.Fill;
            GridHelper.Configurar(gridProdutos);
            gridProdutos.Dock = DockStyle.Fill;

            var pnlDia = new Panel { Dock = DockStyle.Right, Width = 360 };
            pnlDia.Controls.Add(gridDia);
            pnlDia.Controls.Add(new Label { Text = "Vendas por dia", Dock = DockStyle.Top, Height = 26, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(4, 5, 0, 0) });

            var pnlSuperior = new Panel { Dock = DockStyle.Top, Height = 280 };
            pnlSuperior.Controls.Add(grafico);
            pnlSuperior.Controls.Add(pnlDia);

            var pnlProdutos = new Panel { Dock = DockStyle.Fill };
            pnlProdutos.Controls.Add(gridProdutos);
            pnlProdutos.Controls.Add(new Label { Text = "20 produtos mais vendidos no período", Dock = DockStyle.Top, Height = 26, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(4, 5, 0, 0) });

            Controls.Add(pnlProdutos);
            Controls.Add(pnlSuperior);
            Controls.Add(lblResumo);
            Controls.Add(pnlFiltros);

            Tema.Aplicar(this);
            Load += (s, e) => Gerar();
        }

        private void Gerar()
        {
            try
            {
                if (dtInicio.Value.Date > dtFim.Value.Date)
                {
                    Mensagens.Aviso("A data inicial não pode ser maior que a data final.");
                    return;
                }

                ResumoVendas r = _dao.Resumo(dtInicio.Value, dtFim.Value);
                lblResumo.Text = "Vendas: " + r.Quantidade + "   |   Faturamento: " + r.Total.ToString("C2") +
                                 "   |   Itens vendidos: " + r.ItensVendidos + "   |   Ticket médio: " + r.TicketMedio.ToString("C2");

                _tabelaDia = _dao.VendasPorDia(dtInicio.Value, dtFim.Value);
                gridDia.DataSource = _tabelaDia;
                GridHelper.Formatar(gridDia);

                _tabelaProdutos = _dao.ProdutosMaisVendidos(dtInicio.Value, dtFim.Value);
                gridProdutos.DataSource = _tabelaProdutos;
                GridHelper.Formatar(gridProdutos);

                var pontos = new List<KeyValuePair<string, decimal>>();
                foreach (DataRow linha in _tabelaDia.Rows)
                {
                    string dia = Convert.ToString(linha["Dia"]) ?? "";
                    string rotulo = dia.Length >= 5 ? dia.Substring(0, 5) : dia;
                    pontos.Add(new KeyValuePair<string, decimal>(rotulo, Convert.ToDecimal(linha["Total"])));
                }
                grafico.Definir(pontos);
            }
            catch (Exception ex) { Mensagens.Erro("Erro ao gerar o relatório: " + ex.Message); }
        }

        private void Exportar()
        {
            if (_tabelaDia.Rows.Count == 0 && _tabelaProdutos.Rows.Count == 0)
            {
                Mensagens.Aviso("Gere o relatório antes de exportar.");
                return;
            }

            using (var dlg = new SaveFileDialog { Filter = "CSV (Excel)|*.csv", FileName = "relatorio_vendas_" + DateTime.Today.ToString("yyyyMMdd") + ".csv" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Exportador.ParaCsv(_tabelaDia, dlg.FileName);
                    string produtos = Path.Combine(Path.GetDirectoryName(dlg.FileName),
                        Path.GetFileNameWithoutExtension(dlg.FileName) + "_mais_vendidos.csv");
                    Exportador.ParaCsv(_tabelaProdutos, produtos);
                    Mensagens.Info("Arquivos gerados:\n" + dlg.FileName + "\n" + produtos);
                }
                catch (Exception ex) { Mensagens.Erro("Não foi possível salvar o arquivo: " + ex.Message); }
            }
        }
    }
}
