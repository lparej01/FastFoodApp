using FastFoodApp.Services;
using Microsoft.Maui.Storage;

namespace FastFoodApp.Views;

public class LoginPage : ContentPage
{
    private readonly DatabaseService _databaseService;
    private readonly Label _lblTituloLogin;
    private readonly Label _lblTituloPosterior;
    private readonly Entry _usuarioEntry;
    private readonly Entry _claveEntry;
    private readonly Image _logoLoginControl = new();

    private readonly Color _fondoPagina = Color.FromArgb("#121212");
    private readonly Color _fondoCampo = Color.FromArgb("#1E1E1E");
    private readonly Color _bordeCampo = Color.FromArgb("#3A3A3A");
    private readonly Color _textoPrincipal = Colors.White;
    private readonly Color _textoSecundario = Color.FromArgb("#CCCCCC");
    private readonly Color _placeholderColor = Color.FromArgb("#9E9E9E");

    public LoginPage(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "Acceso";
        BackgroundColor = _fondoPagina;

        _lblTituloLogin = new Label
        {
            Text = "Inicio de sesión",
            FontSize = 26,
            FontAttributes = FontAttributes.Bold,
            TextColor = _textoPrincipal
        };

        _lblTituloPosterior = new Label
        {
            Text = "Pollos Parejo",
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = _textoSecundario,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center
        };

        _usuarioEntry = new Entry
        {
            Placeholder = "Usuario o correo",
            PlaceholderColor = _placeholderColor,
            TextColor = _textoPrincipal,
            BackgroundColor = _fondoCampo,
            FontAttributes = FontAttributes.Bold
        };

        _claveEntry = new Entry
        {
            Placeholder = "Contraseña",
            PlaceholderColor = _placeholderColor,
            TextColor = _textoPrincipal,
            BackgroundColor = _fondoCampo,
            IsPassword = true
        };

        var btnEntrar = new Button
        {
            Text = "Ingresar",
            BackgroundColor = Colors.ForestGreen,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 16,
            HeightRequest = 50
        };

        btnEntrar.Clicked += async (_, _) =>
        {
            string usuario = (_usuarioEntry.Text ?? string.Empty).Trim();
            string clave = _claveEntry.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave))
            {
                await DisplayAlert("Campos requeridos", "Ingresa tu usuario o correo y contraseña.", "OK");
                return;
            }

            var usuarioValido = await _databaseService.ValidateUserAsync(usuario, clave);
            if (usuarioValido is null)
            {
                await DisplayAlert("Acceso denegado", "Usuario, correo o contraseña incorrectos.", "OK");
                return;
            }

            if (Preferences.Default.Get(ConfigPage.KeyRecordarUsuario, true))
            {
                Preferences.Default.Set(ConfigPage.KeyUsuarioPredeterminado, usuario);
            }

            if (Application.Current is not null)
            {
                Application.Current.MainPage = new NavigationPage(new MainPage(_databaseService));
            }
        };

        var btnRegistrar = new Button
        {
            Text = "Registrar",
            BackgroundColor = Colors.DodgerBlue,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            HeightRequest = 44
        };

        btnRegistrar.Clicked += async (_, _) =>
        {
            string entradaActual = (_usuarioEntry.Text ?? string.Empty).Trim();
            string nombreSugerido = entradaActual.Contains('@') ? string.Empty : entradaActual;
            string correoSugerido = entradaActual.Contains('@') ? entradaActual : string.Empty;

            string nombre = await DisplayPromptAsync(
                "Registrar usuario",
                "Ingresa el nombre del usuario:",
                "Siguiente",
                "Cancelar",
                "Nombre",
                initialValue: nombreSugerido);

            if (string.IsNullOrWhiteSpace(nombre))
                return;

            string correo = await DisplayPromptAsync(
                "Registrar correo",
                "Ingresa el correo electrónico:",
                "Siguiente",
                "Cancelar",
                "correo@ejemplo.com",
                initialValue: correoSugerido,
                keyboard: Keyboard.Email);

            if (string.IsNullOrWhiteSpace(correo))
                return;

            string clave = await DisplayPromptAsync(
                "Registrar contraseña",
                "Crea una contraseña (mínimo 4 caracteres):",
                "Guardar",
                "Cancelar",
                "Contraseña");

            if (string.IsNullOrWhiteSpace(clave))
                return;

            var (success, message) = await _databaseService.RegisterUserAsync(nombre.Trim(), correo.Trim(), clave);
            if (success)
            {
                _usuarioEntry.Text = nombre.Trim();
                _claveEntry.Text = clave;
                await DisplayAlert("Registro exitoso", message, "OK");
            }
            else
            {
                await DisplayAlert("No se pudo registrar", message, "OK");
            }
        };

        var btnCambiarClave = new Button
        {
            Text = "Cambiar contraseña",
            BackgroundColor = Colors.SlateGray,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            HeightRequest = 44
        };

        btnCambiarClave.Clicked += async (_, _) =>
        {
            string entradaActual = (_usuarioEntry.Text ?? string.Empty).Trim();
            string correoSugerido = entradaActual.Contains('@') ? entradaActual : string.Empty;
            string nombreSugerido = entradaActual.Contains('@') ? string.Empty : entradaActual;

            string correo = await DisplayPromptAsync(
                "Cambiar contraseña",
                "Ingresa el correo registrado del usuario:",
                "Siguiente",
                "Cancelar",
                "correo@ejemplo.com",
                initialValue: correoSugerido,
                keyboard: Keyboard.Email);

            if (string.IsNullOrWhiteSpace(correo))
                return;

            string nombre = await DisplayPromptAsync(
                "Verificar nombre",
                "Ingresa el nombre registrado del usuario:",
                "Siguiente",
                "Cancelar",
                "Nombre registrado",
                initialValue: nombreSugerido);

            if (string.IsNullOrWhiteSpace(nombre))
                return;

            string nuevaClave = await DisplayPromptAsync(
                "Nueva contraseña",
                "Ingresa la nueva contraseña (mínimo 4 caracteres):",
                "Guardar",
                "Cancelar",
                "Nueva contraseña");

            if (string.IsNullOrWhiteSpace(nuevaClave))
                return;

            var (success, message) = await _databaseService.ResetPasswordAsync(correo.Trim(), nombre.Trim(), nuevaClave);
            if (success)
            {
                _usuarioEntry.Text = correo.Trim();
                _claveEntry.Text = nuevaClave;
                await DisplayAlert("Contraseña actualizada", message, "OK");
            }
            else
            {
                await DisplayAlert("No se pudo cambiar", message, "OK");
            }
        };

        Content = new ScrollView
        {
            BackgroundColor = _fondoPagina,
            VerticalScrollBarVisibility = ScrollBarVisibility.Always,
            Content = new VerticalStackLayout
            {
                Padding = 28,
                Spacing = 14,
                VerticalOptions = LayoutOptions.Center,
                BackgroundColor = _fondoPagina,
                Children =
                {
                    _logoLoginControl,
                    _lblTituloLogin,
                    _lblTituloPosterior,
                    new BoxView { HeightRequest = 1, BackgroundColor = _bordeCampo, Margin = new Thickness(0, 6) },
                    new Label
                    {
                        Text = "Usuario o correo",
                        FontSize = 14,
                        TextColor = _textoSecundario
                    },
                    _usuarioEntry,
                    new Label
                    {
                        Text = "Contraseña",
                        FontSize = 14,
                        TextColor = _textoSecundario
                    },
                    _claveEntry,
                    btnEntrar,
                    btnRegistrar,
                    btnCambiarClave
                }
            }
        };

        AplicarConfiguracionVisual();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AplicarConfiguracionVisual();
        AppThemeHelper.AplicarTemaAPagina(this);
        LogoHelper.AplicarLogo(_logoLoginControl, alto: 88);
    }

    private void AplicarConfiguracionVisual()
    {
        string tituloLogin = Preferences.Default.Get(ConfigPage.KeyTituloLogin, "Inicio de sesión");
        string alineacionStr = Preferences.Default.Get(ConfigPage.KeyAlineacionLogin, "Center");
        string tituloPosterior = Preferences.Default.Get(ConfigPage.KeyTituloPosteriorLogin, "Pollos Parejo");

        _lblTituloLogin.Text = tituloLogin;
        _lblTituloLogin.HorizontalTextAlignment = alineacionStr == "Start"
            ? TextAlignment.Start
            : TextAlignment.Center;
        _lblTituloLogin.HorizontalOptions = alineacionStr == "Start"
            ? LayoutOptions.Start
            : LayoutOptions.Center;

        _lblTituloPosterior.Text = tituloPosterior;

        bool recordarUsuario = Preferences.Default.Get(ConfigPage.KeyRecordarUsuario, true);
        if (recordarUsuario && string.IsNullOrWhiteSpace(_usuarioEntry.Text))
        {
            string usuarioGuardado = Preferences.Default.Get(ConfigPage.KeyUsuarioPredeterminado, string.Empty);
            if (!string.IsNullOrWhiteSpace(usuarioGuardado))
            {
                _usuarioEntry.Text = usuarioGuardado;
            }
        }
    }
}