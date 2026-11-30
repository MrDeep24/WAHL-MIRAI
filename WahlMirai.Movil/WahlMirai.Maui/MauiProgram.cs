using Microsoft.Extensions.Logging;
#if MAUI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif

namespace WahlMirai.Maui;

// Punto de entrada de configuración e inicialización del framework .NET MAUI
public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				// Registro de las fuentes tipográficas utilizadas en el diseño visual de la app
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if MAUI_DEVFLOW
		builder.AddMauiDevFlowAgent();
#endif

#if DEBUG
		// Habilita logs de depuración durante la fase de desarrollo
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
