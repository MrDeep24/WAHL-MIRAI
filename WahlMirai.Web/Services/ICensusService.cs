// ============================================================================
// Módulo: M02 — Gestión del Censo Electoral y Lista Blanca
// Descripción: Servicio de administración del padrón activo, lista blanca,
//              importación CSV RFC 4180, cifrado de documento y revocación RN-14.
// ============================================================================

using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WahlMirai.Web.Models;
using WahlMirai.Web.ViewModels;

namespace WahlMirai.Web.Services;

/// <summary>Representa un error de validación detectado en una fila del CSV.</summary>
public class CsvRowError
{
    public int RowNumber { get; set; }
    public string Identifier { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Resumen estadístico de la importación masiva de lista blanca desde CSV.</summary>
public class CsvImportResult
{
    public int ProcessedCount { get; set; }
    public int InsertedCount { get; set; }
    public int DuplicateCount { get; set; }
    public int ErrorCount { get; set; }
    public List<CsvRowError> Errors { get; set; } = new();
}

/// <summary>Proyección administrativa de un usuario del censo con su documento descifrado.</summary>
public class VoterDetailDto
{
    public uint Id { get; set; }
    public string Document { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public byte? GradeId { get; set; }
    public string? GradeName { get; set; }
    public byte RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool ExcluirDePromocion { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

/// <summary>Proyección administrativa de una entrada de lista blanca (<c>census_whitelist</c>).</summary>
public class WhitelistDetailDto
{
    public uint Id { get; set; }
    public string Document { get; set; } = string.Empty;
    public string DocumentHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public byte GradeId { get; set; }
    public string? GradeName { get; set; }
    public bool ExcluirDePromocion { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsClaimed { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public uint? ClaimedByUserId { get; set; }
}

/// <summary>Totales de cobertura de la lista blanca (cargados, reclamados y pendientes).</summary>
public class WhitelistStatsDto
{
    public int TotalUploaded { get; set; }
    public int TotalClaimed { get; set; }
    public int TotalPending { get; set; }
}

/// <summary>Fila parseada de un archivo CSV con su número de línea original.</summary>
public class CsvRowData
{
    public int RowNumber { get; set; }
    public List<string> Fields { get; set; } = new();
}

/// <summary>
/// Contrato de negocio para consulta y mantenimiento del censo activo y lista blanca.
/// </summary>
public interface ICensusService
{
    /// <summary>Consulta la vista SQL <c>vw_active_census</c>.</summary>
    Task<List<VwActiveCensu>> GetActiveCensusAsync();
    /// <summary>Obtiene el censo paginado de electores con filtros combinados.</summary>
    Task<PagedResult<VoterDetailDto>> GetVotersPagedAsync(string? search = null, string? grade = null, string? status = null, byte? roleId = null, int pageNumber = 1, int pageSize = 20);
    /// <summary>Lista todos los electores que cumplen los filtros (sin paginación).</summary>
    Task<List<VoterDetailDto>> GetAllVotersAsync(string? search = null, string? grade = null, string? status = null, byte? roleId = null);
    /// <summary>Obtiene el detalle de un elector por ID descifrando su documento.</summary>
    Task<VoterDetailDto?> GetVoterDetailsAsync(int voterId);
    /// <summary>Actualiza datos de un usuario del censo e invalida sesión si deja de estar ACTIVO (RN-14).</summary>
    Task<bool> UpdateVoterAsync(int voterId, string fullName, string contactEmail, byte? gradeId, byte roleId, string status, bool excluirDePromocion, string adminIp, string? newDocument = null);
    /// <summary>Marca lógicamente al elector como ELIMINADO e invalida su sesión (RN-6, RN-14).</summary>
    Task<bool> SoftDeleteVoterAsync(int voterId, string adminIp);
    /// <summary>Restaura un elector eliminado lógicamente a estado ACTIVO.</summary>
    Task<bool> RestoreVoterAsync(int voterId, string adminIp);
    /// <summary>Reasigna contraseña aleatoria y encola el correo de notificación.</summary>
    Task<bool> ResetPasswordAsync(int voterId, string adminIp);

    // ── M02: Lista Blanca (Whitelist) ─────────────────────────────────────────────
    /// <summary>Agrega individualmente un estudiante autorizado en <c>census_whitelist</c>.</summary>
    Task<CensusWhitelist> AddToWhitelistAsync(string document, string fullName, byte gradeId, bool excluirDePromocion, uint adminUserId, string adminIp, string? contactEmail = null);
    /// <summary>Importa masivamente estudiantes desde un stream CSV RFC 4180.</summary>
    Task<CsvImportResult> ImportCsvAsync(Stream csvStream, uint adminUserId, string adminIp);
    /// <summary>Genera la plantilla CSV descargable con columnas estándar y BOM UTF-8.</summary>
    byte[] GenerateCsvTemplate();
    /// <summary>Lista entradas pendientes de reclamar de <c>vw_pending_whitelist</c> de forma paginada.</summary>
    Task<PagedResult<WhitelistDetailDto>> GetPendingWhitelistPagedAsync(string? search = null, byte? gradeId = null, int pageNumber = 1, int pageSize = 20);
    /// <summary>Calcula estadísticas globales de la lista blanca.</summary>
    Task<WhitelistStatsDto> GetWhitelistStatsAsync();
    /// <summary>Consulta una entrada puntual de la lista blanca por su ID.</summary>
    Task<WhitelistDetailDto?> GetWhitelistEntryAsync(uint id);
    /// <summary>Actualiza una entrada aún no reclamada de la lista blanca.</summary>
    Task<bool> UpdateWhitelistEntryAsync(uint id, string fullName, byte gradeId, bool excluirDePromocion, uint adminUserId, string adminIp, string? contactEmail = null);
    /// <summary>Elimina una entrada pendiente de la lista blanca (rechaza si ya fue reclamada).</summary>
    Task<bool> DeleteWhitelistEntryAsync(uint id, uint adminUserId, string adminIp);
}

/// <summary>
/// Implementación principal de gestión del censo escolar y lista blanca (M02).
/// </summary>
public class CensusService : ICensusService
{
    private readonly WahlMiraiDbContext _context;
    private readonly IAuthService _authService;
    private readonly IAuditService _auditService;
    private readonly IDocumentEncryptionService _encryptionService;
    private readonly ICredentialService _credentialService;
    private readonly IActiveSessionStore _activeSessionStore;

    /// <summary>Inicializa el servicio con DbContext, autenticación, auditoría, cifrado y sesiones.</summary>
    public CensusService(
        WahlMiraiDbContext context,
        IAuthService authService,
        IAuditService auditService,
        IDocumentEncryptionService encryptionService,
        ICredentialService credentialService,
        IActiveSessionStore? activeSessionStore = null)
    {
        _context = context;
        _authService = authService;
        _auditService = auditService;
        _encryptionService = encryptionService;
        _credentialService = credentialService;
        _activeSessionStore = activeSessionStore ?? new ActiveSessionStore();
    }

    public async Task<List<VwActiveCensu>> GetActiveCensusAsync()
    {
        return await _context.VwActiveCensus.ToListAsync();
    }

    public async Task<PagedResult<VoterDetailDto>> GetVotersPagedAsync(
        string? search = null,
        string? grade = null,
        string? status = null,
        byte? roleId = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 20;

        if (_context.Database.IsRelational())
        {
            var query = from v in _context.Voters
                        join ac in _context.VwActiveCensus on v.Id equals ac.Id into acGroup
                        from c in acGroup.DefaultIfEmpty()
                        where v.Role.Name == "ELECTOR"
                        select new
                        {
                            Voter = v,
                            GradeName = c.Grade ?? (v.Grade != null ? v.Grade.Name : null)
                        };

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.Voter.Status == status);
            }

            if (roleId.HasValue && roleId.Value > 0)
            {
                query = query.Where(x => x.Voter.RoleId == roleId.Value);
            }

            if (!string.IsNullOrWhiteSpace(grade))
            {
                query = query.Where(x => x.GradeName == grade);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(x => x.Voter.FullName.ToLower().Contains(s) || x.Voter.ContactEmail.ToLower().Contains(s));
            }

            int totalCount = await query.CountAsync();

            var pagedVoters = await query
                .OrderBy(x => x.Voter.FullName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = new List<VoterDetailDto>();
            foreach (var item in pagedVoters)
            {
                var v = item.Voter;
                string decDoc;
                try
                {
                    decDoc = _encryptionService.Decrypt(v.EncryptedDocument);
                }
                catch
                {
                    decDoc = "N/A";
                }

                dtos.Add(new VoterDetailDto
                {
                    Id = v.Id,
                    Document = decDoc,
                    FullName = v.FullName,
                    ContactEmail = v.ContactEmail,
                    GradeId = v.GradeId,
                    GradeName = item.GradeName,
                    RoleId = v.RoleId,
                    RoleName = Roles.ElectorName,
                    Status = v.Status,
                    ExcluirDePromocion = v.ExcluirDePromocion,
                    RegisteredAt = v.RegisteredAt,
                    UpdatedAt = v.UpdatedAt,
                    DeletedAt = v.DeletedAt
                });
            }

            return new PagedResult<VoterDetailDto>
            {
                Items = dtos,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        var fallbackQuery = _context.Voters
            .Include(v => v.Grade)
            .Include(v => v.Role)
            .Where(v => v.Role.Name == "ELECTOR")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            fallbackQuery = fallbackQuery.Where(v => v.Status == status);
        }

        if (roleId.HasValue && roleId.Value > 0)
        {
            fallbackQuery = fallbackQuery.Where(v => v.RoleId == roleId.Value);
        }

        if (!string.IsNullOrWhiteSpace(grade))
        {
            fallbackQuery = fallbackQuery.Where(v => v.Grade != null && v.Grade.Name == grade);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            fallbackQuery = fallbackQuery.Where(v => v.FullName.ToLower().Contains(s) || v.ContactEmail.ToLower().Contains(s));
        }

        int fallbackTotalCount = await fallbackQuery.CountAsync();

        var fallbackPagedVoters = await fallbackQuery
            .OrderBy(v => v.FullName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var fallbackDtos = new List<VoterDetailDto>();
        foreach (var v in fallbackPagedVoters)
        {
            string decDoc;
            try
            {
                decDoc = _encryptionService.Decrypt(v.EncryptedDocument);
            }
            catch
            {
                decDoc = "N/A";
            }

            fallbackDtos.Add(new VoterDetailDto
            {
                Id = v.Id,
                Document = decDoc,
                FullName = v.FullName,
                ContactEmail = v.ContactEmail,
                GradeId = v.GradeId,
                GradeName = v.Grade?.Name,
                RoleId = v.RoleId,
                RoleName = v.Role?.Name ?? Roles.ElectorName,
                Status = v.Status,
                ExcluirDePromocion = v.ExcluirDePromocion,
                RegisteredAt = v.RegisteredAt,
                UpdatedAt = v.UpdatedAt,
                DeletedAt = v.DeletedAt
            });
        }

        return new PagedResult<VoterDetailDto>
        {
            Items = fallbackDtos,
            TotalCount = fallbackTotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<List<VoterDetailDto>> GetAllVotersAsync(string? search = null, string? grade = null, string? status = null, byte? roleId = null)
    {
        var paged = await GetVotersPagedAsync(search, grade, status, roleId, 1, 5000);
        return paged.Items;
    }

    public async Task<VoterDetailDto?> GetVoterDetailsAsync(int voterId)
    {
        var v = await _context.Voters
            .Include(v => v.Grade)
            .Include(v => v.Role)
            .FirstOrDefaultAsync(v => v.Id == (uint)voterId);

        if (v == null) return null;

        string decDoc;
        try
        {
            decDoc = _encryptionService.Decrypt(v.EncryptedDocument);
        }
        catch
        {
            decDoc = "N/A";
        }

        return new VoterDetailDto
        {
            Id = v.Id,
            Document = decDoc,
            FullName = v.FullName,
            ContactEmail = v.ContactEmail,
            GradeId = v.GradeId,
            GradeName = v.Grade?.Name,
            RoleId = v.RoleId,
            RoleName = v.Role?.Name ?? (v.RoleId == Roles.Admin ? Roles.AdminName : (v.RoleId == Roles.SuperAdmin ? Roles.SuperAdminName : Roles.ElectorName)),
            Status = v.Status,
            ExcluirDePromocion = v.ExcluirDePromocion,
            RegisteredAt = v.RegisteredAt,
            UpdatedAt = v.UpdatedAt,
            DeletedAt = v.DeletedAt
        };
    }

    public async Task<bool> UpdateVoterAsync(int voterId, string fullName, string contactEmail, byte? gradeId, byte roleId, string status, bool excluirDePromocion, string adminIp, string? newDocument = null)
    {
        var voter = await _context.Voters.FindAsync((uint)voterId);
        if (voter == null) return false;

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("El nombre completo es obligatorio.");
        fullName = fullName.Trim();
        if (!Regex.IsMatch(fullName, @"^[\p{L}]+(?:[ '\-][\p{L}]+)*$"))
            throw new ArgumentException("El nombre solo puede contener letras, espacios, guiones o apóstrofes.");

        if (string.IsNullOrWhiteSpace(contactEmail))
            throw new ArgumentException("El correo de contacto es obligatorio.");
        contactEmail = contactEmail.Trim();

        if (!Regex.IsMatch(contactEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new ArgumentException("El formato del correo de contacto no es válido.");

        if (roleId == Roles.Elector && (!gradeId.HasValue || gradeId.Value == 0))
            throw new ArgumentException("Debe seleccionar un grado escolar válido para electores.");

        if (roleId == Roles.Admin || roleId == Roles.SuperAdmin)
        {
            gradeId = null;
        }

        // RN-2.1: contact_email is not unique. Duplicate notification emails are allowed by design.
        var oldValues = $"FullName: {voter.FullName}, Email: {voter.ContactEmail}, GradeId: {voter.GradeId}, RoleId: {voter.RoleId}, Status: {voter.Status}, ExcluirPromocion: {voter.ExcluirDePromocion}";

        // Actualizar documento si se proporcionó uno nuevo
        if (!string.IsNullOrWhiteSpace(newDocument))
        {
            newDocument = newDocument.Trim();
            if (!Regex.IsMatch(newDocument, @"^\d+$"))
                throw new ArgumentException("El documento solo puede contener dígitos numéricos.");
            var docHash = _authService.HashDocument(newDocument);
            var duplicate = await _context.Voters.AnyAsync(v => v.Id != voter.Id && v.DocumentHash == docHash);
            if (duplicate)
                throw new InvalidOperationException("Ya existe otro usuario registrado con el documento especificado.");
            voter.DocumentHash = docHash;
            voter.EncryptedDocument = _encryptionService.Encrypt(newDocument);
        }

        var allowedStatuses = new HashSet<string>(StringComparer.Ordinal) { "ACTIVO", "INACTIVO", "ELIMINADO", "EGRESADO" };
        if (!allowedStatuses.Contains(status))
            throw new ArgumentException("Estado de cuenta no permitido.");

        voter.FullName = fullName;
        voter.ContactEmail = contactEmail;
        voter.GradeId = gradeId;
        voter.RoleId = roleId;
        voter.Status = status;
        voter.ExcluirDePromocion = excluirDePromocion;
        voter.UpdatedAt = DateTime.UtcNow;

        if (status == "ELIMINADO" && voter.DeletedAt == null)
        {
            voter.DeletedAt = DateTime.UtcNow;
        }
        else if (status != "ELIMINADO")
        {
            voter.DeletedAt = null;
        }

        await _context.SaveChangesAsync();

        if (status != "ACTIVO")
        {
            _activeSessionStore.InvalidateSession((uint)voterId, SessionInvalidationReason.AccountDisabledOrDeleted);
        }

        var newValues = $"FullName: {voter.FullName}, Email: {voter.ContactEmail}, GradeId: {voter.GradeId}, RoleId: {voter.RoleId}, Status: {voter.Status}, ExcluirPromocion: {voter.ExcluirDePromocion}";

        await _auditService.LogAsync("USER_UPDATED", null, "users", (int)voter.Id, null, oldValues, newValues,
            $"Updated voter ID {voterId}", adminIp);

        return true;
    }

    public async Task<bool> SoftDeleteVoterAsync(int voterId, string adminIp)
    {
        var voter = await _context.Voters.FindAsync((uint)voterId);
        if (voter == null || voter.Status == "ELIMINADO") return false;

        voter.Status    = "ELIMINADO";
        voter.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _activeSessionStore.InvalidateSession((uint)voterId, SessionInvalidationReason.AccountDisabledOrDeleted);

        await _auditService.LogAsync("USER_DELETED", null, "users", (int)voter.Id, "status", "ACTIVO", "ELIMINADO",
            "Soft delete", adminIp);
        return true;
    }

    public async Task<bool> RestoreVoterAsync(int voterId, string adminIp)
    {
        var voter = await _context.Voters.FindAsync((uint)voterId);
        if (voter == null || voter.Status != "ELIMINADO") return false;

        voter.Status    = "ACTIVO";
        voter.DeletedAt = null;

        await _context.SaveChangesAsync();

        await _auditService.LogAsync("USER_RESTORED", null, "users", (int)voter.Id, "status", "ELIMINADO", "ACTIVO",
            "Restore", adminIp);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(int voterId, string adminIp)
    {
        var voter = await _context.Voters.FindAsync((uint)voterId);
        if (voter == null || string.IsNullOrWhiteSpace(voter.ContactEmail)) return false;

        await _credentialService.IssueNewPasswordAsync(voterId, EmailType.REASIGNACION_ADMIN, null);

        _activeSessionStore.InvalidateSession((uint)voterId, SessionInvalidationReason.AccountDisabledOrDeleted);

        await _auditService.LogAsync("PASSWORD_REASSIGNED", null, "users", voterId, null, null, null,
            $"Password reset issued by admin", adminIp);

        return true;
    }

    // ── M02: Lista Blanca (Whitelist) ─────────────────────────────────────────────

    private static string NormalizeAndValidateContactEmail(string? email, bool isRequired)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            if (isRequired)
                throw new ArgumentException("El correo de contacto es obligatorio.");
            return null!;
        }

        email = email.Trim().ToLowerInvariant();
        if (email.Length > 150 || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new ArgumentException("El formato del correo de contacto no es válido.");

        return email;
    }

    public async Task<CensusWhitelist> AddToWhitelistAsync(
        string document,
        string fullName,
        byte gradeId,
        bool excluirDePromocion,
        uint adminUserId,
        string adminIp,
        string? contactEmail = null)
    {
        if (string.IsNullOrWhiteSpace(document))
            throw new ArgumentException("El número de documento es obligatorio.");

        document = document.Trim();
        if (!Regex.IsMatch(document, @"^\d+$"))
            throw new ArgumentException("El número de documento sólo debe contener dígitos numéricos.");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("El nombre completo es obligatorio.");

        fullName = fullName.Trim();
        if (!Regex.IsMatch(fullName, @"^[\p{L}]+(?:[ '\-][\p{L}]+)*$"))
            throw new ArgumentException("El nombre solo puede contener letras, espacios, guiones o apóstrofes.");

        contactEmail = NormalizeAndValidateContactEmail(contactEmail, isRequired: true);

        var gradeExists = await _context.Grades.AnyAsync(g => g.Id == gradeId);
        if (!gradeExists)
            throw new ArgumentException("El grado escolar seleccionado no es válido.");

        var docHash = _authService.HashDocument(document);

        var existingWhitelist = await _context.CensusWhitelists.AnyAsync(w => w.DocumentHash == docHash);
        if (existingWhitelist)
            throw new InvalidOperationException($"El documento '{document}' ya se encuentra registrado en la lista blanca.");

        var existingUser = await _context.Voters.AnyAsync(v => v.DocumentHash == docHash);
        if (existingUser)
            throw new InvalidOperationException($"El documento '{document}' ya se encuentra registrado como usuario activo en el sistema.");

        var entry = new CensusWhitelist
        {
            DocumentHash = docHash,
            EncryptedDocument = _encryptionService.Encrypt(document),
            FullName = fullName,
            ContactEmail = contactEmail,
            GradeId = gradeId,
            ExcluirDePromocion = excluirDePromocion,
            UploadedByUserId = adminUserId,
            CreatedAt = DateTime.UtcNow,
            ClaimedAt = null,
            ClaimedByUserId = null
        };

        _context.CensusWhitelists.Add(entry);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(
            "WHITELIST_ENTRY_CREATED",
            (int)adminUserId,
            "census_whitelist",
            (int)entry.Id,
            null,
            null,
            null,
            $"Entrada de lista blanca creada: {fullName} (Doc: {document}, Grado ID: {gradeId}, Correo: {contactEmail})",
            adminIp);

        return entry;
    }

    public static List<CsvRowData> ParseCsvContent(string content)
    {
        var rows = new List<CsvRowData>();
        if (string.IsNullOrWhiteSpace(content))
            return rows;

        content = content.TrimStart('\uFEFF');

        // Detectar delimitador según la primera línea fuera de comillas (prioriza ';' si aparece más que ',')
        char delimiter = ',';
        bool inQuoteHeader = false;
        int commaCount = 0;
        int semiCount = 0;

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if (c == '"')
            {
                inQuoteHeader = !inQuoteHeader;
            }
            else if (!inQuoteHeader)
            {
                if (c == '\r' || c == '\n')
                    break;
                if (c == ',') commaCount++;
                else if (c == ';') semiCount++;
            }
        }

        if (semiCount > commaCount)
        {
            delimiter = ';';
        }

        var currentFields = new List<string>();
        var currentField = new StringBuilder();
        bool inQuotes = false;
        int currentRowNumber = 1;
        int fieldStartRowNumber = 1;

        int len = content.Length;
        int iPos = 0;

        while (iPos < len)
        {
            char c = content[iPos];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (iPos + 1 < len && content[iPos + 1] == '"')
                    {
                        // Comillas escapadas ("") según estándar RFC 4180
                        currentField.Append('"');
                        iPos += 2;
                        continue;
                    }
                    else
                    {
                        // Cierre de comillas
                        inQuotes = false;
                        iPos++;
                        continue;
                    }
                }
                else
                {
                    if (c == '\r')
                    {
                        if (iPos + 1 < len && content[iPos + 1] == '\n')
                        {
                            iPos++;
                        }
                        currentRowNumber++;
                        currentField.Append('\n');
                    }
                    else if (c == '\n')
                    {
                        currentRowNumber++;
                        currentField.Append('\n');
                    }
                    else
                    {
                        currentField.Append(c);
                    }
                    iPos++;
                    continue;
                }
            }
            else
            {
                if (c == '"')
                {
                    if (currentField.Length > 0 && string.IsNullOrWhiteSpace(currentField.ToString()))
                    {
                        currentField.Clear();
                    }
                    inQuotes = true;
                    iPos++;
                    continue;
                }
                else if (c == delimiter)
                {
                    currentFields.Add(currentField.ToString().Trim());
                    currentField.Clear();
                    iPos++;
                    continue;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && iPos + 1 < len && content[iPos + 1] == '\n')
                    {
                        iPos++;
                    }

                    currentFields.Add(currentField.ToString().Trim());
                    currentField.Clear();

                    if (currentFields.Any(f => !string.IsNullOrWhiteSpace(f)))
                    {
                        rows.Add(new CsvRowData
                        {
                            RowNumber = fieldStartRowNumber,
                            Fields = currentFields
                        });
                    }

                    currentFields = new List<string>();
                    currentRowNumber++;
                    fieldStartRowNumber = currentRowNumber;
                    iPos++;
                    continue;
                }
                else
                {
                    currentField.Append(c);
                    iPos++;
                    continue;
                }
            }
        }

        if (currentFields.Count > 0 || currentField.Length > 0 || inQuotes)
        {
            currentFields.Add(currentField.ToString().Trim());
            if (currentFields.Any(f => !string.IsNullOrWhiteSpace(f)))
            {
                rows.Add(new CsvRowData
                {
                    RowNumber = fieldStartRowNumber,
                    Fields = currentFields
                });
            }
        }

        return rows;
    }

    public async Task<CsvImportResult> ImportCsvAsync(Stream csvStream, uint adminUserId, string adminIp)
    {
        var result = new CsvImportResult();
        using var reader = new StreamReader(csvStream, Encoding.UTF8);
        var content = await reader.ReadToEndAsync();

        if (string.IsNullOrWhiteSpace(content))
        {
            result.Errors.Add(new CsvRowError { RowNumber = 0, Identifier = "Archivo", Reason = "El archivo CSV está completamente vacío." });
            result.ErrorCount = 1;
            return result;
        }

        var parsedRows = ParseCsvContent(content);
        if (parsedRows.Count <= 1)
        {
            result.Errors.Add(new CsvRowError { RowNumber = 0, Identifier = "Archivo", Reason = "El archivo CSV no contiene filas de datos (solo cabecera o sin contenido)." });
            result.ErrorCount = 1;
            return result;
        }

        // Parse Header
        var header = parsedRows[0].Fields.Select(h => h.Trim().ToLowerInvariant().Replace("\"", "")).ToArray();
        int docIndex = Array.FindIndex(header, h => h.Contains("documento") || h.Contains("cedula") || h.Contains("doc"));
        int nameIndex = Array.FindIndex(header, h => h.Contains("nombre") || h.Contains("fullname") || h.Contains("estudiante"));
        int emailIndex = Array.FindIndex(header, h => h.Contains("correo") || h.Contains("email") || h.Contains("mail"));
        int gradeIndex = Array.FindIndex(header, h => h.Contains("grado") || h.Contains("grade"));
        int excluirIndex = Array.FindIndex(header, h => h.Contains("excluir") || h.Contains("repitente"));

        if (docIndex == -1 || nameIndex == -1)
        {
            result.Errors.Add(new CsvRowError
            {
                RowNumber = 1,
                Identifier = "Cabecera",
                Reason = "Las columnas requeridas 'documento' y 'nombre' (o 'grado_id', 'excluir_promocion') no se encontraron en la primera línea del CSV."
            });
            result.ErrorCount = 1;
            return result;
        }

        var grades = await _context.Grades.ToListAsync();

        // Carga previa de hashes existentes para máxima eficiencia (soporta >2000 registros sin n+1 queries)
        var existingWhitelistHashes = (await _context.CensusWhitelists.Select(w => w.DocumentHash).ToListAsync()).ToHashSet();
        var existingUserHashes = (await _context.Voters.Select(v => v.DocumentHash).ToListAsync()).ToHashSet();

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var processedDocHashes = new HashSet<string>();
            var entriesToAdd = new List<CensusWhitelist>();

            for (int i = 1; i < parsedRows.Count; i++)
            {
                result.ProcessedCount++;
                var rowData = parsedRows[i];
                var rowNum = rowData.RowNumber;
                var columns = rowData.Fields;

                string doc = docIndex < columns.Count ? columns[docIndex] : "";
                string name = nameIndex < columns.Count ? columns[nameIndex] : "";
                string? emailStr = (emailIndex >= 0 && emailIndex < columns.Count) ? columns[emailIndex] : null;
                string gradeStr = (gradeIndex >= 0 && gradeIndex < columns.Count) ? columns[gradeIndex] : "";
                string excluirStr = (excluirIndex >= 0 && excluirIndex < columns.Count) ? columns[excluirIndex] : "0";

                if (string.IsNullOrWhiteSpace(doc) || string.IsNullOrWhiteSpace(name))
                {
                    result.ErrorCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "Documento o nombre en blanco." });
                    continue;
                }

                if (!Regex.IsMatch(doc, @"^\d+$"))
                {
                    result.ErrorCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "El documento debe contener sólo números." });
                    continue;
                }

                if (!Regex.IsMatch(name, @"^[\p{L}]+(?:[ '\-][\p{L}]+)*$"))
                {
                    result.ErrorCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "El nombre contiene caracteres inválidos." });
                    continue;
                }

                if (string.IsNullOrWhiteSpace(emailStr))
                {
                    result.ErrorCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "El correo de contacto es obligatorio." });
                    continue;
                }

                emailStr = emailStr.Trim().ToLowerInvariant();
                if (emailStr.Length > 150 || !Regex.IsMatch(emailStr, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                {
                    result.ErrorCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "El formato del correo electrónico es inválido." });
                    continue;
                }

                // Mapear Grado
                byte? gradeId = null;
                if (!string.IsNullOrWhiteSpace(gradeStr))
                {
                    if (byte.TryParse(gradeStr, out byte parsedGId))
                    {
                        var matchingGrade = grades.FirstOrDefault(g => g.Id == parsedGId);
                        if (matchingGrade != null) gradeId = matchingGrade.Id;
                    }

                    if (!gradeId.HasValue)
                    {
                        var matchingGrade = grades.FirstOrDefault(g => g.Name.Equals(gradeStr, StringComparison.OrdinalIgnoreCase) || g.Name.Contains(gradeStr));
                        if (matchingGrade != null) gradeId = matchingGrade.Id;
                    }
                }

                if (!gradeId.HasValue)
                {
                    result.ErrorCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "No se pudo asociar un grado escolar válido." });
                    continue;
                }

                bool excluir = excluirStr == "1" || excluirStr.Equals("true", StringComparison.OrdinalIgnoreCase) || excluirStr.Equals("si", StringComparison.OrdinalIgnoreCase);

                // Control de duplicados
                var docHash = _authService.HashDocument(doc);
                if (processedDocHashes.Contains(docHash))
                {
                    result.DuplicateCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "Documento duplicado dentro del mismo archivo CSV." });
                    continue;
                }

                if (existingWhitelistHashes.Contains(docHash))
                {
                    result.DuplicateCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "El documento ya existe en la lista blanca de la base de datos." });
                    continue;
                }

                if (existingUserHashes.Contains(docHash))
                {
                    result.DuplicateCount++;
                    result.Errors.Add(new CsvRowError { RowNumber = rowNum, Identifier = doc, Reason = "El documento ya pertenece a un usuario registrado en el sistema." });
                    continue;
                }

                processedDocHashes.Add(docHash);
                existingWhitelistHashes.Add(docHash); // Evitar colisiones posteriores en el mismo lote

                var whitelistEntry = new CensusWhitelist
                {
                    DocumentHash = docHash,
                    EncryptedDocument = _encryptionService.Encrypt(doc),
                    FullName = name,
                    ContactEmail = emailStr,
                    GradeId = gradeId.Value,
                    ExcluirDePromocion = excluir,
                    UploadedByUserId = adminUserId,
                    CreatedAt = DateTime.UtcNow,
                    ClaimedAt = null,
                    ClaimedByUserId = null
                };

                entriesToAdd.Add(whitelistEntry);
                result.InsertedCount++;
            }

            if (entriesToAdd.Any())
            {
                _context.CensusWhitelists.AddRange(entriesToAdd);
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            await _auditService.LogAsync(
                "CSV_IMPORT_WHITELIST",
                (int)adminUserId,
                "census_whitelist",
                null,
                null,
                null,
                null,
                $"Carga masiva CSV lista blanca: Procesados={result.ProcessedCount}, Insertados={result.InsertedCount}, Duplicados={result.DuplicateCount}, Errores={result.ErrorCount}",
                adminIp);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            result.ErrorCount++;
            result.Errors.Add(new CsvRowError { RowNumber = 0, Identifier = "Error Crítico", Reason = $"Error en la transacción de base de datos: {ex.Message}" });
        }

        return result;
    }

    public byte[] GenerateCsvTemplate()
    {
        var csvBuilder = new StringBuilder();
        csvBuilder.AppendLine("documento,nombre,correo_contacto,grado_id,excluir_promocion");
        csvBuilder.AppendLine("1020304050,Juan Pérez,juan.perez@colegio.edu.co,1,0");
        csvBuilder.AppendLine("1020304051,María Gómez,maria.gomez@colegio.edu.co,2,0");
        csvBuilder.AppendLine("1020304052,Carlos Rodríguez,carlos.rodriguez@colegio.edu.co,3,1");
        return Encoding.UTF8.GetBytes(csvBuilder.ToString());
    }

    public async Task<PagedResult<WhitelistDetailDto>> GetPendingWhitelistPagedAsync(
        string? search = null,
        byte? gradeId = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 20;

        if (_context.Database.IsRelational())
        {
            var query = _context.VwPendingWhitelists.AsQueryable();

            if (gradeId.HasValue && gradeId.Value > 0)
            {
                query = query.Where(w => w.GradeId == gradeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(w => w.FullName.ToLower().Contains(s));
            }

            int totalCount = await query.CountAsync();

            var pagedList = await query
                .OrderBy(w => w.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = new List<WhitelistDetailDto>();
            foreach (var w in pagedList)
            {
                string decDoc;
                try
                {
                    decDoc = _encryptionService.Decrypt(w.EncryptedDocument);
                }
                catch
                {
                    decDoc = "N/A";
                }

                dtos.Add(new WhitelistDetailDto
                {
                    Id = w.Id,
                    Document = decDoc,
                    DocumentHash = w.DocumentHash,
                    FullName = w.FullName,
                    ContactEmail = w.ContactEmail,
                    GradeId = w.GradeId,
                    GradeName = w.Grade,
                    ExcluirDePromocion = w.ExcluirDePromocion,
                    CreatedAt = w.CreatedAt,
                    IsClaimed = false,
                    ClaimedAt = null,
                    ClaimedByUserId = null
                });
            }

            return new PagedResult<WhitelistDetailDto>
            {
                Items = dtos,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        var fallbackQuery = _context.CensusWhitelists
            .Include(w => w.Grade)
            .Where(w => w.ClaimedAt == null && w.Status == "PENDIENTE")
            .AsQueryable();

        if (gradeId.HasValue && gradeId.Value > 0)
        {
            fallbackQuery = fallbackQuery.Where(w => w.GradeId == gradeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            fallbackQuery = fallbackQuery.Where(w => w.FullName.ToLower().Contains(s));
        }

        int fallbackTotalCount = await fallbackQuery.CountAsync();

        var fallbackPagedList = await fallbackQuery
            .OrderBy(w => w.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var fallbackDtos = new List<WhitelistDetailDto>();
        foreach (var w in fallbackPagedList)
        {
            string decDoc;
            try
            {
                decDoc = _encryptionService.Decrypt(w.EncryptedDocument);
            }
            catch
            {
                decDoc = "N/A";
            }

            fallbackDtos.Add(new WhitelistDetailDto
            {
                Id = w.Id,
                Document = decDoc,
                DocumentHash = w.DocumentHash,
                FullName = w.FullName,
                ContactEmail = w.ContactEmail,
                GradeId = w.GradeId,
                GradeName = w.Grade?.Name,
                ExcluirDePromocion = w.ExcluirDePromocion,
                CreatedAt = w.CreatedAt,
                IsClaimed = w.ClaimedAt != null,
                ClaimedAt = w.ClaimedAt,
                ClaimedByUserId = w.ClaimedByUserId
            });
        }

        return new PagedResult<WhitelistDetailDto>
        {
            Items = fallbackDtos,
            TotalCount = fallbackTotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<WhitelistStatsDto> GetWhitelistStatsAsync()
    {
        var totalUploaded = await _context.CensusWhitelists.CountAsync();
        var totalClaimed  = await _context.CensusWhitelists.CountAsync(w => w.ClaimedAt != null);
        var totalPending  = await _context.CensusWhitelists.CountAsync(w => w.ClaimedAt == null && w.Status == "PENDIENTE");

        return new WhitelistStatsDto
        {
            TotalUploaded = totalUploaded,
            TotalClaimed  = totalClaimed,
            TotalPending  = totalPending
        };
    }

    public async Task<WhitelistDetailDto?> GetWhitelistEntryAsync(uint id)
    {
        var entry = await _context.CensusWhitelists
            .Include(w => w.Grade)
            .FirstOrDefaultAsync(w => w.Id == id);

        if (entry == null) return null;

        string decDoc;
        try
        {
            decDoc = _encryptionService.Decrypt(entry.EncryptedDocument);
        }
        catch
        {
            decDoc = "N/A";
        }

        return new WhitelistDetailDto
        {
            Id = entry.Id,
            Document = decDoc,
            DocumentHash = entry.DocumentHash,
            FullName = entry.FullName,
            ContactEmail = entry.ContactEmail,
            GradeId = entry.GradeId,
            GradeName = entry.Grade?.Name,
            ExcluirDePromocion = entry.ExcluirDePromocion,
            CreatedAt = entry.CreatedAt,
            IsClaimed = entry.ClaimedAt != null,
            ClaimedAt = entry.ClaimedAt,
            ClaimedByUserId = entry.ClaimedByUserId
        };
    }

    public async Task<bool> UpdateWhitelistEntryAsync(
        uint id,
        string fullName,
        byte gradeId,
        bool excluirDePromocion,
        uint adminUserId,
        string adminIp,
        string? contactEmail = null)
    {
        var entry = await _context.CensusWhitelists.FindAsync(id);
        if (entry == null) return false;

        if (entry.ClaimedAt != null)
            throw new InvalidOperationException("No se puede modificar una entrada de lista blanca que ya ha sido reclamada por un estudiante.");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("El nombre completo es obligatorio.");

        fullName = fullName.Trim();
        if (!Regex.IsMatch(fullName, @"^[\p{L}]+(?:[ '\-][\p{L}]+)*$"))
            throw new ArgumentException("El nombre solo puede contener letras, espacios, guiones o apóstrofes.");

        contactEmail = NormalizeAndValidateContactEmail(contactEmail, isRequired: true);

        var gradeExists = await _context.Grades.AnyAsync(g => g.Id == gradeId);
        if (!gradeExists)
            throw new ArgumentException("El grado seleccionado no es válido.");

        var oldValues = $"FullName: {entry.FullName}, ContactEmail: {entry.ContactEmail}, GradeId: {entry.GradeId}, ExcluirPromocion: {entry.ExcluirDePromocion}";

        entry.FullName = fullName;
        entry.ContactEmail = contactEmail;
        entry.GradeId = gradeId;
        entry.ExcluirDePromocion = excluirDePromocion;

        await _context.SaveChangesAsync();

        var newValues = $"FullName: {entry.FullName}, ContactEmail: {entry.ContactEmail}, GradeId: {entry.GradeId}, ExcluirPromocion: {entry.ExcluirDePromocion}";

        await _auditService.LogAsync(
            "WHITELIST_ENTRY_UPDATED",
            (int)adminUserId,
            "census_whitelist",
            (int)entry.Id,
            null,
            oldValues,
            newValues,
            $"Entrada de lista blanca actualizada: ID {id}",
            adminIp);

        return true;
    }

    public async Task<bool> DeleteWhitelistEntryAsync(uint id, uint adminUserId, string adminIp)
    {
        var entry = await _context.CensusWhitelists.FindAsync(id);
        if (entry == null) return false;

        if (entry.ClaimedAt != null)
            throw new InvalidOperationException("No se puede eliminar una entrada de lista blanca que ya ha sido reclamada.");

        _context.CensusWhitelists.Remove(entry);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(
            "WHITELIST_ENTRY_DELETED",
            (int)adminUserId,
            "census_whitelist",
            (int)id,
            null,
            null,
            null,
            $"Entrada de lista blanca eliminada: ID {id} ({entry.FullName})",
            adminIp);

        return true;
    }
}
