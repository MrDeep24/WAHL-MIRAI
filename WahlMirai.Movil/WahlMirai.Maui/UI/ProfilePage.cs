using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.Services;
using WahlMirai.Maui.UI;

namespace WahlMirai.Maui;

// Pantalla que despliega la información del perfil del estudiante y opciones de configuración
public sealed class ProfilePage : ContentPage
{
    private readonly VerticalStackLayout _content = new() { Spacing = 18, Padding = new Thickness(24, 8, 24, 28) };
    private UserData _user;
    private bool _loggingOut;

    public ProfilePage(UserData user)
    {
        _user = user;
        NavigationPage.SetHasNavigationBar(this, false);
        SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");

        Draw();
        Content = Ui.Page(new ScrollView { Content = _content });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AppStrings.LanguageChanged += OnLanguageChanged;
        try
        {
            var refreshed = await App.Api.GetProfileAsync();
            if (refreshed is not null && refreshed != _user)
            {
                _user = refreshed;
                Draw();
            }
        }
        catch (SessionExpiredException) { }
        catch (Exception) { }
    }

    protected override void OnDisappearing()
    {
        AppStrings.LanguageChanged -= OnLanguageChanged;
        base.OnDisappearing();
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => Draw();

    private void Draw()
    {
        _content.Clear();
        _content.Add(Ui.TopBar(AppStrings.ProfileTitle, async () => await Navigation.PopAsync()));

        var initial = new Label
        {
            Text = Ui.InitialsText(_user.Nombre),
            FontSize = 36,
            FontFamily = "OpenSansSemibold",
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        initial.SetDynamicResource(Label.TextColorProperty, "AccentText");

        var avatar = new Border
        {
            WidthRequest = 96,
            HeightRequest = 96,
            StrokeThickness = 2,
            StrokeShape = new RoundRectangle { CornerRadius = 24 },
            HorizontalOptions = LayoutOptions.Center,
            Content = initial
        };
        avatar.SetDynamicResource(Border.StrokeProperty, "Primary");
        avatar.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimarySoft");

        var isActive = _user.Status.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase);

        var roleChip = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(14, 6),
            Content = new HorizontalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Icons.Create(Icons.Person, 15, "TextSecondary"),
                    Ui.Label(_user.Rol, 12, true, "TextPrimary")
                }
            }
        };
        roleChip.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
        roleChip.SetDynamicResource(Border.StrokeProperty, "BorderColor");

        var statusChip = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(14, 6),
            Content = new HorizontalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Icons.Create(isActive ? Icons.CheckCircle : Icons.Cancel, 15, isActive ? "SuccessText" : "Error"),
                    Ui.Label(isActive ? AppStrings.StatusAccountActive : AppStrings.StatusAccountInactive,
                        12, true, isActive ? "SuccessText" : "Error")
                }
            }
        };
        statusChip.SetDynamicResource(VisualElement.BackgroundColorProperty, isActive ? "SuccessBackground" : "ErrorBackground");

        var nameLabel = Ui.Label(_user.Nombre, 22, true);
        nameLabel.HorizontalTextAlignment = TextAlignment.Center;

        _content.Add(new VerticalStackLayout
        {
            Spacing = 12,
            Margin = new Thickness(0, 8, 0, 6),
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                avatar,
                nameLabel,
                new HorizontalStackLayout
                {
                    Spacing = 10,
                    HorizontalOptions = LayoutOptions.Center,
                    Children = { roleChip, statusChip }
                }
            }
        });

        _content.Add(Ui.Card(new VerticalStackLayout
        {
            Spacing = 13,
            Children =
            {
                InfoRow(Icons.Badge, AppStrings.ProfileDocumentLabel, _user.Documento),
                Divider(),
                InfoRow(Icons.Person, AppStrings.ProfileNameLabel, _user.Nombre),
                Divider(),
                InfoRow(Icons.School, AppStrings.ProfileGradeLabel, _user.Grado)
            }
        }));

        var helpGrid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 14
        };
        helpGrid.Add(Icons.Create(Icons.Info, 22, "AccentText"), 0, 0);
        helpGrid.Add(Ui.Label(AppStrings.ProfileHelpText, 13, true), 1, 0);

        var helpCard = Ui.Card(helpGrid, new Thickness(16), 16);
        var openSite = new TapGestureRecognizer();
        openSite.Tapped += async (_, _) => await Launcher.OpenAsync(new Uri("https://wahl-mirai.lat/"));
        helpCard.GestureRecognizers.Add(openSite);
        _content.Add(helpCard);

        _content.Add(Ui.IconActionButton(
            Icons.Logout,
            AppStrings.SignOutButton,
            LogoutAsync,
            backgroundKey: "PrimaryContainer",
            height: 52,
            fontSize: 16));

        var controlsRow = new HorizontalStackLayout
        {
            Spacing = 12,
            HorizontalOptions = LayoutOptions.Center,
            Children = { Ui.ThemeToggle(), Ui.LanguageToggle() }
        };
        _content.Add(controlsRow);

        var versionLabel = Ui.Label($"{AppStrings.AppTitle} • v{AppInfo.Current.VersionString}", 11, color: "TextSecondary");
        versionLabel.HorizontalTextAlignment = TextAlignment.Center;
        _content.Add(versionLabel);
    }

    private static View InfoRow(string svgIcon, string label, string value)
    {
        return new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 14,
            Children =
            {
                Icons.Create(svgIcon, 22, "AccentText"),
                new VerticalStackLayout
                {
                    Spacing = 2,
                    Children = { Ui.Label(label, 12, color: "TextSecondary"), Ui.Label(value, 15, true) }
                }.InColumn(1)
            }
        };
    }

    private static BoxView Divider()
    {
        var divider = new BoxView { HeightRequest = 1 };
        divider.SetDynamicResource(VisualElement.BackgroundColorProperty, "BorderColor");
        return divider;
    }

    private async Task LogoutAsync()
    {
        if (_loggingOut) return;
        var confirmed = await DisplayAlertAsync(
            AppStrings.SignOutConfirmTitle,
            AppStrings.SignOutConfirmBody,
            AppStrings.SignOutConfirmAction,
            AppStrings.Cancel);
        if (!confirmed) return;

        _loggingOut = true;
        try
        {
            await App.Api.LogoutAsync();
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
        catch (SessionExpiredException) { }
        finally
        {
            _loggingOut = false;
        }
        UI.Ui.ClearPhotoCache();
        AppFlow.SetRoot(new LoginPage());
    }
}

internal static class GridExtensions
{
    public static T InColumn<T>(this T view, int column) where T : View
    {
        Grid.SetColumn(view, column);
        return view;
    }
}
