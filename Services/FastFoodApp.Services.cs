using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Services;

public record PaletaTema(
    Color FondoPagina,
    Color FondoCampo,
    Color FondoTarjeta,
    Color Borde,
    Color TextoPrincipal,
    Color TextoSecundario,
    Color Placeholder
);

public static class AppThemeHelper
{
    public const string KeyTemaColor = "FastFoodApp_TemaColor";

    public static PaletaTema ObtenerTemaActual()
    {
        string tema = Preferences.Default.Get(KeyTemaColor, "Oscuro");

        return tema switch
        {
            "AzulNoche" => new PaletaTema(
                FondoPagina: Color.FromArgb("#0F172A"),
                FondoCampo: Color.FromArgb("#1E293B"),
                FondoTarjeta: Color.FromArgb("#1E293B"),
                Borde: Color.FromArgb("#334155"),
                TextoPrincipal: Colors.White,
                TextoSecundario: Color.FromArgb("#CBD5E1"),
                Placeholder: Color.FromArgb("#94A3B8")
            ),
            "Claro" => new PaletaTema(
                FondoPagina: Color.FromArgb("#F4F6F8"),
                FondoCampo: Colors.White,
                FondoTarjeta: Colors.White,
                Borde: Color.FromArgb("#CBD5E1"),
                TextoPrincipal: Color.FromArgb("#111827"),
                TextoSecundario: Color.FromArgb("#374151"),
                Placeholder: Color.FromArgb("#6B7280")
            ),
            _ => new PaletaTema(
                FondoPagina: Color.FromArgb("#121212"),
                FondoCampo: Color.FromArgb("#1E1E1E"),
                FondoTarjeta: Color.FromArgb("#232323"),
                Borde: Color.FromArgb("#3A3A3A"),
                TextoPrincipal: Colors.White,
                TextoSecundario: Color.FromArgb("#CCCCCC"),
                Placeholder: Color.FromArgb("#9E9E9E")
            )
        };
    }

    public static void AplicarTemaAPagina(ContentPage pagina)
    {
        if (pagina is null)
            return;

        var paleta = ObtenerTemaActual();
        pagina.BackgroundColor = paleta.FondoPagina;

        if (pagina.Content is not null)
        {
            AplicarTemaAElemento(pagina.Content, paleta);
        }
    }

    private static void AplicarTemaAElemento(IView vista, PaletaTema paleta)
    {
        switch (vista)
        {
            case ScrollView scroll:
                scroll.BackgroundColor = paleta.FondoPagina;
                if (scroll.Content is IView contenidoScroll)
                    AplicarTemaAElemento(contenidoScroll, paleta);
                break;

            case ContentView contentView:
                contentView.BackgroundColor = paleta.FondoTarjeta;
                if (contentView.Content is IView contenidoVista)
                    AplicarTemaAElemento(contenidoVista, paleta);
                break;

            case Layout layout:
                if (layout is VerticalStackLayout or HorizontalStackLayout or StackLayout or Grid)
                {
                    if (layout is VisualElement veLayout)
                        veLayout.BackgroundColor = paleta.FondoPagina;
                }

                foreach (var hijo in layout.Children)
                {
                    if (hijo is IView hijoView)
                        AplicarTemaAElemento(hijoView, paleta);
                }
                break;

            case Label label:
                if (label.FontSize >= 18)
                    label.TextColor = paleta.TextoPrincipal;
                else
                    label.TextColor = paleta.TextoSecundario;
                break;

            case Entry entry:
                entry.BackgroundColor = paleta.FondoCampo;
                entry.TextColor = paleta.TextoPrincipal;
                entry.PlaceholderColor = paleta.Placeholder;
                break;

            case Editor editor:
                editor.BackgroundColor = paleta.FondoCampo;
                editor.TextColor = paleta.TextoPrincipal;
                editor.PlaceholderColor = paleta.Placeholder;
                break;

            case Picker picker:
                picker.BackgroundColor = paleta.FondoCampo;
                picker.TextColor = paleta.TextoPrincipal;
                picker.TitleColor = paleta.Placeholder;
                break;

            case BoxView box:
                box.BackgroundColor = paleta.Borde;
                break;
        }
    }
}