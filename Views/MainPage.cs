using FastFoodApp.Services;
using FastFoodApp.Views;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class MainPage : ContentPage
{
    private readonly DatabaseService _databaseService;
    private readonly Label _lblEncabezadoPanel;
    private readonly Image _logoPanelControl = new();

    public MainPage(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Menú Principal - Pollos Parejo";

        var paleta = AppThemeHelper.ObtenerTemaActual();
        BackgroundColor = paleta.FondoPagina;

        _lblEncabezadoPanel = new Label
        {
            Text = "Panel de Control",
            FontSize = 26,
            FontAttributes = FontAttributes.Bold,
            TextColor = paleta.TextoPrincipal,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var lblSubtitulo = new Label
        {
            Text = "Selecciona una opción para continuar:",
            FontSize = 14,
            TextColor = paleta.TextoSecundario,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var tarjetaCatalogo = CrearTarjetaIconoGrande(
            titulo: "Catálogo del Menú",
            icono: "🍽️",
            colorAcento: Colors.OrangeRed,
            onClick: async () => await Navigation.PushAsync(new MenuCatalogPage(_databaseService))
        );

        var tarjetaInventario = CrearTarjetaIconoGrande(
            titulo: "Control de Inventario",
            icono: "📦",
            colorAcento: Colors.DarkSlateGray,
            onClick: async () => await Navigation.PushAsync(new InventoryView(_databaseService))
        );

        var tarjetaCompras = CrearTarjetaIconoGrande(
            titulo: "Registrar Compras",
            icono: "🛒",
            colorAcento: Colors.DarkBlue,
            onClick: async () => await Navigation.PushAsync(new PurchaseView(_databaseService))
        );

        var tarjetaPedidos = CrearTarjetaIconoGrande(
            titulo: "Tomar Pedidos",
            icono: "📝",
            colorAcento: Colors.ForestGreen,
            onClick: async () => await Navigation.PushAsync(new OrderPage(_databaseService))
        );

        var tarjetaRecetas = CrearTarjetaIconoGrande(
            titulo: "Recetas por Plato",
            icono: "📋",
            colorAcento: Colors.Teal,
            onClick: async () => await Navigation.PushAsync(new RecipePage(_databaseService))
        );

        var tarjetaEstadisticas = CrearTarjetaIconoGrande(
            titulo: "Estadísticas y Ganancias",
            icono: "📊",
            colorAcento: Colors.Purple,
            onClick: async () => await Navigation.PushAsync(new EstadisticasPage(_databaseService))
        );

        var tarjetaConfiguracion = CrearTarjetaIconoGrande(
            titulo: "Configuración",
            icono: "⚙️",
            colorAcento: Colors.SlateGray,
            onClick: async () => await Navigation.PushAsync(new ConfigPage())
        );

        var tarjetaCerrarSesion = CrearTarjetaIconoGrande(
            titulo: "Cerrar sesión",
            icono: "🚪",
            colorAcento: Colors.Crimson,
            onClick: async () =>
            {
                bool confirmar = await DisplayAlert(
                    "Cerrar sesión",
                    "¿Deseas salir de tu sesión actual?",
                    "Sí",
                    "No"
                );

                if (!confirmar) return;

                if (Application.Current is not null)
                {
                    Application.Current.MainPage = new NavigationPage(new LoginPage(_databaseService));
                }
            }
        );

        var gridOpciones = new Grid
        {
            ColumnSpacing = 14,
            RowSpacing = 14,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            },
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }
            }
        };

        // Fila 0
        Grid.SetRow(tarjetaCatalogo, 0);
        Grid.SetColumn(tarjetaCatalogo, 0);
        gridOpciones.Children.Add(tarjetaCatalogo);

        Grid.SetRow(tarjetaInventario, 0);
        Grid.SetColumn(tarjetaInventario, 1);
        gridOpciones.Children.Add(tarjetaInventario);

        // Fila 1
        Grid.SetRow(tarjetaCompras, 1);
        Grid.SetColumn(tarjetaCompras, 0);
        gridOpciones.Children.Add(tarjetaCompras);

        Grid.SetRow(tarjetaPedidos, 1);
        Grid.SetColumn(tarjetaPedidos, 1);
        gridOpciones.Children.Add(tarjetaPedidos);

        // Fila 2
        Grid.SetRow(tarjetaRecetas, 2);
        Grid.SetColumn(tarjetaRecetas, 0);
        gridOpciones.Children.Add(tarjetaRecetas);

        Grid.SetRow(tarjetaEstadisticas, 2);
        Grid.SetColumn(tarjetaEstadisticas, 1);
        gridOpciones.Children.Add(tarjetaEstadisticas);

        // Fila 3
        Grid.SetRow(tarjetaConfiguracion, 3);
        Grid.SetColumn(tarjetaConfiguracion, 0);
        gridOpciones.Children.Add(tarjetaConfiguracion);

        // Fila 4: Cerrar sesión en ancho completo de 2 columnas
        Grid.SetRow(tarjetaCerrarSesion, 4);
        Grid.SetColumn(tarjetaCerrarSesion, 0);
        Grid.SetColumnSpan(tarjetaCerrarSesion, 2);
        gridOpciones.Children.Add(tarjetaCerrarSesion);

        Content = new ScrollView
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Always,
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 16,
                Children =
                {
                    _logoPanelControl,
                    _lblEncabezadoPanel,
                    lblSubtitulo,
                    gridOpciones
                }
            }
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AppThemeHelper.AplicarTemaAPagina(this);
        LogoHelper.AplicarLogo(_logoPanelControl, alto: 72);

        string tituloGuardado = Preferences.Default.Get(ConfigPage.KeyNombreNegocio, "Menú Principal - titulo");
        Title = tituloGuardado;
        _lblEncabezadoPanel.Text = "Panel de Control";
    }

    private Border CrearTarjetaIconoGrande(
        string titulo,
        string icono,
        Color colorAcento,
        Func<Task> onClick)
    {
        var paleta = AppThemeHelper.ObtenerTemaActual();

        var franjaSuperior = new BoxView
        {
            HeightRequest = 6,
            BackgroundColor = colorAcento,
            HorizontalOptions = LayoutOptions.Fill
        };

        var lblIconoGrande = new Label
        {
            Text = icono,
            FontSize = 54,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0)
        };

        var lblTitulo = new Label
        {
            Text = titulo,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = paleta.TextoPrincipal,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };

        var tarjeta = new Border
        {
            BackgroundColor = paleta.FondoTarjeta,
            Stroke = colorAcento,
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(0, 0, 0, 14),
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    franjaSuperior,
                    lblIconoGrande,
                    lblTitulo
                }
            }
        };

        var gestoTap = new TapGestureRecognizer();
        gestoTap.Tapped += async (_, _) =>
        {
            tarjeta.Opacity = 0.75;
            await Task.Delay(90);
            tarjeta.Opacity = 1.0;
            await onClick();
        };

        tarjeta.GestureRecognizers.Add(gestoTap);
        return tarjeta;
    }
}