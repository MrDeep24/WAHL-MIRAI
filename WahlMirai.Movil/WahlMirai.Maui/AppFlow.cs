namespace WahlMirai.Maui;

// Helper estático para manejar la navegación principal y los mensajes de error globales
public static class AppFlow
{
    // Cambia la página raíz de la aplicación (por ejemplo, al iniciar sesión o cerrar sesión)
    public static void SetRoot(Page page)
    {
        var navigation = new NavigationPage(page);
        NavigationPage.SetHasNavigationBar(page, false);
        var window = Application.Current?.Windows.FirstOrDefault();
        if (window is not null)
            window.Page = navigation;
    }

    // Muestra una alerta emergente estandarizada según el tipo de excepción ocurrida
    public static async Task ShowErrorAsync(Page page, Exception exception)
    {
        var message = Services.WahlMiraiApi.MapNetworkMessage(exception);
        await page.DisplayAlertAsync(Services.AppStrings.AppTitle, message, Services.AppStrings.Ok);
    }
}
