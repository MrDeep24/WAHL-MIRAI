// ============================================================================
// Módulo: M04 — Autopostulación y Revisión de Candidaturas (Administración)
// Autor del módulo: Camilo Camelo
// Descripción: Servicio de revisión administrativa de postulaciones usando
//              la vista vw_pending_candidacies, auditoría y cola de correos.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WahlMirai.Web.Models;

namespace WahlMirai.Web.Services;

/// <summary>
/// Implementa la consulta de candidaturas pendientes/dictaminadas y las acciones de
/// aprobación (con o sin excepción), rechazo (definitivo o subsanable) y retiro.
/// </summary>
public class CandidateReviewService : ICandidateReviewService
{
    private readonly WahlMiraiDbContext _context;
    private readonly IAuditService _auditService;

    /// <summary>
    /// Inicializa el servicio de revisión con el contexto EF Core y auditoría forense.
    /// </summary>
    public CandidateReviewService(WahlMiraiDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    /// <summary>
    /// Lista candidaturas para revisión cruzando los conteos precalculados de <c>vw_pending_candidacies</c>.
    /// </summary>
    public async Task<List<CandidateReviewDetailDto>> GetCandidatesForReviewAsync(uint? eventId, string? status)
    {
        if (_context.Database.IsRelational())
        {
            var query = _context.Candidates
                .Include(c => c.VotingEvent)
                .Include(c => c.Voter).ThenInclude(v => v!.Grade)
                .Include(c => c.CandidacyDocuments)
                .Include(c => c.ReviewedByVoter)
                .Where(c => !c.IsBlankVote)
                .AsQueryable();

            if (eventId.HasValue && eventId.Value > 0)
            {
                query = query.Where(c => c.VotingEventId == eventId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(c => c.Status == status);
            }

            var candidates = await query.OrderByDescending(c => c.EnrolledAt).ToListAsync();

            // Consultar la vista vw_pending_candidacies para obtener los conteos pre-agregados
            var pendingViewQuery = _context.VwPendingCandidacies.AsQueryable();
            if (eventId.HasValue && eventId.Value > 0)
            {
                pendingViewQuery = pendingViewQuery.Where(v => v.VotingEventId == eventId.Value);
            }
            var pendingCounts = await pendingViewQuery.ToDictionaryAsync(v => v.CandidateId);

            // Cargar requisitos para todos los cargos presentes (pendientes y no pendientes)
            // para poder construir la lista de RequirementCheckDto completa en todos los casos
            var allPositionIds = candidates
                .Select(c => c.VotingEvent.PositionId)
                .Distinct()
                .ToList();

            var fallbackRequirements = allPositionIds.Any()
                ? await _context.PositionRequirements
                    .Where(r => allPositionIds.Contains(r.PositionId))
                    .ToListAsync()
                : new List<PositionRequirement>();

            var result = new List<CandidateReviewDetailDto>();
            foreach (var c in candidates)
            {
                if (pendingCounts.TryGetValue(c.Id, out var pView))
                {
                    int mandatoryCount = (int)pView.MandatoryRequirements;
                    int mandatoryUploaded = (int)pView.MandatoryDocumentsUploaded;
                    bool isEligible = mandatoryCount == 0 || mandatoryUploaded >= mandatoryCount;

                    // Construir el detalle de soportes a partir de los documentos ya cargados
                    // (los requisitos detallados se cargan solo para este cargo, si es que existen)
                    var positionRequirements = fallbackRequirements
                        .Where(r => r.PositionId == c.VotingEvent.PositionId)
                        .ToList();

                    var reqChecks = positionRequirements
                        .OrderBy(r => r.DisplayOrder)
                        .Select(req =>
                        {
                            var doc = c.CandidacyDocuments.FirstOrDefault(cd => cd.RequirementId == req.Id);
                            return new RequirementCheckDto
                            {
                                RequirementId = req.Id,
                                Description = req.Description,
                                IsMandatory = req.IsMandatory,
                                IsUploaded = doc != null,
                                FileUrl = doc?.FileUrl,
                                UploadedAt = doc?.UploadedAt
                            };
                        })
                        .ToList();

                    result.Add(new CandidateReviewDetailDto
                    {
                        CandidateId = c.Id,
                        EventId = c.VotingEventId,
                        EventTitle = c.VotingEvent.Title,
                        CandidateName = c.Name,
                        CandidateEmail = c.Voter?.ContactEmail,
                        GradeName = c.Voter?.Grade?.Name ?? "N/A",
                        Slogan = c.Slogan,
                        PhotoUrl = c.PhotoUrl,
                        GovernmentPlanUrl = c.GovernmentPlanUrl,
                        Status = c.Status,
                        IsBlankVote = c.IsBlankVote,
                        ApprovedWithExceptions = c.ApprovedWithExceptions,
                        ExceptionsDetail = c.ExceptionsDetail,
                        RejectionReason = c.RejectionReason,
                        AllowCorrection = c.AllowCorrection,
                        EnrolledAt = c.EnrolledAt,
                        ReviewedByName = c.ReviewedByVoter?.FullName,
                        ReviewedAt = c.ReviewedAt,
                        IsEligible = isEligible,
                        MandatoryCount = mandatoryCount,
                        MandatoryUploadedCount = mandatoryUploaded,
                        Requirements = reqChecks
                    });
                }
                else
                {
                    result.Add(BuildCandidateDto(c, fallbackRequirements.Where(r => r.PositionId == c.VotingEvent.PositionId).ToList()));
                }
            }

            return result;
        }

        var fallbackQuery = _context.Candidates
            .Include(c => c.VotingEvent)
            .Include(c => c.Voter).ThenInclude(v => v!.Grade)
            .Include(c => c.CandidacyDocuments)
            .Include(c => c.ReviewedByVoter)
            .Where(c => !c.IsBlankVote)
            .AsQueryable();

        if (eventId.HasValue && eventId.Value > 0)
        {
            fallbackQuery = fallbackQuery.Where(c => c.VotingEventId == eventId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            fallbackQuery = fallbackQuery.Where(c => c.Status == status);
        }

        var fallbackCandidates = await fallbackQuery.OrderByDescending(c => c.EnrolledAt).ToListAsync();

        var posIds = fallbackCandidates.Select(c => c.VotingEvent.PositionId).Distinct().ToList();
        var requirements = await _context.PositionRequirements
            .Where(r => posIds.Contains(r.PositionId))
            .ToListAsync();

        var fallbackResult = new List<CandidateReviewDetailDto>();
        foreach (var c in fallbackCandidates)
        {
            fallbackResult.Add(BuildCandidateDto(c, requirements.Where(r => r.PositionId == c.VotingEvent.PositionId).ToList()));
        }

        return fallbackResult;
    }

    /// <summary>
    /// Obtiene el detalle completo y checklist documental de una candidatura por su ID.
    /// </summary>
    public async Task<CandidateReviewDetailDto?> GetCandidateReviewDetailAsync(uint candidateId)
    {
        var c = await _context.Candidates
            .Include(c => c.VotingEvent)
            .Include(c => c.Voter).ThenInclude(v => v!.Grade)
            .Include(c => c.CandidacyDocuments)
            .Include(c => c.ReviewedByVoter)
            .FirstOrDefaultAsync(cand => cand.Id == candidateId && !cand.IsBlankVote);

        if (c == null) return null;

        var requirements = await _context.PositionRequirements
            .Where(r => r.PositionId == c.VotingEvent.PositionId)
            .ToListAsync();

        return BuildCandidateDto(c, requirements);
    }

    /// <summary>
    /// Aprueba la candidatura (con o sin excepción RN-10.1), registra auditoría y encola notificación.
    /// </summary>
    public async Task ApproveCandidateAsync(uint candidateId, bool withExceptions, string? exceptionsDetail, uint adminUserId, string clientIp)
    {
        var candidate = await _context.Candidates
            .Include(c => c.Voter)
            .Include(c => c.VotingEvent)
            .FirstOrDefaultAsync(c => c.Id == candidateId);

        if (candidate == null)
            throw new InvalidOperationException("Candidato no encontrado.");

        if (candidate.VotingEvent?.Status == "FINALIZADA")
            throw new InvalidOperationException("No se pueden dictaminar candidaturas de un proceso electoral FINALIZADA (RN-7.2).");

        if (withExceptions && string.IsNullOrWhiteSpace(exceptionsDetail))
            throw new ArgumentException("Al aprobar con excepción, se debe ingresar el detalle justificado.");

        var oldStatus = candidate.Status;

        candidate.Status = "APROBADO";
        candidate.ApprovedWithExceptions = withExceptions;
        candidate.ExceptionsDetail = withExceptions ? exceptionsDetail : null;
        candidate.RejectionReason = null;
        candidate.ReviewedByUserId = adminUserId;
        candidate.ReviewedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Registrar auditoría
        await _auditService.LogAsync(
            "CANDIDACY_APPROVED",
            (int)adminUserId,
            "candidates",
            (int)candidate.Id,
            "status",
            oldStatus,
            "APROBADO",
            withExceptions ? $"Aprobado con excepción: {exceptionsDetail}" : "Aprobación regular sin excepciones",
            clientIp
        );

        // Encolar correo si el candidato está asociado a un elector con correo
        if (candidate.VoterId.HasValue && candidate.Voter != null && !string.IsNullOrEmpty(candidate.Voter.ContactEmail))
        {
            var emailLog = new EmailQueue
            {
                VoterId = candidate.VoterId.Value,
                EmailType = EmailType.CANDIDATURA_APROBADA.ToString(),
                Status = "PENDIENTE",
                Attempts = 0,
                CreatedAt = DateTime.UtcNow
            };
            _context.EmailQueues.Add(emailLog);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Rechaza la candidatura con motivo obligatorio, notifica por correo y habilita subsanación si aplica.
    /// </summary>
    public async Task RejectCandidateAsync(uint candidateId, string rejectionReason, bool allowCorrection, uint adminUserId, string clientIp)
    {
        if (string.IsNullOrWhiteSpace(rejectionReason))
            throw new ArgumentException("Debe proporcionar un motivo obligatorio para el rechazo de la candidatura (RN-10).");

        var candidate = await _context.Candidates
            .Include(c => c.Voter)
            .Include(c => c.VotingEvent)
            .FirstOrDefaultAsync(c => c.Id == candidateId);

        if (candidate == null)
            throw new InvalidOperationException("Candidato no encontrado.");

        if (candidate.VotingEvent?.Status == "FINALIZADA")
            throw new InvalidOperationException("No se pueden dictaminar candidaturas de un proceso electoral FINALIZADA (RN-7.2).");

        var oldStatus = candidate.Status;

        candidate.Status = "RECHAZADO";
        candidate.ApprovedWithExceptions = false;
        candidate.ExceptionsDetail = null;
        candidate.RejectionReason = rejectionReason;
        candidate.AllowCorrection = allowCorrection;
        candidate.ReviewedByUserId = adminUserId;
        candidate.ReviewedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Registrar auditoría
        await _auditService.LogAsync(
            "CANDIDACY_REJECTED",
            (int)adminUserId,
            "candidates",
            (int)candidate.Id,
            "status",
            oldStatus,
            "RECHAZADO",
            $"Motivo rechazo: {rejectionReason}",
            clientIp
        );

        // Encolar correo si el candidato tiene elector asociado
        if (candidate.VoterId.HasValue && candidate.Voter != null && !string.IsNullOrEmpty(candidate.Voter.ContactEmail))
        {
            var emailLog = new EmailQueue
            {
                VoterId = candidate.VoterId.Value,
                EmailType = EmailType.CANDIDATURA_RECHAZADA.ToString(),
                Status = "PENDIENTE",
                Attempts = 0,
                CreatedAt = DateTime.UtcNow
            };
            _context.EmailQueues.Add(emailLog);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Retira de forma definitiva una candidatura previamente aprobada (estado RETIRADO).
    /// </summary>
    public async Task WithdrawCandidateAsync(uint candidateId, string reason, uint adminUserId, string clientIp)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Debe proporcionar un motivo para el retiro de la candidatura.");

        var candidate = await _context.Candidates
            .Include(c => c.Voter)
            .Include(c => c.VotingEvent)
            .FirstOrDefaultAsync(c => c.Id == candidateId);

        if (candidate == null)
            throw new InvalidOperationException("Candidato no encontrado.");

        if (candidate.VotingEvent?.Status == "FINALIZADA")
            throw new InvalidOperationException("No se pueden retirar candidaturas de un proceso electoral FINALIZADA (RN-7.2).");
            
        if (candidate.Status != "APROBADO")
            throw new InvalidOperationException("Solo se pueden retirar candidaturas previamente aprobadas.");

        if (await _context.Votes.AnyAsync(v => v.CandidateId == candidateId))
            throw new InvalidOperationException("No se puede retirar una candidatura que ya tiene votos emitidos en la elección.");

        var oldStatus = candidate.Status;

        candidate.Status = "RETIRADO";
        candidate.ApprovedWithExceptions = false;
        candidate.ExceptionsDetail = null;
        candidate.RejectionReason = reason;
        candidate.AllowCorrection = false; // El retiro es definitivo
        candidate.ReviewedByUserId = adminUserId;
        candidate.ReviewedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Registrar auditoría
        await _auditService.LogAsync(
            "CANDIDACY_WITHDRAWN",
            (int)adminUserId,
            "candidates",
            (int)candidate.Id,
            "status",
            oldStatus,
            "RETIRADO",
            $"Motivo retiro: {reason}",
            clientIp
        );
    }

    private static CandidateReviewDetailDto BuildCandidateDto(Candidate c, List<PositionRequirement> requirements)
    {
        var reqChecks = new List<RequirementCheckDto>();
        int mandatoryCount = 0;
        int mandatoryUploaded = 0;

        foreach (var req in requirements.OrderBy(r => r.DisplayOrder))
        {
            var doc = c.CandidacyDocuments.FirstOrDefault(cd => cd.RequirementId == req.Id);
            bool isUploaded = doc != null;

            if (req.IsMandatory)
            {
                mandatoryCount++;
                if (isUploaded) mandatoryUploaded++;
            }

            reqChecks.Add(new RequirementCheckDto
            {
                RequirementId = req.Id,
                Description = req.Description,
                IsMandatory = req.IsMandatory,
                IsUploaded = isUploaded,
                FileUrl = doc?.FileUrl,
                UploadedAt = doc?.UploadedAt
            });
        }

        bool isEligible = mandatoryCount == 0 || mandatoryUploaded >= mandatoryCount;

        return new CandidateReviewDetailDto
        {
            CandidateId = c.Id,
            EventId = c.VotingEventId,
            EventTitle = c.VotingEvent.Title,
            CandidateName = c.Name,
            CandidateEmail = c.Voter?.ContactEmail,
            GradeName = c.Voter?.Grade?.Name ?? "N/A",
            Slogan = c.Slogan,
            PhotoUrl = c.PhotoUrl,
            GovernmentPlanUrl = c.GovernmentPlanUrl,
            Status = c.Status,
            IsBlankVote = c.IsBlankVote,
            ApprovedWithExceptions = c.ApprovedWithExceptions,
            ExceptionsDetail = c.ExceptionsDetail,
            RejectionReason = c.RejectionReason,
            AllowCorrection = c.AllowCorrection,
            EnrolledAt = c.EnrolledAt,
            ReviewedByName = c.ReviewedByVoter?.FullName,
            ReviewedAt = c.ReviewedAt,
            IsEligible = isEligible,
            MandatoryCount = mandatoryCount,
            MandatoryUploadedCount = mandatoryUploaded,
            Requirements = reqChecks
        };
    }
}
