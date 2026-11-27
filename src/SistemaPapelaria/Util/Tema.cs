using System.Drawing.Drawing2D;

namespace SistemaPapelaria.Util
{
    /// <summary>
    /// Tema visual do sistema: paleta de cores e estilo moderno (botões planos, campos limpos, painéis claros).
    /// Cada tela chama Tema.Aplicar(this) depois de montar seus controles, o que evita repetir estilo em todo lugar.
    /// </summary>
    public static class Tema
    {
        // ---------- paleta ----------
        public static readonly Color Fundo = Color.FromArgb(244, 246, 250);
        public static readonly Color PainelLateral = Color.FromArgb(248, 250, 252);
        public static readonly Color Borda = Color.FromArgb(226, 232, 240);
        public static readonly Color Texto = Color.FromArgb(30, 41, 59);
        public static readonly Color TextoSuave = Color.FromArgb(100, 116, 139);

        public static readonly Color Primaria = Color.FromArgb(79, 70, 229);
        public static readonly Color PrimariaEscura = Color.FromArgb(67, 56, 202);
        public static readonly Color Sucesso = Color.FromArgb(22, 163, 74);
        public static readonly Color SucessoEscuro = Color.FromArgb(21, 128, 61);
        public static readonly Color Perigo = Color.FromArgb(220, 38, 38);
        public static readonly Color PerigoEscuro = Color.FromArgb(185, 28, 28);
        public static readonly Color Aviso = Color.FromArgb(245, 158, 11);

        public static readonly Color Menu = Color.FromArgb(15, 23, 42);
        public static readonly Color MenuHover = Color.FromArgb(30, 41, 59);

        // cores "antigas" usadas em painéis das telas; são trocadas pelo tom do tema
        private static readonly int LegadoA = Color.FromArgb(240, 243, 246).ToArgb();
        private static readonly int LegadoB = Color.FromArgb(236, 240, 243).ToArgb();

        /// <summary>Aplica o tema ao formulário (ou painel) e a todos os controles dentro dele.</summary>
        public static void Aplicar(Control raiz)
        {
            if (raiz is Form form)
            {
                form.BackColor = Fundo;
                form.ForeColor = Texto;
            }
            Estilizar(raiz);
        }

        private static void Estilizar(Control pai)
        {
            foreach (Control c in pai.Controls)
            {
                if (c is Button botao)
                {
                    EstilizarBotao(botao);
                }
                else if (c is ComboBox combo)
                {
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Color.White;
                }
                else if (!(c is DataGridView) && (c.BackColor.ToArgb() == LegadoA || c.BackColor.ToArgb() == LegadoB))
                {
                    c.BackColor = PainelLateral;
                }

                if (c.HasChildren && !(c is DataGridView) && !(c is UpDownBase))
                    Estilizar(c);
            }
        }

        private static bool Contem(string texto, params string[] palavras)
        {
            foreach (string p in palavras)
                if (texto.Contains(p)) return true;
            return false;
        }

        /// <summary>Botão plano. A cor depende da ação: excluir/cancelar = vermelho, finalizar/receber = verde, buscar/salvar = índigo.</summary>
        private static void EstilizarBotao(Button b)
        {
            if ((b.Tag as string) == "menu") return; // botões do menu lateral têm estilo próprio

            string t = (b.Text ?? "").ToLowerInvariant();
            Color fundo = Color.White, hover = Color.FromArgb(241, 245, 249);
            bool secundario = false;

            if (Contem(t, "excluir", "cancelar"))
            {
                fundo = Perigo; hover = PerigoEscuro;
            }
            else if (Contem(t, "finalizar", "receber"))
            {
                fundo = Sucesso; hover = SucessoEscuro;
            }
            else if (Contem(t, "salvar", "registrar", "criar", "gerar", "entrar", "adicionar", "buscar", "pesquisar"))
            {
                fundo = Primaria; hover = PrimariaEscura;
            }
            else
            {
                secundario = true;
            }

            b.UseVisualStyleBackColor = false;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.BackColor = fundo;
            b.ForeColor = secundario ? Texto : Color.White;
            b.FlatAppearance.BorderSize = secundario ? 1 : 0;
            b.FlatAppearance.BorderColor = Borda;
            b.FlatAppearance.MouseOverBackColor = hover;
            b.FlatAppearance.MouseDownBackColor = hover;
            if (b.Height < 32) b.Height = 32;
        }

        /// <summary>Retângulo com cantos arredondados (usado por cartões e gráficos).</summary>
        public static GraphicsPath CaminhoArredondado(RectangleF r, float raio)
        {
            float d = raio * 2f;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
