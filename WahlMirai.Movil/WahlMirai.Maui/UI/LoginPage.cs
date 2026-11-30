using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.Services;
using WahlMirai.Maui.UI;
using PathShape = Microsoft.Maui.Controls.Shapes.Path;

namespace WahlMirai.Maui;

// Pantalla de autenticación donde el estudiante ingresa su número de documento y contraseña
public sealed class LoginPage : ContentPage
{
    private readonly Entry _document = new()
    {
        Keyboard = Keyboard.Numeric,
        MaxLength = 20,
        FontSize = 16,
        FontFamily = "OpenSansSemibold"
    };
    private readonly Entry _password = new()
    {
        Placeholder = "********",
        IsPassword = true,
        FontSize = 15,
        FontFamily = "OpenSansRegular"
    };
    private readonly Button _submit = new()
    {
        FontSize = 16,
        FontFamily = "OpenSansSemibold",
        HeightRequest = 52,
        CornerRadius = 10
    };
    private readonly Border _errorBox;
    private readonly Label _errorText = Ui.Label("", 13, true, "Error");
    private readonly Label _subtitleLabel;
    private readonly Label _documentTitleLabel;
    private readonly Label _passwordTitleLabel;
    private readonly Border _documentBox;
    private readonly Border _passwordBox;
    private readonly ActivityIndicator _spinner = new()
    {
        IsVisible = false,
        IsRunning = false,
        WidthRequest = 22,
        HeightRequest = 22,
        Color = Colors.White
    };
    private bool _showPassword;

    public LoginPage()
    {
        NavigationPage.SetHasNavigationBar(this, false);
        SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");

        _document.TextChanged += (_, args) =>
        {
            var digits = new string(args.NewTextValue?.Where(char.IsDigit).ToArray() ?? []);
            if (digits != args.NewTextValue) _document.Text = digits;
            ClearError();
        };
        _password.TextChanged += (_, _) => ClearError();

        _errorText.VerticalTextAlignment = TextAlignment.Center;
        var errorIcon = Icons.Create(Icons.Warning, 18, "Error");
        var errorRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8
        };
        errorRow.Add(errorIcon, 0, 0);
        errorRow.Add(_errorText, 1, 0);

        _errorBox = new Border
        {
            IsVisible = false,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(12, 10),
            Content = errorRow
        };
        _errorBox.SetDynamicResource(VisualElement.BackgroundColorProperty, "ErrorBackground");

        _submit.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimaryContainer");
        _submit.TextColor = Colors.White;
        _submit.Clicked += async (_, _) => await LoginAsync();

        var logo = new Border
        {
            WidthRequest = 100,
            HeightRequest = 100,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 24 },
            Shadow = new Shadow
            {
                Brush = Colors.Black,
                Opacity = 0.2f,
                Radius = 10,
                Offset = new Point(0, 4)
            },
            Content = new Image { Source = "wahlmirai_logo.png", Aspect = Aspect.AspectFill }
        };

        var title = Ui.Label(AppStrings.AppTitle, 28, true);
        title.HorizontalTextAlignment = TextAlignment.Center;
        _subtitleLabel = Ui.Label(AppStrings.AppSubtitle, 14, color: "TextSecondary");
        _subtitleLabel.HorizontalTextAlignment = TextAlignment.Center;

        var header = new VerticalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.Center,
            Children = { logo, title, _subtitleLabel }
        };

        _documentTitleLabel = Ui.Label(AppStrings.DocumentLabel, 14, true);
        _passwordTitleLabel = Ui.Label(AppStrings.PasswordLabel, 14, true);

        var (docSection, docBorder) = CreateDocumentField();
        _documentBox = docBorder;
        var (passSection, passBorder) = CreatePasswordField();
        _passwordBox = passBorder;

        var form = Ui.Card(new VerticalStackLayout
        {
            Spacing = 16,
            Children =
            {
                docSection,
                passSection,
                _errorBox,
                new Grid
                {
                    Margin = new Thickness(0, 4, 0, 0),
                    Children =
                    {
                        _submit,
                        new Grid
                        {
                            Children = { _spinner },
                            HorizontalOptions = LayoutOptions.Center,
                            VerticalOptions = LayoutOptions.Center,
                            InputTransparent = true
                        }
                    }
                }
            }
        }, new Thickness(20), 20);

        var controlsRow = new HorizontalStackLayout
        {
            Spacing = 12,
            HorizontalOptions = LayoutOptions.Center,
            Children = { Ui.ThemeToggle(), Ui.LanguageToggle() }
        };

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(24, 24),
            Spacing = 26,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            Children = { header, form, controlsRow }
        };

        ApplyStrings();
        Content = Ui.Page(new ScrollView { Content = content });
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AppStrings.LanguageChanged += OnLanguageChanged;
        ApplyStrings();
    }

    protected override void OnDisappearing()
    {
        AppStrings.LanguageChanged -= OnLanguageChanged;
        base.OnDisappearing();
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => ApplyStrings();

    private void ApplyStrings()
    {
        _subtitleLabel.Text = AppStrings.AppSubtitle;
        _documentTitleLabel.Text = AppStrings.DocumentLabel;
        _document.Placeholder = AppStrings.DocumentPlaceholder;
        _passwordTitleLabel.Text = AppStrings.PasswordLabel;
        if (_submit.IsEnabled)
            _submit.Text = AppStrings.SignInButton;
    }

    private (View Section, Border Box) CreateDocumentField()
    {
        _document.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        _document.SetDynamicResource(Entry.PlaceholderColorProperty, "TextSecondary");
        _document.BackgroundColor = Colors.Transparent;
        _document.HeightRequest = 48;
        _document.ReturnType = ReturnType.Next;
        _document.Completed += (_, _) => _password.Focus();

        var icon = Icons.Create(Icons.Badge, 20, "TextSecondary");

        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
            Padding = new Thickness(12, 2)
        };
        row.Add(icon, 0, 0);
        row.Add(_document, 1, 0);

        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = row
        };
        border.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
        border.SetDynamicResource(Border.StrokeProperty, "BorderColor");

        var section = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { _documentTitleLabel, border }
        };
        return (section, border);
    }

    private (View Section, Border Box) CreatePasswordField()
    {
        _password.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        _password.SetDynamicResource(Entry.PlaceholderColorProperty, "TextSecondary");
        _password.BackgroundColor = Colors.Transparent;
        _password.HeightRequest = 48;
        _password.ReturnType = ReturnType.Done;
        _password.Completed += async (_, _) => await LoginAsync();

        var lockIcon = Icons.Create(Icons.Lock, 20, "TextSecondary");
        var converter = new PathGeometryConverter();
        PathShape eyeIcon = Icons.Create(Icons.EyeClosed, 20, "TextSecondary");

        var eyeBtn = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            Content = eyeIcon
        };
        var eyeTap = new TapGestureRecognizer();
        eyeTap.Tapped += (_, _) =>
        {
            _showPassword = !_showPassword;
            _password.IsPassword = !_showPassword;
            eyeIcon.Data = (Geometry)converter.ConvertFromInvariantString(_showPassword ? Icons.EyeOpen : Icons.EyeClosed)!;
            eyeIcon.SetDynamicResource(Shape.FillProperty, _showPassword ? "Primary" : "TextSecondary");
        };
        eyeBtn.GestureRecognizers.Add(eyeTap);

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 10,
            Padding = new Thickness(12, 2, 4, 2)
        };
        row.Add(lockIcon, 0, 0);
        row.Add(_password, 1, 0);
        row.Add(eyeBtn, 2, 0);

        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = row
        };
        border.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
        border.SetDynamicResource(Border.StrokeProperty, "BorderColor");

        var section = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { _passwordTitleLabel, border }
        };
        return (section, border);
    }

    private async Task LoginAsync()
    {
        if (!_submit.IsEnabled) return;
        ClearError();

        if (string.IsNullOrWhiteSpace(_document.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            SetError(AppStrings.FillAllFields);
            return;
        }

        _submit.IsEnabled = false;
        _submit.Text = "";
        _document.IsEnabled = false;
        _password.IsEnabled = false;
        _spinner.IsVisible = _spinner.IsRunning = true;

        try
        {
            var user = await App.Api.LoginAsync(_document.Text, _password.Text);
            AppFlow.SetRoot(new VotingListPage(user));
        }
        catch (Exception exception)
        {
            SetError(WahlMiraiApi.MapNetworkMessage(exception));
        }
        finally
        {
            _submit.IsEnabled = true;
            _submit.Text = AppStrings.SignInButton;
            _document.IsEnabled = true;
            _password.IsEnabled = true;
            _spinner.IsVisible = _spinner.IsRunning = false;
        }
    }

    private void ClearError()
    {
        if (!_errorBox.IsVisible) return;
        _errorBox.IsVisible = false;
        _documentBox.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        _passwordBox.SetDynamicResource(Border.StrokeProperty, "BorderColor");
    }

    private void SetError(string message)
    {
        _errorText.Text = message;
        _errorBox.IsVisible = true;
        _documentBox.SetDynamicResource(Border.StrokeProperty, "Error");
        _passwordBox.SetDynamicResource(Border.StrokeProperty, "Error");
    }
}
