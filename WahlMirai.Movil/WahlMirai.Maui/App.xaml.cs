namespace WahlMirai.Maui;

// Clase principal que administra el ciclo de vida y estado global de la aplicación Wahl Mirai
public partial class App : Application
{
    // Control para evitar mostrar múltiples alertas de sesión expirada al mismo tiempo
    private static int _handlingExpiredSession;

    // Instancia global de la base de datos SQLite para caché offline
    public static Services.LocalVotingDatabase LocalDatabase { get; } = new();

    // Servicio de API REST que gestiona las peticiones HTTP hacia el servidor backend
    public static Services.WahlMiraiApi Api { get; } = new(new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(20)
    }, LocalDatabase);

    public App()
    {
        InitializeComponent();

        // Suscripción al evento de expiración de sesión para notificar al usuario y volver al Login
        Api.SessionExpired += async (_, _) =>
        {
            if (Interlocked.Exchange(ref _handlingExpiredSession, 1) != 0)
                return;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                try
                {
                    var currentPage = Current?.Windows.FirstOrDefault()?.Page;
                    if (currentPage is NavigationPage navigation)
                        currentPage = navigation.CurrentPage;

                    if (currentPage is not null)
                        await currentPage.DisplayAlertAsync(
                            Services.AppStrings.SessionExpiredTitle,
                            Services.AppStrings.SessionExpiredBody,
                            Services.AppStrings.Ok);

                    UI.Ui.ClearPhotoCache();
                    await LocalDatabase.ClearAsync();
                    AppFlow.SetRoot(new LoginPage());
                }
                finally
                {
                    Interlocked.Exchange(ref _handlingExpiredSession, 0);
                }
            });
        };
    }

    // Creación de la ventana principal al iniciar la app
    protected override Window CreateWindow(IActivationState? activationState)
    {
        ThemeManager.Apply(Preferences.Default.Get("is_dark_theme", false));
        return new Window(new NavigationPage(new SplashPage()));
    }
}
