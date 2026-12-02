using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.Json;

namespace WahlMirai.Maui.Services;

public sealed class WahlMiraiApi(HttpClient httpClient, LocalVotingDatabase localDatabase)
{
    public static Uri BaseUri => Uri.TryCreate(Preferences.Default.Get("api_base_url", "https://wahl-mirai.lat/"), UriKind.Absolute, out var configured)
        ? configured
        : new Uri("https://wahl-mirai.lat/");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public event EventHandler? SessionExpired;
    public UserData? CurrentUser { get; private set; }
    public bool LastReadWasFromCache { get; private set; }

    public async Task<UserData> LoginAsync(string document, string password, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(BaseUri, "api/mobile/login"))
        {
            Content = JsonContent.Create(new LoginRequest { Document = document.Trim(), Password = password })
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await CreateApiExceptionAsync(response, response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => AppStrings.InvalidCredentials,
                (HttpStatusCode)429 => AppStrings.TooManyLoginAttempts,
                _ => AppStrings.ServerError((int)response.StatusCode)
            }, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException(AppStrings.EmptyServerResponse);
        await localDatabase.ClearAsync();
        await SecureStorage.Default.SetAsync("wahlmirai_token", result.Token);
        CurrentUser = result.User.ToDomain();
        return CurrentUser;
    }

    public async Task<UserData?> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/mobile/profile", null, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return CurrentUser;

        var dto = await response.Content.ReadFromJsonAsync<UserDto>(JsonOptions, cancellationToken);
        if (dto is not null)
            CurrentUser = dto.ToDomain();
        return CurrentUser;
    }

    public async Task<IReadOnlyList<VotingItem>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        await localDatabase.InitializeAsync();
        try
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Get, "api/mobile/events", null, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw await CreateApiExceptionAsync(response, AppStrings.EventsLoadError((int)response.StatusCode), cancellationToken);
            var items = await response.Content.ReadFromJsonAsync<List<VotingItem>>(JsonOptions, cancellationToken) ?? [];
            await localDatabase.ReplaceEventsAsync(items);
            LastReadWasFromCache = false;
            return items;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (SessionExpiredException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var cachedItems = await localDatabase.GetEventsAsync();
            if (cachedItems.Count > 0)
            {
                LastReadWasFromCache = true;
                return cachedItems;
            }
            LastReadWasFromCache = false;
            throw new InvalidOperationException(MapNetworkMessage(ex), ex);
        }
    }

    public async Task<VotingItem> GetEventAsync(string id, CancellationToken cancellationToken = default)
    {
        await localDatabase.InitializeAsync();
        try
        {
            using var response = await SendAuthorizedAsync(HttpMethod.Get, $"api/mobile/events/{Uri.EscapeDataString(id)}", null, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw await CreateApiExceptionAsync(response, AppStrings.EventLoadError((int)response.StatusCode), cancellationToken);
            var item = await response.Content.ReadFromJsonAsync<VotingItem>(JsonOptions, cancellationToken)
                ?? throw new InvalidOperationException(AppStrings.EventNotFound);
            await localDatabase.ReplaceEventAsync(item);
            LastReadWasFromCache = false;
            return item;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (SessionExpiredException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var cachedItem = await localDatabase.GetEventAsync(id);
            if (cachedItem is not null)
            {
                LastReadWasFromCache = true;
                return cachedItem;
            }
            LastReadWasFromCache = false;
            throw new InvalidOperationException(MapNetworkMessage(ex), ex);
        }
    }

    public async Task<string> CastVoteAsync(string eventId, string candidateId, CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(eventId, out var eventIdNumber))
            throw new InvalidOperationException(AppStrings.InvalidEventId);
        if (!int.TryParse(candidateId, out var candidateIdNumber))
            throw new InvalidOperationException(AppStrings.InvalidCandidateId);

        using var response = await SendAuthorizedAsync(HttpMethod.Post, "api/mobile/vote",
            JsonContent.Create(new VoteRequest { EventId = eventIdNumber, CandidateId = candidateIdNumber }), cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await CreateApiExceptionAsync(response, AppStrings.VoteFailed, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<VoteResponse>(JsonOptions, cancellationToken);
        if (result?.Success != true)
            throw new InvalidOperationException(result?.Message ?? AppStrings.VoteFailed);

        Preferences.Default.Set($"voted_{eventId}", true);
        LastReadWasFromCache = false;

        try
        {
            await GetEventAsync(eventId, cancellationToken);
        }
        catch (SessionExpiredException)
        {
            throw;
        }
        catch (Exception)
        {
            var cachedItem = await localDatabase.GetEventAsync(eventId);
            if (cachedItem is not null)
            {
                cachedItem.HasVoted = true;
                await localDatabase.ReplaceEventAsync(cachedItem);
            }
        }

        return string.IsNullOrWhiteSpace(result.Message)
            ? AppStrings.VoteSuccessDefault
            : result.Message;
    }

    public async Task LogoutAsync()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(await SecureStorage.Default.GetAsync("wahlmirai_token")))
            {
                using var response = await SendAuthorizedAsync(HttpMethod.Post, "api/mobile/logout", null);
            }
        }
        finally
        {
            SecureStorage.Default.Remove("wahlmirai_token");
            CurrentUser = null;
            LastReadWasFromCache = false;
            var cachedEvents = await localDatabase.GetEventsAsync();
            foreach (var ev in cachedEvents)
            {
                Preferences.Default.Remove($"voted_{ev.Id}");
            }
            await localDatabase.ClearAsync();
        }
    }

    public async Task<byte[]> DownloadAsync(string rawUrl, CancellationToken cancellationToken = default)
    {
        var uri = ResolveUrl(rawUrl) ?? throw new InvalidOperationException(AppStrings.InvalidDocumentUrl);
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        var token = await SecureStorage.Default.GetAsync("wahlmirai_token");
        var isApiOrigin = uri.Scheme == BaseUri.Scheme
            && uri.Host.Equals(BaseUri.Host, StringComparison.OrdinalIgnoreCase)
            && uri.Port == BaseUri.Port;
        if (isApiOrigin && !string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && isApiOrigin)
        {
            SecureStorage.Default.Remove("wahlmirai_token");
            SessionExpired?.Invoke(this, EventArgs.Empty);
            throw new SessionExpiredException();
        }
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(AppStrings.DocumentDownloadError((int)response.StatusCode));
        if (response.Content.Headers.ContentLength > 10 * 1024 * 1024)
            throw new InvalidOperationException(AppStrings.PdfSizeLimitExceeded);
        var data = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (data.Length > 10 * 1024 * 1024)
            throw new InvalidOperationException(AppStrings.PdfSizeLimitExceeded);
        return data;
    }

    public static Uri? ResolveUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (Uri.TryCreate(raw, UriKind.Absolute, out var absolute)
            && absolute.Scheme is "http" or "https")
            return absolute;
        return new Uri(BaseUri, raw.TrimStart('/'));
    }

    public static string MapNetworkMessage(Exception exception) => exception switch
    {
        InvalidOperationException invalid => invalid.Message,
        HttpRequestException { InnerException: SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.TryAgain } }
            => AppStrings.HostNotFound(BaseUri),
        HttpRequestException { InnerException: AuthenticationException }
            => AppStrings.SslError,
        HttpRequestException => AppStrings.NetworkError,
        TaskCanceledException => AppStrings.TimeoutError,
        _ => string.IsNullOrWhiteSpace(exception.Message)
            ? AppStrings.UnexpectedCommError
            : exception.Message
    };

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(method, new Uri(BaseUri, path)) { Content = content };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        var token = await SecureStorage.Default.GetAsync("wahlmirai_token");
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            response.Dispose();
            SecureStorage.Default.Remove("wahlmirai_token");
            SessionExpired?.Invoke(this, EventArgs.Empty);
            throw new SessionExpiredException();
        }
        return response;
    }

    private static async Task<Exception> CreateApiExceptionAsync(
        HttpResponseMessage response, string fallback, CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions, cancellationToken);
            if (!string.IsNullOrWhiteSpace(error?.Message))
                return new InvalidOperationException(error.Message);
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }
        return new InvalidOperationException(fallback);
    }
}

public sealed class SessionExpiredException : Exception
{
    public SessionExpiredException() : base(AppStrings.SessionExpiredRuntime) { }
}
