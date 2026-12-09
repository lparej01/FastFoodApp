using System.Globalization;
using FastFoodApp.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class ConfigPage : ContentPage
{
    public const string KeyNombreNegocio = "FastFoodApp_NombreNegocio";
    public const string KeyTasaDefecto = "FastFoodApp_UltimaTasaVES";
    public const string KeyFechaTasa = "FastFoodApp_FechaUltimaTasa";
    public const string KeyAlertaStockBajo = "FastFoodApp_AlertaStockBajo";
    public const string KeyMensajeTicket = "FastFoodApp_MensajeTicket";

    // Ajustes de Inicio de Sesión y Títulos
    public const string KeyRequiereLogin = "FastFoodApp_RequiereLogin";
    public const string KeyRecordarUsuario = "FastFoodApp_RecordarUsuario";
    public const string KeyUsuarioPredeterminado = "FastFoodApp_UsuarioPredeterminado";
    public const string KeyTituloLogin = "FastFoodApp_TituloLogin";
    public const string KeyAlineacionLogin = "FastFoodApp_AlineacionLogin"; // "Center" o "Start"
    public const string KeyTituloPosteriorLogin = "FastFoodApp_TituloPosteriorLogin";

    // Galería interna persistente en AppDataDirectory
    public const string KeyImagenesGaleria = "FastFoodApp_ImagenesGaleria";

    private readonly Picker _temaPicker;
    private readonly Entry _nombreNegocioEntry;
    private readonly Entry _tituloLoginEntry;
    private readonly Picker _alineacionLoginPicker;
    private readonly Entry _tituloPosteriorLoginEntry;
    private readonly Entry _tasaDefectoEntry;
    private readonly Entry _mensajeTicketEntry;
    private readonly Entry _usuarioLoginEntry;
    private readonly Switch _requiereLoginSwitch;
    private readonly Switch _recordarUsuarioSwitch;
    private readonly Switch _alertaStockSwitch;
    private readonly VerticalStackLayout _galeriaContainer;
    private readonly List<string> _rutasGaleria = new();
    private readonly Label _estadoGuardadoLabel;

    public ConfigPage()
    {
        Title = "Configuración ⚙️";
        var paleta = AppThemeHelper.ObtenerTemaActual();
        BackgroundColor = paleta.FondoPagina;

        _temaPicker = new Picker
        {
            Title = "Selecciona el color del tema",
            TitleColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo,
            ItemsSource = new List<string> { "Oscuro", "AzulNoche", "Claro" }
        };

        _temaPicker.SelectedIndexChanged += (_, _) =>
        {
            if (_temaPicker.SelectedItem is string temaSeleccionado)
            {
                Preferences.Default.Set(AppThemeHelper.KeyTemaColor, temaSeleccionado);
                AppThemeHelper.AplicarTemaAPagina(this);
                var p = AppThemeHelper.ObtenerTemaActual();
                _estadoGuardadoLabel.TextColor = p.TextoSecundario;
                _estadoGuardadoLabel.Text = $"Tema aplicado: {temaSeleccionado}";
            }
        };

        _nombreNegocioEntry = new Entry
        {
            Placeholder = "Título o nombre del negocio (ej. Menú Principal - Pollos Parejo)",
            PlaceholderColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo,
            FontAttributes = FontAttributes.Bold
        };

        _tituloLoginEntry = new Entry
        {
            Placeholder = "Texto de inicio de sesión (ej. Inicio de sesión)",
            PlaceholderColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo,
            FontAttributes = FontAttributes.Bold
        };

        _alineacionLoginPicker = new Picker
        {
            Title = "Alineación del título de inicio de sesión",
            TitleColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo,
            ItemsSource = new List<string> { "Centrado", "A la izquierda" }
        };

        _tituloPosteriorLoginEntry = new Entry
        {
            Placeholder = "Título que viene después (ej. Pollos Parejo - Acceso al Sistema)",
            PlaceholderColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo
        };

        _tasaDefectoEntry = new Entry
        {
            Placeholder = "Tasa VES por USD (ej. 45.00)",
            PlaceholderColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo,
            Keyboard = Keyboard.Numeric,
            FontAttributes = FontAttributes.Bold
        };

        _mensajeTicketEntry = new Entry
        {
            Placeholder = "Nota o pie de pedido (ej. ¡Gracias por su compra!)",
            PlaceholderColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo
        };

        _usuarioLoginEntry = new Entry
        {
            Placeholder = "Usuario predeterminado para inicio de sesión (opcional)",
            PlaceholderColor = paleta.Placeholder,
            TextColor = paleta.TextoPrincipal,
            BackgroundColor = paleta.FondoCampo
        };

        _requiereLoginSwitch = new Switch
        {
            IsToggled = true,
            ThumbColor = Colors.White,
            OnColor = Colors.ForestGreen
        };

        _recordarUsuarioSwitch = new Switch
        {
            IsToggled = true,
            ThumbColor = Colors.White,
            OnColor = Colors.DodgerBlue
        };

        _alertaStockSwitch = new Switch
        {
            IsToggled = true,
            ThumbColor = Colors.White,
            OnColor = Colors.ForestGreen
        };

        var btnAgregarImagen = new Button
        {
            Text = "Agregar Imagen a Galería Interna",
            BackgroundColor = Colors.DodgerBlue,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 44
        };
        btnAgregarImagen.Clicked += OnAgregarImagenGaleriaClicked;

        _galeriaContainer = new VerticalStackLayout
        {
            Spacing = 10
        };

        _estadoGuardadoLabel = new Label
        {
            Text = string.Empty,
            FontSize = 13,
            TextColor = paleta.TextoSecundario
        };

        var btnGuardar = new Button
        {
            Text = "Guardar Configuración",
            BackgroundColor = Colors.ForestGreen,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 48
        };

        var btnRestablecer = new Button
        {
            Text = "Restablecer Valores por Defecto",
            BackgroundColor = Colors.SlateGray,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 44
        };

        btnGuardar.Clicked += async (_, _) =>
        {
            string nombreNegocio = string.IsNullOrWhiteSpace(_nombreNegocioEntry.Text)
                ? "Menú Principal - Pollos Parejo"
                : _nombreNegocioEntry.Text.Trim();

            string tituloLogin = string.IsNullOrWhiteSpace(_tituloLoginEntry.Text)
                ? "Inicio de sesión"
                : _tituloLoginEntry.Text.Trim();

            string alineacionGuardada = _alineacionLoginPicker.SelectedIndex == 1
                ? "Start"
                : "Center";

            string tituloPosteriorLogin = (_tituloPosteriorLoginEntry.Text ?? string.Empty).Trim();

            string textoTasa = (_tasaDefectoEntry.Text ?? string.Empty).Trim().Replace(',', '.');
            if (!decimal.TryParse(textoTasa, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tasa) || tasa <= 0)
            {
                await DisplayAlert("Tasa inválida", "Ingresa una tasa de cambio mayor que 0.", "OK");
                return;
            }

            string mensajeTicket = (_mensajeTicketEntry.Text ?? string.Empty).Trim();
            string usuarioLogin = (_usuarioLoginEntry.Text ?? string.Empty).Trim();
            string hoy = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            string temaElegido = _temaPicker.SelectedItem as string ?? "Oscuro";
            Preferences.Default.Set(AppThemeHelper.KeyTemaColor, temaElegido);

            Preferences.Default.Set(KeyNombreNegocio, nombreNegocio);
            Preferences.Default.Set(KeyTituloLogin, tituloLogin);
            Preferences.Default.Set(KeyAlineacionLogin, alineacionGuardada);
            Preferences.Default.Set(KeyTituloPosteriorLogin, tituloPosteriorLogin);
            Preferences.Default.Set(KeyTasaDefecto, tasa.ToString("F2", CultureInfo.InvariantCulture));
            Preferences.Default.Set(KeyFechaTasa, hoy);
            Preferences.Default.Set(KeyMensajeTicket, mensajeTicket);
            Preferences.Default.Set(KeyAlertaStockBajo, _alertaStockSwitch.IsToggled);
            Preferences.Default.Set(KeyRequiereLogin, _requiereLoginSwitch.IsToggled);
            Preferences.Default.Set(KeyRecordarUsuario, _recordarUsuarioSwitch.IsToggled);
            Preferences.Default.Set(KeyUsuarioPredeterminado, usuarioLogin);
            GuardarListaGaleria();

            AppThemeHelper.AplicarTemaAPagina(this);
            var nuevaPaleta = AppThemeHelper.ObtenerTemaActual();
            _estadoGuardadoLabel.TextColor = nuevaPaleta.TextoSecundario;

            string etiquetaAlineacion = alineacionGuardada == "Start" ? "a la izquierda" : "centrado";
            Title = $"Configuración — {nombreNegocio}";
            _estadoGuardadoLabel.Text = $"Guardado a las {DateTime.Now:HH:mm}. Tema: {temaElegido} • Título login: \"{tituloLogin}\" ({etiquetaAlineacion}).";

            await DisplayAlert("Configuración guardada", "El tema, títulos, galería y opciones se guardaron.", "OK");
        };

        btnRestablecer.Clicked += async (_, _) =>
        {
            bool confirmar = await DisplayAlert(
                "Restablecer",
                "¿Deseas volver a los valores predeterminados?",
                "Sí, restablecer",
                "Cancelar");

            if (!confirmar)
                return;

            Preferences.Default.Set(AppThemeHelper.KeyTemaColor, "Oscuro");
            Preferences.Default.Set(KeyNombreNegocio, "Menú Principal - Pollos Parejo");
            Preferences.Default.Set(KeyTituloLogin, "Inicio de sesión");
            Preferences.Default.Set(KeyAlineacionLogin, "Center");
            Preferences.Default.Set(KeyTituloPosteriorLogin, "Pollos Parejo");
            Preferences.Default.Set(KeyTasaDefecto, "1.00");
            Preferences.Default.Set(KeyAlertaStockBajo, true);
            Preferences.Default.Set(KeyMensajeTicket, "¡Gracias por su preferencia!");
            Preferences.Default.Set(KeyRequiereLogin, true);
            Preferences.Default.Set(KeyRecordarUsuario, true);
            Preferences.Default.Set(KeyUsuarioPredeterminado, string.Empty);

            CargarValores();
            AppThemeHelper.AplicarTemaAPagina(this);
            await DisplayAlert("Listo", "Valores restablecidos.", "OK");
        };

        CargarValores();

        Content = new ScrollView
        {
            BackgroundColor = paleta.FondoPagina,
            VerticalScrollBarVisibility = ScrollBarVisibility.Always,
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 12,
                Children =
                {
                    new Label
                    {
                        Text = "Título y Apariencia",
                        FontSize = 20,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    new Label
                    {
                        Text = "Color del tema",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _temaPicker,
                    new Label
                    {
                        Text = "Título / Nombre del negocio",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _nombreNegocioEntry,
                    new BoxView { HeightRequest = 1, BackgroundColor = paleta.Borde, Margin = new Thickness(0, 4) },
                    new Label
                    {
                        Text = "Inicio de Sesión",
                        FontSize = 20,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    new Label
                    {
                        Text = "Texto del título de inicio de sesión",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _tituloLoginEntry,
                    new Label
                    {
                        Text = "Alineación del título de inicio de sesión",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _alineacionLoginPicker,
                    new Label
                    {
                        Text = "Título que viene después",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _tituloPosteriorLoginEntry,
                    new HorizontalStackLayout
                    {
                        Spacing = 12,
                        VerticalOptions = LayoutOptions.Center,
                        Children =
                        {
                            _requiereLoginSwitch,
                            new Label
                            {
                                Text = "Pedir inicio de sesión al entrar",
                                FontSize = 14,
                                TextColor = paleta.TextoPrincipal,
                                VerticalOptions = LayoutOptions.Center
                            }
                        }
                    },
                    new HorizontalStackLayout
                    {
                        Spacing = 12,
                        VerticalOptions = LayoutOptions.Center,
                        Children =
                        {
                            _recordarUsuarioSwitch,
                            new Label
                            {
                                Text = "Autocompletar usuario en inicio de sesión",
                                FontSize = 14,
                                TextColor = paleta.TextoPrincipal,
                                VerticalOptions = LayoutOptions.Center
                            }
                        }
                    },
                    new Label
                    {
                        Text = "Usuario predeterminado (opcional)",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _usuarioLoginEntry,
                    new BoxView { HeightRequest = 1, BackgroundColor = paleta.Borde, Margin = new Thickness(0, 4) },
                    new Label
                    {
                        Text = "Operación y Ventas",
                        FontSize = 20,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    new Label
                    {
                        Text = "Tasa de cambio base (VES por USD)",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _tasaDefectoEntry,
                    new Label
                    {
                        Text = "Mensaje / Nota de pedido",
                        FontSize = 14,
                        TextColor = paleta.TextoSecundario
                    },
                    _mensajeTicketEntry,
                    new HorizontalStackLayout
                    {
                        Spacing = 12,
                        VerticalOptions = LayoutOptions.Center,
                        Children =
                        {
                            _alertaStockSwitch,
                            new Label
                            {
                                Text = "Mostrar alertas de stock mínimo al vender",
                                FontSize = 14,
                                TextColor = paleta.TextoPrincipal,
                                VerticalOptions = LayoutOptions.Center
                            }
                        }
                    },
                    new BoxView { HeightRequest = 1, BackgroundColor = paleta.Borde, Margin = new Thickness(0, 4) },
                    new Label
                    {
                        Text = "Galería Interna",
                        FontSize = 20,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = paleta.TextoPrincipal
                    },
                    btnAgregarImagen,
                    _galeriaContainer,
                    new BoxView { HeightRequest = 1, BackgroundColor = paleta.Borde, Margin = new Thickness(0, 4) },
                    btnGuardar,
                    btnRestablecer,
                    _estadoGuardadoLabel
                }
            }
        };

        AppThemeHelper.AplicarTemaAPagina(this);
    }

    private async void OnAgregarImagenGaleriaClicked(object? sender, EventArgs e)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await DisplayAlert("Aviso", "El selector de imágenes no está disponible en este dispositivo.", "OK");
                return;
            }

            FileResult? archivo = await MediaPicker.Default.PickPhotoAsync();
            if (archivo is null)
                return;

            string carpetaGaleria = Path.Combine(FileSystem.AppDataDirectory, "Gallery");
            Directory.CreateDirectory(carpetaGaleria);

            string extension = Path.GetExtension(archivo.FileName);
            if (string.IsNullOrWhiteSpace(extension))
                extension = ".jpg";

            string rutaDestino = Path.Combine(carpetaGaleria, $"img_{DateTime.Now:yyyyMMdd_HHmmssfff}{extension}");

            await using (Stream origen = await archivo.OpenReadAsync())
            await using (FileStream destino = File.Create(rutaDestino))
            {
                await origen.CopyToAsync(destino);
            }

            _rutasGaleria.Add(rutaDestino);
            GuardarListaGaleria();
            RenderizarGaleria();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo agregar la imagen: {ex.Message}", "OK");
        }
    }

    private void CargarGaleria()
    {
        _rutasGaleria.Clear();
        string raw = Preferences.Default.Get(KeyImagenesGaleria, string.Empty);

        if (!string.IsNullOrWhiteSpace(raw))
        {
            foreach (string ruta in raw.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                if (File.Exists(ruta))
                    _rutasGaleria.Add(ruta);
            }
        }

        GuardarListaGaleria();
        RenderizarGaleria();
    }

    private void GuardarListaGaleria()
    {
        Preferences.Default.Set(KeyImagenesGaleria, string.Join("|", _rutasGaleria));
    }

    private void RenderizarGaleria()
    {
        _galeriaContainer.Children.Clear();
        var paleta = AppThemeHelper.ObtenerTemaActual();

        if (_rutasGaleria.Count == 0)
        {
            _galeriaContainer.Children.Add(new Label
            {
                Text = "No hay imágenes en la galería interna todavía.",
                FontSize = 14,
                TextColor = paleta.TextoSecundario
            });
            return;
        }

        foreach (string ruta in _rutasGaleria.ToList())
        {
            var btnEliminar = new Button
            {
                Text = "Quitar",
                BackgroundColor = Colors.Firebrick,
                TextColor = Colors.White,
                HeightRequest = 36,
                HorizontalOptions = LayoutOptions.End
            };

            btnEliminar.Clicked += async (_, _) =>
            {
                bool confirmar = await DisplayAlert("Quitar imagen", "¿Deseas quitar esta imagen de la galería interna?", "Sí", "No");
                if (!confirmar)
                    return;

                _rutasGaleria.Remove(ruta);
                GuardarListaGaleria();

                try
                {
                    if (File.Exists(ruta))
                        File.Delete(ruta);
                }
                catch
                {
                    // Ignorar si el archivo está en uso temporalmente
                }

                RenderizarGaleria();
            };

            var tarjeta = new ContentView
            {
                Padding = 10,
                BackgroundColor = paleta.FondoTarjeta,
                Content = new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Image
                        {
                            Source = ImageSource.FromFile(ruta),
                            HeightRequest = 160,
                            Aspect = Aspect.AspectFill
                        },
                        new HorizontalStackLayout
                        {
                            Children =
                            {
                                new Label
                                {
                                    Text = Path.GetFileName(ruta),
                                    FontSize = 13,
                                    TextColor = paleta.TextoPrincipal,
                                    VerticalOptions = LayoutOptions.Center,
                                    HorizontalOptions = LayoutOptions.FillAndExpand
                                },
                                btnEliminar
                            }
                        }
                    }
                }
            };

            _galeriaContainer.Children.Add(tarjeta);
        }

        AppThemeHelper.AplicarTemaAPagina(this);
    }

    private void CargarValores()
    {
        string temaActual = Preferences.Default.Get(AppThemeHelper.KeyTemaColor, "Oscuro");
        if (_temaPicker.ItemsSource is IList<string> listaTemas)
        {
            int indiceTema = listaTemas.IndexOf(temaActual);
            _temaPicker.SelectedIndex = indiceTema >= 0 ? indiceTema : 0;
        }

        string nombre = Preferences.Default.Get(KeyNombreNegocio, "Menú Principal - Pollos Parejo");
        string tituloLogin = Preferences.Default.Get(KeyTituloLogin, "Inicio de sesión");
        string alineacion = Preferences.Default.Get(KeyAlineacionLogin, "Center");
        string tituloPosterior = Preferences.Default.Get(KeyTituloPosteriorLogin, "Pollos Parejo");
        string tasa = Preferences.Default.Get(KeyTasaDefecto, "1.00");
        bool alertaStock = Preferences.Default.Get(KeyAlertaStockBajo, true);
        string mensaje = Preferences.Default.Get(KeyMensajeTicket, "¡Gracias por su preferencia!");
        bool requiereLogin = Preferences.Default.Get(KeyRequiereLogin, true);
        bool recordarUsuario = Preferences.Default.Get(KeyRecordarUsuario, true);
        string usuarioLogin = Preferences.Default.Get(KeyUsuarioPredeterminado, string.Empty);

        Title = $"Configuración — {nombre}";
        _nombreNegocioEntry.Text = nombre;
        _tituloLoginEntry.Text = tituloLogin;
        _alineacionLoginPicker.SelectedIndex = alineacion == "Start" ? 1 : 0;
        _tituloPosteriorLoginEntry.Text = tituloPosterior;
        _tasaDefectoEntry.Text = tasa;
        _alertaStockSwitch.IsToggled = alertaStock;
        _mensajeTicketEntry.Text = mensaje;
        _requiereLoginSwitch.IsToggled = requiereLogin;
        _recordarUsuarioSwitch.IsToggled = recordarUsuario;
        _usuarioLoginEntry.Text = usuarioLogin;
        _estadoGuardadoLabel.Text = $"Título actual: {nombre} • Tema: {temaActual}";

        CargarGaleria();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AppThemeHelper.AplicarTemaAPagina(this);
    }
}