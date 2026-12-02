// ============================================================================
// Módulo: M04 — Autopostulación y Revisión de Candidaturas
// Autor del módulo: Camilo Camelo
// Descripción: Servicio de dominio para validar elegibilidad, almacenar
//              propuestas, cifrar soportes (.enc) en App_Data y auditar envíos.
// ============================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using WahlMirai.Web.Models;

namespace WahlMirai.Web.Services;

    /// <summary>
    /// Gestiona la autopostulación de electores en etapa INSCRIPCION, incluyendo
    /// reenvío por subsanación y cifrado de fotografía, plan de gobierno y soportes.
    /// </summary>
    public class CandidacyService(
        IConfiguration config,
        IDocumentEncryptionService docEncryptor,
        WahlMiraiDbContext context,
        IAuditService auditService) : ICandidacyService
    {
        private readonly IConfiguration _config = config ?? throw new ArgumentNullException(nameof(config));
        private readonly IDocumentEncryptionService _docEncryptor = docEncryptor ?? throw new ArgumentNullException(nameof(docEncryptor));
        private readonly WahlMiraiDbContext _context = context ?? throw new ArgumentNullException(nameof(context));
        private readonly IAuditService _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));

        // Allowed file extensions and max size (10 MB)
        private static readonly string[] AllowedExtensions = [".pdf", ".png", ".jpg", ".jpeg"];
        private const long MaxFileSize = 10 * 1024 * 1024;

        // ─── Eligible Events ──────────────────────────────────────────────────────

    /// <summary>
    /// Lista elecciones abiertas en etapa INSCRIPCION compatibles con el grado del elector
    /// (restringiendo Personería a último grado y habilitando reintento si hubo subsanación).
    /// </summary>
    public async Task<List<PostulableEventDto>> GetEligibleEventsForPostulationAsync(int voterId)
    {
        var voter = await _context.Voters.Include(v => v.Grade).FirstOrDefaultAsync(v => v.Id == (uint)voterId);
        if (voter == null || voter.GradeId == null) return [];

        // Fetch all non-deleted events for the voter's grade
        var events = await _context.VotingEvents
            .Include(ve => ve.EventGrades)
            .Include(ve => ve.Position)
            .Where(ve =>
                ve.Status != "ELIMINADO" &&
                ve.ElectionType == "PERSONAS" &&
                ve.EventGrades.Any(eg => eg.GradeId == voter.GradeId))
            .ToListAsync();

        var now = DateTime.Now;
        var result = new List<PostulableEventDto>();

        foreach (var ve in events)
        {
            // Restricción: Para personero solo pueden aspirar estudiantes de grado 11
            if (ve.Position != null && ve.Position.Name.Contains("personero", StringComparison.OrdinalIgnoreCase))
            {
                bool isGrade11 = voter.Grade != null && (voter.Grade.IsLastGrade || voter.Grade.Name.Contains("11"));
                if (!isGrade11) continue;
            }

            // Dynamically check if currently in INSCRIPCION window
            var regStart = ve.RegistrationStartDate.ToDateTime(ve.RegistrationStartTime);
            var regEnd = ve.RegistrationEndDate.ToDateTime(ve.RegistrationEndTime);
            if (now < regStart || now >= regEnd) continue;

            // Skip if already enrolled AND not correctable
            var existingCandidacy = await _context.Candidates
                .FirstOrDefaultAsync(c => c.VotingEventId == ve.Id && c.VoterId == (uint)voterId);
            if (existingCandidacy != null)
            {
                // Only allow re-display if previously rejected and correction is allowed
                if (existingCandidacy.Status != "RECHAZADO" || !existingCandidacy.AllowCorrection)
                    continue;
            }

            result.Add(new PostulableEventDto
            {
                Id = ve.Id,
                Title = ve.Title,
                Description = ve.Description,
                PositionName = ve.Position?.Name ?? "General",
                RegistrationEndDateTime = regEnd
            });
        }

        return result;
    }

    // ─── Form Detail ──────────────────────────────────────────────────────────

    /// <summary>
    /// Carga los datos del cargo y los requisitos documentales para renderizar el formulario.
    /// </summary>
    public async Task<PostulationFormDto?> GetPostulationFormDetailAsync(int eventId, int voterId)
    {
        var ve = await _context.VotingEvents
            .Include(v => v.Position)
                .ThenInclude(p => p.PositionRequirements.OrderBy(r => r.DisplayOrder))
            .FirstOrDefaultAsync(v => v.Id == (uint)eventId && v.Status != "ELIMINADO");

        if (ve == null) return null;

        var voter = await _context.Voters.Include(v => v.Grade).FirstOrDefaultAsync(v => v.Id == (uint)voterId);
        if (voter == null) return null;

        // Restricción: Para personero solo pueden aspirar estudiantes de grado 11
        if (ve.Position != null && ve.Position.Name.Contains("personero", StringComparison.OrdinalIgnoreCase))
        {
            bool isGrade11 = voter.Grade != null && (voter.Grade.IsLastGrade || voter.Grade.Name.Contains("11"));
            if (!isGrade11) return null;
        }

        // Validate still in INSCRIPCION window
        var regStart = ve.RegistrationStartDate.ToDateTime(ve.RegistrationStartTime);
        var regEnd = ve.RegistrationEndDate.ToDateTime(ve.RegistrationEndTime);
        var now = DateTime.Now;
        if (now < regStart || now >= regEnd) return null;

        return new PostulationFormDto
        {
            EventId = ve.Id,
            EventTitle = ve.Title,
            PositionName = ve.Position?.Name ?? "General",
            PositionDescription = ve.Position?.Description ?? "",
            RegistrationEndDateTime = regEnd,
            Requirements = ve.Position?.PositionRequirements?.ToList() ?? []
        };
    }

    // ─── Submit Postulation ───────────────────────────────────────────────────

    /// <summary>
    /// Valida requisitos obligatorios, formatos/tamaños, cifra archivos como .enc en disco,
    /// persiste propuestas/documentos en BD y asienta el evento de auditoría.
    /// </summary>
    public async Task<PostulationResult> SubmitPostulationAsync(
        PostulationSubmitDto dto, int voterId, string clientIp, string webRootPath)
    {
        // 1. Load event and validate INSCRIPCION window
        var ve = await _context.VotingEvents
            .Include(v => v.Position)
                .ThenInclude(p => p.PositionRequirements)
            .FirstOrDefaultAsync(v => v.Id == dto.EventId && v.Status != "ELIMINADO");

        if (ve == null)
            return Fail("El proceso electoral no existe.");

        var voter = await _context.Voters.Include(v => v.Grade).FirstOrDefaultAsync(v => v.Id == (uint)voterId);
        if (voter == null)
            return Fail("Elector no encontrado.");

        // Restricción: Para personero solo pueden aspirar estudiantes de grado 11
        if (ve.Position != null && ve.Position.Name.Contains("personero", StringComparison.OrdinalIgnoreCase))
        {
            bool isGrade11 = voter.Grade != null && (voter.Grade.IsLastGrade || voter.Grade.Name.Contains("11"));
            if (!isGrade11)
                return Fail("A las elecciones de personero solo pueden aspirar e inscribirse los estudiantes de grado 11.");
        }

        // Validación de consentimiento explícito de publicación (RF-M04-01)
        if (!dto.AcceptPublicationConsent)
            return Fail("Debe autorizar la exhibición pública de sus datos para postularse como candidato.");

        var now = DateTime.Now;
        var regStart = ve.RegistrationStartDate.ToDateTime(ve.RegistrationStartTime);
        var regEnd = ve.RegistrationEndDate.ToDateTime(ve.RegistrationEndTime);
        if (now < regStart || now >= regEnd)
            return Fail("El período de inscripción de candidatos no está activo.");

        // 2. Check for existing enrolment — allow correction path
        var existingCandidate = await _context.Candidates
            .Include(c => c.CandidateProposals)
            .Include(c => c.CandidacyDocuments)
            .FirstOrDefaultAsync(c => c.VotingEventId == dto.EventId && c.VoterId == (uint)voterId);

        bool isCorrection = false;
        if (existingCandidate != null)
        {
            if (existingCandidate.Status == "RECHAZADO" && existingCandidate.AllowCorrection)
                isCorrection = true;
            else
                return Fail("Ya tienes una postulación registrada en esta elección.");
        }

        // 3. Validate mandatory documents are present
        List<PositionRequirement> mandatoryReqs = ve.Position?.PositionRequirements?.Where(r => r.IsMandatory).ToList() ?? [];
        foreach (var req in mandatoryReqs)
        {
            if (!dto.Documents.TryGetValue(req.Id, out var docFile) || docFile == null)
                return Fail($"El documento obligatorio «{req.Description}» es requerido.");
        }

        // 4. Validate file types and sizes
        var allFiles = new List<IFormFile>();
        if (dto.Photo != null) allFiles.Add(dto.Photo);
        if (dto.GovernmentPlan != null) allFiles.Add(dto.GovernmentPlan);
        allFiles.AddRange(dto.Documents.Values.Where(f => f != null));

        foreach (var file in allFiles)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return Fail($"El archivo «{file.FileName}» tiene un formato no permitido. Use PDF, PNG, JPG o JPEG.");
            if (file.Length == 0 || file.Length > MaxFileSize)
                return Fail($"El archivo «{file.FileName}» está vacío o supera el límite de 10 MB.");
            if (!await HasValidMagicBytesAsync(file, ext))
                return Fail($"El contenido del archivo «{file.FileName}» no corresponde a un {ext.TrimStart('.').ToUpperInvariant()} válido.");
        }

        // 5. Persist files and build candidate inside a compensating block
        var basePath = _config["CandidacyUploads:BasePath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "candidacy-uploads");
        var uploadBase = Path.Combine(basePath, "candidacies");
        Directory.CreateDirectory(uploadBase);

        var createdFiles = new List<string>();
        var useTransaction = _context.Database.IsRelational();
        await using var transaction = useTransaction ? await _context.Database.BeginTransactionAsync() : null;

        Candidate candidate;
        try
        {
            string? photoUrl = null;
            if (dto.Photo != null)
                photoUrl = await SaveFileAsync(dto.Photo, uploadBase, "photo", createdFiles);

            string? govPlanUrl = null;
            if (dto.GovernmentPlan != null)
                govPlanUrl = await SaveFileAsync(dto.GovernmentPlan, uploadBase, "plan", createdFiles);

            // 6. Get voter full name for the candidate Name field
            var candidateName = voter != null
                ? voter.FullName.Trim()
                : $"Candidato #{voterId}";

            // 7. Create or update candidate
            if (isCorrection && existingCandidate != null)
            {
                // Reset the existing record
                candidate = existingCandidate;
                candidate.Slogan = dto.Slogan?.Trim();
                if (photoUrl != null) candidate.PhotoUrl = photoUrl;
                if (govPlanUrl != null) candidate.GovernmentPlanUrl = govPlanUrl;
                candidate.Status = "PENDIENTE";
                candidate.RejectionReason = null;
                candidate.AllowCorrection = false;
                candidate.ApprovedWithExceptions = false;
                candidate.ExceptionsDetail = null;
                candidate.ReviewedByUserId = null;
                candidate.ReviewedAt = null;
                candidate.EnrolledAt = now;

                // Remove old proposals and documents to replace them
                _context.CandidateProposals.RemoveRange(candidate.CandidateProposals);
                _context.CandidacyDocuments.RemoveRange(candidate.CandidacyDocuments);
            }
            else
            {
                candidate = new Candidate
                {
                    VotingEventId = dto.EventId,
                    VoterId = (uint)voterId,
                    Name = candidateName,
                    Slogan = dto.Slogan?.Trim(),
                    PhotoUrl = photoUrl,
                    GovernmentPlanUrl = govPlanUrl,
                    IsBlankVote = false,
                    Status = "PENDIENTE",
                    EnrolledAt = now
                };
                _context.Candidates.Add(candidate);
            }
            await _context.SaveChangesAsync();

            // 8. Save proposals preserving order
            byte order = 1;
            foreach (var content in dto.Proposals.Where(p => !string.IsNullOrWhiteSpace(p)))
            {
                _context.CandidateProposals.Add(new CandidateProposal
                {
                    CandidateId = candidate.Id,
                    Content = content.Trim(),
                    DisplayOrder = order++
                });
            }

            // 9. Save candidacy documents
            foreach (var (reqId, file) in dto.Documents)
            {
                if (file == null) continue;
                var fileUrl = await SaveFileAsync(file, uploadBase, $"doc_{reqId}", createdFiles);
                _context.CandidacyDocuments.Add(new CandidacyDocument
                {
                    CandidateId = candidate.Id,
                    RequirementId = reqId,
                    FileUrl = fileUrl,
                    UploadedAt = now
                });
            }

            await _context.SaveChangesAsync();
            if (transaction != null)
                await transaction.CommitAsync();
        }
        catch
        {
            if (transaction != null)
                await transaction.RollbackAsync();
            foreach (var path in createdFiles)
            {
                try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); } catch { /* best-effort cleanup */ }
            }
            throw;
        }

        // 10. Audit
        await _auditService.LogAsync(
            "CANDIDACY_SUBMITTED", voterId, "candidates", (int)candidate.Id,
            null, null, "PENDIENTE",
            $"Evento: {ve.Title} | Cargo: {ve.Position?.Name ?? "General"}", clientIp);

        return new PostulationResult { Success = true, CandidateId = candidate.Id };
    }

    // ─── My Postulations ──────────────────────────────────────────────────────

    public async Task<List<MyPostulationDto>> GetMyPostulationsAsync(int voterId)
    {
        return await _context.Candidates
            .Include(c => c.VotingEvent).ThenInclude(ve => ve.Position)
            .Where(c => c.VoterId == (uint)voterId && !c.IsBlankVote)
            .OrderByDescending(c => c.EnrolledAt)
            .Select(c => new MyPostulationDto
            {
                CandidateId = c.Id,
                EventId = c.VotingEventId,
                EventTitle = c.VotingEvent.Title,
                PositionName = c.VotingEvent.Position.Name,
                Status = c.Status,
                ApprovedWithExceptions = c.ApprovedWithExceptions,
                ExceptionsDetail = c.ExceptionsDetail,
                RejectionReason = c.RejectionReason,
                AllowCorrection = c.AllowCorrection,
                EnrolledAt = c.EnrolledAt,
                ReviewedAt = c.ReviewedAt
            })
            .ToListAsync();
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private static async Task<bool> HasValidMagicBytesAsync(IFormFile file, string ext)
    {
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header, 0, header.Length);
        if (read < 4) return false;

        return ext switch
        {
            ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46, // %PDF
            ".png" => read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            _ => false
        };
    }

    private async Task<string> SaveFileAsync(IFormFile file, string uploadBase, string prefix, List<string>? createdFiles = null)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{prefix}_{Guid.NewGuid():N}{ext}";
        // Read file bytes
        await using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var bytes = memoryStream.ToArray();
        var plain = Convert.ToBase64String(bytes);
        var cipher = _docEncryptor.Encrypt(plain);
        var fullPath = Path.Combine(uploadBase, fileName + ".enc");
        await System.IO.File.WriteAllTextAsync(fullPath, cipher);
        createdFiles?.Add(fullPath);
        return $"/uploads/candidacies/{fileName}.enc";
    }

    private static PostulationResult Fail(string message) =>
        new() { Success = false, ErrorMessage = message };
}
