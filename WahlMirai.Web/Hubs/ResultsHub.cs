// ============================================================================
// Módulo: M06 — Escrutinio y Resultados en Tiempo Real (SignalR)
// Autor del módulo: Camilo Camelo
// Descripción: Hub de SignalR encargado de agrupar los clientes conectados por
//              elección para transmitir actualizaciones de votos en vivo.
// ============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WahlMirai.Web.Models;
using WahlMirai.Web.Services;

namespace WahlMirai.Web.Hubs;

/// <summary>
/// Hub de SignalR expuesto en <c>/hubs/resultsHub</c> para gestionar salas por evento electoral.
/// Permite que la vista de escrutinio reciba nuevos conteos sin recargar la página, aplicando RN-4, RN-4.1 y RN-5.
/// </summary>
[Authorize]
public class ResultsHub : Hub
{
    private readonly WahlMiraiDbContext _context;
    private readonly IVotingService _votingService;

    /// <summary>
    /// Inicializa el hub con el contexto de datos y el servicio de votación para validar acceso a salas.
    /// </summary>
    public ResultsHub(WahlMiraiDbContext context, IVotingService votingService)
    {
        _context = context;
        _votingService = votingService;
    }

    /// <summary>
    /// Suscribe la conexión actual del navegador al grupo del evento electoral indicado, validando RN-4, RN-4.1 y RN-5.
    /// </summary>
    public async Task JoinEventGroup(int eventId)
    {
        var votingEvent = await _context.VotingEvents.FindAsync((uint)eventId);
        if (votingEvent == null)
        {
            throw new HubException("Proceso electoral no encontrado.");
        }

        var role = Context.User?.FindFirstValue(ClaimTypes.Role);
        if (role != "ADMIN" && role != "SUPER_ADMIN")
        {
            var userIdStr = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
            {
                throw new HubException("No autorizado.");
            }

            if (votingEvent.Status == "ACTIVA")
            {
                bool hasVoted = await _votingService.HasVotedAsync(userId, eventId);
                if (!hasVoted)
                {
                    throw new HubException("Debes emitir tu voto antes de consultar resultados en vivo (RN-4).");
                }
            }
            else if (votingEvent.Status == "FINALIZADA")
            {
                var voter = await _context.Voters.FindAsync((uint)userId);
                if (voter == null)
                {
                    throw new HubException("No autorizado.");
                }

                bool gradeIsEnabled = await _context.EventGrades
                    .AnyAsync(eg => eg.VotingEventId == (uint)eventId && eg.GradeId == voter.GradeId);
                if (!gradeIsEnabled)
                {
                    throw new HubException("Tu grado escolar no está habilitado para esta elección (RN-4.1).");
                }
            }
            else
            {
                throw new HubException("Los resultados no están disponibles en la etapa actual.");
            }
        }

        // Cada elección tiene su propio grupo ("Event_{id}") para aislar notificaciones.
        await Groups.AddToGroupAsync(Context.ConnectionId, $"Event_{eventId}");
    }

    /// <summary>
    /// Retira la conexión actual del grupo del evento electoral indicado.
    /// </summary>
    public async Task LeaveEventGroup(int eventId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Event_{eventId}");
    }
}
