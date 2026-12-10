using System.Collections.ObjectModel;
using System.Globalization;
using FastFoodApp.Models;
using FastFoodApp.Services;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class OrderItemDraft
{
    public int MenuItemId { get; set; }
    public string NombrePlato { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitarioUSD { get; set; }
    public decimal SubtotalUSD => Cantidad * PrecioUnitarioUSD;
    public string Resumen => $"{Cantidad}x {NombrePlato} — ${SubtotalUSD:F2} USD (toca para editar/quitar)";
}

public class OrderPage : ContentPage
{
    private const string PrefUltimaTasa = "FastFoodApp_UltimaTasaVES";
    private const string PrefFechaUltimaTasa = "FastFoodApp_FechaUltimaTasa";

    private readonly DatabaseService _databaseService;
    private readonly ObservableCollection<OrderItemDraft> _carrito = new();
    private List<PlatoMenu> _platosDisponibles = new();

    private readonly Picker _platoPicker;
    private readonly Entry _cantidadEntry;
    private readonly Entry _tasaEntry;
    private readonly Label _estadoTasaLabel;
    private readonly Label _totalLabel;
    private readonly ListView _carritoListView;

    public OrderPage(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Tomar Pedidos 📝";

        _platoPicker = new Picker
        {
            Title = "Selecciona un plato del menú",
            ItemDisplayBinding = new Binding("Nombre")
        };

        _cantidadEntry = new Entry
        {
            Placeholder = "Cantidad (ej. 2)",
            Keyboard = Keyboard.Numeric,
            Text = "1"
        };

        _tasaEntry = new Entry
        {
            Placeholder = "Precio del dólar en VES (ej. 45.00)",
            Keyboard = Keyboard.Numeric
        };

        _estadoTasaLabel = new Label
        {
            FontSize = 12,
            TextColor = Colors.DimGray
        };

        var btnGuardarTasa = new Button
        {
            Text = "Guardar tasa del día",
            BackgroundColor = Colors.DarkSlateBlue,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold
        };

        _tasaEntry.TextChanged += (_, _) =>
        {
            if (TryParseTasa(_tasaEntry.Text, out decimal tasaValida))
            {
                GuardarTasaDelDia(tasaValida);
            }

            ActualizarTotal();
        };

        btnGuardarTasa.Clicked += async (_, _) =>
        {
            if (!TryParseTasa(_tasaEntry.Text, out decimal tasaValida))
            {
                await DisplayAlert("Aviso", "Ingresa una tasa de cambio válida mayor que 0.", "OK");
                return;
            }

            GuardarTasaDelDia(tasaValida);
            ActualizarTotal();
            await DisplayAlert("Tasa Guardada", $"Tasa del día establecida en {tasaValida:F2} VES por USD.", "OK");
        };

        var btnAgregarItem = new Button
        {
            Text = "Agregar al Pedido",
            BackgroundColor = Colors.DodgerBlue,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold
        };

        var btnVaciarCarrito = new Button
        {
            Text = "Vaciar carrito",
            BackgroundColor = Colors.IndianRed,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold
        };

        _carritoListView = new ListView
        {
            HeightRequest = 160,
            ItemsSource = _carrito,
            ItemTemplate = new DataTemplate(() =>
            {
                var cell = new TextCell();
                cell.SetBinding(TextCell.TextProperty, "Resumen");
                return cell;
            })
        };

        _carritoListView.ItemSelected += async (_, e) =>
        {
            if (e.SelectedItem is not OrderItemDraft itemSeleccionado)
                return;

            _carritoListView.SelectedItem = null;

            string accion = await DisplayActionSheet(
                $"{itemSeleccionado.NombrePlato} ({itemSeleccionado.Cantidad}x)",
                "Cancelar",
                "Quitar plato",
                "Reducir en 1");

            int index = _carrito.IndexOf(itemSeleccionado);
            if (index < 0)
                return;

            if (accion == "Reducir en 1")
            {
                int nuevaCantidad = itemSeleccionado.Cantidad - 1;
                if (nuevaCantidad <= 0)
                {
                    _carrito.RemoveAt(index);
                }
                else
                {
                    _carrito[index] = new OrderItemDraft
                    {
                        MenuItemId = itemSeleccionado.MenuItemId,
                        NombrePlato = itemSeleccionado.NombrePlato,
                        Cantidad = nuevaCantidad,
                        PrecioUnitarioUSD = itemSeleccionado.PrecioUnitarioUSD
                    };
                }

                ActualizarTotal();
            }
            else if (accion == "Quitar plato")
            {
                _carrito.RemoveAt(index);
                ActualizarTotal();
            }
        };

        btnVaciarCarrito.Clicked += async (_, _) =>
        {
            if (_carrito.Count == 0)
                return;

            bool confirmar = await DisplayAlert(
                "Vaciar carrito",
                "¿Deseas quitar todos los platos del pedido actual?",
                "Sí, vaciar",
                "Cancelar");

            if (!confirmar)
                return;

            _carrito.Clear();
            ActualizarTotal();
        };

        _totalLabel = new Label
        {
            Text = "Total: $0.00 USD (0.00 VES)",
            FontSize = 18,
            FontAttributes = FontAttributes.Bold
        };

        var btnConfirmarPedido = new Button
        {
            Text = "Confirmar y Guardar Pedido",
            BackgroundColor = Colors.ForestGreen,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 48
        };

        var btnVerHistorial = new Button
        {
            Text = "Ver Historial de Pedidos",
            BackgroundColor = Colors.SlateGray,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 45
        };

        btnAgregarItem.Clicked += async (_, _) =>
        {
            if (_platoPicker.SelectedItem is not PlatoMenu platoSeleccionado)
            {
                await DisplayAlert("Aviso", "Selecciona un plato de la lista.", "OK");
                return;
            }

            if (!int.TryParse(_cantidadEntry.Text, out int cantidad) || cantidad <= 0)
            {
                await DisplayAlert("Aviso", "Ingresa una cantidad válida mayor que 0.", "OK");
                return;
            }

            var existente = _carrito.FirstOrDefault(x => x.MenuItemId == platoSeleccionado.Id);
            if (existente != null)
            {
                int nuevaCantidad = existente.Cantidad + cantidad;
                int index = _carrito.IndexOf(existente);
                _carrito[index] = new OrderItemDraft
                {
                    MenuItemId = existente.MenuItemId,
                    NombrePlato = existente.NombrePlato,
                    Cantidad = nuevaCantidad,
                    PrecioUnitarioUSD = existente.PrecioUnitarioUSD
                };
            }
            else
            {
                _carrito.Add(new OrderItemDraft
                {
                    MenuItemId = platoSeleccionado.Id,
                    NombrePlato = platoSeleccionado.Nombre,
                    Cantidad = cantidad,
                    PrecioUnitarioUSD = platoSeleccionado.PrecioUSD
                });
            }

            ActualizarTotal();
            _cantidadEntry.Text = "1";
        };

        btnConfirmarPedido.Clicked += async (_, _) =>
        {
            if (_carrito.Count == 0)
            {
                await DisplayAlert("Aviso", "Agrega al menos un plato antes de guardar el pedido.", "OK");
                return;
            }

            if (!TryParseTasa(_tasaEntry.Text, out decimal tasa))
            {
                await DisplayAlert("Aviso", "Ingresa una tasa del día válida en VES mayor que 0 antes de confirmar.", "OK");
                return;
            }

            GuardarTasaDelDia(tasa);

            var order = new Order
            {
                UserId = 1,
                Fecha = DateTime.Now,
                TotalUSD = _carrito.Sum(x => x.SubtotalUSD),
                TasaCambioVES = tasa,
                Estado = "Completado"
            };

            var detalles = new List<OrderDetail>();
            foreach (var item in _carrito)
            {
                decimal costoLineaBs = await _databaseService.CalcularCostoEstimadoLineaBsAsync(
                    item.MenuItemId,
                    item.Cantidad,
                    tasa);

                detalles.Add(new OrderDetail
                {
                    MenuItemId = item.MenuItemId,
                    Cantidad = item.Cantidad,
                    PrecioVentaUSD = item.PrecioUnitarioUSD,
                    CostoEstimadoVES = costoLineaBs,
                    TasaCambioVES = tasa
                });
            }

            var (success, message, _) = await _databaseService.ConfirmarPedidoYDescontarStockAsync(
                order,
                detalles,
                tasa);

            if (!success)
            {
                await DisplayAlert("No se pudo confirmar", message, "OK");
                return;
            }

            await DisplayAlert("Pedido Guardado", message, "OK");

            _carrito.Clear();
            ActualizarTotal();
        };

        btnVerHistorial.Clicked += async (_, _) =>
        {
            await Navigation.PushAsync(new OrderHistoryPage(_databaseService));
        };

        CargarTasaGuardada();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 12,
                Children =
                {
                    new Label { Text = "Nuevo Pedido", FontSize = 20, FontAttributes = FontAttributes.Bold },
                    _platoPicker,
                    _cantidadEntry,
                    new Label { Text = "Tasa del día (VES por USD)", FontSize = 14, FontAttributes = FontAttributes.Bold },
                    _tasaEntry,
                    _estadoTasaLabel,
                    btnGuardarTasa,
                    btnAgregarItem,
                    new BoxView { HeightRequest = 1, BackgroundColor = Colors.LightGray },
                    new Label { Text = "Detalle del Pedido", FontSize = 16, FontAttributes = FontAttributes.Bold },
                    _carritoListView,
                    btnVaciarCarrito,
                    _totalLabel,
                    btnConfirmarPedido,
                    btnVerHistorial
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AppThemeHelper.AplicarTemaAPagina(this);
        CargarTasaGuardada();
        _platosDisponibles = await _databaseService.GetPlatosAsync();
        _platoPicker.ItemsSource = _platosDisponibles;
        ActualizarTotal();
    }

    private void CargarTasaGuardada()
    {
        string hoy = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string fechaGuardada = Preferences.Default.Get(PrefFechaUltimaTasa, string.Empty);
        string tasaGuardada = Preferences.Default.Get(PrefUltimaTasa, "1.00");

        if (string.IsNullOrWhiteSpace(_tasaEntry.Text))
        {
            _tasaEntry.Text = tasaGuardada;
        }

        if (fechaGuardada == hoy)
        {
            _estadoTasaLabel.Text = $"Tasa activa de hoy ({DateTime.Today:dd/MM/yyyy})";
        }
        else if (!string.IsNullOrWhiteSpace(fechaGuardada))
        {
            _estadoTasaLabel.Text = $"Última tasa guardada ({fechaGuardada}). Revísala o actualízala para hoy.";
        }
        else
        {
            _estadoTasaLabel.Text = "Coloca el precio del dólar en bolívares para la jornada.";
        }
    }

    private void GuardarTasaDelDia(decimal tasa)
    {
        string hoy = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Preferences.Default.Set(PrefUltimaTasa, tasa.ToString("F2", CultureInfo.InvariantCulture));
        Preferences.Default.Set(PrefFechaUltimaTasa, hoy);
        _estadoTasaLabel.Text = $"Tasa activa de hoy ({DateTime.Today:dd/MM/yyyy}): {tasa:F2} VES";
    }

    private static bool TryParseTasa(string? texto, out decimal tasa)
    {
        tasa = 0m;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        string normalizado = texto.Trim().Replace(',', '.');
        return decimal.TryParse(normalizado, NumberStyles.Any, CultureInfo.InvariantCulture, out tasa) && tasa > 0;
    }

    private decimal ObtenerTasaActual()
    {
        return TryParseTasa(_tasaEntry.Text, out decimal tasa) ? tasa : 1m;
    }

    private void ActualizarTotal()
    {
        decimal totalUsd = _carrito.Sum(x => x.SubtotalUSD);
        decimal tasa = ObtenerTasaActual();
        decimal totalVes = totalUsd * tasa;
        _totalLabel.Text = $"Total: ${totalUsd:F2} USD ({totalVes:F2} VES)";
    }
}