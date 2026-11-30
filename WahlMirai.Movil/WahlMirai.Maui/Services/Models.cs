using System.Text.Json.Serialization;

namespace WahlMirai.Maui.Services;

// Modelo de dominio que representa la información de perfil del usuario
public sealed record UserData(
    string Documento = "",
    string Nombre = "",
    string Grado = "",
    string Rol = "",
    string Status = "ACTIVO");

// Estructura DTO para la solicitud de inicio de sesión hacia la API REST
public sealed class LoginRequest
{
    [JsonPropertyName("document")]
    public string Document { get; set; } = "";

    [JsonPropertyName("password")]
    public string Password { get; set; } = "";
}

// Estructura DTO para la respuesta del servidor tras autenticación exitosa
public sealed class LoginResponse
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

    [JsonPropertyName("expiresAt")]
    public string ExpiresAt { get; set; } = "";

    [JsonPropertyName("user")]
    public UserDto User { get; set; } = new();
}

// Estructura DTO que mapea los campos de usuario retornados por el backend
public sealed class UserDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("documento")]
    public string Documento { get; set; } = "";

    [JsonPropertyName("nombre")]
    public string Nombre { get; set; } = "";

    [JsonPropertyName("grado")]
    public string Grado { get; set; } = "";

    [JsonPropertyName("rol")]
    public string Rol { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ACTIVO";

    public UserData ToDomain() => new(Documento, Nombre, Grado, Rol, Status);
}

// Modelo que representa un candidato dentro de una votación
public sealed class Candidate
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("number")] public string Number { get; set; } = "00";
    [JsonPropertyName("grade")] public string Grade { get; set; } = "General";
    [JsonPropertyName("slogan")] public string Slogan { get; set; } = "";
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";
    [JsonPropertyName("proposals")] public List<Proposal> Proposals { get; set; } = [];
    [JsonPropertyName("photoUrl")] public string? PhotoUrl { get; set; }
    [JsonPropertyName("pdfUrl")] public string? PdfUrl { get; set; }
    [JsonPropertyName("isWhiteVote")] public bool IsWhiteVote { get; set; }
    [JsonPropertyName("status")] public string Status { get; set; } = "APROBADO";
    [JsonPropertyName("votes")] public int Votes { get; set; }
    [JsonPropertyName("percentage")] public float Percentage { get; set; }
}

// Modelo de una propuesta específica de candidato
public sealed class Proposal
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("text")] public string Text { get; set; } = "";
}

// Resumen de escrutinio y ganador definitivo / empate técnico (RN-17)
public sealed record ElectionWinnerSummary(
    int TotalVotes,
    Candidate? TopCandidate,
    Candidate? Winner,
    bool IsTie,
    bool IsAbsoluteMajority,
    bool IsFinalized);

// Modelo principal para un proceso o evento de votación en la app
public sealed class VotingItem
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("electionType")] public string ElectionType { get; set; } = "PERSONAS";
    [JsonPropertyName("registrationStartDate")] public long RegistrationStartDate { get; set; }
    [JsonPropertyName("registrationEndDate")] public long RegistrationEndDate { get; set; }
    [JsonPropertyName("proposalsStartDate")] public long ProposalsStartDate { get; set; }
    [JsonPropertyName("proposalsEndDate")] public long ProposalsEndDate { get; set; }
    [JsonPropertyName("votingStartDate")] public long VotingStartDate { get; set; }
    [JsonPropertyName("votingEndDate")] public long VotingEndDate { get; set; }
    [JsonPropertyName("hasVoted")] public bool HasVoted { get; set; }
    [JsonPropertyName("status")] public string ServerStatus { get; set; } = "PROGRAMADA";
    [JsonPropertyName("candidates")] public List<Candidate> Candidates { get; set; } = [];

    // Propiedad calculada para determinar el estado de la votación
    [JsonIgnore]
    public string Status => !string.IsNullOrWhiteSpace(ServerStatus)
        && Enum.TryParse<VotingStatus>(ServerStatus, true, out var status)
            ? status.ToString()
            : GetStatusFromDates();

    // Suma del total de votos emitidos hasta el momento
    [JsonIgnore]
    public int TotalVotes => Candidates.Sum(candidate => candidate.Votes);

    // Calcula el resumen completo de ganador, empate técnico y mayoría absoluta
    public ElectionWinnerSummary GetWinnerSummary()
    {
        var totalVotes = TotalVotes;
        var sorted = Candidates.OrderByDescending(candidate => candidate.Votes).ToList();
        var top = sorted.FirstOrDefault();
        var second = sorted.Skip(1).FirstOrDefault();
        var isFinalized = Status == nameof(VotingStatus.FINALIZADA);
        var isTie = isFinalized && top is not null && second is not null
            && top.Votes == second.Votes && top.Votes > 0;
        var winner = isFinalized && top is not null && totalVotes > 0 && !isTie ? top : null;
        var threshold = (totalVotes / 2) + 1;
        var isAbsoluteMajority = winner is not null && winner.Votes >= threshold;

        return new ElectionWinnerSummary(
            TotalVotes: totalVotes,
            TopCandidate: top,
            Winner: winner,
            IsTie: isTie,
            IsAbsoluteMajority: isAbsoluteMajority,
            IsFinalized: isFinalized);
    }

    // Determina el candidato ganador en caso de elección finalizada
    [JsonIgnore]
    public Candidate? Winner => GetWinnerSummary().Winner;

    // Indica si existe un empate en el primer lugar
    [JsonIgnore]
    public bool IsTie => GetWinnerSummary().IsTie;

    // Cadena con el tiempo restante o la fecha de cierre formateada para la interfaz
    [JsonIgnore]
    public string TimeDisplay => AppStrings.FormatTimeDisplay(this);

    private string GetStatusFromDates()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (now < RegistrationStartDate) return nameof(VotingStatus.PROGRAMADA);
        if (now <= RegistrationEndDate) return nameof(VotingStatus.INSCRIPCION);
        if (now <= ProposalsEndDate) return nameof(VotingStatus.PROPUESTAS);
        if (now <= VotingEndDate) return nameof(VotingStatus.ACTIVA);
        return nameof(VotingStatus.FINALIZADA);
    }
}

// Estados posibles de un evento electoral
public enum VotingStatus
{
    PROGRAMADA, INSCRIPCION, PROPUESTAS, ACTIVA, FINALIZADA, ELIMINADO
}

// Solicitud para registrar un voto
public sealed class VoteRequest
{
    [JsonPropertyName("eventId")] public int EventId { get; set; }
    [JsonPropertyName("candidateId")] public int CandidateId { get; set; }
}

// Respuesta recibida tras enviar un voto
public sealed class VoteResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("message")] public string Message { get; set; } = "";
}

// Estructura genérica para procesar mensajes de error del servidor
public sealed class ErrorResponse
{
    [JsonPropertyName("message")] public string? Message { get; set; }
    [JsonPropertyName("code")] public string? Code { get; set; }
}
