// ============================================================================
// Módulo: M03 — Gestión de Elecciones, Cargos y Etapas
// Autor del módulo: Camilo Camelo
// Descripción: Implementación de la lógica de negocio para crear, editar y
//              transicionar automáticamente las etapas electorales (RN-12, RN-7.2).
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WahlMirai.Web.Models;

namespace WahlMirai.Web.Services;

/// <summary>
/// Servicio principal de administración de elecciones estudiantiles, control de ventanas
/// cronológicas contiguas y generación automática de voto en blanco.
/// </summary>
public class EventService : IEventService
{
    private readonly WahlMiraiDbContext _context;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Inicializa el servicio de eventos con acceso a BD, auditoría y reloj inyectable.
    /// </summary>
    public EventService(WahlMiraiDbContext context, IAuditService auditService, TimeProvider? timeProvider = null)
    {
        _context = context;
        _auditService = auditService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Recupera todas las elecciones vigentes sincronizando su estado actual antes de retornar.
    /// </summary>
    public async Task<List<VotingEvent>> GetEventsAsync()
    {
        var events = await _context.VotingEvents
            .Where(e => e.Status != "ELIMINADO")
            .Include(e => e.Candidates)
            .Include(e => e.EventGrades).ThenInclude(eg => eg.Grade)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
            
        await UpdateEventStatusesAsync(events);
        return events;
    }

    /// <summary>
    /// Consulta una elección puntual con sus candidatos activos, propuestas y grados habilitados.
    /// </summary>
    public async Task<VotingEvent?> GetEventByIdAsync(uint id)
    {
        var ev = await _context.VotingEvents
            .Include(e => e.Candidates.Where(c => c.Status != "RECHAZADO"))
                .ThenInclude(c => c.CandidateProposals)
            .Include(e => e.Candidates)
                .ThenInclude(c => c.Voter)
            .Include(e => e.EventGrades)
                .ThenInclude(eg => eg.Grade)
            .FirstOrDefaultAsync(e => e.Id == id && e.Status != "ELIMINADO");
            
        if (ev != null)
        {
            await UpdateEventStatusesAsync(new[] { ev });
        }
        return ev;
    }

    /// <summary>
    /// Valida ventanas de etapa, verifica exclusividad de cargo activo, crea la elección
    /// y genera automáticamente la casilla institucional de Voto en Blanco.
    /// </summary>
    public async Task<VotingEvent> CreateEventAsync(VotingEvent newEvent, List<byte> gradeIds, string clientIp)
    {
        if (newEvent.ElectionType != "PERSONAS")
        {
            throw new ArgumentException("Solo se admiten procesos electorales de tipo PERSONAS (RF-M03-01).");
        }

        ValidateStageWindows(newEvent, isNew: true, _timeProvider.GetLocalNow().DateTime);

        if (newEvent.ElectionType == "PERSONAS")
        {
            // Impide abrir dos votaciones simultáneas para el mismo cargo electoral.
            var nowTime = _timeProvider.GetLocalNow().DateTime;
            var activeEvents = await _context.VotingEvents
                .Include(e => e.Position)
                .Where(e => e.PositionId == newEvent.PositionId &&
                            e.ElectionType == "PERSONAS" &&
                            e.Status != "ELIMINADO")
                .ToListAsync();

            var activeEvent = activeEvents.FirstOrDefault(e => CalculateStatus(e, nowTime) != "FINALIZADA");
            if (activeEvent != null)
            {
                var posName = activeEvent.Position?.Name ?? "el cargo seleccionado";
                throw new InvalidOperationException($"Solo puede estar activa una votación por cargo. Ya existe un proceso electoral en curso para el cargo '{posName}'.");
            }
        }

        newEvent.Status = CalculateStatus(newEvent, _timeProvider.GetLocalNow().DateTime);
        newEvent.CreatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        _context.VotingEvents.Add(newEvent);
        await _context.SaveChangesAsync();

        // Sync event_grades
        if (gradeIds != null && gradeIds.Any())
        {
            var eventGrades = gradeIds.Select(gid => new EventGrade { VotingEventId = newEvent.Id, GradeId = gid }).ToList();
            _context.EventGrades.AddRange(eventGrades);
        }

        // Voto en blanco autogenerado SOLO para tipo PERSONAS
        if (newEvent.ElectionType == "PERSONAS")
        {
            var blankVote = new Candidate
            {
                VotingEventId = newEvent.Id,
                Name = "Voto en Blanco",
                IsBlankVote = true,
                Status = "APROBADO",
                EnrolledAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            _context.Candidates.Add(blankVote);
        }

        await _context.SaveChangesAsync();

        await _auditService.LogAsync("EVENT_CREATED", (int)newEvent.CreatedByVoterId, "voting_events", (int)newEvent.Id, null, null, null, null, clientIp);
        
        return newEvent;
    }

    /// <summary>
    /// Actualiza fechas, descripción y grados de una elección mientras no se encuentre FINALIZADA.
    /// </summary>
    public async Task<VotingEvent?> UpdateEventAsync(VotingEvent updatedEvent, List<byte> gradeIds, string clientIp)
    {
        var existing = await _context.VotingEvents
            .Include(e => e.EventGrades)
            .FirstOrDefaultAsync(e => e.Id == updatedEvent.Id && e.Status != "ELIMINADO");

        if (existing == null) return null;

        var currentStatus = CalculateStatus(existing, _timeProvider.GetLocalNow().DateTime);
        if (existing.Status == "FINALIZADA" || currentStatus == "FINALIZADA")
        {
            throw new InvalidOperationException("No se puede editar un proceso electoral en estado FINALIZADA. La elección es de solo lectura (RN-7.2).");
        }

        if (currentStatus == "ACTIVA" && existing.EventGrades.Count > 0)
        {
            var existingGrades = existing.EventGrades.Select(g => g.GradeId).OrderBy(x => x).ToList();
            var incomingGrades = (gradeIds ?? new List<byte>()).OrderBy(x => x).ToList();
            if (!existingGrades.SequenceEqual(incomingGrades))
            {
                throw new InvalidOperationException("No se pueden modificar los grados habilitados mientras la votación está ACTIVA.");
            }
        }

        if (updatedEvent.ElectionType != "PERSONAS" && existing.ElectionType == "PERSONAS")
        {
            throw new ArgumentException("Solo se admiten procesos electorales de tipo PERSONAS (RF-M03-01).");
        }

        ValidateStageWindows(updatedEvent, isNew: false, _timeProvider.GetLocalNow().DateTime);

        if (updatedEvent.ElectionType == "PERSONAS")
        {
            var nowTime = _timeProvider.GetLocalNow().DateTime;
            var activeEvents = await _context.VotingEvents
                .Include(e => e.Position)
                .Where(e => e.PositionId == updatedEvent.PositionId &&
                            e.ElectionType == "PERSONAS" &&
                            e.Status != "ELIMINADO" &&
                            e.Id != updatedEvent.Id)
                .ToListAsync();

            var activeEvent = activeEvents.FirstOrDefault(e => CalculateStatus(e, nowTime) != "FINALIZADA");
            if (activeEvent != null)
            {
                var posName = activeEvent.Position?.Name ?? "el cargo seleccionado";
                throw new InvalidOperationException($"Solo puede estar activa una votación por cargo. Ya existe un proceso electoral en curso para el cargo '{posName}'.");
            }
        }

        var oldValues = $"Title:{existing.Title}, RegStart:{existing.RegistrationStartDate}, VotEnd:{existing.VotingEndDate}";

        existing.Title = updatedEvent.Title;
        existing.Description = updatedEvent.Description;
        
        existing.RegistrationStartDate = updatedEvent.RegistrationStartDate;
        existing.RegistrationStartTime = updatedEvent.RegistrationStartTime;
        existing.RegistrationEndDate = updatedEvent.RegistrationEndDate;
        existing.RegistrationEndTime = updatedEvent.RegistrationEndTime;

        existing.ProposalsStartDate = updatedEvent.ProposalsStartDate;
        existing.ProposalsStartTime = updatedEvent.ProposalsStartTime;
        existing.ProposalsEndDate = updatedEvent.ProposalsEndDate;
        existing.ProposalsEndTime = updatedEvent.ProposalsEndTime;

        existing.VotingStartDate = updatedEvent.VotingStartDate;
        existing.VotingStartTime = updatedEvent.VotingStartTime;
        existing.VotingEndDate = updatedEvent.VotingEndDate;
        existing.VotingEndTime = updatedEvent.VotingEndTime;

        existing.Status = CalculateStatus(existing, _timeProvider.GetLocalNow().DateTime);
        
        // Sync grades
        if (gradeIds != null)
        {
            _context.EventGrades.RemoveRange(existing.EventGrades);
            var newGrades = gradeIds.Select(gid => new EventGrade { VotingEventId = existing.Id, GradeId = gid }).ToList();
            _context.EventGrades.AddRange(newGrades);
        }

        await _context.SaveChangesAsync();

        await _auditService.LogAsync("EVENT_UPDATED", (int)updatedEvent.CreatedByVoterId, "voting_events", (int)existing.Id, null, oldValues, $"Title:{existing.Title}, RegStart:{existing.RegistrationStartDate}, VotEnd:{existing.VotingEndDate}", null, clientIp);

        return existing;
    }

    /// <summary>
    /// Marca la elección como ELIMINADO (borrado lógico RN-7.1) y asienta auditoría.
    /// </summary>
    public async Task<bool> SoftDeleteEventAsync(uint id, string clientIp, int? adminUserId = null)
    {
        var ev = await _context.VotingEvents.FindAsync(id);
        if (ev == null || ev.Status == "ELIMINADO") return false;

        ev.Status = "ELIMINADO";
        ev.DeletedAt = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("EVENT_DELETED", adminUserId, "voting_events", (int)id, "status", "PROGRAMADA/ACTIVA/FINALIZADA", "ELIMINADO", null, clientIp);
        
        return true;
    }

    /// <summary>
    /// Registra un candidato directamente (validando grado 11 si el cargo es Personero).
    /// </summary>
    public async Task<Candidate> AddCandidateAsync(uint eventId, uint voterId, string? slogan, string? photoUrl, string clientIp)
    {
        var ev = await _context.VotingEvents
            .Include(e => e.Position)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev == null || ev.Status != "PROGRAMADA")
            throw new InvalidOperationException("Solo se pueden añadir candidatos cuando el evento está en estado PROGRAMADA.");

        if (ev.ElectionType != "PERSONAS")
            throw new InvalidOperationException("Este método solo es válido para elecciones de tipo PERSONAS.");

        var voter = await _context.Voters.Include(v => v.Grade).FirstOrDefaultAsync(v => v.Id == voterId);
        if (voter == null || voter.Status != "ACTIVO")
            throw new InvalidOperationException("El elector no existe o no está ACTIVO.");

        if (ev.Position != null && ev.Position.Name.Contains("personero", StringComparison.OrdinalIgnoreCase))
        {
            bool isGrade11 = voter.Grade != null && (voter.Grade.IsLastGrade || voter.Grade.Name.Contains("11"));
            if (!isGrade11)
            {
                throw new InvalidOperationException("A las elecciones de personero solo pueden aspirar e inscribirse los estudiantes de grado 11.");
            }
        }

        var candidate = new Candidate
        {
            VotingEventId = eventId,
            VoterId = voterId,
            Name = voter.FullName,
            Slogan = slogan,
            PhotoUrl = photoUrl,
            Status = "APROBADO",
            IsBlankVote = false,
            EnrolledAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        _context.Candidates.Add(candidate);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync("CANDIDATE_ADDED", null, "candidates", (int)candidate.Id, null, null, $"VoterId: {voterId}", null, clientIp);

        return candidate;
    }

    public async Task<Candidate> AddProposalOptionAsync(uint eventId, string name, string? slogan, string? photoUrl, string clientIp)
    {
        var ev = await _context.VotingEvents.FindAsync(eventId);
        if (ev == null || ev.Status != "PROGRAMADA")
            throw new InvalidOperationException("Solo se pueden añadir opciones cuando el evento está en estado PROGRAMADA.");
        
        if (ev.ElectionType != "TEMAS")
            throw new InvalidOperationException("Este método solo es válido para elecciones de tipo TEMAS.");

        var candidate = new Candidate
        {
            VotingEventId = eventId,
            VoterId = null,
            Name = name,
            Slogan = slogan,
            PhotoUrl = photoUrl,
            Status = "APROBADO",
            IsBlankVote = false,
            EnrolledAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        _context.Candidates.Add(candidate);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync("PROPOSAL_OPTION_ADDED", null, "candidates", (int)candidate.Id, null, null, $"Name: {name}", null, clientIp);

        return candidate;
    }

    public async Task<List<VoterSearchResultDto>> SearchVoterAsync(string term)
    {
        if (string.IsNullOrWhiteSpace(term)) return new List<VoterSearchResultDto>();

        var query = _context.Voters
            .Include(v => v.Grade)
            .Where(v => v.Status == "ACTIVO" && v.RoleId == Roles.Elector);

        string termLower = term.ToLower();
        string hashedDoc = ComputeSha256Hash(term);

        var matches = await query.Where(v => v.FullName.ToLower().Contains(termLower) || v.DocumentHash == hashedDoc)
            .Take(10)
            .ToListAsync();

        return matches.Select(v => new VoterSearchResultDto
        {
            Id = v.Id,
            FullName = v.FullName,
            Documento = DecryptDocument(v.EncryptedDocument),
            GradeName = v.Grade?.Name ?? "N/A"
        }).ToList();
    }
    
    private string DecryptDocument(string encryptedDocument)
    {
        if (string.IsNullOrEmpty(encryptedDocument)) return "";
        if (encryptedDocument.StartsWith("PENDIENTE_CIFRAR:"))
            return encryptedDocument.Substring(17);
            
        // Simulando descifrado, como especificado, mostramos solo los últimos 4 dígitos o algo legible.
        // Como no tenemos la clave de cifrado aquí, es una simplificación
        if (encryptedDocument.Length > 4)
            return "******" + encryptedDocument.Substring(encryptedDocument.Length - 4);
            
        return encryptedDocument;
    }
    
    private string ComputeSha256Hash(string rawData)
    {
        using (SHA256 sha256Hash = SHA256.Create())
        {
            byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }

    /// <summary>
    /// Valida que las tres etapas (Inscripción, Propuestas y Votación) sean contiguas
    /// y que la votación ocurra dentro de un único día calendario (RN-12).
    /// </summary>
    private static void ValidateStageWindows(VotingEvent ev, bool isNew, DateTime now)
    {
        if (ev.ElectionType != "PERSONAS")
            throw new ArgumentException("Solo se admiten procesos electorales de tipo PERSONAS (RF-M03-01).");

        var regStart = ev.RegistrationStartDate.ToDateTime(ev.RegistrationStartTime);
        var regEnd = ev.RegistrationEndDate.ToDateTime(ev.RegistrationEndTime);
        var propStart = ev.ProposalsStartDate.ToDateTime(ev.ProposalsStartTime);
        var propEnd = ev.ProposalsEndDate.ToDateTime(ev.ProposalsEndTime);
        var votStart = ev.VotingStartDate.ToDateTime(ev.VotingStartTime);
        var votEnd = ev.VotingEndDate.ToDateTime(ev.VotingEndTime);

        // Regla: La votación debe realizarse en un solo día
        if (ev.VotingStartDate != ev.VotingEndDate)
            throw new ArgumentException("La hora y fecha de votación debe ser de un solo día (las fechas de inicio y fin de votación deben ser iguales).");

        if (isNew && regStart < now.AddMinutes(-15))
            throw new ArgumentException("La fecha de inicio de inscripción de candidatos debe ser a partir de la fecha y hora actual.");

        if (regEnd <= regStart)
            throw new ArgumentException("La fecha/hora de fin de inscripción de candidatos debe ser posterior a su inicio.");

        // RN-12: Las tres etapas son estrictamente contiguas: Consulta de Propuestas inicia exactamente cuando finaliza Inscripción
        if (propStart != regEnd)
            throw new ArgumentException("Las etapas deben ser estrictamente contiguas: la consulta de propuestas debe iniciar exactamente cuando finaliza la inscripción de candidatos (RN-12).");

        if (propEnd <= propStart)
            throw new ArgumentException("La fecha/hora de fin de consulta de propuestas debe ser posterior a su inicio.");

        // RN-12: Las tres etapas son estrictamente contiguas: Votación inicia exactamente cuando finaliza Consulta de Propuestas
        if (votStart != propEnd)
            throw new ArgumentException("Las etapas deben ser estrictamente contiguas: la votación debe iniciar exactamente cuando finaliza la consulta de propuestas (RN-12).");

        if (votEnd <= votStart)
            throw new ArgumentException("La fecha/hora de fin de votación debe ser posterior a su inicio.");
    }

    private static int GetStatusRank(string? status) => status switch
    {
        "INSCRIPCION" => 1,
        "PROPUESTAS" => 2,
        "ACTIVA" => 3,
        "FINALIZADA" => 4,
        _ => 0
    };

    /// <summary>
    /// Calcula el estado vigente de la elección comparando la hora actual contra las
    /// ventanas de etapa, garantizando progresión monótona (nunca regresa a PROGRAMADA).
    /// </summary>
    public static string CalculateStatus(VotingEvent ve, DateTime now)
    {
        if (ve.Status == "ELIMINADO") return "ELIMINADO";

        var votEnd = ve.VotingEndDate.ToDateTime(ve.VotingEndTime);
        var votStart = ve.VotingStartDate.ToDateTime(ve.VotingStartTime);
        var propStart = ve.ProposalsStartDate.ToDateTime(ve.ProposalsStartTime);
        var regStart = ve.RegistrationStartDate.ToDateTime(ve.RegistrationStartTime);

        string computed;
        if (now >= votEnd)
            computed = "FINALIZADA";
        else if (now >= votStart)
            computed = "ACTIVA";
        else if (now >= propStart)
            computed = "PROPUESTAS";
        else if (now >= regStart)
            computed = "INSCRIPCION";
        else
            computed = "PROGRAMADA";

        // RN-12: Una elección que ya superó su fecha de inicio de inscripción o cuyo estado ya avanzó
        // a INSCRIPCION, PROPUESTAS, ACTIVA o FINALIZADA nunca regresa a PROGRAMADA.
        int currentRank = GetStatusRank(ve.Status);
        int computedRank = GetStatusRank(computed);

        if (computedRank < currentRank)
        {
            return ve.Status;
        }

        if (computed == "PROGRAMADA" && (now >= regStart || currentRank > 0))
        {
            return ve.Status is "INSCRIPCION" or "PROPUESTAS" or "ACTIVA" or "FINALIZADA"
                ? ve.Status
                : "INSCRIPCION";
        }

        return computed;
    }

    private async Task UpdateEventStatusesAsync(IEnumerable<VotingEvent> events)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        bool hasChanges = false;

        foreach (var ve in events)
        {
            if (ve.Status == "ELIMINADO") continue;

            var calculated = CalculateStatus(ve, now);
            if (ve.Status != calculated)
            {
                ve.Status = calculated;
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await _context.SaveChangesAsync();
        }
    }
}
