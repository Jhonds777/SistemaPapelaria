using SistemaPapelaria.Componentes;
using SistemaPapelaria.DAO;
using SistemaPapelaria.Models;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Forms
{
    /// <summary>
    /// Tela principal: menu lateral de navegação (respeitando o perfil do usuário) e dashboard
    /// com indicadores, gráfico de vendas e lista de produtos com estoque baixo.
    /// </summary>
    public class FrmPrincipal : Form
    {
        private readonly VendaDAO _vendaDao = new VendaDAO();
        private readonly ProdutoDAO _produtoDao = new ProdutoDAO();

        private readonly Label lblVendasHoje = new Label();
        private readonly Label lblDetalheHoje = new Label();
        private readonly Label lblVendasMes = new Label();
        private readonly Label lblDetalheMes = new Label();
        private readonly Label lblEstoqueBaixo = new Label();
        private readonly Label lblDetalheBaixo = new Label();
        private readonly Label lblCadastros = new Label();
        private readonly Label lblDetalheCadastros = new Label();
        private readonly GraficoBarras grafico = new GraficoBarras { Titulo = "Vendas dos últimos 7 dias (R$)", Dock = DockStyle.Fill };
        private readonly DataGridView gridBaixo = new DataGridView();
        private readonly Label lblStatus = new Label();

        private Label _secaoAtual;
        private int _itensNaSecao;

        public FrmPrincipal()
        {
            Text = "Sistema Gerenciador de Papelaria";
            Size = new Size(1280, 760);
            MinimumSize = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10f);

            // Ordem de inclusão (Dock): o painel Fill primeiro, depois o menu lateral.
            var conteudo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 0, 28, 12), BackColor = Tema.Fundo };
            MontarConteudo(conteudo);
            Controls.Add(conteudo);
            Controls.Add(MontarMenuLateral());

            Tema.Aplicar(this);

            Load += (s, e) => AtualizarDashboard();
            Activated += (s, e) => AtualizarDashboard(); // atualiza ao voltar de qualquer tela
        }

        // ------------------------------------------------------------------ MENU LATERAL
        private Panel MontarMenuLateral()
        {
            var lateral = new Panel { Dock = DockStyle.Left, Width = 260, BackColor = Tema.Menu };

            // --- marca ---
            var marca = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Tema.Menu };
            marca.Controls.Add(new Label
            {
                Text = "Papelaria",
                AutoSize = true,
                Location = new Point(24, 22),
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Tema.Menu
            });
            marca.Controls.Add(new Label
            {
                Text = "Gestão de estoque e vendas",
                AutoSize = true,
                Location = new Point(27, 62),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Tema.Menu
            });

            // --- itens de navegação ---
            var itens = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Tema.Menu,
                Padding = new Padding(14, 0, 8, 8)
            };

            IniciarSecao(itens, "VENDAS");
            Nav(itens, "Nova venda", "vendas", () => new FrmVenda());
            Nav(itens, "Histórico de vendas", "historico", () => new FrmHistoricoVendas());
            Nav(itens, "Relatório de vendas", "relatorios", () => new FrmRelatorioVendas());
            FecharSecao(itens);

            IniciarSecao(itens, "ESTOQUE E COMPRAS");
            Nav(itens, "Controle de estoque", "estoque", () => new FrmEstoque());
            Nav(itens, "Pedidos de compra", "compras", () => new FrmPedidosCompra());
            FecharSecao(itens);

            IniciarSecao(itens, "CADASTROS");
            Nav(itens, "Clientes", "clientes", () => new FrmClientes());
            Nav(itens, "Produtos", "produtos", () => new FrmProdutos());
            Nav(itens, "Categorias", "categorias", () => new FrmCategorias());
            Nav(itens, "Fornecedores", "fornecedores", () => new FrmFornecedores());
            Nav(itens, "Usuários", "usuarios", () => new FrmUsuarios());
            FecharSecao(itens);

            // --- rodapé: usuário logado e sair ---
            var rodape = new Panel { Dock = DockStyle.Bottom, Height = 112, BackColor = Tema.Menu };
            rodape.Controls.Add(new Label
            {
                Text = Sessao.Atual.Nome,
                Location = new Point(24, 12),
                Size = new Size(212, 22),
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Tema.Menu
            });
            rodape.Controls.Add(new Label
            {
                Text = Sessao.Atual.PerfilNome,
                Location = new Point(24, 35),
                Size = new Size(212, 20),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Tema.Menu
            });
            var btnSair = new Button
            {
                Text = "Sair do sistema",
                Location = new Point(24, 64),
                Size = new Size(212, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Tema.MenuHover,
                ForeColor = Color.FromArgb(226, 232, 240),
                Cursor = Cursors.Hand,
                Tag = "menu"
            };
            btnSair.FlatAppearance.BorderSize = 0;
            btnSair.FlatAppearance.MouseOverBackColor = Tema.Perigo;
            btnSair.FlatAppearance.MouseDownBackColor = Tema.PerigoEscuro;
            btnSair.Click += (s, e) => Close();
            rodape.Controls.Add(btnSair);

            // Dock: Fill primeiro, depois Bottom e Top
            lateral.Controls.Add(itens);
            lateral.Controls.Add(rodape);
            lateral.Controls.Add(marca);
            return lateral;
        }

        private void IniciarSecao(FlowLayoutPanel host, string titulo)
        {
            _secaoAtual = new Label
            {
                Text = titulo,
                AutoSize = false,
                Size = new Size(228, 32),
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(10, 0, 0, 4),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                BackColor = Tema.Menu,
                Margin = new Padding(0, 10, 0, 0)
            };
            _itensNaSecao = 0;
            host.Controls.Add(_secaoAtual);
        }

        /// <summary>Adiciona o botão ao menu somente se o perfil do usuário tiver a permissão.</summary>
        private void Nav(FlowLayoutPanel host, string texto, string permissao, Func<Form> criarFormulario)
        {
            if (!Sessao.Pode(permissao)) return;

            var botao = new Button
            {
                Text = "   " + texto,
                Size = new Size(228, 42),
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = Tema.Menu,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 1, 0, 1),
                Tag = "menu"
            };
            botao.FlatAppearance.BorderSize = 0;
            botao.FlatAppearance.MouseOverBackColor = Tema.MenuHover;
            botao.FlatAppearance.MouseDownBackColor = Tema.Primaria;
            botao.Click += (s, e) =>
            {
                using (Form f = criarFormulario())
                    f.ShowDialog(this);
                AtualizarDashboard();
            };
            host.Controls.Add(botao);
            _itensNaSecao++;
        }

        /// <summary>Remove o título da seção se o perfil não tem acesso a nenhum item dela.</summary>
        private void FecharSecao(FlowLayoutPanel host)
        {
            if (_itensNaSecao == 0 && _secaoAtual != null)
                host.Controls.Remove(_secaoAtual);
        }

        // ------------------------------------------------------------------ DASHBOARD
        private void MontarConteudo(Panel conteudo)
        {
            // --- cabeçalho ---
            var cabecalho = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Tema.Fundo };
            cabecalho.Controls.Add(new Label
            {
                Text = "Visão geral",
                AutoSize = true,
                Location = new Point(0, 20),
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = Tema.Texto,
                BackColor = Tema.Fundo
            });
            cabecalho.Controls.Add(new Label
            {
                Text = "Olá, " + PrimeiroNome(Sessao.Atual.Nome) + "  ·  " + DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy"),
                AutoSize = true,
                Location = new Point(3, 64),
                Font = new Font("Segoe UI", 10f),
                ForeColor = Tema.TextoSuave,
                BackColor = Tema.Fundo
            });

            // --- cartões de indicadores ---
            var cartoes = new TableLayoutPanel { Dock = DockStyle.Top, Height = 124, ColumnCount = 4, RowCount = 1, BackColor = Tema.Fundo };
            for (int i = 0; i < 4; i++) cartoes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            cartoes.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            cartoes.Controls.Add(CriarCartao("Vendas hoje", lblVendasHoje, lblDetalheHoje, Tema.Sucesso, false), 0, 0);
            cartoes.Controls.Add(CriarCartao("Vendas no mês", lblVendasMes, lblDetalheMes, Tema.Primaria, false), 1, 0);
            cartoes.Controls.Add(CriarCartao("Estoque baixo", lblEstoqueBaixo, lblDetalheBaixo, Tema.Perigo, false), 2, 0);
            cartoes.Controls.Add(CriarCartao("Cadastros ativos", lblCadastros, lblDetalheCadastros, Tema.Aviso, true), 3, 0);

            // --- corpo: gráfico (esquerda) + estoque baixo (direita) ---
            var corpo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 18, 0, 0), BackColor = Tema.Fundo };
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            corpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var cartaoGrafico = new Cartao { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 0), Padding = new Padding(18, 14, 18, 14) };
            cartaoGrafico.Controls.Add(grafico);
            corpo.Controls.Add(cartaoGrafico, 0, 0);

            var cartaoBaixo = new Cartao { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(18, 14, 18, 14) };
            GridHelper.Configurar(gridBaixo);
            gridBaixo.Dock = DockStyle.Fill;
            var tituloBaixo = new Label
            {
                Text = "Produtos com estoque baixo",
                Dock = DockStyle.Top,
                Height = 34,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Tema.Texto,
                BackColor = Color.Transparent
            };
            cartaoBaixo.Controls.Add(gridBaixo);    // Fill primeiro
            cartaoBaixo.Controls.Add(tituloBaixo);  // Top depois
            corpo.Controls.Add(cartaoBaixo, 1, 0);

            // --- rodapé ---
            lblStatus.Dock = DockStyle.Bottom;
            lblStatus.Height = 26;
            lblStatus.TextAlign = ContentAlignment.MiddleRight;
            lblStatus.Font = new Font("Segoe UI", 8.5f);
            lblStatus.ForeColor = Tema.TextoSuave;
            lblStatus.BackColor = Tema.Fundo;

            conteudo.Controls.Add(corpo);       // Fill primeiro
            conteudo.Controls.Add(lblStatus);   // Bottom
            conteudo.Controls.Add(cartoes);     // Top
            conteudo.Controls.Add(cabecalho);   // Top (fica acima dos cartões)
        }

        private static string PrimeiroNome(string nome)
        {
            if (string.IsNullOrWhiteSpace(nome)) return "";
            return nome.Trim().Split(' ')[0];
        }

        private Cartao CriarCartao(string titulo, Label valor, Label detalhe, Color cor, bool ultimo)
        {
            var cartao = new Cartao
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, ultimo ? 0 : 16, 0),
                Padding = new Padding(20, 12, 12, 10),
                Acento = cor
            };

            var lblTitulo = new Label
            {
                Text = titulo,
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Tema.TextoSuave,
                BackColor = Color.Transparent
            };

            valor.Dock = DockStyle.Fill;
            valor.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            valor.ForeColor = Tema.Texto;
            valor.BackColor = Color.Transparent;
            valor.TextAlign = ContentAlignment.MiddleLeft;
            valor.Text = "-";

            detalhe.Dock = DockStyle.Bottom;
            detalhe.Height = 22;
            detalhe.Font = new Font("Segoe UI", 9f);
            detalhe.ForeColor = Tema.TextoSuave;
            detalhe.BackColor = Color.Transparent;
            detalhe.TextAlign = ContentAlignment.MiddleLeft;

            cartao.Controls.Add(valor);     // Fill primeiro
            cartao.Controls.Add(detalhe);   // Bottom
            cartao.Controls.Add(lblTitulo); // Top
            return cartao;
        }

        private void AtualizarDashboard()
        {
            try
            {
                Indicadores ind = _vendaDao.ObterIndicadores();

                lblVendasHoje.Text = ind.VendasHoje.ToString("C2");
                lblDetalheHoje.Text = ind.QuantidadeVendasHoje + (ind.QuantidadeVendasHoje == 1 ? " venda concluída" : " vendas concluídas");
                lblVendasMes.Text = ind.VendasMes.ToString("C2");
                lblDetalheMes.Text = DateTime.Now.ToString("MMMM 'de' yyyy");
                lblEstoqueBaixo.Text = ind.EstoqueBaixo.ToString();
                lblEstoqueBaixo.ForeColor = ind.EstoqueBaixo > 0 ? Tema.Perigo : Tema.Texto;
                lblDetalheBaixo.Text = "produto(s) no estoque mínimo ou abaixo";
                lblCadastros.Text = ind.TotalProdutos + " produtos";
                lblDetalheCadastros.Text = ind.TotalClientes + " clientes ativos";

                grafico.Definir(_vendaDao.VendasUltimosDias(7));

                gridBaixo.DataSource = _produtoDao.Listar("", null, true, true);
                GridHelper.Formatar(gridBaixo);
                GridHelper.MostrarApenas(gridBaixo, "Codigo", "Nome", "Quantidade", "EstoqueMinimo");
                gridBaixo.ClearSelection();

                lblStatus.Text = "Atualizado às " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro ao atualizar o painel: " + ex.Message;
            }
        }
    }
}
