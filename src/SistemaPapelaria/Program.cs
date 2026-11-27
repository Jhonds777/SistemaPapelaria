using System.Globalization;
using SistemaPapelaria.Forms;

namespace SistemaPapelaria
{
    internal static class Program
    {
        /// <summary>Ponto de entrada: exibe o login e, se autenticado, abre a tela principal.</summary>
        [STAThread]
        static void Main()
        {
            // Formatos de data/moeda em português do Brasil
            var cultura = new CultureInfo("pt-BR");
            CultureInfo.DefaultThreadCurrentCulture = cultura;
            CultureInfo.DefaultThreadCurrentUICulture = cultura;
            CultureInfo.CurrentCulture = cultura;

            ApplicationConfiguration.Initialize();

            using (var login = new FrmLogin())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;
            }

            Application.Run(new FrmPrincipal());
        }
    }
}
