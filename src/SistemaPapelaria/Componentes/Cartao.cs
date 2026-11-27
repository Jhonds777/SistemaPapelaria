using System.Drawing.Drawing2D;
using SistemaPapelaria.Util;

namespace SistemaPapelaria.Componentes
{
    /// <summary>Painel "cartão": fundo branco, cantos arredondados, borda suave e faixa de destaque opcional.</summary>
    public class Cartao : Panel
    {
        /// <summary>Raio dos cantos, em pixels.</summary>
        public int Raio { get; set; } = 12;

        /// <summary>Cor da faixa lateral de destaque (Color.Empty = sem faixa).</summary>
        public Color Acento { get; set; } = Color.Empty;

        public Cartao()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent; // os cantos mostram o fundo do formulário
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width < 4 || Height < 4) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var area = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (GraphicsPath caminho = Tema.CaminhoArredondado(area, Raio))
            using (var preenchimento = new SolidBrush(Color.White))
            using (var borda = new Pen(Tema.Borda))
            {
                g.FillPath(preenchimento, caminho);
                g.DrawPath(borda, caminho);

                if (!Acento.IsEmpty)
                {
                    g.SetClip(caminho);
                    using (var faixa = new SolidBrush(Acento))
                        g.FillRectangle(faixa, 0, 0, 5, Height);
                    g.ResetClip();
                }
            }
        }
    }
}
