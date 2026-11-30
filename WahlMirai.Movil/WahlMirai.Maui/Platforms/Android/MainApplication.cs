using Android.App;
using Android.Runtime;

namespace WahlMirai.Maui;

// Punto de entrada de la aplicación para el proceso de tiempo de ejecución de Android
[Application]
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
	}

	// Delegado para crear e inicializar la aplicación MAUI
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
