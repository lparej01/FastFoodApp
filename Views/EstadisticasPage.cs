using System.Globalization;
using FastFoodApp.Services;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class EstadisticasPage : ContentPage
{
    private enum FiltroFecha
    {
        Hoy,
        Ultimos7Dias,
        Todo
    }

    private readonly DatabaseService _databaseService;
    private readonly Button _btnHoy;
    private readonly Button _btn7Dias;
    private readonly Button _btnTodo;
    private readonly Label _lblPeriodoActivo;
    private readonly Label _lblVentas;
    private readonly Label _lblCostos;
    private readonly Label _lblGanancia;
    private readonly VerticalStackLayout _listaPlatosLayout;

    private FiltroFecha _filtroActual = FiltroFecha.Todo;

    public EstadisticasPage(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Estadísticas y Ganancias 📊";

        var paleta = AppThemeHelper.ObtenerTemaActual();
        BackgroundColor = paleta.FondoPagina;

        _btnHoy = new Button
        {
            Text = "Hoy",
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 40
        };
        _btnHoy.Clicked += async (_, _) => await AplicarFiltroAsync(FiltroFecha.Hoy);

        _btn7Dias = new Button
        {
            Text = "7 días",
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 40
        };
        _btn7Dias.Clicked += async (_, _) => await AplicarFiltroAsync(FiltroFecha.Ultimos7Dias);

        _btnTodo = new Button
        {
            Text = "Todo",
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 40
        };
        _btnTodo.Clicked += async (_, _) => await AplicarFiltroAsync(FiltroFecha.Todo);

        var filaBotones = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            },
            ColumnSpacing = 8
        };
        filaBotones.Add(_btnHoy, 0, 0);
        filaBotones.Add(_btn7Dias, 1, 0);
        filaBotones.Add(_btnTodo, 2, 0);

        _lblPeriodoActivo = new Label
        {
            Text = "Período: Todo el historial",
            FontSize = 12,
            TextColor = paleta.Placeholder
        };

        _lblVentas = new Label
        {
            Text = "Ventas: $0.00 (Bs. 0.00)",
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = paleta.TextoPrincipal
        };

        _lblCostos = new Label
        {
            Text = "Costo insumos: $0.00 (Bs. 0.00)",
            FontSize = 15,
            TextColor = paleta.TextoSecundario
        };

        _lblGanancia = new Label
        {
            Text = "Ganancia neta: $0.00 (Bs. 0.00)",
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.LimeGreen
        };

        _listaPlatosLayout = new VerticalStackLayout { Spacing = 8 };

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
                        Text = "Filtrar Período",
                        FontSize = 15,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    filaBotones,
                    _lblPeriodoActivo,
                    new Border
                    {
                        BackgroundColor = paleta.FondoTarjeta,
                        Stroke = paleta.Borde,
                        StrokeThickness = 1,
                        Padding = 14,
                        Content = new VerticalStackLayout
                        {
                            Spacing = 6,
                            Children = { _lblVentas, _lblCostos, _lblGanancia }
                        }
                    },
                    new Label
                    {
                        Text = "Desglose por Plato (Venta, Costo y Ganancia)",
                        FontSize = 17,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    _listaPlatosLayout
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AppThemeHelper.AplicarTemaAPagina(this);
        await AplicarFiltroAsync(_filtroActual);
    }

    private async Task AplicarFiltroAsync(FiltroFecha filtro)
    {
        _filtroActual = filtro;
        ActualizarEstilosBotonesFiltro();

        (DateTime? desde, DateTime? hasta, string descripcion) = ObtenerRangoFechas(filtro);
        _lblPeriodoActivo.Text = $"Período: {descripcion}";

        await CargarEstadisticasAsync(desde, hasta);
    }

    private static (DateTime? Desde, DateTime? Hasta, string Descripcion) ObtenerRangoFechas(FiltroFecha filtro)
    {
        DateTime inicioHoy = DateTime.Today;
        DateTime finHoy = DateTime.Today.AddDays(1).AddTicks(-1);

        return filtro switch
        {
            FiltroFecha.Hoy => (
                inicioHoy,
                finHoy,
                $"Hoy ({inicioHoy:dd/MM/yyyy})"
            ),
            FiltroFecha.Ultimos7Dias => (
                inicioHoy.AddDays(-6),
                finHoy,
                $"Últimos 7 días ({inicioHoy.AddDays(-6):dd/MM/yyyy} - {inicioHoy:dd/MM/yyyy})"
            ),
            _ => (
                null,
                null,
                "Todo el historial"
            )
        };
    }

    private void ActualizarEstilosBotonesFiltro()
    {
        var paleta = AppThemeHelper.ObtenerTemaActual();

        EstilizarBoton(_btnHoy, _filtroActual == FiltroFecha.Hoy, paleta);
        EstilizarBoton(_btn7Dias, _filtroActual == FiltroFecha.Ultimos7Dias, paleta);
        EstilizarBoton(_btnTodo, _filtroActual == FiltroFecha.Todo, paleta);
    }

    private static void EstilizarBoton(Button boton, bool activo, dynamic paleta)
    {
        boton.BackgroundColor = activo ? Colors.Teal : paleta.FondoTarjeta;
        boton.TextColor = activo ? Colors.White : paleta.TextoPrincipal;
    }

    private static decimal ObtenerTasaDelDia()
    {
        // Cambia "TasaDelDia" por el nombre exacto de clave que guardas en ConfigPage si es diferente
        string raw = Preferences.Default.Get("TasaDelDia", "1");
        if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tasa) && tasa > 0m)
            return tasa;

        if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.CurrentCulture, out tasa) && tasa > 0m)
            return tasa;

        return 1m;
    }

    private async Task CargarEstadisticasAsync(DateTime? desde, DateTime? hasta)
    {
        _listaPlatosLayout.Children.Clear();
        var paleta = AppThemeHelper.ObtenerTemaActual();
        decimal tasaDelDia = ObtenerTasaDelDia();

        var stats = await _databaseService.ObtenerEstadisticasGananciasAsync(
            tasaDelDia: tasaDelDia,
            ventasEnBolivares: true,
            comprasEnBolivares: false,
            desde: desde,
            hasta: hasta
        );

        _lblVentas.Text = $"Ventas: ${stats.VentaTotalUSD:F2} (Bs. {stats.VentaTotalBs:F2})";
        _lblCostos.Text = $"Costo insumos: ${stats.CostoTotalUSD:F2} (Bs. {stats.CostoTotalBs:F2})";
        _lblGanancia.Text = $"Ganancia neta: ${stats.GananciaTotalUSD:F2} (Bs. {stats.GananciaTotalBs:F2})";
        _lblGanancia.TextColor = stats.GananciaTotalUSD >= 0 ? Colors.LimeGreen : Colors.IndianRed;

        if (stats.PorPlato.Count == 0)
        {
            _listaPlatosLayout.Children.Add(new Label
            {
                Text = "No hay ventas registradas en este período.",
                FontSize = 13,
                TextColor = paleta.Placeholder
            });
            return;
        }

        foreach (var item in stats.PorPlato)
        {
            decimal ventaBs = item.VentaTotalUSD * stats.TasaAplicada;
            decimal costoBs = item.CostoTotalUSD * stats.TasaAplicada;
            decimal gananciaBs = item.GananciaUSD * stats.TasaAplicada;

            var tarjeta = new Border
            {
                BackgroundColor = paleta.FondoTarjeta,
                Stroke = paleta.Borde,
                StrokeThickness = 1,
                Padding = 12
            };

            tarjeta.Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    new Label
                    {
                        Text = $"{item.NombrePlato} (x{item.UnidadesVendidas})",
                        FontSize = 15,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    new Label
                    {
                        Text = $"Venta: ${item.VentaTotalUSD:F2} (Bs. {ventaBs:F2}) • Costo: ${item.CostoTotalUSD:F2} (Bs. {costoBs:F2})",
                        FontSize = 13,
                        TextColor = paleta.TextoSecundario
                    },
                    new Label
                    {
                        Text = $"Ganancia: ${item.GananciaUSD:F2} (Bs. {gananciaBs:F2})",
                        FontSize = 14,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = item.GananciaUSD >= 0 ? Colors.LimeGreen : Colors.IndianRed
                    }
                }
            };

            _listaPlatosLayout.Children.Add(tarjeta);
        }
    }
}