// ============================================================================
// Módulo: M05 — Proceso de Votación y Control de Voto Único
// Autor del módulo: Camilo Camelo
// Descripción: Controlador del elector para visualizar su panel de elecciones,
//              consultar propuestas, abrir el tarjetón y confirmar el sufragio.
// ============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WahlMirai.Web.Services;

namespace WahlMirai.Web.Controllers;

/// <summary>
/// Controlador de experiencia electoral para usuarios con rol <c>ELECTOR</c>.
/// </summary>
[Authorize(Roles = "ELECTOR")]
public class ElectorController : Controller
{
    private readonly IVotingService _votingService;
    private readonly ICandidacyService _candidacyService;

    /// <summary>
    /// Inyecta los servicios de votación y candidaturas para el panel del estudiante.
    /// </summary>
    public ElectorController(IVotingService votingService, ICandidacyService candidacyService)
    {
        _votingService = votingService;
        _candidacyService = candidacyService;
    }

    /// <summary>
    /// Muestra el dashboard del elector con sus votaciones elegibles y métricas de participación.
    /// </summary>
    public async Task<IActionResult> Dashboard()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

        // Use the dashboard method that returns all relevant events for the elector's grade
        var events = await _votingService.GetEventsForVoterDashboardAsync(userId);
        var myPostulations = await _candidacyService.GetMyPostulationsAsync(userId);
        
        // Enhance with participation status and postulation info
        var eventsWithStatus = new List<dynamic>();
        foreach(var e in events)
        {
            bool hasVoted = await _votingService.HasVotedAsync(userId, (int)e.Id);
            var postulation = myPostulations.FirstOrDefault(p => p.EventId == e.Id);
            eventsWithStatus.Add(new { 
                Event = e, 
                HasVoted = hasVoted, 
                Status = e.Status,
                MyPostulation = postulation
            });
        }

        ViewBag.Events = eventsWithStatus;
        ViewBag.GradeName = await _votingService.GetVoterGradeNameAsync(userId);

        // Métricas rápidas para Bento Grid
        int totalEvents = eventsWithStatus.Count;
        int totalVoted = eventsWithStatus.Count(x => (bool)x.HasVoted);
        int totalActiveToVote = eventsWithStatus.Count(x => (string)x.Status == "ACTIVA" && !(bool)x.HasVoted);
        int totalInscriptions = eventsWithStatus.Count(x => (string)x.Status == "INSCRIPCION");
        int participationPercent = totalEvents > 0 ? (int)Math.Round((double)totalVoted / totalEvents * 100) : 0;

        ViewBag.TotalEvents = totalEvents;
        ViewBag.TotalVoted = totalVoted;
        ViewBag.TotalActiveToVote = totalActiveToVote;
        ViewBag.TotalInscriptions = totalInscriptions;
        ViewBag.ParticipationPercent = participationPercent;

        return View();
    }

    /// <summary>
    /// Redirige según la etapa actual del evento o renderiza el tarjetón de votación en etapa ACTIVA.
    /// </summary>
    public async Task<IActionResult> Votar(int id)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

        var events = await _votingService.GetEventsForVoterDashboardAsync(userId);
        var currentEvent = events.FirstOrDefault(e => e.Id == id);
        
        if (currentEvent == null)
        {
            TempData["Error"] = "El proceso electoral no está disponible para tu grado o no existe.";
            return RedirectToAction(nameof(Dashboard));
        }

        // Si la elección está en etapa de INSCRIPCION
        if (currentEvent.Status == "INSCRIPCION")
        {
            TempData["Info"] = "Este proceso electoral se encuentra actualmente en etapa de Inscripción de Candidatos.";
            var postulations = await _candidacyService.GetMyPostulationsAsync(userId);
            var myPost = postulations.FirstOrDefault(p => p.EventId == currentEvent.Id);
            if (myPost != null)
            {
                return RedirectToAction("Status", "Candidacy", new { id = myPost.CandidateId });
            }
            return RedirectToAction("Apply", "Candidacy", new { id = currentEvent.Id });
        }

        // Si la elección está en etapa de PROPUESTAS
        if (currentEvent.Status == "PROPUESTAS")
        {
            TempData["Info"] = "Este proceso electoral se encuentra actualmente en etapa de Consulta de Propuestas.";
            return RedirectToAction(nameof(Propuestas), new { id = currentEvent.Id });
        }

        // Si la elección ya finalizó
        if (currentEvent.Status == "FINALIZADA")
        {
            return RedirectToAction("Index", "Results", new { id = currentEvent.Id });
        }

        // Si la elección aún está programada y no ha iniciado inscripción
        if (currentEvent.Status == "PROGRAMADA")
        {
            TempData["Info"] = $"Este proceso electoral aún no ha iniciado. Las inscripciones inician el {currentEvent.RegistrationStartDate:dd/MM/yyyy} a las {currentEvent.RegistrationStartTime:HH:mm}.";
            return RedirectToAction(nameof(Dashboard));
        }

        // Si ya votó
        if (await _votingService.HasVotedAsync(userId, id))
        {
            TempData["Info"] = "Ya has participado en esta elección. Puedes consultar los resultados.";
            return RedirectToAction("Index", "Results", new { id = currentEvent.Id });
        }

        var candidates = await _votingService.GetCandidatesForEventAsync(id);
        if (candidates == null || !candidates.Any())
        {
            TempData["Error"] = "Aún no hay candidatos aprobados registrados para esta elección.";
            return RedirectToAction(nameof(Dashboard));
        }

        ViewBag.EventId = id;
        ViewBag.EventTitle = currentEvent.Title;
        ViewBag.Candidates = candidates;
        return View();
    }

    /// <summary>
    /// Presenta el catálogo de candidatos aprobados y sus planes de gobierno para consulta previa.
    /// </summary>
    public async Task<IActionResult> Propuestas(int id)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

        var events = await _votingService.GetEventsForVoterDashboardAsync(userId);
        var currentEvent = events.FirstOrDefault(e => e.Id == id);
        
        if (currentEvent == null)
        {
            TempData["Error"] = "El proceso electoral no está disponible para tu grado.";
            return RedirectToAction(nameof(Dashboard));
        }

        // Permitir acceso en PROPUESTAS, ACTIVA y FINALIZADA (todos pueden ver candidatos y planes)
        if (currentEvent.Status != "PROPUESTAS" && currentEvent.Status != "ACTIVA" && currentEvent.Status != "FINALIZADA")
        {
            TempData["Info"] = "La consulta de propuestas no está disponible en la etapa actual del proceso electoral.";
            return RedirectToAction(nameof(Dashboard));
        }

        var candidates = await _votingService.GetCandidatesForEventAsync(id);
        ViewBag.Event = currentEvent;
        ViewBag.Candidates = candidates;
        return View();
    }

    /// <summary>
    /// Registra de forma transaccional el sufragio único y anónimo del elector para la elección dada.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarVoto(int eventId, int candidateId)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        var result = await _votingService.CastVoteDetailedAsync(userId, eventId, candidateId, ip);

        if (result.Success)
        {
            TempData["Success"] = "¡Tu voto ha sido registrado exitosamente!";
            return RedirectToAction(nameof(Dashboard));
        }

        TempData["Error"] = result.ErrorMessage
            ?? "Hubo un problema al registrar tu voto. Es posible que ya hayas participado.";
        return RedirectToAction(nameof(Dashboard));
    }
}

