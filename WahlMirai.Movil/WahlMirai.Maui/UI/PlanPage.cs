using Microsoft.Maui.Controls.Shapes;
using WahlMirai.Maui.Services;
using WahlMirai.Maui.UI;

namespace WahlMirai.Maui;

// Pantalla para consultar el plan de gobierno y propuestas del candidato seleccionado
public sealed class PlanPage : ContentPage
{
    private readonly string _eventId;
    private readonly string _candidateId;
    private readonly VerticalStackLayout _content = new() { Spacing = 16, Padding = new Thickness(20, 8, 20, 24) };
    private readonly Grid _bottomBarHost = new();
    private VotingItem? _item;
    private Candidate? _candidate;
    private bool _showPlan;
    private bool _loadingDocument;
    private bool _isUploadedDocument;
    private string? _documentError;
    private string? _documentPath;
    private readonly List<byte[]> _documentPages = [];

    public PlanPage(string eventId, string candidateId)
    {
        _eventId = eventId;
        _candidateId = candidateId;

        NavigationPage.SetHasNavigationBar(this, false);
        SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");

        var rootLayout = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        rootLayout.Add(new ScrollView { Content = _content }, 0, 0);
        rootLayout.Add(_bottomBarHost, 0, 1);

        Content = Ui.Page(rootLayout);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_candidate is not null) return;

        CleanupStaleCache();

        _content.Clear();
        _content.Add(Ui.TopBar(AppStrings.PlanTitle, async () => await Navigation.PopAsync()));
        var spinner = new ActivityIndicator { IsRunning = true, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(20, 48) };
        spinner.SetDynamicResource(ActivityIndicator.ColorProperty, "Primary");
        _content.Add(spinner);

        try
        {
            _item = await App.Api.GetEventAsync(_eventId);
            _candidate = _item.Candidates.FirstOrDefault(candidate => candidate.Id == _candidateId);

            if (_candidate is null)
            {
                _content.Clear();
                _content.Add(Ui.TopBar(AppStrings.PlanTitle, async () => await Navigation.PopAsync()));
                _content.Add(Ui.Label(AppStrings.CandidateNotFound, 14, color: "Error"));
                return;
            }

            _showPlan = !string.IsNullOrWhiteSpace(_candidate.PdfUrl);
            Draw();
        }
        catch (Exception exception)
        {
            if (exception is SessionExpiredException) return;
            _content.Clear();
            _content.Add(Ui.TopBar(AppStrings.PlanTitle, async () => await Navigation.PopAsync()));
            _content.Add(Ui.Label(WahlMiraiApi.MapNetworkMessage(exception), 14, color: "Error"));
        }
    }

    private static void CleanupStaleCache()
    {
        try
        {
            var cutoff = DateTime.UtcNow.AddHours(-6);
            foreach (var file in Directory.EnumerateFiles(FileSystem.CacheDirectory, "plan_*"))
            {
                if (File.GetLastWriteTimeUtc(file) < cutoff)
                    File.Delete(file);
            }
        }
        catch (IOException) { }
    }

    private void Draw()
    {
        var candidate = _candidate!;
        var item = _item!;
        _content.Clear();
        _content.Add(Ui.TopBar(AppStrings.PlanTitle, async () => await Navigation.PopAsync()));

        if (App.Api.LastReadWasFromCache)
        {
            _content.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    Ui.Label(AppStrings.OfflineDetailTitle, 13, true, "Error"),
                    Ui.Label(AppStrings.OfflinePlanBody, 12, color: "TextSecondary")
                }
            }, new Thickness(12)));
        }

        // 1. Header Hero del Candidato
        var nameLabel = Ui.Label(candidate.Name, 24, true);
        nameLabel.HorizontalTextAlignment = TextAlignment.Center;
        var metaLabel = Ui.Label(AppStrings.PlanCandidateMeta(candidate.Number, candidate.Grade), 14, true, "AccentText");
        metaLabel.HorizontalTextAlignment = TextAlignment.Center;

        var hero = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(0, 8, 0, 4),
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.CandidateAvatar(candidate, 96, circular: true),
                new BoxView { HeightRequest = 6, Color = Colors.Transparent },
                nameLabel,
                metaLabel
            }
        };

        if (!string.IsNullOrWhiteSpace(candidate.Slogan))
        {
            var sloganText = Ui.Label($"“{candidate.Slogan}”", 14, true, "TextSecondary");
            sloganText.HorizontalTextAlignment = TextAlignment.Center;
            var sloganPill = new Border
            {
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Padding = new Thickness(18, 10),
                Margin = new Thickness(0, 4, 0, 0),
                Content = sloganText
            };
            sloganPill.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
            sloganPill.SetDynamicResource(Border.StrokeProperty, "BorderColor");
            hero.Add(sloganPill);
        }
        _content.Add(hero);

        // 2. Tarjeta de Plan de Gobierno (PDF)
        var pdfBadge = new Border
        {
            WidthRequest = 42,
            HeightRequest = 42,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 21 },
            Content = Icons.Create(Icons.Pdf, 22, "Error")
        };
        pdfBadge.SetDynamicResource(VisualElement.BackgroundColorProperty, "ErrorBackground");

        var pdfSubtitle = _documentPages.Count > 0 && _isUploadedDocument
            ? AppStrings.PdfUploadedSubtitle(_documentPages.Count)
            : _documentPages.Count > 0
                ? AppStrings.PdfSummarySubtitle(_documentPages.Count)
                : !string.IsNullOrWhiteSpace(candidate.PdfUrl)
                    ? AppStrings.PdfOfficialSubtitle
                    : AppStrings.PdfDefaultFileName;

        var pdfHeader = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 12
        };
        pdfHeader.Add(pdfBadge, 0, 0);
        pdfHeader.Add(new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Label(AppStrings.PdfCardTitle, 15, true, "AccentText"), Ui.Label(pdfSubtitle, 12, color: "TextSecondary") }
        }, 1, 0);
        pdfHeader.Add(Icons.Create(_showPlan ? Icons.ChevronUp : Icons.OpenInNew, 20, "AccentText"), 2, 0);

        var toggle = Ui.IconActionButton(
            _showPlan ? Icons.EyeClosed : Icons.EyeOpen,
            _showPlan ? AppStrings.HidePdf : AppStrings.ShowPdf,
            () =>
            {
                _showPlan = !_showPlan;
                Draw();
                return Task.CompletedTask;
            },
            backgroundKey: "Transparent",
            foregroundKey: "AccentText",
            height: 44,
            fontSize: 14,
            borderKey: "Primary");

        var pdfCardContent = new VerticalStackLayout { Spacing = 12 };
        pdfCardContent.Add(pdfHeader);
        pdfCardContent.Add(toggle);

        if (_showPlan)
        {
            if (_loadingDocument)
            {
                var loadingBox = new Border
                {
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    HeightRequest = 100,
                    Content = new HorizontalStackLayout
                    {
                        Spacing = 10,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center,
                        Children =
                        {
                            new ActivityIndicator { IsRunning = true }.WithDynamicColor(),
                            Ui.Label(AppStrings.LoadingPdf, 14, color: "TextSecondary").WithAlignment(LayoutOptions.Center, LayoutOptions.Center)
                        }
                    }
                };
                loadingBox.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
                pdfCardContent.Add(loadingBox);
            }
            else if (_documentError is not null)
            {
                var errRow = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
                    ColumnSpacing = 10
                };
                errRow.Add(Icons.Create(Icons.Warning, 20, "Error"), 0, 0);
                errRow.Add(Ui.Label(_documentError, 13, true, "Error"), 1, 0);

                var errBox = new Border
                {
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    Padding = new Thickness(14),
                    Content = new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            errRow,
                            Ui.Button(AppStrings.Retry, async () =>
                            {
                                _documentError = null;
                                _documentPages.Clear();
                                await LoadDocumentPreviewAsync();
                            }, primary: false)
                        }
                    }
                };
                errBox.SetDynamicResource(VisualElement.BackgroundColorProperty, "ErrorBackground");
                pdfCardContent.Add(errBox);
            }
            else if (_documentPages.Count > 0)
            {
                var pagesStack = new VerticalStackLayout { Spacing = 12 };
                foreach (var pageBytes in _documentPages)
                {
                    pagesStack.Add(new Border
                    {
                        StrokeThickness = 0,
                        StrokeShape = new RoundRectangle { CornerRadius = 8 },
                        Padding = 0,
                        Content = new Image
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(pageBytes)),
                            Aspect = Aspect.AspectFit,
                            HorizontalOptions = LayoutOptions.Fill
                        }
                    });
                }

                var pagesContainer = new Border
                {
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    Padding = new Thickness(12),
                    Content = pagesStack
                };
                pagesContainer.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceLow");
                pdfCardContent.Add(pagesContainer);
            }

            pdfCardContent.Add(Ui.IconActionButton(
                Icons.OpenInNew,
                string.IsNullOrWhiteSpace(candidate.PdfUrl) ? AppStrings.OpenGeneratedPdf : AppStrings.OpenOfficialDoc,
                OpenDocumentAsync,
                backgroundKey: "PrimaryContainer",
                height: 46));
        }

        var pdfCard = Ui.Card(pdfCardContent, new Thickness(18));
        var headerTap = new TapGestureRecognizer();
        headerTap.Tapped += (_, _) =>
        {
            _showPlan = !_showPlan;
            Draw();
        };
        pdfHeader.GestureRecognizers.Add(headerTap);
        _content.Add(pdfCard);

        // 3. Sección de Propuestas de Gobierno
        var hasSummary = !string.IsNullOrWhiteSpace(candidate.Summary);
        var hasProposals = candidate.Proposals.Count > 0;

        if (hasSummary || hasProposals)
        {
            _content.Add(Ui.Label(AppStrings.ProposalsHeader, 18, true).WithMargin(0, 6, 0, 0));

            if (hasSummary)
            {
                _content.Add(Ui.Card(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children = { Ui.Label(AppStrings.ProposalSummaryTitle, 14, true), Ui.Label(candidate.Summary, 13, color: "TextSecondary") }
                }));
            }

            foreach (var (proposal, index) in candidate.Proposals.Select((proposal, index) => (proposal, index)))
            {
                var badge = new Border
                {
                    WidthRequest = 30,
                    HeightRequest = 30,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 15 },
                    VerticalOptions = LayoutOptions.Start,
                    Content = new Label
                    {
                        Text = (index + 1).ToString(),
                        TextColor = Colors.White,
                        FontSize = 14,
                        FontFamily = "OpenSansSemibold",
                        HorizontalTextAlignment = TextAlignment.Center,
                        VerticalTextAlignment = TextAlignment.Center
                    }
                }.WithDynamicBackground("PrimaryContainer");

                var row = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
                    ColumnSpacing = 14
                };
                row.Add(badge, 0, 0);
                row.Add(Ui.Label(proposal.Text, 14), 1, 0);
                _content.Add(Ui.Card(row, new Thickness(16), 14));
            }
        }
        else if (!string.IsNullOrWhiteSpace(candidate.PdfUrl))
        {
            _content.Add(Ui.Card(
                Ui.Label(AppStrings.NoWrittenProposalsNotice, 13, color: "TextSecondary"),
                new Thickness(14), 14));
        }

        // 4. Barra inferior fija para votar por el candidato
        _bottomBarHost.Clear();
        if (!item.HasVoted && item.Status == "ACTIVA" && !App.Api.LastReadWasFromCache)
        {
            var voteBtn = Ui.IconActionButton(
                Icons.HowToVote,
                AppStrings.VoteForCandidate(candidate.Name),
                async () =>
                {
                    var detailPage = Navigation.NavigationStack
                        .OfType<VotingDetailPage>()
                        .LastOrDefault();
                    if (detailPage is not null)
                    {
                        detailPage.PreselectCandidate(candidate.Id);
                        await Navigation.PopAsync();
                    }
                    else
                    {
                        await Navigation.PushAsync(new VotingDetailPage(item.Id, candidate.Id));
                    }
                },
                backgroundKey: "PrimaryContainer",
                height: 52,
                fontSize: 16);

            var bar = new Border
            {
                StrokeThickness = 1,
                Padding = new Thickness(20, 12),
                Content = voteBtn
            };
            bar.SetDynamicResource(VisualElement.BackgroundColorProperty, "CardBackground");
            bar.SetDynamicResource(Border.StrokeProperty, "BorderColor");
            _bottomBarHost.Add(bar);
        }

        if (_showPlan && !_loadingDocument && _documentPages.Count == 0 && _documentError is null)
            _ = LoadDocumentPreviewAsync();
    }

    private async Task EnsureDocumentFileAsync()
    {
        if (_documentPath is not null && File.Exists(_documentPath))
            return;

        var candidate = _candidate!;
        byte[] bytes;
        if (!string.IsNullOrWhiteSpace(candidate.PdfUrl))
        {
            bytes = await App.Api.DownloadAsync(candidate.PdfUrl);
            _isUploadedDocument = true;
        }
        else
        {
            bytes = CandidatePlanPdf.Create(candidate);
            _isUploadedDocument = false;
        }

        var extension = GetDocumentExtension(bytes);
        var safeId = string.Concat(candidate.Id.Where(char.IsLetterOrDigit));
        if (string.IsNullOrEmpty(safeId)) safeId = "doc";
        _documentPath = System.IO.Path.Combine(FileSystem.CacheDirectory, $"plan_{safeId}_{AppStrings.CurrentLanguage}{extension}");
        await File.WriteAllBytesAsync(_documentPath, bytes);
    }

    private async Task LoadDocumentPreviewAsync()
    {
        _loadingDocument = true;
        Draw();

        try
        {
            await EnsureDocumentFileAsync();
            var extension = System.IO.Path.GetExtension(_documentPath!);

            if (extension is ".png" or ".jpg" or ".webp")
            {
                _documentPages.Add(await File.ReadAllBytesAsync(_documentPath!));
            }
            else
            {
#if ANDROID
                var pages = await Task.Run(() => Platforms.Android.PdfPageRenderer.Render(_documentPath!));
                _documentPages.AddRange(pages);
                if (pages.Count == 0)
                    _documentError = AppStrings.PdfNoPages;
#else
                _documentError = AppStrings.PdfPreviewAndroidOnly;
#endif
            }
        }
        catch (Exception exception)
        {
            _documentError = exception is SessionExpiredException
                ? AppStrings.SessionExpiredDuringDocument
                : WahlMiraiApi.MapNetworkMessage(exception);
        }
        finally
        {
            _loadingDocument = false;
            Draw();
        }
    }

    private async Task OpenDocumentAsync()
    {
        try
        {
            await EnsureDocumentFileAsync();
            await Launcher.OpenAsync(new OpenFileRequest(AppStrings.PlanTitle, new ReadOnlyFile(_documentPath!)));
        }
        catch (Exception exception)
        {
            if (exception is SessionExpiredException) return;
            await AppFlow.ShowErrorAsync(this, exception);
        }
    }

    private static string GetDocumentExtension(byte[] bytes)
    {
        if (bytes.Length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46)
            return ".pdf";
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4e && bytes[3] == 0x47)
            return ".png";
        if (bytes.Length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff)
            return ".jpg";
        if (bytes.Length >= 12 && bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F'
            && bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P')
            return ".webp";
        throw new InvalidOperationException(AppStrings.UnsupportedDocumentFormat);
    }
}

internal static class ActivityIndicatorExtensions
{
    public static ActivityIndicator WithDynamicColor(this ActivityIndicator indicator)
    {
        indicator.SetDynamicResource(ActivityIndicator.ColorProperty, "Primary");
        return indicator;
    }
}
