// ============================================================================
// Módulo: M06 — Escrutinio y Resultados en Tiempo Real (SignalR)
// Autor del módulo: Camilo Camelo
// Descripción: Hub de SignalR encargado de agrupar los clientes conectados por
//              elección para transmitir actualizaciones de votos en vivo.
// ============================================================================

using Microsoft.AspNetCore.SignalR;

namespace WahlMirai.Web.Hubs;

/// <summary>
/// Hub de SignalR expuesto en <c>/hubs/resultsHub</c> para gestionar salas por evento electoral.
/// Permite que la vista de escrutinio reciba nuevos conteos sin recargar la página.
/// </summary>
public class ResultsHub : Hub
{
    /// <summary>
    /// Suscribe la conexión actual del navegador al grupo del evento electoral indicado.
    /// </summary>
    public async Task JoinEventGroup(int eventId)
    {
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
