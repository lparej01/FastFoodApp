using System.Globalization;
using FastFoodApp.Models;
using FastFoodApp.Services;

namespace FastFoodApp.Views;

public class PurchaseView : ContentPage
{
    private readonly DatabaseService _databaseService;

    private readonly Color _fondoPagina = Color.FromArgb("#121212");
    private readonly Color _fondoCampo = Color.FromArgb("#1E1E1E");
    private readonly Color _bordeSeparador = Color.FromArgb("#3A3A3A");
    private readonly Color _textoPrincipal = Colors.White;
    private readonly Color _textoSecundario = Color.FromArgb("#CCCCCC");
    private readonly Color _colorPlaceholder = Color.FromArgb("#9E9E9E");

    public PurchaseView(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Registro de Compras 🛒";
        BackgroundColor = _fondoPagina;

        var proveedorEntry = new Entry
        {
            Placeholder = "Proveedor (ej. Distribuidora Central)",
            PlaceholderColor = _colorPlaceholder,
            TextColor = _textoPrincipal,
            BackgroundColor = _fondoCampo
        };

        var insumoPicker = new Picker
        {
            Title = "Selecciona un insumo o producto",
            TitleColor = _colorPlaceholder,
            TextColor = _textoPrincipal,
            BackgroundColor = _fondoCampo,
            ItemDisplayBinding = new Binding("Nombre")
        };

        var cantidadEntry = new Entry
        {
            Placeholder = "Cantidad comprada (ej. 5)",
            PlaceholderColor = _colorPlaceholder,
            TextColor = _textoPrincipal,
            BackgroundColor = _fondoCampo,
            Keyboard = Keyboard.Numeric,
            FontAttributes = FontAttributes.Bold
        };

        var costoEntry = new Entry
        {
            Placeholder = "Costo total USD (ej. 25.00)",
            PlaceholderColor = _colorPlaceholder,
            TextColor = _textoPrincipal,
            BackgroundColor = _fondoCampo,
            Keyboard = Keyboard.Numeric,
            FontAttributes = FontAttributes.Bold
        };

        var btnRegistrar = new Button
        {
            Text = "Registrar Compra",
            BackgroundColor = Colors.RoyalBlue,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 48
        };

        btnRegistrar.Clicked += async (_, _) =>
        {
            if (insumoPicker.SelectedItem is not InventoryItem insumo)
            {
                await DisplayAlert("Falta insumo", "Selecciona un producto del almacén.", "OK");
                return;
            }

            string cantTexto = (cantidadEntry.Text ?? string.Empty).Trim().Replace(',', '.');
            string costoTexto = (costoEntry.Text ?? string.Empty).Trim().Replace(',', '.');

            if (!decimal.TryParse(cantTexto, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal cantidad) || cantidad <= 0)
            {
                await DisplayAlert("Cantidad inválida", "Ingresa una cantidad mayor que 0.", "OK");
                return;
            }

            if (!decimal.TryParse(costoTexto, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal costo) || costo < 0)
            {
                await DisplayAlert("Costo inválido", "Ingresa un costo válido en USD.", "OK");
                return;
            }

            // Actualiza stock del insumo en inventario
            insumo.StockActual += (float)cantidad;
            await _databaseService.SaveInventoryItemAsync(insumo);

            proveedorEntry.Text = string.Empty;
            cantidadEntry.Text = string.Empty;
            costoEntry.Text = string.Empty;
            insumoPicker.SelectedItem = null;

            await DisplayAlert("Compra registrada", $"Se sumaron {cantidad:0.##} {insumo.UnidadMedida} a '{insumo.Nombre}'.", "OK");
        };

        Content = new ScrollView
        {
            BackgroundColor = _fondoPagina,
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 14,
                BackgroundColor = _fondoPagina,
                Children =
                {
                    new Label
                    {
                        Text = "Registrar Compra de Insumos",
                        FontSize = 20,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = _textoPrincipal
                    },
                    new Label
                    {
                        Text = "Proveedor",
                        FontSize = 14,
                        TextColor = _textoSecundario
                    },
                    proveedorEntry,
                    new Label
                    {
                        Text = "Producto / Insumo",
                        FontSize = 14,
                        TextColor = _textoSecundario
                    },
                    insumoPicker,
                    new Label
                    {
                        Text = "Cantidad",
                        FontSize = 14,
                        TextColor = _textoSecundario
                    },
                    cantidadEntry,
                    new Label
                    {
                        Text = "Costo (USD)",
                        FontSize = 14,
                        TextColor = _textoSecundario
                    },
                    costoEntry,
                    new BoxView { HeightRequest = 1, BackgroundColor = _bordeSeparador, Margin = new Thickness(0, 4) },
                    btnRegistrar
                }
            }
        };

        Appearing += async (_, _) =>
        {
            insumoPicker.ItemsSource = await _databaseService.GetInventoryItemsAsync();
        };
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AppThemeHelper.AplicarTemaAPagina(this);
       
    }
}