using FastFoodApp.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Services;

public static class LogoHelper
{
    public static string ObtenerRutaLogo()
    {
        // 1. Revisa si hay un logo elegido explícitamente en ConfigPage y si el archivo existe en disco
        string rutaLogo = Preferences.Default.Get(ConfigPage.KeyLogoNegocio, string.Empty);
        if (!string.IsNullOrWhiteSpace(rutaLogo) && File.Exists(rutaLogo))
            return rutaLogo;

        // 2. Respaldo: si no hay un logo específico marcado, toma la primera imagen válida de la galería interna
        string rawGaleria = Preferences.Default.Get(ConfigPage.KeyImagenesGaleria, string.Empty);
        if (!string.IsNullOrWhiteSpace(rawGaleria))
        {
            string? primeraValida = rawGaleria
                .Split('|', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(File.Exists);

            if (!string.IsNullOrWhiteSpace(primeraValida))
                return primeraValida;
        }

        return string.Empty;
    }

    public static void AplicarLogo(Image imagenControl, double alto = 72)
    {
        if (imagenControl is null)
            return;

        string ruta = ObtenerRutaLogo();
        bool existe = !string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta);

        imagenControl.HeightRequest = alto;
        imagenControl.Aspect = Aspect.AspectFit;
        imagenControl.HorizontalOptions = LayoutOptions.Center;
        imagenControl.IsVisible = existe;
        imagenControl.Source = existe ? ImageSource.FromFile(ruta) : null;
    }
}