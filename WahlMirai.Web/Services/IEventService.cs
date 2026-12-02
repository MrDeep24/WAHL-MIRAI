// ============================================================================
// Módulo: M03 — Gestión de Elecciones, Cargos y Etapas
// Autor del módulo: Camilo Camelo
// Descripción: Contrato del servicio de dominio para el ciclo de vida de los
//              procesos electorales, sus grados habilitados y candidatos.
// ============================================================================

using System.Collections.Generic;
using System.Threading.Tasks;
using WahlMirai.Web.Models;

namespace WahlMirai.Web.Services;

/// <summary>
/// DTO liviano utilizado en el buscador administrativo de electores para asociar candidatos.
/// </summary>
public class VoterSearchResultDto
{
    public uint Id { get; set; }
    public string Documento { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string GradeName { get; set; } = string.Empty;
}

/// <summary>
/// Define las operaciones CRUD, transición automática de etapas y gestión de
/// participantes para las elecciones estudiantiles.
/// </summary>
public interface IEventService
{
    /// <summary>Lista las elecciones no eliminadas actualizando sus estados según el reloj actual.</summary>
    Task<List<VotingEvent>> GetEventsAsync();

    /// <summary>Obtiene el detalle completo de una elección (candidatos, propuestas y grados).</summary>
    Task<VotingEvent?> GetEventByIdAsync(uint id);

    /// <summary>Crea una elección de tipo PERSONAS validando etapas contiguas y exclusividad por cargo.</summary>
    Task<VotingEvent> CreateEventAsync(VotingEvent newEvent, List<byte> gradeIds, string clientIp);

    /// <summary>Actualiza una elección vigente (bloqueado en FINALIZADA por RN-7.2) y sincroniza grados.</summary>
    Task<VotingEvent?> UpdateEventAsync(VotingEvent updatedEvent, List<byte> gradeIds, string clientIp);

    /// <summary>Marca una elección como ELIMINADO de forma lógica preservando votos e historial (RN-7.1).</summary>
    Task<bool> SoftDeleteEventAsync(uint id, string clientIp, int? adminUserId = null);

    /// <summary>Inscribe administrativamente un candidato en un evento en estado PROGRAMADA.</summary>
    Task<Candidate> AddCandidateAsync(uint eventId, uint voterId, string? slogan, string? photoUrl, string clientIp);

    /// <summary>Registra una opción temática (herencia de diseño para elecciones TEMAS).</summary>
    Task<Candidate> AddProposalOptionAsync(uint eventId, string name, string? slogan, string? photoUrl, string clientIp);

    /// <summary>Busca electores activos por nombre o hash de documento para asignación rápida.</summary>
    Task<List<VoterSearchResultDto>> SearchVoterAsync(string term);
}
