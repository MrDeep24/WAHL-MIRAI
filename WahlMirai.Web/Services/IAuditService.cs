// ============================================================================
// Módulo: Seguridad y Auditoría — Trazabilidad Forense (RN-8)
// Descripción: Servicio transversal que registra en audit_log toda operación
//              sensible (altas, ediciones, bajas, votos, recuperación y acceso).
// ============================================================================

using WahlMirai.Web.Models;

namespace WahlMirai.Web.Services;

/// <summary>
/// Define el registro centralizado de eventos de auditoría en base de datos.
/// </summary>
public interface IAuditService
{
    /// <summary>Registra un evento forense con usuario responsable, entidad afectada e IP.</summary>
    Task LogAsync(string action, int? voterId, string targetEntity, int? targetId,
        string? fieldName, string? oldValue, string? newValue, string? details, string? ipAddress);
}

/// <summary>
/// Implementación EF Core de <see cref="IAuditService"/> sobre la tabla <c>audit_log</c>.
/// </summary>
public class AuditService : IAuditService
{
    private readonly WahlMiraiDbContext _context;

    /// <summary>Inicializa el servicio de auditoría con el contexto de base de datos.</summary>
    public AuditService(WahlMiraiDbContext context)
    {
        _context = context;
    }

    /// <summary>Persiste de forma inmutable una entrada de auditoría con marca temporal UTC.</summary>
    public async Task LogAsync(string action, int? voterId, string targetEntity, int? targetId,
        string? fieldName, string? oldValue, string? newValue, string? details, string? ipAddress)
    {
        var log = new AuditLog
        {
            Action       = action,
            VoterId      = voterId.HasValue ? (uint?)voterId.Value : null,
            TargetEntity = targetEntity,
            TargetId     = targetId,
            FieldName    = fieldName,
            OldValue     = oldValue,
            NewValue     = newValue,
            Details      = details,
            IpAddress    = ipAddress,
            OccurredAt   = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}
