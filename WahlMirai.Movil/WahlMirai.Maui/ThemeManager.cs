namespace WahlMirai.Maui;

// Administrador de temas visuales dinámicos (Modo Claro / Modo Oscuro)
public static class ThemeManager
{
    // Paleta de colores para el Tema Claro (alineada con DESIGN.md / Theme.kt)
    private static readonly IReadOnlyDictionary<string, Color> Light = new Dictionary<string, Color>
    {
        ["PageBackground"] = Color.FromArgb("#F8F9FF"),
        ["CardBackground"] = Colors.White,
        ["SurfaceLow"] = Color.FromArgb("#EFF4FF"),
        ["SurfaceHigh"] = Color.FromArgb("#DCE9FF"),
        ["TextPrimary"] = Color.FromArgb("#0B1C30"),
        ["TextSecondary"] = Color.FromArgb("#424750"),
        ["BorderColor"] = Color.FromArgb("#E2E8F0"),
        ["Primary"] = Color.FromArgb("#2563EB"),
        ["PrimaryContainer"] = Color.FromArgb("#003466"),
        ["PrimarySoft"] = Color.FromArgb("#D5E3FF"),
        ["AccentText"] = Color.FromArgb("#1A4B84"),
        ["Success"] = Color.FromArgb("#16A34A"),
        ["SuccessBackground"] = Color.FromArgb("#D1FAE5"),
        ["SuccessText"] = Color.FromArgb("#065F46"),
        ["WarningBackground"] = Color.FromArgb("#FEF3C7"),
        ["WarningBorder"] = Color.FromRgba(245, 158, 11, 140),
        ["WarningText"] = Color.FromArgb("#B45309"),
        ["InfoBackground"] = Color.FromArgb("#0891B2"),
        ["Error"] = Color.FromArgb("#BA1A1A"),
        ["ErrorBackground"] = Color.FromArgb("#FFDAD6"),
        ["Track"] = Color.FromArgb("#E2E8F0")
    };

    // Paleta de colores para el Tema Oscuro (alineada con DESIGN.md / Theme.kt)
    private static readonly IReadOnlyDictionary<string, Color> Dark = new Dictionary<string, Color>
    {
        ["PageBackground"] = Color.FromArgb("#0B1220"),
        ["CardBackground"] = Color.FromArgb("#111B2E"),
        ["SurfaceLow"] = Color.FromArgb("#172338"),
        ["SurfaceHigh"] = Color.FromArgb("#1E293B"),
        ["TextPrimary"] = Colors.White,
        ["TextSecondary"] = Color.FromArgb("#94A3B8"),
        ["BorderColor"] = Color.FromArgb("#334155"),
        ["Primary"] = Color.FromArgb("#3B82F6"),
        ["PrimaryContainer"] = Color.FromArgb("#1E3A8A"),
        ["PrimarySoft"] = Color.FromArgb("#172B4D"),
        ["AccentText"] = Color.FromArgb("#60A5FA"),
        ["Success"] = Color.FromArgb("#16A34A"),
        ["SuccessBackground"] = Color.FromArgb("#064E3B"),
        ["SuccessText"] = Color.FromArgb("#34D399"),
        ["WarningBackground"] = Color.FromArgb("#451A03"),
        ["WarningBorder"] = Color.FromRgba(245, 158, 11, 140),
        ["WarningText"] = Color.FromArgb("#FCD34D"),
        ["InfoBackground"] = Color.FromArgb("#0891B2"),
        ["Error"] = Color.FromArgb("#EF4444"),
        ["ErrorBackground"] = Color.FromArgb("#7F1D1D"),
        ["Track"] = Color.FromArgb("#1E293B")
    };

    // Indica si el modo oscuro está activo actualmente
    public static bool IsDark { get; private set; }

    // Evento notificador para actualizar componentes personalizados al cambiar de tema
    public static event EventHandler? ThemeChanged;

    // Obtiene un color actual de la paleta activa
    public static Color GetColor(string key) => (IsDark ? Dark : Light)[key];

    // Aplica la paleta correspondiente en los recursos globales de la app
    public static void Apply(bool isDark)
    {
        IsDark = isDark;
        var resources = Application.Current?.Resources;
        if (resources is null) return;

        foreach (var color in isDark ? Dark : Light)
            resources[color.Key] = color.Value;

        Application.Current!.UserAppTheme = isDark ? AppTheme.Dark : AppTheme.Light;
        ApplySystemBars(isDark);
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    // Sincroniza la barra de estado y navegación de Android con el tema actual
    public static void ApplySystemBars(bool isDark)
    {
#if ANDROID
        var activity = Platform.CurrentActivity;
        var window = activity?.Window;
        if (window is null) return;

        var bg = isDark
            ? global::Android.Graphics.Color.ParseColor("#0B1220")
            : global::Android.Graphics.Color.ParseColor("#F8F9FF");

        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            window.SetStatusBarColor(bg);
            window.SetNavigationBarColor(bg);
        }

        var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView);
        if (controller is not null)
        {
            controller.AppearanceLightStatusBars = !isDark;
            controller.AppearanceLightNavigationBars = !isDark;
        }
#endif
    }

    // Alterna entre tema claro y oscuro y guarda la preferencia del usuario
    public static void Toggle()
    {
        var next = !IsDark;
        Preferences.Default.Set("is_dark_theme", next);
        Apply(next);
    }
}
