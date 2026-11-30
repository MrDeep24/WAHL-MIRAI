using Android.App;
using Android.Content.PM;
using Android.OS;

namespace WahlMirai.Maui;

// Actividad principal de Android en .NET MAUI
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Bloquea capturas de pantalla y grabación por motivos de seguridad en las votaciones
        Window?.SetFlags(Android.Views.WindowManagerFlags.Secure, Android.Views.WindowManagerFlags.Secure);

        // Ajusta la ventana cuando el teclado virtual aparece en pantalla
        Window?.SetSoftInputMode(Android.Views.SoftInput.AdjustResize);

        // Aplica inmediatamente la apariencia de barras del sistema según el tema guardado
        ThemeManager.ApplySystemBars(Preferences.Default.Get("is_dark_theme", false));
    }
}
