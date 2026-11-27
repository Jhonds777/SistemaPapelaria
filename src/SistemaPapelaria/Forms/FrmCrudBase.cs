using SistemaPapelaria.DAO;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>
    /// Formulário-base de CRUD (Template Method). Contém a tela padrão: pesquisa no topo, grade à esquerda,
    /// campos de edição à direita e botões Novo / Salvar / Excluir. Cada cadastro herda desta classe e informa
    /// apenas os seus campos, a validação e as chamadas ao DAO. Evita repetir o mesmo código em 5 telas.
    /// </summary>
    public abstract class FrmCrudBase : Form
    {
        protected readonly DataGridView Grid = new DataGridView();
        protected readonly FlowLayoutPanel PnlFiltros = new FlowLayoutPanel();
        protected readonly TextBox TxtBusca = new TextBox();
        protected readonly Button BtnBuscar = new Button();
        protected readonly FlowLayoutPanel PnlCampos = new FlowLayoutPanel();
        protected readonly Button BtnNovo = new Button();
        protected readonly Button BtnSalvar = new Button();
        protected readonly Button BtnExcluir = new Button();

        /// <summary>Id do registro em edição (0 = novo registro).</summary>
        protected int IdAtual;

        private bool _carregando;

        // ---------- membros que cada cadastro deve implementar ----------
        protected abstract string Titulo { get; }
        protected abstract string NomeTabela { get; }
        protected abstract void ConstruirCampos();
        protected abstract void CarregarGrid(string busca);
        protected abstract void PreencherCampos(object item);
        protected abstract void LimparCamposEspecificos();
        /// <summary>Retorna a mensagem de erro de validação ou null se estiver tudo certo.</summary>
        protected abstract string Validar();
        protected abstract int SalvarRegistro(out bool novo);
        /// <summary>Exclui (ou inativa) o registro e retorna o resultado ("excluído" / "inativado...").</summary>
        protected abstract string ExcluirRegistro();
        protected virtual string DescricaoAuditoria() { return ""; }
        protected virtual void AposPopularGrid() { }

        protected FrmCrudBase()
        {
            Size = new Size(1120, 640);
            MinimumSize = new Size(960, 520);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            Padding = new Padding(12, 6, 12, 12);

            // --- grade ---
            GridHelper.Configurar(Grid);
            Grid.Dock = DockStyle.Fill;
            Grid.SelectionChanged += (s, e) => SelecionarLinhaAtual();
            Grid.CellClick += (s, e) => SelecionarLinhaAtual();

            // --- barra de pesquisa ---
            PnlFiltros.Dock = DockStyle.Top;
            PnlFiltros.Height = 46;
            PnlFiltros.Padding = new Padding(8, 8, 8, 0);
            PnlFiltros.Controls.Add(new Label { Text = "Pesquisar:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            TxtBusca.Width = 260;
            TxtBusca.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Buscar(); }
            };
            PnlFiltros.Controls.Add(TxtBusca);
            BtnBuscar.Text = "Buscar";
            BtnBuscar.Click += (s, e) => Buscar();
            PnlFiltros.Controls.Add(BtnBuscar);

            // --- painel lateral (campos + botões) ---
            var pnlDireita = new Panel
            {
                Dock = DockStyle.Right,
                Width = 380,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(240, 243, 246)
            };
            PnlCampos.Dock = DockStyle.Fill;
            PnlCampos.FlowDirection = FlowDirection.TopDown;
            PnlCampos.WrapContents = false;
            PnlCampos.AutoScroll = true;

            var pnlBotoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 8, 0, 0) };
            BtnNovo.Text = "Novo";
            BtnSalvar.Text = "Salvar";
            BtnExcluir.Text = "Excluir";
            foreach (Button b in new[] { BtnNovo, BtnSalvar, BtnExcluir }) { b.Width = 105; b.Height = 32; }
            BtnNovo.Click += (s, e) => LimparCampos();
            BtnSalvar.Click += (s, e) => ExecutarSalvar();
            BtnExcluir.Click += (s, e) => ExecutarExcluir();
            pnlBotoes.Controls.AddRange(new Control[] { BtnNovo, BtnSalvar, BtnExcluir });

            pnlDireita.Controls.Add(PnlCampos);
            pnlDireita.Controls.Add(pnlBotoes);

            // A ordem importa no Dock: o controle Fill entra primeiro, os demais depois.
            Controls.Add(Grid);
            Controls.Add(pnlDireita);
            Controls.Add(PnlFiltros);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Text = Titulo;
            try
            {
                ConstruirCampos();
                Tema.Aplicar(this);
                CarregarGrid("");
                LimparCampos();
            }
            catch (Exception ex)
            {
                Mensagens.Erro("Erro ao carregar os dados: " + ex.Message);
            }
        }

        // ---------- ajudantes para os formulários filhos montarem os campos ----------

        protected void AddControle(string rotulo, Control controle)
        {
            PnlCampos.Controls.Add(new Label { Text = rotulo, AutoSize = true, Margin = new Padding(3, 8, 3, 2) });
            controle.Width = 330;
            PnlCampos.Controls.Add(controle);
        }

        protected TextBox AddTexto(string rotulo, int tamanhoMaximo = 100, bool senha = false)
        {
            var t = new TextBox { MaxLength = tamanhoMaximo, UseSystemPasswordChar = senha };
            AddControle(rotulo, t);
            return t;
        }

        protected ComboBox AddCombo(string rotulo)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            AddControle(rotulo, c);
            return c;
        }

        protected NumericUpDown AddNumero(string rotulo, int casasDecimais, decimal maximo)
        {
            var n = new NumericUpDown
            {
                DecimalPlaces = casasDecimais,
                Minimum = 0,
                Maximum = maximo,
                ThousandsSeparator = true
            };
            AddControle(rotulo, n);
            return n;
        }

        protected CheckBox AddCheck(string texto)
        {
            var c = new CheckBox { Text = texto, AutoSize = true, Checked = true, Margin = new Padding(3, 12, 3, 3) };
            PnlCampos.Controls.Add(c);
            return c;
        }

        protected Label AddInfo(string rotulo)
        {
            var l = new Label { AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
            AddControle(rotulo, l);
            return l;
        }

        protected static string NuloSeVazio(string texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        }

        protected void ModoConsulta()
        {
            PnlCampos.Enabled = false;
            BtnNovo.Enabled = false;
            BtnSalvar.Enabled = false;
            BtnExcluir.Enabled = false;
        }

        // ---------- operações comuns ----------

        protected void PopularGrid(object dados)
        {
            _carregando = true;
            try
            {
                Grid.DataSource = dados;
                GridHelper.Formatar(Grid);
                Grid.ClearSelection();
                AposPopularGrid();
            }
            finally { _carregando = false; }
        }

        protected void Buscar()
        {
            try { CarregarGrid(TxtBusca.Text.Trim()); }
            catch (Exception ex) { Mensagens.Erro("Erro ao pesquisar: " + ex.Message); }
        }

        protected void LimparCampos()
        {
            _carregando = true;
            try
            {
                IdAtual = 0;
                LimparCamposEspecificos();
                Grid.ClearSelection();
            }
            finally { _carregando = false; }
        }

        private void SelecionarLinhaAtual()
        {
            if (_carregando || Grid.CurrentRow == null || Grid.CurrentRow.DataBoundItem == null) return;
            PreencherCampos(Grid.CurrentRow.DataBoundItem);
        }

        private void ExecutarSalvar()
        {
            try
            {
                string erro = Validar();
                if (erro != null)
                {
                    Mensagens.Aviso(erro);
                    return;
                }

                bool novo;
                int id = SalvarRegistro(out novo);
                AuditoriaDAO.Registrar(novo ? "INSERT" : "UPDATE", NomeTabela, id, DescricaoAuditoria());

                Mensagens.Info("Registro salvo com sucesso!");
                CarregarGrid(TxtBusca.Text.Trim());
                LimparCampos();
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao salvar: " + ex.Message); }
        }

        private void ExecutarExcluir()
        {
            if (IdAtual == 0)
            {
                Mensagens.Aviso("Selecione um registro na grade para excluir.");
                return;
            }
            if (!Mensagens.Confirmar("Confirma a exclusão do registro selecionado?"))
                return;

            try
            {
                string resultado = ExcluirRegistro();
                AuditoriaDAO.Registrar("DELETE", NomeTabela, IdAtual, DescricaoAuditoria() + " - " + resultado);
                Mensagens.Info("Registro " + resultado + " com sucesso.");
                CarregarGrid(TxtBusca.Text.Trim());
                LimparCampos();
            }
            catch (NegocioException ex) { Mensagens.Aviso(ex.Message); }
            catch (Exception ex) { Mensagens.Erro("Erro ao excluir: " + ex.Message); }
        }
    }
}
