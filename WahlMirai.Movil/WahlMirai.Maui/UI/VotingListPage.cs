using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.Services;
using WahlMirai.Maui.UI;
using PathShape = Microsoft.Maui.Controls.Shapes.Path;

namespace WahlMirai.Maui;

// Pantalla principal que lista todas las votaciones activas y finalizadas del estudiante
public sealed class VotingListPage : ContentPage
{
    private readonly UserData _user;
    private readonly VerticalStackLayout _cards = new() { Spacing = 16, Padding = new Thickness(0, 4, 0, 24) };
    private readonly RefreshView _refresh = new();
    private readonly Grid _rootGrid;
    private readonly View[] _topActions;
    private IReadOnlyList<VotingItem> _items = [];
    private bool _showResults;
    private bool _loading;
    private string _renderedLanguage = AppStrings.CurrentLanguage;
    private CancellationTokenSource? _polling;
    private Label? _subtitleLabel;
    private Border? _activeFilterChip;
    private PathShape? _activeFilterIcon;
    private Label? _activeFilterText;
    private Border? _resultsFilterChip;
    private PathShape? _resultsFilterIcon;
    private Label? _resultsFilterText;

    public VotingListPage(UserData user)
    {
        _user = user;
        NavigationPage.SetHasNavigationBar(this, false);
        SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");

        _topActions =
        [
            Ui.ThemeButton(),
            Ui.UserProfileButton(_user, async () => await Navigation.PushAsync(new ProfilePage(_user)))
        ];

        _refresh.Content = new ScrollView { Content = _cards, Margin = new Thickness(16, 0), VerticalOptions = LayoutOptions.Fill };
        _refresh.VerticalOptions = LayoutOptions.Fill;
        _refresh.SetDynamicResource(RefreshView.RefreshColorProperty, "Primary");
        _refresh.Command = new Command(async () => await LoadAsync(showRefreshing: true));

        _rootGrid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            },
            RowSpacing = 6
        };

        BuildShellChrome();
        ShowSkeletons();

        Content = Ui.Page(_rootGrid);
    }

    private void BuildShellChrome()
    {
        _rootGrid.Clear();
        _subtitleLabel = Ui.Label(AppStrings.VotingsSubtitle, 14, color: "TextSecondary").WithMargin(16, 0, 16, 4);
        _rootGrid.Add(Ui.TopBar(AppStrings.VotingsTitle, actions: _topActions), 0, 0);
        _rootGrid.Add(_subtitleLabel, 0, 1);
        _rootGrid.Add(CreateFilters(), 0, 2);
        _rootGrid.Add(_refresh, 0, 3);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_renderedLanguage != AppStrings.CurrentLanguage)
        {
            _renderedLanguage = AppStrings.CurrentLanguage;
            BuildShellChrome();
            if (_items.Count > 0) DrawCards();
        }
        await LoadAsync();

        _polling?.Cancel();
        _polling = new CancellationTokenSource();
        _ = PollAsync(_polling.Token);
    }

    protected override void OnDisappearing()
    {
        _polling?.Cancel();
        _polling = null;
        base.OnDisappearing();
    }

    private void ShowSkeletons()
    {
        _cards.Clear();
        for (var i = 0; i < 3; i++)
        {
            var bar1 = new BoxView { WidthRequest = 96, HeightRequest = 24, CornerRadius = 8, HorizontalOptions = LayoutOptions.Start };
            var bar2 = new BoxView { WidthRequest = 110, HeightRequest = 18, CornerRadius = 6, HorizontalOptions = LayoutOptions.End };
            bar1.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
            bar2.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");

            var head = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
            head.Add(bar1, 0, 0);
            head.Add(bar2, 1, 0);

            var title = new BoxView { HeightRequest = 22, CornerRadius = 6 };
            title.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
            var cta = new BoxView { HeightRequest = 44, CornerRadius = 10 };
            cta.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");

            _cards.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 12,
                Children = { head, title, cta }
            }));
        }
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                if (App.Api.LastReadWasFromCache)
                    continue;
                if (_items.Any(item => item.Status == "ACTIVA"))
                    await LoadAsync(cancellationToken, silent: true);
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task LoadAsync(CancellationToken cancellationToken = default, bool showRefreshing = false, bool silent = false)
    {
        if (_loading) return;
        _loading = true;
        if (showRefreshing) _refresh.IsRefreshing = true;

        try
        {
            var fresh = await App.Api.GetEventsAsync(cancellationToken);
            var changed = !silent || EventsSnapshotChanged(_items, fresh);
            _items = fresh;
            if (changed)
                DrawCards();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (SessionExpiredException) { }
        catch (Exception exception)
        {
            if (_items.Count == 0)
            {
                _cards.Clear();
                var msg = Ui.Label(WahlMiraiApi.MapNetworkMessage(exception), 14, color: "TextPrimary");
                msg.HorizontalTextAlignment = TextAlignment.Center;

                _cards.Add(Ui.Card(new VerticalStackLayout
                {
                    Spacing = 14,
                    Padding = new Thickness(8, 18),
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        Icons.Create(Icons.CloudOff, 48, "Error"),
                        msg,
                        Ui.Button(AppStrings.Retry, async () =>
                        {
                            ShowSkeletons();
                            await LoadAsync();
                        })
                    }
                }));
            }
            else if (showRefreshing && !silent)
            {
                await AppFlow.ShowErrorAsync(this, exception);
            }
        }
        finally
        {
            _loading = false;
            if (showRefreshing) _refresh.IsRefreshing = false;
        }
    }

    private static bool EventsSnapshotChanged(IReadOnlyList<VotingItem> current, IReadOnlyList<VotingItem> fresh)
    {
        if (current.Count != fresh.Count) return true;
        for (var i = 0; i < current.Count; i++)
        {
            var a = current[i];
            var b = fresh[i];
            if (a.Id != b.Id || a.Status != b.Status || a.HasVoted != b.HasVoted || a.TotalVotes != b.TotalVotes)
                return true;
        }
        return false;
    }

    private View CreateFilters()
    {
        (_activeFilterChip, _activeFilterIcon, _activeFilterText) = CreateFilterChip(Icons.HowToVote, AppStrings.FilterActive, false);
        (_resultsFilterChip, _resultsFilterIcon, _resultsFilterText) = CreateFilterChip(Icons.CheckCircle, AppStrings.FilterResults, true);
        UpdateFilterStyles();

        return new HorizontalStackLayout
        {
            Spacing = 10,
            Padding = new Thickness(16, 2, 16, 8),
            Children = { _activeFilterChip, _resultsFilterChip }
        };
    }

    private (Border Chip, PathShape Icon, Label Text) CreateFilterChip(string svgIcon, string title, bool isResultsTab)
    {
        var icon = Icons.Create(svgIcon, 18);
        var label = new Label
        {
            Text = title,
            FontSize = 14,
            FontFamily = "OpenSansSemibold",
            VerticalTextAlignment = TextAlignment.Center
        };

        var chip = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(16, 9),
            Content = new HorizontalStackLayout { Spacing = 8, Children = { icon, label } }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            _showResults = isResultsTab;
            UpdateFilterStyles();
            DrawCards();
        };
        chip.GestureRecognizers.Add(tap);
        return (chip, icon, label);
    }

    private void UpdateFilterStyles()
    {
        if (_activeFilterChip is not null && _activeFilterIcon is not null && _activeFilterText is not null)
            ApplyChipStyle(_activeFilterChip, _activeFilterIcon, _activeFilterText, !_showResults);
        if (_resultsFilterChip is not null && _resultsFilterIcon is not null && _resultsFilterText is not null)
            ApplyChipStyle(_resultsFilterChip, _resultsFilterIcon, _resultsFilterText, _showResults);
    }

    private static void ApplyChipStyle(Border chip, PathShape icon, Label text, bool selected)
    {
        chip.SetDynamicResource(VisualElement.BackgroundColorProperty, selected ? "PrimaryContainer" : "SurfaceLow");
        if (selected)
        {
            chip.RemoveDynamicResource(Border.StrokeProperty);
            chip.Stroke = Colors.Transparent;
            icon.RemoveDynamicResource(Shape.FillProperty);
            text.RemoveDynamicResource(Label.TextColorProperty);
            icon.Fill = Colors.White;
            text.TextColor = Colors.White;
        }
        else
        {
            chip.SetDynamicResource(Border.StrokeProperty, "BorderColor");
            icon.SetDynamicResource(Shape.FillProperty, "TextSecondary");
            text.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
        }
    }

    private void DrawCards()
    {
        _cards.Clear();
        if (App.Api.LastReadWasFromCache)
        {
            _cards.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    Ui.Label(AppStrings.OfflineCacheTitle, 13, true, "Error"),
                    Ui.Label(AppStrings.OfflineListBody, 12, color: "TextSecondary")
                }
            }, new Thickness(12)));
        }

        var filtered = _showResults
            ? _items.Where(item => item.HasVoted || item.Status == "FINALIZADA")
            : _items.Where(item => item.Status is "ACTIVA" or "PROGRAMADA" or "INSCRIPCION" or "PROPUESTAS" && !item.HasVoted);

        var any = false;
        foreach (var item in filtered)
        {
            any = true;
            _cards.Add(CreateVotingCard(item));
        }

        if (!any)
        {
            var emptyText = Ui.Label(
                _showResults ? AppStrings.EmptyResults : AppStrings.EmptyActive,
                16, true);
            emptyText.HorizontalTextAlignment = TextAlignment.Center;

            _cards.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 14,
                Padding = new Thickness(12, 28),
                HorizontalOptions = LayoutOptions.Center,
                Children = { Icons.Create(Icons.HowToVote, 52, "TextSecondary"), emptyText }
            }));
        }
    }

    private View CreateVotingCard(VotingItem item)
    {
        var canOpen = item.Status is "ACTIVA" or "PROPUESTAS" or "FINALIZADA" || item.HasVoted;
        var badgeBgKey = item.HasVoted ? "Success" : item.Status switch
        {
            "ACTIVA" => "Primary",
            "PROPUESTAS" => "InfoBackground",
            _ => null
        };
        var badgeIconPath = item.HasVoted ? Icons.CheckCircle : item.Status switch
        {
            "ACTIVA" => Icons.Bolt,
            "PROGRAMADA" or "INSCRIPCION" or "PROPUESTAS" => Icons.Clock,
            _ => Icons.Check
        };

        var head = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8
        };
        var badge = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(10, 4),
            Content = new HorizontalStackLayout
            {
                Spacing = 5,
                Children =
                {
                    Icons.Create(badgeIconPath, 13, staticColor: Colors.White),
                    new Label
                    {
                        Text = Ui.StatusLabel(item),
                        TextColor = Colors.White,
                        FontSize = 12,
                        FontFamily = "OpenSansSemibold",
                        VerticalTextAlignment = TextAlignment.Center
                    }
                }
            }
        };
        if (badgeBgKey is not null)
            badge.SetDynamicResource(VisualElement.BackgroundColorProperty, badgeBgKey);
        else
            badge.BackgroundColor = Ui.WhiteVoteNeutralColor;

        var timeIconPath = item.Status == "FINALIZADA" ? Icons.Calendar : Icons.Clock;
        var timeRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 4,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center
        };
        timeRow.Add(Icons.Create(timeIconPath, 14, "TextSecondary"), 0, 0);
        var timeLabel = Ui.Label(item.TimeDisplay, 12, color: "TextSecondary").Clamp(1);
        timeLabel.VerticalTextAlignment = TextAlignment.Center;
        timeRow.Add(timeLabel, 1, 0);

        head.Add(badge, 0, 0);
        head.Add(timeRow, 1, 0);

        var body = new VerticalStackLayout { Spacing = 12 };
        body.Add(head);
        body.Add(Ui.Label(item.Title, 18, true));
        if (!string.IsNullOrWhiteSpace(item.Description))
            body.Add(Ui.Label(item.Description, 13, color: "TextSecondary").Clamp(2));

        var showResults = item.HasVoted || item.Status == "FINALIZADA";
        var summary = item.GetWinnerSummary();

        if (summary.IsFinalized)
            body.Add(CreateFinalizedBanner(summary));

        var orderedCandidates = showResults
            ? item.Candidates.OrderByDescending(c => c.Votes).ToList()
            : item.Candidates;
        var displayedCandidates = orderedCandidates.Take(4).ToList();
        var hiddenCount = Math.Max(0, orderedCandidates.Count - displayedCandidates.Count);

        foreach (var (candidate, index) in displayedCandidates.Select((c, idx) => (c, idx)))
        {
            var barColor = candidate.IsWhiteVote
                ? Ui.WhiteVoteNeutralColor
                : Ui.CandidateColors[index % Ui.CandidateColors.Length];

            var line = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10
            };
            line.Add(new BoxView
            {
                Color = barColor,
                WidthRequest = 10,
                HeightRequest = 10,
                CornerRadius = 5,
                VerticalOptions = LayoutOptions.Center
            });
            line.Add(Ui.Label(candidate.Name, 14).Clamp(1), 1, 0);
            if (showResults)
            {
                var pctInt = (int)(Math.Clamp(candidate.Percentage, 0, 1) * 100);
                line.Add(Ui.Label($"{pctInt}% ({candidate.Votes})", 13, true), 2, 0);
            }
            body.Add(line);

            if (showResults)
            {
                var target = Math.Clamp(candidate.Percentage, 0, 1);
                var track = new ProgressBar
                {
                    Progress = 0,
                    ProgressColor = barColor,
                    HeightRequest = 6,
                    Margin = new Thickness(20, -4, 0, 0)
                };
                track.SetDynamicResource(VisualElement.BackgroundColorProperty, "Track");
                if (target > 0)
                    _ = track.ProgressTo(target, 550, Easing.CubicOut);
                body.Add(track);
            }
        }

        if (hiddenCount > 0)
            body.Add(Ui.Label(AppStrings.FormatExtraOptions(hiddenCount), 12, true, "AccentText").WithMargin(20, 0, 0, 0));
        if (showResults)
            body.Add(Ui.Label(AppStrings.FormatTotalCast(summary.TotalVotes), 12, color: "TextSecondary").WithMargin(20, 0, 0, 0));

        var buttonText = item.HasVoted ? AppStrings.StatusAlreadyVoted : item.Status switch
        {
            "FINALIZADA" => AppStrings.ActionViewResults,
            "PROPUESTAS" => AppStrings.ActionViewProposals,
            "ACTIVA" => AppStrings.ActionVote,
            _ => AppStrings.ActionComingSoon
        };
        var buttonIcon = item.HasVoted ? Icons.CheckCircle : item.Status switch
        {
            "FINALIZADA" => Icons.BarChart,
            "PROPUESTAS" => Icons.EyeOpen,
            _ => Icons.HowToVote
        };

        View action = canOpen
            ? Ui.IconActionButton(
                buttonIcon,
                buttonText,
                async () => await OpenDetailsAsync(item),
                backgroundKey: item.HasVoted ? "Success" : item.Status == "ACTIVA" ? "Primary" : "PrimaryContainer",
                height: 46)
            : Ui.IconActionButton(
                buttonIcon,
                buttonText,
                () => Task.CompletedTask,
                backgroundKey: "SurfaceHigh",
                foregroundKey: "TextSecondary",
                height: 46);
        if (!canOpen)
            action.IsEnabled = false;

        body.Add(action);

        var card = Ui.Card(body);
        if (canOpen)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OpenDetailsAsync(item);
            card.GestureRecognizers.Add(tap);
        }
        return card;
    }

    private static View CreateFinalizedBanner(ElectionWinnerSummary summary)
    {
        string bgKey, borderKey, textKey, text;
        if (summary.Winner is { } winner)
        {
            bgKey = "SuccessBackground";
            borderKey = "Success";
            textKey = "SuccessText";
            text = AppStrings.FormatWinnerCardBanner(winner, summary.TotalVotes);
        }
        else if (summary.IsTie && summary.TopCandidate is { } top)
        {
            bgKey = "WarningBackground";
            borderKey = "WarningBorder";
            textKey = "WarningText";
            text = AppStrings.FormatTieCardBanner(top.Votes);
        }
        else
        {
            bgKey = "SurfaceLow";
            borderKey = "BorderColor";
            textKey = "TextSecondary";
            text = AppStrings.FinalizedNoVotesCard;
        }

        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 8
        };
        row.Add(Icons.Create(Icons.Trophy, 18, textKey), 0, 0);
        row.Add(Ui.Label(text, 12, true, textKey).Clamp(2), 1, 0);

        var banner = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 9),
            Content = row
        };
        banner.SetDynamicResource(VisualElement.BackgroundColorProperty, bgKey);
        banner.SetDynamicResource(Border.StrokeProperty, borderKey);
        return banner;
    }

    private async Task OpenDetailsAsync(VotingItem item)
    {
        if (item.Status is "ACTIVA" or "PROPUESTAS" or "FINALIZADA" || item.HasVoted)
            await Navigation.PushAsync(new VotingDetailPage(item.Id));
    }
}

// Métodos de extensión para sintetizar código fluido de interfaz
internal static class ViewExtensions
{
    public static T WithDynamicBackground<T>(this T view, string key) where T : VisualElement
    {
        view.SetDynamicResource(VisualElement.BackgroundColorProperty, key);
        return view;
    }

    public static T WithMargin<T>(this T view, double left, double top, double right, double bottom) where T : View
    {
        view.Margin = new Thickness(left, top, right, bottom);
        return view;
    }

    public static T WithAlignment<T>(this T view, LayoutOptions horizontal, LayoutOptions vertical) where T : View
    {
        view.HorizontalOptions = horizontal;
        view.VerticalOptions = vertical;
        return view;
    }

    public static T Clamp<T>(this T view, int lines) where T : Label
    {
        view.MaxLines = lines;
        view.LineBreakMode = LineBreakMode.TailTruncation;
        return view;
    }
}
