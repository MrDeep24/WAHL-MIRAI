using SQLite;

namespace WahlMirai.Maui.Services;

// Entidad SQLite para almacenar el evento de votación en la base de datos local
[Table("voting_events")]
public sealed class CachedVotingEvent
{
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = "";

    [Column("title")]
    public string Title { get; set; } = "";

    [Column("description")]
    public string? Description { get; set; }

    [Column("election_type")]
    public string ElectionType { get; set; } = "PERSONAS";

    [Column("registration_start_date")]
    public long RegistrationStartDate { get; set; }

    [Column("registration_end_date")]
    public long RegistrationEndDate { get; set; }

    [Column("proposals_start_date")]
    public long ProposalsStartDate { get; set; }

    [Column("proposals_end_date")]
    public long ProposalsEndDate { get; set; }

    [Column("voting_start_date")]
    public long VotingStartDate { get; set; }

    [Column("voting_end_date")]
    public long VotingEndDate { get; set; }

    [Column("has_voted")]
    public bool HasVoted { get; set; }

    [Column("status")]
    public string ServerStatus { get; set; } = "PROGRAMADA";

    [Column("cached_at_utc")]
    public long CachedAtUtc { get; set; }
}

// Entidad SQLite para guardar la información de los candidatos localmente
[Table("candidates")]
public sealed class CachedCandidate
{
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = "";

    [Indexed]
    [Column("voting_event_id")]
    public string VotingEventId { get; set; } = "";

    [Column("name")]
    public string Name { get; set; } = "";

    [Column("number")]
    public string Number { get; set; } = "00";

    [Column("grade")]
    public string Grade { get; set; } = "General";

    [Column("slogan")]
    public string Slogan { get; set; } = "";

    [Column("summary")]
    public string Summary { get; set; } = "";

    [Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [Column("government_plan_url")]
    public string? PdfUrl { get; set; }

    [Column("is_blank_vote")]
    public bool IsWhiteVote { get; set; }

    [Column("status")]
    public string Status { get; set; } = "APROBADO";

    [Column("votes")]
    public int Votes { get; set; }

    [Column("percentage")]
    public float Percentage { get; set; }
}

// Entidad SQLite para almacenar las propuestas de cada candidato
[Table("candidate_proposals")]
public sealed class CachedProposal
{
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = "";

    [Indexed]
    [Column("candidate_id")]
    public string CandidateId { get; set; } = "";

    [Column("content")]
    public string Content { get; set; } = "";

    [Column("display_order")]
    public int DisplayOrder { get; set; }
}

// Repositorio de base de datos local (SQLite) para asegurar soporte offline y respuestas rápidas
public sealed class LocalVotingDatabase
{
    private const string DatabaseName = "wahl_mirai.db3";
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    // Inicializa la conexión SQLite y crea las tablas si aún no existen
    public async Task InitializeAsync()
    {
        if (_connection is not null)
            return;

        await _initializeLock.WaitAsync();
        try
        {
            if (_connection is not null)
                return;

            var path = Path.Combine(FileSystem.AppDataDirectory, DatabaseName);
            var connection = new SQLiteAsyncConnection(path);
            await connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
            await connection.CreateTableAsync<CachedVotingEvent>();
            await connection.CreateTableAsync<CachedCandidate>();
            await connection.CreateTableAsync<CachedProposal>();
            _connection = connection;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    // Reemplaza de forma atómica todas las votaciones locales con la información fresca del servidor
    public async Task ReplaceEventsAsync(IReadOnlyCollection<VotingItem> items)
    {
        var connection = await GetConnectionAsync();
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await connection.RunInTransactionAsync(database =>
        {
            database.DeleteAll<CachedProposal>();
            database.DeleteAll<CachedCandidate>();
            database.DeleteAll<CachedVotingEvent>();

            foreach (var item in items)
            {
                database.Insert(ToCachedEvent(item, timestamp));
                foreach (var candidate in item.Candidates)
                {
                    database.Insert(ToCachedCandidate(item.Id, candidate));
                    foreach (var (proposal, index) in candidate.Proposals.Select((value, index) => (value, index)))
                    {
                        database.Insert(new CachedProposal
                        {
                            Id = proposal.Id,
                            CandidateId = candidate.Id,
                            Content = proposal.Text,
                            DisplayOrder = index
                        });
                    }
                }
            }
        });
    }

    // Actualiza los datos de un evento de votación específico
    public async Task ReplaceEventAsync(VotingItem item)
    {
        var connection = await GetConnectionAsync();
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await connection.RunInTransactionAsync(database =>
        {
            var oldCandidates = database.Table<CachedCandidate>()
                .Where(candidate => candidate.VotingEventId == item.Id)
                .ToList();
            foreach (var oldCandidate in oldCandidates)
                database.Table<CachedProposal>()
                    .Where(proposal => proposal.CandidateId == oldCandidate.Id)
                    .Delete();
            database.Table<CachedCandidate>()
                .Where(candidate => candidate.VotingEventId == item.Id)
                .Delete();
            database.Table<CachedVotingEvent>()
                .Where(votingEvent => votingEvent.Id == item.Id)
                .Delete();

            database.Insert(ToCachedEvent(item, timestamp));
            foreach (var candidate in item.Candidates)
            {
                database.Insert(ToCachedCandidate(item.Id, candidate));
                foreach (var (proposal, index) in candidate.Proposals.Select((value, index) => (value, index)))
                {
                    database.Insert(new CachedProposal
                    {
                        Id = proposal.Id,
                        CandidateId = candidate.Id,
                        Content = proposal.Text,
                        DisplayOrder = index
                    });
                }
            }
        });
    }

    // Borra la base de datos local al cerrar sesión
    public async Task ClearAsync()
    {
        var connection = await GetConnectionAsync();
        await connection.RunInTransactionAsync(database =>
        {
            database.DeleteAll<CachedProposal>();
            database.DeleteAll<CachedCandidate>();
            database.DeleteAll<CachedVotingEvent>();
        });
    }

    // Obtiene la lista completa de votaciones guardadas en la base de datos local
    public async Task<IReadOnlyList<VotingItem>> GetEventsAsync()
    {
        var connection = await GetConnectionAsync();
        var events = await connection.Table<CachedVotingEvent>().ToListAsync();
        return await ToDomainItemsAsync(connection, events);
    }

    // Obtiene el detalle de un evento específico guardado localmente
    public async Task<VotingItem?> GetEventAsync(string id)
    {
        var connection = await GetConnectionAsync();
        var votingEvent = await connection.FindAsync<CachedVotingEvent>(id);
        if (votingEvent is null)
            return null;

        var items = await ToDomainItemsAsync(connection, [votingEvent]);
        return items.FirstOrDefault();
    }

    private async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        await InitializeAsync();
        return _connection!;
    }

    private static CachedVotingEvent ToCachedEvent(VotingItem item, long cachedAtUtc) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Description = item.Description,
        ElectionType = item.ElectionType,
        RegistrationStartDate = item.RegistrationStartDate,
        RegistrationEndDate = item.RegistrationEndDate,
        ProposalsStartDate = item.ProposalsStartDate,
        ProposalsEndDate = item.ProposalsEndDate,
        VotingStartDate = item.VotingStartDate,
        VotingEndDate = item.VotingEndDate,
        HasVoted = item.HasVoted,
        ServerStatus = item.ServerStatus,
        CachedAtUtc = cachedAtUtc
    };

    private static CachedCandidate ToCachedCandidate(string eventId, Candidate candidate) => new()
    {
        Id = candidate.Id,
        VotingEventId = eventId,
        Name = candidate.Name,
        Number = candidate.Number,
        Grade = candidate.Grade,
        Slogan = candidate.Slogan,
        Summary = candidate.Summary,
        PhotoUrl = candidate.PhotoUrl,
        PdfUrl = candidate.PdfUrl,
        IsWhiteVote = candidate.IsWhiteVote,
        Status = candidate.Status,
        Votes = candidate.Votes,
        Percentage = candidate.Percentage
    };

    private static async Task<IReadOnlyList<VotingItem>> ToDomainItemsAsync(
        SQLiteAsyncConnection connection,
        IReadOnlyCollection<CachedVotingEvent> events)
    {
        if (events.Count == 0)
            return [];

        var eventIds = events.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var candidates = await connection.Table<CachedCandidate>().ToListAsync();
        var relevantCandidates = candidates.Where(candidate => eventIds.Contains(candidate.VotingEventId)).ToList();
        var proposals = await connection.Table<CachedProposal>().ToListAsync();

        return events.Select(item => new VotingItem
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            ElectionType = item.ElectionType,
            RegistrationStartDate = item.RegistrationStartDate,
            RegistrationEndDate = item.RegistrationEndDate,
            ProposalsStartDate = item.ProposalsStartDate,
            ProposalsEndDate = item.ProposalsEndDate,
            VotingStartDate = item.VotingStartDate,
            VotingEndDate = item.VotingEndDate,
            HasVoted = item.HasVoted,
            ServerStatus = item.ServerStatus,
            Candidates = relevantCandidates
                .Where(candidate => candidate.VotingEventId == item.Id)
                .Select(candidate => new Candidate
                {
                    Id = candidate.Id,
                    Name = candidate.Name,
                    Number = candidate.Number,
                    Grade = candidate.Grade,
                    Slogan = candidate.Slogan,
                    Summary = candidate.Summary,
                    PhotoUrl = candidate.PhotoUrl,
                    PdfUrl = candidate.PdfUrl,
                    IsWhiteVote = candidate.IsWhiteVote,
                    Status = string.IsNullOrWhiteSpace(candidate.Status) ? "APROBADO" : candidate.Status,
                    Votes = candidate.Votes,
                    Percentage = candidate.Percentage,
                    Proposals = proposals
                        .Where(proposal => proposal.CandidateId == candidate.Id)
                        .OrderBy(proposal => proposal.DisplayOrder)
                        .Select(proposal => new Proposal { Id = proposal.Id, Text = proposal.Content })
                        .ToList()
                })
                .ToList()
        }).ToList();
    }
}
