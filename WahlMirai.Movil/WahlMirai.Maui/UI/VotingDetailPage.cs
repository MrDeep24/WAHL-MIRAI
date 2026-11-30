using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.Services;
using WahlMirai.Maui.UI;

namespace WahlMirai.Maui;

// Pantalla detallada de un evento de votación para seleccionar candidato y emitir el voto
public sealed class VotingDetailPage : ContentPage
{
    private readonly string _eventId;
    private readonly string? _preselectedCandidateId;
    private readonly VerticalStackLayout _body = new() { Spacing = 12, Padding = new Thickness(16, 4, 16, 14) };
    private readonly RefreshView _refresh = new();
    private readonly Button _voteButton = new()
    {
        Text = AppStrings.DetailLoadingButton,
        IsEnabled = false,
        HeightRequest = 52,
        CornerRadius = 10,
        FontSize = 16,
        FontFamily = "OpenSansSemibold",
        Margin = new Thickness(16, 4, 16, 14)
    };
    private readonly Label _submitErrorLabel = Ui.Label("", 13, true, "Error");
    private readonly Grid _rootOverlayHost = new();
    private readonly Dictionary<string, (Border Card, RadioButton Radio, Border Pill, bool IsWhite)> _cardRefs = new();
    private VotingItem? _item;
    private string? _selectedId;
    private bool _loading;
    private bool _submitting;
    private bool _isReceiptOpen;
    private CancellationTokenSource? _polling;
    private View? _activeDialogOverlay;

    public VotingDetailPage(string eventId, string? preselectedCandidateId = null)
    {
        _eventId = eventId;
        _preselectedCandidateId = preselectedCandidateId;
        _selectedId = preselectedCandidateId;

        NavigationPage.SetHasNavigationBar(this, false);
        SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");

        _body.Add(Ui.TopBar(AppStrings.DetailTitle, async () => await Navigation.PopAsync()));
        var indicator = new ActivityIndicator
        {
            IsRunning = true,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(20, 48)
        };
        indicator.SetDynamicResource(ActivityIndicator.ColorProperty, "Primary");
        _body.Add(indicator);

        _voteButton.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceHigh");
        _voteButton.SetDynamicResource(Button.TextColorProperty, "TextSecondary");
        _voteButton.Clicked += (_, _) => ShowConfirmModal();

        _submitErrorLabel.IsVisible = false;
        _submitErrorLabel.Margin = new Thickness(16, 0, 16, 4);

        var bottomArea = new VerticalStackLayout
        {
            Spacing = 4,
            Children = { _submitErrorLabel, _voteButton }
        };

        _refresh.Content = new ScrollView { Content = _body };
        _refresh.SetDynamicResource(RefreshView.RefreshColorProperty, "Primary");
        _refresh.Command = new Command(async () => await LoadAsync(forceRefresh: true));

        var layout = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        layout.Add(_refresh, 0, 0);
        layout.Add(bottomArea, 0, 1);

        _rootOverlayHost.Add(Ui.Page(layout));
        Content = _rootOverlayHost;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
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

    protected override bool OnBackButtonPressed()
    {
        if (_submitting)
            return true;

        if (_isReceiptOpen)
        {
            DismissOverlay();
            AppFlow.SetRoot(new VotingListPage(App.Api.CurrentUser ?? new UserData()));
            return true;
        }

        if (_activeDialogOverlay is not null)
        {
            DismissOverlay();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(4), cancellationToken);
                if (App.Api.LastReadWasFromCache)
                    continue;
                if (_item?.Status == "ACTIVA")
                    await LoadAsync(cancellationToken);
                else if (_item?.Status == "FINALIZADA")
                    return;
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task LoadAsync(CancellationToken cancellationToken = default, bool forceRefresh = false)
    {
        if (_loading) return;
        _loading = true;
        if (forceRefresh) _refresh.IsRefreshing = true;

        try
        {
            var fresh = await App.Api.GetEventAsync(_eventId, cancellationToken);
            var changed = forceRefresh
                || _item is null
                || _item.Status != fresh.Status
                || _item.HasVoted != fresh.HasVoted
                || _item.TotalVotes != fresh.TotalVotes
                || _item.Candidates.Count != fresh.Candidates.Count
                || _item.Candidates.Zip(fresh.Candidates).Any(pair => pair.First.Votes != pair.Second.Votes);
            _item = fresh;
            _selectedId ??= _preselectedCandidateId;
            if (changed)
                Draw();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (SessionExpiredException) { }
        catch (Exception exception)
        {
            if (_item is null)
            {
                _body.Clear();
                _body.Add(Ui.TopBar(AppStrings.DetailTitle, async () => await Navigation.PopAsync()));
                _body.Add(Ui.Label(WahlMiraiApi.MapNetworkMessage(exception), 14, color: "Error"));
                _body.Add(Ui.Button(AppStrings.Retry, async () => await LoadAsync()));
            }
            else if (forceRefresh)
            {
                await AppFlow.ShowErrorAsync(this, exception);
            }
        }
        finally
        {
            _loading = false;
            if (forceRefresh) _refresh.IsRefreshing = false;
        }
    }

    private void Draw()
    {
        if (_item is null) return;
        _body.Clear();
        _cardRefs.Clear();
        _body.Add(Ui.TopBar(_item.Title, async () => await Navigation.PopAsync()));

        if (!string.IsNullOrWhiteSpace(_item.Description))
            _body.Add(Ui.Label(_item.Description, 14));

        var isTopicElection = _item.ElectionType.Equals("TEMAS", StringComparison.OrdinalIgnoreCase);
        var subtitle = _item.HasVoted
            ? AppStrings.DetailSubtitleVoted
            : _item.Status == "FINALIZADA"
                ? AppStrings.DetailSubtitleFinalized
                : _item.Status == "PROPUESTAS"
                    ? AppStrings.DetailSubtitleProposals
                    : _item.Status != "ACTIVA"
                        ? AppStrings.DetailSubtitleNotActive
                        : isTopicElection
                            ? AppStrings.DetailSubtitleChooseTopic
                            : AppStrings.DetailSubtitleChooseCandidate;
        _body.Add(Ui.Label(subtitle, 14, color: "TextSecondary"));

        if (App.Api.LastReadWasFromCache)
        {
            _body.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    Ui.Label(AppStrings.OfflineDetailTitle, 13, true, "Error"),
                    Ui.Label(AppStrings.OfflineDetailBody, 12, color: "TextSecondary")
                }
            }, new Thickness(12)));
        }

        var showResults = _item.HasVoted || _item.Status == "FINALIZADA";
        var summary = _item.GetWinnerSummary();
        if (showResults)
            _body.Add(CreateResultsBanner(summary, _item.Status == "ACTIVA"));

        IEnumerable<Candidate> candidates = showResults
            ? _item.Candidates.OrderByDescending(c => c.Votes)
            : _item.Candidates;

        foreach (var (candidate, index) in candidates.Select((candidate, index) => (candidate, index)))
        {
            var isWinner = summary.Winner?.Id == candidate.Id;
            var isTiedTop = summary.IsTie && summary.TopCandidate?.Votes == candidate.Votes && candidate.Votes > 0;
            _body.Add(CreateCandidateCard(candidate, index, showResults, isTopicElection, isWinner, isTiedTop));
        }

        UpdateVoteButton();
    }

    private View CreateCandidateCard(
        Candidate candidate,
        int index,
        bool showResults,
        bool isTopicElection,
        bool isWinner,
        bool isTiedTop)
    {
        var item = _item!;
        var isSelected = candidate.Id == _selectedId;
        var locked = item.HasVoted || item.Status != "ACTIVA";
        var barColor = candidate.IsWhiteVote
            ? Ui.WhiteVoteNeutralColor
            : Ui.CandidateColors[index % Ui.CandidateColors.Length];

        var cardContent = new VerticalStackLayout { Spacing = 9 };
        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 10
        };

        var radio = new RadioButton
        {
            IsChecked = isSelected,
            IsEnabled = !locked,
            VerticalOptions = LayoutOptions.Center,
            Value = candidate.Id,
            GroupName = "candidate",
            Content = ""
        };
        radio.CheckedChanged += (_, args) =>
        {
            if (args.Value && !locked && _selectedId != candidate.Id)
                SelectCandidateInPlace(candidate.Id);
        };

        header.Add(radio, 0, 0);
        header.Add(Ui.CandidateAvatar(candidate, 50, showNumberBadge: !isTopicElection), 1, 0);

        var nameLabel = Ui.Label(candidate.Name, 16, true);
        var selectedPill = CreateStatusPill(AppStrings.PillSelected, "Primary");
        selectedPill.IsVisible = isSelected && !isWinner && !isTiedTop;

        var titleRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8
        };
        titleRow.Add(nameLabel, 0, 0);
        if (isWinner)
            titleRow.Add(CreateStatusPill(AppStrings.PillWinner, "Success"), 1, 0);
        else if (isTiedTop)
            titleRow.Add(CreateStatusPill(AppStrings.PillTie, null, Color.FromArgb("#D97706")), 1, 0);
        else
            titleRow.Add(selectedPill, 1, 0);

        var details = new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center };
        details.Add(titleRow);

        if (candidate.IsWhiteVote)
            details.Add(Ui.Label(AppStrings.WhiteVoteSubtitle, 12, color: "TextSecondary"));
        else if (!isTopicElection)
            details.Add(Ui.Label(AppStrings.CandidateMeta(candidate.Number, candidate.Grade), 12, true, "AccentText"));

        header.Add(details, 2, 0);
        cardContent.Add(header);

        var hasPlanInfo = !string.IsNullOrWhiteSpace(candidate.Slogan)
            || candidate.Proposals.Count > 0
            || !string.IsNullOrWhiteSpace(candidate.PdfUrl);

        if (!candidate.IsWhiteVote && !isTopicElection && hasPlanInfo)
        {
            if (!string.IsNullOrWhiteSpace(candidate.Slogan))
                cardContent.Add(Ui.Label($"“{candidate.Slogan}”", 13, color: "TextSecondary").WithMargin(40, 0, 0, 0));

            var planBtn = Ui.IconActionButton(
                Icons.Document,
                AppStrings.ViewGovernmentPlan,
                async () => await Navigation.PushAsync(new PlanPage(item.Id, candidate.Id)),
                backgroundKey: "SurfaceLow",
                foregroundKey: "AccentText",
                height: 38,
                fontSize: 12,
                borderKey: "Primary");
            planBtn.HorizontalOptions = LayoutOptions.Start;
            cardContent.Add(planBtn.WithMargin(40, 0, 0, 0));
        }
        else if (!candidate.IsWhiteVote && isTopicElection && !string.IsNullOrWhiteSpace(candidate.Slogan))
        {
            cardContent.Add(Ui.Label(candidate.Slogan, 13, color: "TextSecondary").WithMargin(40, 0, 0, 0));
        }

        if (showResults)
        {
            var pctInt = (int)(Math.Clamp(candidate.Percentage, 0, 1) * 100);
            var resRow = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                Margin = new Thickness(40, 2, 0, 0)
            };
            resRow.Add(Ui.Label(AppStrings.ResultsLabel, 12, color: "TextSecondary"), 0, 0);
            resRow.Add(new Label
            {
                Text = AppStrings.FormatCandidateVotes(pctInt, candidate.Votes),
                FontSize = 12,
                FontFamily = "OpenSansSemibold",
                TextColor = barColor
            }, 1, 0);
            cardContent.Add(resRow);

            var target = Math.Clamp(candidate.Percentage, 0, 1);
            var bar = new ProgressBar
            {
                Progress = 0,
                ProgressColor = barColor,
                HeightRequest = 7,
                Margin = new Thickness(40, -4, 0, 0)
            };
            bar.SetDynamicResource(VisualElement.BackgroundColorProperty, "Track");
            if (target > 0)
                _ = bar.ProgressTo(target, 550, Easing.CubicOut);
            cardContent.Add(bar);
        }

        var border = Ui.Card(cardContent, new Thickness(14), 16);
        ApplyCandidateCardState(border, candidate.IsWhiteVote, isWinner, isSelected);

        if (!locked)
        {
            _cardRefs[candidate.Id] = (border, radio, selectedPill, candidate.IsWhiteVote);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => SelectCandidateInPlace(candidate.Id);
            border.GestureRecognizers.Add(tap);
        }
        return border;
    }

    public void PreselectCandidate(string candidateId)
    {
        if (_item is { HasVoted: false, Status: "ACTIVA" } && _cardRefs.ContainsKey(candidateId))
            SelectCandidateInPlace(candidateId);
        else
            _selectedId = candidateId;
    }

    private void SelectCandidateInPlace(string candidateId)
    {
        _selectedId = candidateId;
        _submitErrorLabel.IsVisible = false;
        foreach (var (id, refs) in _cardRefs)
        {
            var selected = id == candidateId;
            if (refs.Radio.IsChecked != selected)
                refs.Radio.IsChecked = selected;
            refs.Pill.IsVisible = selected;
            ApplyCandidateCardState(refs.Card, refs.IsWhite, false, selected);
        }
        UpdateVoteButton();
    }

    private static void ApplyCandidateCardState(Border card, bool isWhiteVote, bool isWinner, bool isSelected)
    {
        card.StrokeThickness = isSelected || isWinner ? 2 : 1;
        if (isWinner)
        {
            card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SuccessBackground");
            card.SetDynamicResource(Border.StrokeProperty, "Success");
        }
        else if (isSelected)
        {
            card.SetDynamicResource(VisualElement.BackgroundColorProperty, "PrimarySoft");
            card.SetDynamicResource(Border.StrokeProperty, "Primary");
        }
        else if (isWhiteVote)
        {
            card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
            card.RemoveDynamicResource(Border.StrokeProperty);
            card.Stroke = Color.FromRgba(100, 116, 139, 102);
        }
        else
        {
            card.SetDynamicResource(VisualElement.BackgroundColorProperty, "CardBackground");
            card.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        }
    }

    private static Border CreateStatusPill(string text, string? dynamicBgKey, Color? staticBg = null)
    {
        var pill = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Padding = new Thickness(8, 2),
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = text,
                FontSize = 10,
                FontFamily = "OpenSansSemibold",
                TextColor = Colors.White
            }
        };
        if (dynamicBgKey is not null)
            pill.SetDynamicResource(VisualElement.BackgroundColorProperty, dynamicBgKey);
        else if (staticBg is not null)
            pill.BackgroundColor = staticBg;
        return pill;
    }

    private static View CreateResultsBanner(ElectionWinnerSummary summary, bool isLive)
    {
        string bgKey, borderKey, accentKey, headline, title, subtitle;

        if (summary.IsFinalized && summary.Winner is { } winner)
        {
            var pct = summary.TotalVotes > 0 ? ((winner.Votes * 1000f) / summary.TotalVotes) / 10f : 0f;
            bgKey = "SuccessBackground";
            borderKey = "Success";
            accentKey = "SuccessText";
            headline = AppStrings.BannerFinalizedWinnerHeadline(summary.IsAbsoluteMajority);
            title = winner.Name;
            subtitle = AppStrings.BannerFinalizedWinnerSubtitle(winner.Votes, pct, summary.TotalVotes);
        }
        else if (summary.IsFinalized && summary.IsTie && summary.TopCandidate is { } top)
        {
            bgKey = "WarningBackground";
            borderKey = "WarningBorder";
            accentKey = "WarningText";
            headline = AppStrings.BannerTieHeadline;
            title = AppStrings.BannerTieTitle;
            subtitle = AppStrings.BannerTieSubtitle(top.Votes, summary.TotalVotes);
        }
        else if (summary.IsFinalized)
        {
            bgKey = "SurfaceLow";
            borderKey = "BorderColor";
            accentKey = "TextSecondary";
            headline = AppStrings.BannerNoVotesHeadline;
            title = AppStrings.BannerNoVotesTitle;
            subtitle = AppStrings.BannerNoVotesSubtitle;
        }
        else
        {
            bgKey = "SurfaceLow";
            borderKey = "Primary";
            accentKey = "AccentText";
            headline = AppStrings.BannerLiveHeadline(isLive);
            title = summary.TopCandidate is { } leader && summary.TotalVotes > 0
                ? AppStrings.BannerLiveLeader(leader.Name)
                : AppStrings.BannerLiveTotal(summary.TotalVotes);
            subtitle = AppStrings.BannerLiveSubtitle(summary.TotalVotes);
        }

        var trophyBg = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            VerticalOptions = LayoutOptions.Center,
            Content = Icons.Create(Icons.Trophy, 24, accentKey)
        };
        trophyBg.SetDynamicResource(VisualElement.BackgroundColorProperty, "CardBackground");

        var textCol = new VerticalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Label(headline, 11, true, accentKey),
                Ui.Label(title, 16, true),
                Ui.Label(subtitle, 12, color: "TextSecondary")
            }
        };

        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12
        };
        row.Add(trophyBg, 0, 0);
        row.Add(textCol, 1, 0);

        var card = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(14),
            Content = row
        };
        card.SetDynamicResource(VisualElement.BackgroundColorProperty, bgKey);
        card.SetDynamicResource(Border.StrokeProperty, borderKey);
        return card;
    }

    private void UpdateVoteButton()
    {
        if (_item is null) return;
        var canVote = _item is { HasVoted: false, Status: "ACTIVA" };
        _voteButton.IsEnabled = canVote && _selectedId is not null && !_submitting;
        _voteButton.Text = _item.HasVoted ? AppStrings.StatusAlreadyVoted
            : _item.Status == "FINALIZADA" ? AppStrings.VoteButtonFinalized
            : _item.Status != "ACTIVA" ? AppStrings.VoteButtonStage(_item.Status)
            : _selectedId is null ? AppStrings.VoteButtonSelectPrompt
            : AppStrings.CastVoteButton;

        var backgroundKey = _item.HasVoted ? "Success"
            : canVote && _selectedId is not null ? "PrimaryContainer" : "SurfaceHigh";
        _voteButton.SetDynamicResource(VisualElement.BackgroundColorProperty, backgroundKey);

        if (_item.HasVoted || (canVote && _selectedId is not null))
        {
            _voteButton.RemoveDynamicResource(Button.TextColorProperty);
            _voteButton.TextColor = Colors.White;
        }
        else
        {
            _voteButton.SetDynamicResource(Button.TextColorProperty, "TextSecondary");
        }
    }

    private void DismissOverlay()
    {
        _isReceiptOpen = false;
        if (_activeDialogOverlay is not null)
        {
            _rootOverlayHost.Remove(_activeDialogOverlay);
            _activeDialogOverlay = null;
        }
    }

    private void ShowConfirmModal()
    {
        if (_item is null || _selectedId is null || _submitting) return;
        var selected = _item.Candidates.FirstOrDefault(candidate => candidate.Id == _selectedId);
        if (selected is null)
        {
            _selectedId = null;
            UpdateVoteButton();
            return;
        }

        DismissOverlay();

        var candidateBox = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12)
        };
        candidateBox.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
        candidateBox.SetDynamicResource(Border.StrokeProperty, "Primary");

        var candidateInfo = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Label(selected.Name, 15, true) }
        };
        if (!selected.IsWhiteVote)
            candidateInfo.Add(Ui.Label($"No. {selected.Number}", 12, true, "AccentText"));

        var candidateRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12
        };
        candidateRow.Add(Ui.CandidateAvatar(selected, 44, showNumberBadge: false), 0, 0);
        candidateRow.Add(candidateInfo, 1, 0);
        candidateBox.Content = candidateRow;

        var confirmBtn = new Button
        {
            Text = AppStrings.ConfirmVoteButton,
            FontSize = 14,
            FontFamily = "OpenSansSemibold",
            TextColor = Colors.White,
            CornerRadius = 10,
            HeightRequest = 46
        };
        confirmBtn.SetDynamicResource(VisualElement.BackgroundColorProperty, "Success");

        var cancelBtn = new Button
        {
            Text = AppStrings.Cancel,
            FontSize = 14,
            FontFamily = "OpenSansSemibold",
            CornerRadius = 10,
            HeightRequest = 46,
            BorderWidth = 1,
            BackgroundColor = Colors.Transparent
        };
        cancelBtn.SetDynamicResource(Button.BorderColorProperty, "BorderColor");
        cancelBtn.SetDynamicResource(Button.TextColorProperty, "TextSecondary");

        var spinner = new ActivityIndicator
        {
            IsVisible = false,
            IsRunning = false,
            Color = Colors.White,
            WidthRequest = 20,
            HeightRequest = 20,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true
        };

        cancelBtn.Clicked += (_, _) =>
        {
            if (!_submitting) DismissOverlay();
        };

        confirmBtn.Clicked += async (_, _) =>
        {
            if (_submitting) return;
            _submitting = true;
            confirmBtn.IsEnabled = false;
            confirmBtn.Text = "";
            cancelBtn.IsEnabled = false;
            spinner.IsVisible = spinner.IsRunning = true;
            await ExecuteVoteAsync();
        };

        var buttons = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10
        };
        buttons.Add(cancelBtn, 0, 0);
        buttons.Add(new Grid { Children = { confirmBtn, spinner } }, 1, 0);

        var dialogCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Ui.Label(AppStrings.ConfirmVoteTitle, 20, true),
                Ui.Label(AppStrings.ConfirmVoteIntro, 14, color: "TextSecondary"),
                candidateBox,
                Ui.Label(AppStrings.ConfirmVoteWarning, 13, true, "Error"),
                buttons
            }
        }, new Thickness(20), 20);
        dialogCard.VerticalOptions = LayoutOptions.Center;
        dialogCard.Margin = new Thickness(24);

        var backdrop = new Grid
        {
            BackgroundColor = Color.FromRgba(0, 0, 0, 150),
            Children = { dialogCard }
        };
        _activeDialogOverlay = backdrop;
        _rootOverlayHost.Add(backdrop);
    }

    private async Task ExecuteVoteAsync()
    {
        try
        {
            await App.Api.CastVoteAsync(_item!.Id, _selectedId!);
            DismissOverlay();
            ShowReceiptModal();
        }
        catch (SessionExpiredException)
        {
            DismissOverlay();
        }
        catch (Exception exception)
        {
            DismissOverlay();
            _submitErrorLabel.Text = WahlMiraiApi.MapNetworkMessage(exception);
            _submitErrorLabel.IsVisible = true;
        }
        finally
        {
            _submitting = false;
            UpdateVoteButton();
        }
    }

    private void ShowReceiptModal()
    {
        _isReceiptOpen = true;
        var timestamp = DateTime.Now.ToString("dd/MM/yyyy • HH:mm");

        var checkCircle = new Border
        {
            WidthRequest = 64,
            HeightRequest = 64,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 32 },
            HorizontalOptions = LayoutOptions.Center,
            Content = Icons.Create(Icons.CheckCircle, 38, "Success")
        };
        checkCircle.SetDynamicResource(VisualElement.BackgroundColorProperty, "SuccessBackground");

        var titleLbl = Ui.Label(AppStrings.ReceiptTitle, 20, true);
        titleLbl.HorizontalTextAlignment = TextAlignment.Center;

        var eventLbl = Ui.Label(_item!.Title, 15, true);
        eventLbl.HorizontalTextAlignment = TextAlignment.Center;

        var stampRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 6
        };
        stampRow.Add(Icons.Create(Icons.ShieldCheck, 16, "Success"), 0, 0);
        stampRow.Add(Ui.Label(AppStrings.ReceiptConfirmed(timestamp), 12, color: "TextSecondary"), 1, 0);

        var stampPill = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(12, 8),
            HorizontalOptions = LayoutOptions.Center,
            Content = stampRow
        };
        stampPill.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");

        var secretLbl = Ui.Label(AppStrings.ReceiptSecret, 13, color: "TextSecondary");
        secretLbl.HorizontalTextAlignment = TextAlignment.Center;

        var backBtn = new Button
        {
            Text = AppStrings.BackToElections,
            FontSize = 15,
            FontFamily = "OpenSansSemibold",
            TextColor = Colors.White,
            CornerRadius = 10,
            HeightRequest = 48
        };
        backBtn.SetDynamicResource(VisualElement.BackgroundColorProperty, "Success");
        backBtn.Clicked += (_, _) =>
        {
            DismissOverlay();
            AppFlow.SetRoot(new VotingListPage(App.Api.CurrentUser ?? new UserData()));
        };

        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { checkCircle, titleLbl, eventLbl, stampPill, secretLbl, backBtn }
        }, new Thickness(22), 20);
        card.VerticalOptions = LayoutOptions.Center;
        card.Margin = new Thickness(24);

        var backdrop = new Grid
        {
            BackgroundColor = Color.FromRgba(0, 0, 0, 160),
            Children = { card }
        };
        _activeDialogOverlay = backdrop;
        _rootOverlayHost.Add(backdrop);
    }
}
