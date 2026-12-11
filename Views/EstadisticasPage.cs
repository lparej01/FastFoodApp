using System.Globalization;
using FastFoodApp.Services;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class EstadisticasPage : ContentPage
{
    private const string PrefUltimaTasa = "FastFoodApp_UltimaTasaVES";

    private enum FiltroFecha
    {
        Ultimos7Dias,
        UltimoMes,
        Todo
    }

    private readonly DatabaseService _databaseService;
    private readonly Button _btn7Dias;
    private readonly Button _btn1Mes;
    private readonly Button _btnTodo;
    private readonly Button _btnReiniciarBd;
    private readonly Label _lblPeriodoActivo;
    private readonly Label _lblTasasReferencia;
    private readonly Label _lblVentasUsd;
    private readonly Label _lblVentasBs;
    private readonly Label _lblAcumuladoGeneral;
    private readonly Label _lblCostos;
    private readonly Label _lblGanancia;
    private readonly VerticalStackLayout _listaPlatosLayout;

    private FiltroFecha _filtroActual = FiltroFecha.Ultimos7Dias;

    public EstadisticasPage(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Estadísticas y Ganancias 📊";

        var paleta = AppThemeHelper.ObtenerTemaActual();
        BackgroundColor = paleta.FondoPagina;

        _btn7Dias = new Button
        {
            Text = "7 días",
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 40
        };
        _btn7Dias.Clicked += async (_, _) => await AplicarFiltroAsync(FiltroFecha.Ultimos7Dias);

        _btn1Mes = new Button
        {
            Text = "1 mes",
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 40
        };
        _btn1Mes.Clicked += async (_, _) => await AplicarFiltroAsync(FiltroFecha.UltimoMes);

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
        filaBotones.Add(_btn7Dias, 0, 0);
        filaBotones.Add(_btn1Mes, 1, 0);
        filaBotones.Add(_btnTodo, 2, 0);

        _lblPeriodoActivo = new Label
        {
            Text = "Período: Últimos 7 días",
            FontSize = 12,
            TextColor = paleta.Placeholder
        };

        _lblTasasReferencia = new Label
        {
            Text = "Cálculo en Bs. (dólar venta vs. dólar compra)",
            FontSize = 12,
            TextColor = paleta.TextoSecundario
        };

        _lblVentasUsd = new Label
        {
            Text = "Total ventas (USD): $0.00 USD",
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.DodgerBlue
        };

        _lblVentasBs = new Label
        {
            Text = "Total ventas (Bs.): Bs. 0.00",
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = paleta.TextoPrincipal
        };

        _lblAcumuladoGeneral = new Label
        {
            Text = "Acumulado total sistema: $0.00 USD  |  Bs. 0.00",
            FontSize = 12,
            TextColor = paleta.Placeholder
        };

        _lblCostos = new Label
        {
            Text = "Costo insumos: Bs. 0.00",
            FontSize = 15,
            TextColor = paleta.TextoSecundario
        };

        _lblGanancia = new Label
        {
            Text = "Ganancia neta: Bs. 0.00",
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.LimeGreen
        };

        _listaPlatosLayout = new VerticalStackLayout { Spacing = 8 };

        _btnReiniciarBd = new Button
        {
            Text = "Reiniciar Base de Datos a Cero",
            BackgroundColor = Colors.DarkRed,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 42,
            Margin = new Thickness(0, 12, 0, 0)
        };
        _btnReiniciarBd.Clicked += async (_, _) => await ReiniciarBaseDeDatosAsync();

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
                    _lblTasasReferencia,
                    new Border
                    {
                        BackgroundColor = paleta.FondoTarjeta,
                        Stroke = paleta.Borde,
                        StrokeThickness = 1,
                        Padding = 14,
                        Content = new VerticalStackLayout
                        {
                            Spacing = 6,
                            Children =
                            {
                                _lblVentasUsd,
                                _lblVentasBs,
                                _lblAcumuladoGeneral,
                                _lblCostos,
                                _lblGanancia
                            }
                        }
                    },
                    new Label
                    {
                        Text = "Desglose por Plato (en Bs. y USD)",
                        FontSize = 17,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    _listaPlatosLayout,
                    _btnReiniciarBd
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

    private async Task ReiniciarBaseDeDatosAsync()
    {
        bool confirmar = await DisplayAlert(
            "Reiniciar Base de Datos",
            "Esto borrará TODOS los pedidos, compras, platos, recetas e inventario actuales para empezar desde cero. ¿Continuar?",
            "Sí, dejar en cero",
            "Cancelar");

        if (!confirmar)
            return;

        var (ok, msg) = await _databaseService.ReiniciarBaseDeDatosACeroAsync();
        await DisplayAlert(ok ? "Listo" : "Error", msg, "OK");

        if (ok)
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
        DateTime finHoy = DateTime.Today.AddDays(1).AddTicks(-1);

        return filtro switch
        {
            FiltroFecha.Ultimos7Dias => (
                DateTime.Today.AddDays(-6),
                finHoy,
                $"Últimos 7 días ({DateTime.Today.AddDays(-6):dd/MM/yyyy} - {DateTime.Today:dd/MM/yyyy})"
            ),
            FiltroFecha.UltimoMes => (
                DateTime.Today.AddMonths(-1),
                finHoy,
                $"Último mes ({DateTime.Today.AddMonths(-1):dd/MM/yyyy} - {DateTime.Today:dd/MM/yyyy})"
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

        EstilizarBoton(_btn7Dias, _filtroActual == FiltroFecha.Ultimos7Dias, paleta.FondoTarjeta, paleta.TextoPrincipal);
        EstilizarBoton(_btn1Mes, _filtroActual == FiltroFecha.UltimoMes, paleta.FondoTarjeta, paleta.TextoPrincipal);
        EstilizarBoton(_btnTodo, _filtroActual == FiltroFecha.Todo, paleta.FondoTarjeta, paleta.TextoPrincipal);
    }

    private static void EstilizarBoton(Button boton, bool activo, Color fondoTarjeta, Color textoPrincipal)
    {
        boton.BackgroundColor = activo ? Colors.Teal : fondoTarjeta;
        boton.TextColor = activo ? Colors.White : textoPrincipal;
    }

    private static decimal ObtenerTasaVentaActual()
    {
        string raw = Preferences.Default.Get(PrefUltimaTasa, "1.00");
        string normalizado = raw.Trim().Replace(',', '.');
        if (decimal.TryParse(normalizado, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tasa) && tasa > 0m)
            return tasa;

        return 1m;
    }

    private async Task CargarEstadisticasAsync(DateTime? desde, DateTime? hasta)
    {
        _listaPlatosLayout.Children.Clear();
        var paleta = AppThemeHelper.ObtenerTemaActual();
        decimal tasaVenta = ObtenerTasaVentaActual();

        var stats = await _databaseService.ObtenerEstadisticasGananciasAsync(
            tasaDelDia: tasaVenta,
            desde: desde,
            hasta: hasta
        );

        var statsGeneral = await _databaseService.ObtenerEstadisticasGananciasAsync(
            tasaDelDia: tasaVenta,
            desde: null,
            hasta: null
        );

        _lblTasasReferencia.Text = $"Tasa venta actual: Bs. {tasaVenta:F2} • Costos según tasa de compra en Bs.";
        _lblVentasUsd.Text = $"Total ventas (USD): ${stats.VentaTotalUSD:F2} USD";
        _lblVentasBs.Text = $"Total ventas (Bs.): Bs. {stats.VentaTotalBs:F2}";
        _lblAcumuladoGeneral.Text = $"Acumulado general: ${statsGeneral.VentaTotalUSD:F2} USD  |  Bs. {statsGeneral.VentaTotalBs:F2}";
        _lblCostos.Text = $"Costo insumos: Bs. {stats.CostoTotalBs:F2} (Ref. ${stats.CostoTotalUSD:F2} USD)";
        _lblGanancia.Text = $"Ganancia neta: Bs. {stats.GananciaTotalBs:F2} (Ref. ${stats.GananciaTotalUSD:F2} USD)";
        _lblGanancia.TextColor = stats.GananciaTotalBs >= 0 ? Colors.LimeGreen : Colors.IndianRed;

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
                        Text = $"Venta: Bs. {item.VentaTotalBs:F2} (${item.VentaTotalUSD:F2} USD) • Costo: Bs. {item.CostoTotalBs:F2}",
                        FontSize = 13,
                        TextColor = paleta.TextoSecundario
                    },
                    new Label
                    {
                        Text = $"Ganancia: Bs. {item.GananciaBs:F2} (Ref. ${item.GananciaUSD:F2} USD)",
                        FontSize = 14,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = item.GananciaBs >= 0 ? Colors.LimeGreen : Colors.IndianRed
                    }
                }
            };

            _listaPlatosLayout.Children.Add(tarjeta);
        }
    }
}