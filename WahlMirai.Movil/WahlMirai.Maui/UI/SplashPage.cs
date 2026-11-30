using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.UI;

namespace WahlMirai.Maui;

// Pantalla de bienvenida (Splash Screen) alineada con SplashScreen.kt
public sealed class SplashPage : ContentPage
{
    private readonly VerticalStackLayout _content;

    public SplashPage()
    {
        NavigationPage.SetHasNavigationBar(this, false);
        SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");

        var logoBorder = new Border
        {
            WidthRequest = 110,
            HeightRequest = 110,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 24 },
            HorizontalOptions = LayoutOptions.Center,
            Shadow = new Shadow
            {
                Brush = Colors.Black,
                Opacity = 0.2f,
                Radius = 12,
                Offset = new Point(0, 4)
            },
            Content = new Image
            {
                Source = "wahlmirai_logo.png",
                Aspect = Aspect.AspectFill
            }
        };

        var titleLabel = Ui.Label(Services.AppStrings.AppTitle, 28, true);
        titleLabel.HorizontalTextAlignment = TextAlignment.Center;

        var sloganLabel = Ui.Label(Services.AppStrings.AppSubtitle, 14, color: "TextSecondary");
        sloganLabel.HorizontalTextAlignment = TextAlignment.Center;

        _content = new VerticalStackLayout
        {
            Spacing = 6,
            Opacity = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                logoBorder,
                new BoxView { HeightRequest = 14, Color = Colors.Transparent },
                titleLabel,
                sloganLabel
            }
        };

        Content = Ui.Page(new Grid { Children = { _content } });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _content.FadeToAsync(1, 900, Easing.CubicOut);
        await Task.Delay(1100);
        if (Navigation.NavigationStack.LastOrDefault() == this)
            AppFlow.SetRoot(new LoginPage());
    }
}
