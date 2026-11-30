using System.Collections.Concurrent;
using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.Services;

namespace WahlMirai.Maui.UI;

// Biblioteca de utilidades de interfaz y componentes visuales reutilizables
public static class Ui
{
    private static readonly ConcurrentDictionary<string, byte[]> CandidatePhotoCache = new();
    private static readonly ConcurrentQueue<string> CandidatePhotoOrder = new();

    public static readonly Color[] CandidateColors =
    [
        Color.FromArgb("#2563EB"), Color.FromArgb("#059669"), Color.FromArgb("#D97706"),
        Color.FromArgb("#7C3AED"), Color.FromArgb("#0891B2"), Color.FromArgb("#DB2777")
    ];

    public static readonly Color WhiteVoteNeutralColor = Color.FromArgb("#64748B");

    public static void ClearPhotoCache()
    {
        CandidatePhotoCache.Clear();
        while (CandidatePhotoOrder.TryDequeue(out _)) { }
    }

    // Envuelve el contenido de la página sobre el fondo gráfico del patrón de votación
    public static Grid Page(VisualElement content)
    {
        var root = new Grid { BackgroundColor = Colors.Transparent };
        root.Add(new VotingPatternView());
        root.Add(content);
        return root;
    }

    // Crea una etiqueta de texto tipográfica estándar con tema dinámico
    public static Label Label(string text, double size = 14, bool bold = false, string color = "TextPrimary")
    {
        var label = new Label
        {
            Text = text,
            FontSize = size,
            FontFamily = bold ? "OpenSansSemibold" : "OpenSansRegular",
            LineBreakMode = LineBreakMode.WordWrap
        };
        label.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, color);
        return label;
    }

    // Contenedor tipo tarjeta con bordes redondeados, tema dinámico y sombra sutil en modo claro
    public static Border Card(View content, Thickness? padding = null, double radius = 16)
    {
        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = radius },
            Padding = padding ?? new Thickness(16),
            Content = content
        };
        border.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        border.SetDynamicResource(VisualElement.BackgroundColorProperty, "CardBackground");

        void SyncShadow()
        {
            border.Shadow = ThemeManager.IsDark
                ? new Shadow { Brush = Colors.Transparent, Opacity = 0f, Radius = 0f, Offset = Point.Zero }
                : new Shadow
                {
                    Brush = Colors.Black,
                    Opacity = 0.08f,
                    Radius = 8,
                    Offset = new Point(0, 2)
                };
        }
        SyncShadow();
        void OnThemeChanged(object? _, EventArgs __) => SyncShadow();
        border.HandlerChanging += (_, args) =>
        {
            if (args.OldHandler is not null) ThemeManager.ThemeChanged -= OnThemeChanged;
            if (args.NewHandler is not null)
            {
                ThemeManager.ThemeChanged += OnThemeChanged;
                SyncShadow();
            }
        };
        return border;
    }

    // Botón estándar reutilizable con soporte opcional de ícono SVG
    public static Button Button(string text, Func<Task> onClick, bool primary = true)
    {
        var button = new Button
        {
            Text = text,
            FontSize = 15,
            FontFamily = "OpenSansSemibold",
            CornerRadius = 10,
            HeightRequest = 50
        };
        button.SetDynamicResource(VisualElement.BackgroundColorProperty, primary ? "PrimaryContainer" : "SurfaceLow");
        if (primary)
            button.TextColor = Colors.White;
        else
            button.SetDynamicResource(Microsoft.Maui.Controls.Button.TextColorProperty, "AccentText");
        button.Clicked += async (_, _) => await onClick();
        return button;
    }

    // Botón con ícono vectorial SVG y texto centrado
    public static Border IconActionButton(
        string svgIcon,
        string text,
        Func<Task> onClick,
        string backgroundKey = "PrimaryContainer",
        string? foregroundKey = null,
        Color? staticForeground = null,
        double height = 50,
        double fontSize = 15,
        string? borderKey = null)
    {
        var icon = Icons.Create(svgIcon, 19, foregroundKey, staticForeground ?? Colors.White);
        var label = new Label
        {
            Text = text,
            FontSize = fontSize,
            FontFamily = "OpenSansSemibold",
            VerticalTextAlignment = TextAlignment.Center,
            InputTransparent = true
        };
        if (foregroundKey is not null)
            label.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, foregroundKey);
        else
            label.TextColor = staticForeground ?? Colors.White;

        var content = new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
            Children = { icon, label }
        };

        var border = new Border
        {
            HeightRequest = height,
            StrokeThickness = borderKey is null ? 0 : 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(14, 0),
            Content = content
        };
        if (backgroundKey == "Transparent")
            border.BackgroundColor = Colors.Transparent;
        else
            border.SetDynamicResource(VisualElement.BackgroundColorProperty, backgroundKey);
        if (borderKey is not null)
            border.SetDynamicResource(Border.StrokeProperty, borderKey);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (!border.IsEnabled) return;
            await onClick();
        };
        border.GestureRecognizers.Add(tap);
        return border;
    }

    // Genera las iniciales a partir del nombre del candidato/usuario (idéntico a CandidateAvatar.kt)
    public static string InitialsText(string name)
    {
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        if (parts.Length == 1)
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
    }

    public static Label Initials(string name, double size = 54)
    {
        var label = new Label
        {
            Text = InitialsText(name),
            FontSize = size * 0.34,
            FontFamily = "OpenSansSemibold",
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        label.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, "AccentText");
        return label;
    }

    // Genera el avatar del candidato con foto autenticada o sus iniciales y badge con número
    public static View CandidateAvatar(Candidate candidate, double size = 54, bool circular = false, bool showNumberBadge = true)
    {
        var content = new Grid { WidthRequest = size, HeightRequest = size };
        var placeholder = candidate.IsWhiteVote
            ? (View)Icons.Create(Icons.HowToVote, size * 0.46, staticColor: WhiteVoteNeutralColor)
            : Initials(candidate.Name, size);

        var background = new Border
        {
            Stroke = candidate.IsWhiteVote
                ? Color.FromRgba(100, 116, 139, 115)
                : Color.FromRgba(37, 99, 235, 76),
            StrokeThickness = 1,
            Padding = 0,
            Content = placeholder
        };
        background.StrokeShape = circular ? new Ellipse() : new RoundRectangle { CornerRadius = 14 };
        background.SetDynamicResource(VisualElement.BackgroundColorProperty,
            candidate.IsWhiteVote ? "SurfaceLow" : "PrimarySoft");
        content.Add(background);

        if (!candidate.IsWhiteVote && !string.IsNullOrWhiteSpace(candidate.PhotoUrl))
        {
            var resolved = WahlMiraiApi.ResolveUrl(candidate.PhotoUrl)?.ToString();
            if (resolved is not null && CandidatePhotoCache.TryGetValue(resolved, out var cachedBytes))
            {
                background.Content = new Image
                {
                    Source = ImageSource.FromStream(() => new MemoryStream(cachedBytes)),
                    Aspect = Aspect.AspectFill
                };
            }
            else
            {
                _ = LoadCandidatePhotoAsync(candidate, background, placeholder);
            }
        }

        if (showNumberBadge && !candidate.IsWhiteVote && !string.IsNullOrWhiteSpace(candidate.Number))
        {
            var numberLabel = new Label
            {
                Text = candidate.Number,
                FontSize = size >= 80 ? 13 : 10,
                FontFamily = "OpenSansSemibold",
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };
            var number = new Border
            {
                Padding = new Thickness(6, 2),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.End,
                Content = numberLabel
            };
            number.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimaryContainer");
            content.Add(number);
        }
        return content;
    }

    private static async Task LoadCandidatePhotoAsync(Candidate candidate, Border frame, View placeholder)
    {
        try
        {
            var uri = WahlMiraiApi.ResolveUrl(candidate.PhotoUrl!)!.ToString();
            if (!CandidatePhotoCache.TryGetValue(uri, out var bytes))
            {
                bytes = await App.Api.DownloadAsync(candidate.PhotoUrl!);
                if (CandidatePhotoCache.TryAdd(uri, bytes))
                {
                    CandidatePhotoOrder.Enqueue(uri);
                    while (CandidatePhotoCache.Count > 32 && CandidatePhotoOrder.TryDequeue(out var oldest))
                        CandidatePhotoCache.TryRemove(oldest, out _);
                }
            }
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                frame.Content = new Image
                {
                    Source = ImageSource.FromStream(() => new MemoryStream(bytes)),
                    Aspect = Aspect.AspectFill
                };
            });
        }
        catch (SessionExpiredException)
        {
            await MainThread.InvokeOnMainThreadAsync(() => frame.Content = placeholder);
        }
        catch (Exception exception) when (exception is HttpRequestException
            or TaskCanceledException or InvalidOperationException or IOException)
        {
            await MainThread.InvokeOnMainThreadAsync(() => frame.Content = placeholder);
        }
    }

    // Barra superior con título, botón vectorial de regreso y acciones secundarias
    public static View TopBar(string title, Func<Task>? onBack = null, params View[] actions)
    {
        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Padding = new Thickness(16, 10, 16, 6),
            ColumnSpacing = 10,
            VerticalOptions = LayoutOptions.Start
        };
        if (onBack is not null)
        {
            var back = new Border
            {
                WidthRequest = 40,
                HeightRequest = 40,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                Content = Icons.Create(Icons.Back, 22, "AccentText")
            };
            back.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await onBack();
            back.GestureRecognizers.Add(tap);
            row.Add(back, 0, 0);
        }
        var titleLabel = Label(title, 19, true);
        titleLabel.MaxLines = 1;
        titleLabel.LineBreakMode = LineBreakMode.TailTruncation;
        titleLabel.VerticalTextAlignment = TextAlignment.Center;
        row.Add(titleLabel, 1, 0);
        if (actions.Length > 0)
        {
            var actionRow = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
            foreach (var action in actions) actionRow.Add(action);
            row.Add(actionRow, 2, 0);
        }
        return row;
    }

    // Botón compacto vectorial para cambiar de tema claro a oscuro (sincronizado con ThemeChanged)
    public static View ThemeButton()
    {
        var icon = Icons.Create(ThemeManager.IsDark ? Icons.Sun : Icons.Moon, 20);
        var button = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Content = icon
        };
        button.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");

        var converter = new PathGeometryConverter();
        void SyncAppearance()
        {
            icon.Data = (Geometry)converter.ConvertFromInvariantString(ThemeManager.IsDark ? Icons.Sun : Icons.Moon)!;
            icon.Fill = ThemeManager.IsDark
                ? Color.FromArgb("#FBBF24")
                : ThemeManager.GetColor("PrimaryContainer");
        }

        SyncAppearance();
        void OnThemeChanged(object? _, EventArgs __) => SyncAppearance();

        button.HandlerChanging += (_, args) =>
        {
            if (args.OldHandler is not null)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            if (args.NewHandler is not null)
            {
                ThemeManager.ThemeChanged += OnThemeChanged;
                SyncAppearance();
            }
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => ThemeManager.Toggle();
        button.GestureRecognizers.Add(tap);
        return button;
    }

    // Botón circular con las iniciales del estudiante para acceder a su perfil
    public static View UserProfileButton(UserData user, Func<Task> onClick)
    {
        var label = new Label
        {
            Text = InitialsText(user.Nombre),
            FontSize = 14,
            FontFamily = "OpenSansSemibold",
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            InputTransparent = true
        };
        label.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, "AccentText");

        var avatar = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeThickness = 1.5,
            StrokeShape = new Ellipse(),
            Content = label
        };
        avatar.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimarySoft");
        avatar.SetDynamicResource(Border.StrokeProperty, "Primary");

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await onClick();
        avatar.GestureRecognizers.Add(tap);
        return avatar;
    }

    // Interruptor deslizable animado para cambio de tema (Sol / Luna vectoriales)
    public static View ThemeToggle()
    {
        var converter = new PathGeometryConverter();
        var light = Icons.Create(Icons.Sun, 18);
        var dark = Icons.Create(Icons.Moon, 18);
        var thumbIcon = Icons.Create(ThemeManager.IsDark ? Icons.Moon : Icons.Sun, 18);

        var thumb = new Border
        {
            WidthRequest = 36,
            HeightRequest = 36,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            TranslationX = ThemeManager.IsDark ? 48 : 4,
            Content = thumbIcon
        };
        thumb.SetDynamicResource(VisualElement.BackgroundColorProperty, "CardBackground");

        void SyncColors()
        {
            light.Fill = !ThemeManager.IsDark ? Color.FromArgb("#F59E0B") : Color.FromArgb("#64748B");
            dark.Fill = ThemeManager.IsDark ? Color.FromArgb("#60A5FA") : Color.FromArgb("#94A3B8");
            thumbIcon.Data = (Geometry)converter.ConvertFromInvariantString(ThemeManager.IsDark ? Icons.Moon : Icons.Sun)!;
            thumbIcon.Fill = ThemeManager.IsDark ? Color.FromArgb("#60A5FA") : Color.FromArgb("#F59E0B");
        }
        SyncColors();

        var track = new Grid
        {
            WidthRequest = 92,
            HeightRequest = 44,
            Padding = 4,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        track.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
        track.Add(light, 0, 0);
        track.Add(dark, 1, 0);
        track.Add(thumb);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            ThemeManager.Toggle();
            SyncColors();
            await thumb.TranslateToAsync(ThemeManager.IsDark ? 48 : 4, 0, 350, Easing.CubicOut);
        };
        track.GestureRecognizers.Add(tap);

        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            HorizontalOptions = LayoutOptions.Center,
            Content = track
        };
        border.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        return border;
    }

    // Selector de idioma compacto (ES / EN) sincronizado con AppStrings
    public static View LanguageToggle()
    {
        var esLabel = new Label
        {
            Text = "ES",
            FontSize = 13,
            FontFamily = "OpenSansSemibold",
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        var enLabel = new Label
        {
            Text = "EN",
            FontSize = 13,
            FontFamily = "OpenSansSemibold",
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        var esPill = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(14, 7),
            Content = esLabel
        };
        var enPill = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(14, 7),
            Content = enLabel
        };

        void SyncPills()
        {
            var isEn = AppStrings.IsEnglish;
            if (!isEn)
            {
                esPill.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimaryContainer");
                esLabel.RemoveDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty);
                esLabel.TextColor = Colors.White;

                enPill.BackgroundColor = Colors.Transparent;
                enLabel.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, "TextSecondary");
            }
            else
            {
                enPill.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimaryContainer");
                enLabel.RemoveDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty);
                enLabel.TextColor = Colors.White;

                esPill.BackgroundColor = Colors.Transparent;
                esLabel.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, "TextSecondary");
            }
        }
        SyncPills();

        var esTap = new TapGestureRecognizer();
        esTap.Tapped += (_, _) => AppStrings.SetLanguage("es");
        esPill.GestureRecognizers.Add(esTap);

        var enTap = new TapGestureRecognizer();
        enTap.Tapped += (_, _) => AppStrings.SetLanguage("en");
        enPill.GestureRecognizers.Add(enTap);

        var row = new HorizontalStackLayout
        {
            Spacing = 4,
            Children = { esPill, enPill }
        };

        var container = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(4),
            HorizontalOptions = LayoutOptions.Center,
            Content = row
        };
        container.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
        container.SetDynamicResource(Border.StrokeProperty, "BorderColor");

        void OnLangChanged(object? _, EventArgs __) => SyncPills();
        container.HandlerChanging += (_, args) =>
        {
            if (args.OldHandler is not null) AppStrings.LanguageChanged -= OnLangChanged;
            if (args.NewHandler is not null)
            {
                AppStrings.LanguageChanged += OnLangChanged;
                SyncPills();
            }
        };
        return container;
    }

    // Devuelve la etiqueta descriptiva según el estado de la votación
    public static string StatusLabel(VotingItem item) => item.HasVoted ? AppStrings.StatusAlreadyVoted : item.Status switch
    {
        "ACTIVA" => AppStrings.StatusActive,
        "PROGRAMADA" => AppStrings.StatusScheduled,
        "INSCRIPCION" => AppStrings.StatusRegistration,
        "PROPUESTAS" => AppStrings.StatusProposals,
        _ => AppStrings.StatusEnded
    };

    // Configura banderas de seguridad para restringir capturas de pantalla en Android
    public static void SetSecureWindow(bool secure)
    {
#if ANDROID
        if (Platform.CurrentActivity?.Window is { } window)
        {
            if (secure)
                window.SetFlags(Android.Views.WindowManagerFlags.Secure, Android.Views.WindowManagerFlags.Secure);
            else
                window.ClearFlags(Android.Views.WindowManagerFlags.Secure);
        }
#endif
    }
}
