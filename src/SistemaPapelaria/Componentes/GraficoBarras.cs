using System.Drawing.Drawing2D;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Componentes
{
    /// <summary>Gráfico de barras moderno desenhado com GDI+ (sem bibliotecas externas): grade, barras com degradê e valores.</summary>
    public class GraficoBarras : Control
    {
        private List<KeyValuePair<string, decimal>> _dados = new List<KeyValuePair<string, decimal>>();

        public string Titulo { get; set; } = "";

        public GraficoBarras()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        public void Definir(List<KeyValuePair<string, decimal>> dados)
        {
            _dados = dados ?? new List<KeyValuePair<string, decimal>>();
            Invalidate();
        }

        /// <summary>Arredonda o máximo para um valor "bonito" (1, 2, 5 x 10^n) para a escala do eixo.</summary>
        private static decimal EscalaMaxima(decimal maximo)
        {
            double m = (double)maximo;
            if (m <= 0) return 100m;
            double potencia = Math.Pow(10, Math.Floor(Math.Log10(m)));
            double fracao = m / potencia;
            double bonito = fracao <= 1 ? 1 : fracao <= 2 ? 2 : fracao <= 5 ? 5 : 10;
            return (decimal)(bonito * potencia);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            using (var fonteTitulo = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var pincelTitulo = new SolidBrush(Tema.Texto))
                g.DrawString(Titulo, fonteTitulo, pincelTitulo, 2, 0);

            if (_dados.Count == 0) return;

            const int topo = 46, rodape = 28, esquerda = 58, direita = 6, folga = 16;
            int largura = Width - esquerda - direita;
            int alturaTotal = Height - topo - rodape;
            if (largura <= 40 || alturaTotal <= 60) return;

            int areaTopo = topo + folga;       // espaço para o valor acima da barra mais alta
            int altura = alturaTotal - folga;

            decimal escala = EscalaMaxima(_dados.Max(d => d.Value));
            int n = _dados.Count;
            float espaco = (float)largura / n;
            float larguraBarra = Math.Min(espaco * 0.55f, 56f);

            using (var fonteEixo = new Font("Segoe UI", 8.5f))
            using (var fonteValor = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var pincelSuave = new SolidBrush(Tema.TextoSuave))
            using (var pincelTexto = new SolidBrush(Tema.Texto))
            using (var linhaGrade = new Pen(Color.FromArgb(236, 240, 245)))
            using (var alinhaDireita = new StringFormat { Alignment = StringAlignment.Far })
            using (var centralizado = new StringFormat { Alignment = StringAlignment.Center })
            {
                // grade horizontal e valores do eixo
                for (int i = 0; i <= 4; i++)
                {
                    float y = areaTopo + altura - altura * i / 4f;
                    g.DrawLine(linhaGrade, esquerda, y, esquerda + largura, y);
                    string rotulo = (escala * i / 4m).ToString("N0");
                    g.DrawString(rotulo, fonteEixo, pincelSuave, new RectangleF(0, y - 8, esquerda - 8, 16), alinhaDireita);
                }

                for (int i = 0; i < n; i++)
                {
                    decimal valor = _dados[i].Value;
                    float h = (float)(valor / escala) * altura;
                    if (h < 2f) h = 2f;
                    float x = esquerda + i * espaco + (espaco - larguraBarra) / 2f;
                    float y = areaTopo + altura - h;

                    bool hoje = i == n - 1;
                    Color cima = hoje ? Color.FromArgb(99, 102, 241) : Color.FromArgb(165, 180, 252);
                    Color baixo = hoje ? Tema.PrimariaEscura : Color.FromArgb(129, 140, 248);

                    var retangulo = new RectangleF(x, y, larguraBarra, h);
                    float raio = Math.Min(6f, Math.Min(larguraBarra / 2f, h / 2f));
                    using (var degrade = new LinearGradientBrush(retangulo, cima, baixo, LinearGradientMode.Vertical))
                    {
                        if (raio < 0.5f)
                        {
                            g.FillRectangle(degrade, retangulo);
                        }
                        else
                        {
                            using (var caminho = new GraphicsPath())
                            {
                                caminho.AddArc(x, y, raio * 2, raio * 2, 180, 90);
                                caminho.AddArc(x + larguraBarra - raio * 2, y, raio * 2, raio * 2, 270, 90);
                                caminho.AddLine(x + larguraBarra, y + h, x, y + h);
                                caminho.CloseFigure();
                                g.FillPath(degrade, caminho);
                            }
                        }
                    }

                    if (valor > 0)
                        g.DrawString(valor.ToString("N0"), fonteValor, pincelTexto,
                            new RectangleF(x - 14, y - 18, larguraBarra + 28, 16), centralizado);

                    g.DrawString(_dados[i].Key, fonteEixo, hoje ? pincelTexto : pincelSuave,
                        new RectangleF(x - 14, areaTopo + altura + 6, larguraBarra + 28, 18), centralizado);
                }
            }
        }
    }
}
