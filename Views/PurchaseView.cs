using System.Globalization;
using FastFoodApp.Models;
using FastFoodApp.Services;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class PurchaseView : ContentPage
{
    private const string PrefUltimaTasa = "FastFoodApp_UltimaTasaVES";
    private const string PrefFechaUltimaTasa = "FastFoodApp_FechaUltimaTasa";

    private readonly DatabaseService _databaseService;
    private readonly Picker _pickerIngrediente;
    private readonly Entry _txtCantidad;
    private readonly Entry _txtTasaDia;
    private readonly Entry _txtCostoUsd;
    private readonly Entry _txtMontoBolivares;
    private readonly Label _lblResumenConversion;
    private readonly VerticalStackLayout _historialComprasLayout;

    private List<InventoryItem> _ingredientes = new();
    private bool _actualizandoCampos = false;

    public PurchaseView(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Registro de Compras 🛒";

        var paleta = AppThemeHelper.ObtenerTemaActual();
        BackgroundColor = paleta.FondoPagina;

        _pickerIngrediente = new Picker
        {
            Title = "Selecciona un insumo",
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoTarjeta
        };

        _txtCantidad = new Entry
        {
            Placeholder = "Cantidad comprada (ej. 10)",
            Keyboard = Keyboard.Numeric,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoTarjeta
        };
        _txtCantidad.TextChanged += (_, _) => RecalcularDesdeUsd();

        _txtTasaDia = new Entry
        {
            Text = ObtenerTasaGuardada().ToString("F2", CultureInfo.InvariantCulture),
            Placeholder = "Tasa del día (Bs./USD)",
            Keyboard = Keyboard.Numeric,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoTarjeta
        };
        _txtTasaDia.TextChanged += (_, _) => RecalcularDesdeUsd();

        _txtCostoUsd = new Entry
        {
            Placeholder = "Total compra en Dólares ($ USD)",
            Keyboard = Keyboard.Numeric,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoTarjeta
        };
        _txtCostoUsd.TextChanged += (_, _) => RecalcularDesdeUsd();

        _txtMontoBolivares = new Entry
        {
            Placeholder = "Total compra en Bolívares (Bs.)",
            Keyboard = Keyboard.Numeric,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoTarjeta
        };
        _txtMontoBolivares.TextChanged += (_, _) => RecalcularDesdeBolivares();

        _lblResumenConversion = new Label
        {
            Text = "$0.00 USD  ×  Tasa 1.00  =  Bs. 0.00",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Teal
        };

        var btnGuardarCompra = new Button
        {
            Text = "Guardar Compra y Sumar Stock",
            BackgroundColor = Colors.DarkBlue,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 46
        };
        btnGuardarCompra.Clicked += async (_, _) => await GuardarCompraAsync();

        _historialComprasLayout = new VerticalStackLayout { Spacing = 8 };

        Content = new ScrollView
        {
            BackgroundColor = paleta.FondoPagina,
            VerticalScrollBarVisibility = ScrollBarVisibility.Always,
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 12,
                BackgroundColor = paleta.FondoPagina,
                Children =
                {
                    new Label
                    {
                        Text = "Nueva Compra de Insumo",
                        FontSize = 18,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    new Label { Text = "Insumo:", TextColor = paleta.TextoSecundario, FontSize = 13 },
                    _pickerIngrediente,
                    new Label { Text = "Cantidad comprada:", TextColor = paleta.TextoSecundario, FontSize = 13 },
                    _txtCantidad,
                    new Label { Text = "Tasa de compra (Bs. por $1):", TextColor = paleta.TextoSecundario, FontSize = 13 },
                    _txtTasaDia,
                    new Label { Text = "Total de la compra en Dólares ($ USD):", TextColor = paleta.TextoSecundario, FontSize = 13 },
                    _txtCostoUsd,
                    new Label { Text = "Total de la compra en Bolívares (Bs.):", TextColor = paleta.TextoSecundario, FontSize = 13 },
                    _txtMontoBolivares,
                    new Border
                    {
                        BackgroundColor = paleta.FondoTarjeta,
                        Stroke = paleta.Borde,
                        StrokeThickness = 1,
                        Padding = 12,
                        Content = _lblResumenConversion
                    },
                    btnGuardarCompra,
                    new Label
                    {
                        Text = "Compras Registradas",
                        FontSize = 17,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal,
                        Margin = new Thickness(0, 8, 0, 0)
                    },
                    _historialComprasLayout
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AppThemeHelper.AplicarTemaAPagina(this);

        if (string.IsNullOrWhiteSpace(_txtTasaDia.Text))
            _txtTasaDia.Text = ObtenerTasaGuardada().ToString("F2", CultureInfo.InvariantCulture);

        await CargarDatosAsync();
    }

    private static decimal ObtenerTasaGuardada()
    {
        string raw = Preferences.Default.Get(PrefUltimaTasa, string.Empty);
        if (string.IsNullOrWhiteSpace(raw))
            raw = Preferences.Default.Get("TasaDelDia", "1");

        if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tasa) && tasa > 0m)
            return tasa;

        if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.CurrentCulture, out tasa) && tasa > 0m)
            return tasa;

        return 1m;
    }

    private static bool IntentarLeerDecimal(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        string limpio = texto.Trim().Replace(',', '.');
        return decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out valor) ||
               decimal.TryParse(texto.Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, out valor);
    }

    private void RecalcularDesdeUsd()
    {
        if (_actualizandoCampos)
            return;

        _actualizandoCampos = true;
        try
        {
            IntentarLeerDecimal(_txtTasaDia.Text, out decimal tasa);
            IntentarLeerDecimal(_txtCostoUsd.Text, out decimal costoUsd);
            IntentarLeerDecimal(_txtCantidad.Text, out decimal cantidad);

            decimal tasaSegura = tasa > 0m ? tasa : 1m;
            decimal montoBs = costoUsd * tasaSegura;

            _txtMontoBolivares.Text = montoBs > 0m
                ? montoBs.ToString("F2", CultureInfo.InvariantCulture)
                : "0.00";

            decimal costoUnitBs = cantidad > 0m ? (montoBs / cantidad) : 0m;
            _lblResumenConversion.Text = cantidad > 0m
                ? $"${costoUsd:F2} USD × {tasaSegura:F2} = Bs. {montoBs:F2} (Unitario: Bs. {costoUnitBs:F2})"
                : $"${costoUsd:F2} USD × {tasaSegura:F2} = Bs. {montoBs:F2}";
        }
        finally
        {
            _actualizandoCampos = false;
        }
    }

    private void RecalcularDesdeBolivares()
    {
        if (_actualizandoCampos)
            return;

        _actualizandoCampos = true;
        try
        {
            IntentarLeerDecimal(_txtTasaDia.Text, out decimal tasa);
            IntentarLeerDecimal(_txtMontoBolivares.Text, out decimal montoBs);
            IntentarLeerDecimal(_txtCantidad.Text, out decimal cantidad);

            decimal tasaSegura = tasa > 0m ? tasa : 1m;
            decimal costoUsd = montoBs / tasaSegura;

            _txtCostoUsd.Text = costoUsd > 0m
                ? costoUsd.ToString("F4", CultureInfo.InvariantCulture)
                : "0.00";

            decimal costoUnitBs = cantidad > 0m ? (montoBs / cantidad) : 0m;
            _lblResumenConversion.Text = cantidad > 0m
                ? $"${costoUsd:F2} USD × {tasaSegura:F2} = Bs. {montoBs:F2} (Unitario: Bs. {costoUnitBs:F2})"
                : $"${costoUsd:F2} USD × {tasaSegura:F2} = Bs. {montoBs:F2}";
        }
        finally
        {
            _actualizandoCampos = false;
        }
    }

    private async Task CargarDatosAsync()
    {
        _ingredientes = await _databaseService.GetInventoryItemsAsync();
        _pickerIngrediente.ItemsSource = _ingredientes.Select(i => $"{i.Nombre} ({i.UnidadMedida})").ToList();

        _historialComprasLayout.Children.Clear();
        var paleta = AppThemeHelper.ObtenerTemaActual();
        decimal tasaActual = IntentarLeerDecimal(_txtTasaDia.Text, out decimal t) && t > 0m ? t : ObtenerTasaGuardada();

        var compras = await _databaseService.GetPurchasesAsync();
        foreach (var c in compras.Take(20))
        {
            decimal tasaGuardada = c.TasaCambioVES > 0m ? c.TasaCambioVES : tasaActual;
            decimal totalUsdGuardado = c.TotalCost > 0m ? c.TotalCost : c.UnitCost;
            decimal montoBsGuardado = c.TotalVES > 0m ? c.TotalVES : (totalUsdGuardado * tasaGuardada);
            decimal unitarioBs = c.QuantityPurchased > 0m ? (montoBsGuardado / c.QuantityPurchased) : 0m;

            _historialComprasLayout.Children.Add(new Border
            {
                BackgroundColor = paleta.FondoTarjeta,
                Stroke = paleta.Borde,
                StrokeThickness = 1,
                Padding = 10,
                Content = new VerticalStackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        new Label
                        {
                            Text = $"{c.IngredientName} — Cant: {c.QuantityPurchased:0.##}",
                            FontAttributes = FontAttributes.Bold,
                            TextColor = paleta.TextoPrincipal
                        },
                        new Label
                        {
                            Text = $"Total: ${totalUsdGuardado:F2} USD  |  Bs. {montoBsGuardado:F2} (Tasa: {tasaGuardada:F2})",
                            FontSize = 12,
                            TextColor = paleta.TextoSecundario
                        },
                        new Label
                        {
                            Text = $"Costo unitario: Bs. {unitarioBs:F2}  •  {c.PurchaseDate:dd/MM/yyyy HH:mm}",
                            FontSize = 11,
                            TextColor = paleta.Placeholder
                        }
                    }
                }
            });
        }
    }

    private async Task GuardarCompraAsync()
    {
        if (_pickerIngrediente.SelectedIndex < 0 || _pickerIngrediente.SelectedIndex >= _ingredientes.Count)
        {
            await DisplayAlert("Aviso", "Selecciona un insumo.", "OK");
            return;
        }

        if (!IntentarLeerDecimal(_txtCantidad.Text, out decimal cantidad) || cantidad <= 0m)
        {
            await DisplayAlert("Aviso", "Ingresa una cantidad válida mayor que 0.", "OK");
            return;
        }

        if (!IntentarLeerDecimal(_txtTasaDia.Text, out decimal tasaDia) || tasaDia <= 0m)
        {
            await DisplayAlert("Aviso", "Ingresa una tasa del día válida mayor que 0.", "OK");
            return;
        }

        if (!IntentarLeerDecimal(_txtCostoUsd.Text, out decimal costoUsd) || costoUsd <= 0m)
        {
            await DisplayAlert("Aviso", "Ingresa el costo en dólares o en bolívares.", "OK");
            return;
        }

        string hoy = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Preferences.Default.Set(PrefUltimaTasa, tasaDia.ToString("F2", CultureInfo.InvariantCulture));
        Preferences.Default.Set(PrefFechaUltimaTasa, hoy);

        var ingrediente = _ingredientes[_pickerIngrediente.SelectedIndex];
        var (ok, mensaje) = await _databaseService.RegistrarCompraConTasaAsync(
            ingredientId: ingrediente.Id,
            quantity: cantidad,
            costoUsd: costoUsd,
            tasaCambioVes: tasaDia
        );

        if (!ok)
        {
            await DisplayAlert("Error al guardar", mensaje, "OK");
            return;
        }

        await DisplayAlert("Compra registrada", mensaje, "OK");

        _txtCantidad.Text = string.Empty;
        _txtCostoUsd.Text = string.Empty;
        _txtMontoBolivares.Text = string.Empty;

        await CargarDatosAsync();
    }
}