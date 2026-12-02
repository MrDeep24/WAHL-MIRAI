// ============================================================================
// Módulo: M03 — Gestión de Elecciones, Cargos y Etapas
// Autor del módulo: Camilo Camelo
// Descripción: Controlador administrativo para crear, editar y dar de baja
//              lógica los procesos electorales, grados y requisitos por cargo.
// ============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using WahlMirai.Web.Models;
using WahlMirai.Web.Services;

namespace WahlMirai.Web.Controllers;

/// <summary>
/// Panel de administración de procesos electorales (accesible para ADMIN y SUPER_ADMIN).
/// </summary>
[Authorize(Roles = "ADMIN,SUPER_ADMIN")]
public class AdminEventsController : Controller
{
    private readonly IEventService _eventService;
    private readonly ICandidateReviewService _candidateReviewService;
    private readonly WahlMiraiDbContext _context;

    /// <summary>
    /// Inyecta el servicio de eventos, el revisor de candidaturas y el contexto de datos.
    /// </summary>
    public AdminEventsController(
        IEventService eventService,
        ICandidateReviewService candidateReviewService,
        WahlMiraiDbContext context)
    {
        _eventService = eventService;
        _candidateReviewService = candidateReviewService;
        _context = context; 
    }

    /// <summary>
    /// Muestra el listado principal de elecciones registradas y sus estados actualizados.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var events = await _eventService.GetEventsAsync();
        return View(events);
    }

    /// <summary>
    /// Prepara el formulario de creación con etapas contiguas sugeridas y cargos disponibles.
    /// </summary>
    public IActionResult Create()
    {
        ViewBag.Grades = _context.Grades.ToList();
        var allActivePositions = _context.ElectionPositions.Where(p => p.Status == "ACTIVO").ToList();
        ViewBag.Positions = allActivePositions;

        // Identifica qué cargos ya tienen una votación activa o pendiente para evitar duplicidad simultánea.
        var now = DateTime.Now;
        var activePositionIds = _context.VotingEvents
            .Where(e => e.ElectionType == "PERSONAS" && e.Status != "ELIMINADO")
            .AsEnumerable()
            .Where(e => e.VotingEndDate.ToDateTime(e.VotingEndTime) > now)
            .Select(e => e.PositionId)
            .Distinct()
            .ToList();
        ViewBag.ActivePositionIds = activePositionIds;

        var firstPos = allActivePositions.FirstOrDefault(p => !activePositionIds.Contains(p.Id))
                       ?? allActivePositions.FirstOrDefault();
        var firstPosId = firstPos?.Id ?? 1;

        ViewBag.PositionRequirements = _context.PositionRequirements
            .Where(pr => pr.PositionId == firstPosId)
            .OrderBy(pr => pr.DisplayOrder)
            .ToList();

        // Ventanas por defecto: Inscripción (2 días) -> Propuestas (2 días) -> Votación (1 día).
        var today = DateTime.Now;
        var regEndDate = DateOnly.FromDateTime(today.AddDays(2));
        var regEndTime = new TimeOnly(18, 0);
        var propEndDate = DateOnly.FromDateTime(today.AddDays(4));
        var propEndTime = new TimeOnly(8, 0);

        return View("Form", new VotingEvent { 
            PositionId = firstPosId,
            ElectionType = "PERSONAS",
            RegistrationStartDate = DateOnly.FromDateTime(today),
            RegistrationStartTime = new TimeOnly(today.Hour, today.Minute),
            RegistrationEndDate = regEndDate,
            RegistrationEndTime = regEndTime,

            ProposalsStartDate = regEndDate,
            ProposalsStartTime = regEndTime,
            ProposalsEndDate = propEndDate,
            ProposalsEndTime = propEndTime,

            VotingStartDate = propEndDate,
            VotingStartTime = propEndTime,
            VotingEndDate = propEndDate,
            VotingEndTime = new TimeOnly(16, 0)
        });
    }

    /// <summary>
    /// Crea un nuevo proceso electoral de tipo PERSONAS y persiste sus requisitos documentales.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VotingEvent model, List<byte> gradeIds, string? requirementsJson)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        try
        {
            model.CreatedByVoterId = await GetValidAdminVoterIdAsync();
            if (model.ElectionType != "PERSONAS")
            {
                throw new ArgumentException("Solo se admiten procesos electorales de tipo PERSONAS (RF-M03-01).");
            }

            if (model.PositionId == 0)
            {
                model.PositionId = (await _context.ElectionPositions.FirstOrDefaultAsync(p => p.Status == "ACTIVO"))?.Id ?? 1;
            }

            var createdEvent = await _eventService.CreateEventAsync(model, gradeIds, ip);
            
            // Guardar requisitos de candidatura configurados para este cargo
            await SavePositionRequirementsAsync(model.PositionId, requirementsJson);

            TempData["Success"] = "Proceso electoral creado correctamente. Ahora puedes añadir temas o candidatos.";
            return RedirectToAction(nameof(Edit), new { id = createdEvent.Id });
        }
        catch (Exception ex)
        {
            // Ante fallo de validación, recarga catálogos para re-renderizar el formulario sin perder datos.
            TempData["Error"] = GetErrorMessage(ex);
            ViewBag.Grades = _context.Grades.ToList();
            ViewBag.Positions = _context.ElectionPositions.Where(p => p.Status == "ACTIVO").ToList();
            var nowTime = DateTime.Now;
            ViewBag.ActivePositionIds = _context.VotingEvents
                .Where(e => e.ElectionType == "PERSONAS" && e.Status != "ELIMINADO")
                .AsEnumerable()
                .Where(e => e.VotingEndDate.ToDateTime(e.VotingEndTime) > nowTime)
                .Select(e => e.PositionId)
                .Distinct()
                .ToList();
            ViewBag.PositionRequirements = _context.PositionRequirements
                .Where(pr => pr.PositionId == model.PositionId)
                .OrderBy(pr => pr.DisplayOrder)
                .ToList();
            return View("Form", model);
        }
    }

    /// <summary>
    /// Carga la vista de edición (o solo lectura si el evento está FINALIZADA) y la revisión de candidatos.
    /// </summary>
    public async Task<IActionResult> Edit(uint id)
    {
        var ev = await _eventService.GetEventByIdAsync(id);
        if (ev == null) return NotFound();

        ViewBag.Grades = _context.Grades.ToList();
        ViewBag.Positions = _context.ElectionPositions.Where(p => p.Status == "ACTIVO").ToList();
        ViewBag.PositionRequirements = _context.PositionRequirements
            .Where(pr => pr.PositionId == ev.PositionId)
            .OrderBy(pr => pr.DisplayOrder)
            .ToList();

        if (ev.ElectionType == "PERSONAS")
        {
            ViewBag.CandidatesForReview = await _candidateReviewService.GetCandidatesForReviewAsync(id, null);
        }

        // RN-7.2: Las elecciones finalizadas se muestran en modo estrictamente de solo lectura.
        ViewBag.IsReadOnly = (ev.Status == "FINALIZADA");
        return View("Form", ev);
    }

    /// <summary>
    /// Guarda cambios de fechas, grados y requisitos de una elección que no haya finalizado.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VotingEvent model, List<byte> gradeIds, string? requirementsJson)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        try
        {
            var existing = await _eventService.GetEventByIdAsync(model.Id);
            if (existing == null) return NotFound();
            if (existing.Status == "FINALIZADA")
            {
                TempData["Error"] = "No se puede editar un proceso electoral en estado FINALIZADA. La elección es de solo lectura (RN-7.2).";
                return RedirectToAction("Edit", new { id = model.Id });
            }

            model.CreatedByVoterId = await GetValidAdminVoterIdAsync();
            if (model.ElectionType != "PERSONAS")
            {
                throw new ArgumentException("Solo se admiten procesos electorales de tipo PERSONAS (RF-M03-01).");
            }

            if (model.PositionId == 0)
            {
                model.PositionId = (await _context.ElectionPositions.FirstOrDefaultAsync(p => p.Status == "ACTIVO"))?.Id ?? 1;
            }

            var updated = await _eventService.UpdateEventAsync(model, gradeIds, ip);
            if (updated == null) return NotFound();

            // Guardar requisitos de candidatura configurados para este cargo
            await SavePositionRequirementsAsync(model.PositionId, requirementsJson);
            
            TempData["Success"] = "Proceso electoral actualizado correctamente.";
            return RedirectToAction("Edit", new { id = model.Id }); 
        }
        catch (Exception ex)
        {
            TempData["Error"] = GetErrorMessage(ex);
            ViewBag.Grades = _context.Grades.ToList();
            ViewBag.Positions = _context.ElectionPositions.Where(p => p.Status == "ACTIVO").ToList();
            ViewBag.PositionRequirements = _context.PositionRequirements
                .Where(pr => pr.PositionId == model.PositionId)
                .OrderBy(pr => pr.DisplayOrder)
                .ToList();
            if (model.ElectionType == "PERSONAS")
            {
                ViewBag.CandidatesForReview = await _candidateReviewService.GetCandidatesForReviewAsync(model.Id, null);
            }
            return View("Form", model);
        }
    }

    /// <summary>
    /// Endpoint AJAX que devuelve en JSON los requisitos configurados para un cargo electoral.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPositionRequirements(uint positionId)
    {
        var reqs = await _context.PositionRequirements
            .Where(pr => pr.PositionId == positionId)
            .OrderBy(pr => pr.DisplayOrder)
            .Select(pr => new {
                id = pr.Id,
                description = pr.Description,
                isMandatory = pr.IsMandatory,
                displayOrder = pr.DisplayOrder
            })
            .ToListAsync();

        return Json(reqs);
    }

    /// <summary>
    /// Sincroniza la lista de requisitos documentales enviados en JSON con la tabla <c>position_requirements</c>.
    /// </summary>
    private async Task SavePositionRequirementsAsync(uint positionId, string? requirementsJson)
    {
        if (string.IsNullOrWhiteSpace(requirementsJson) || positionId == 0) return;

        try
        {
            var items = System.Text.Json.JsonSerializer.Deserialize<List<RequirementInputDto>>(requirementsJson, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (items == null) return;

            var existing = await _context.PositionRequirements
                .Include(r => r.CandidacyDocuments)
                .Where(r => r.PositionId == positionId)
                .ToListAsync();

            byte order = 1;
            var processedIds = new HashSet<uint>();

            foreach (var item in items)
            {
                var desc = item.Description?.Trim();
                if (string.IsNullOrWhiteSpace(desc)) continue;

                PositionRequirement? match = null;
                if (item.Id > 0)
                {
                    match = existing.FirstOrDefault(r => r.Id == item.Id);
                }
                if (match == null)
                {
                    match = existing.FirstOrDefault(r => !processedIds.Contains(r.Id) && r.Description.Equals(desc, StringComparison.OrdinalIgnoreCase));
                }

                if (match != null)
                {
                    match.Description = desc;
                    match.IsMandatory = item.IsMandatory;
                    match.DisplayOrder = order++;
                    processedIds.Add(match.Id);
                }
                else
                {
                    var newReq = new PositionRequirement
                    {
                        PositionId = positionId,
                        Description = desc,
                        IsMandatory = item.IsMandatory,
                        DisplayOrder = order++
                    };
                    _context.PositionRequirements.Add(newReq);
                }
            }

            // Eliminar requisitos que el admin quitó si no tienen documentos enlazados
            foreach (var exReq in existing)
            {
                if (!processedIds.Contains(exReq.Id))
                {
                    if (!exReq.CandidacyDocuments.Any())
                    {
                        _context.PositionRequirements.Remove(exReq);
                    }
                    else
                    {
                        exReq.IsMandatory = false;
                    }
                }
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception)
        {
            // Silencioso para no romper flujo principal en caso de parseo de requerimientos
        }
    }

    /// <summary>
    /// Realiza el borrado lógico (estado ELIMINADO) de una elección preservando sus votos e historial.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(uint id)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        var adminId = (int)await GetValidAdminVoterIdAsync();
        var success = await _eventService.SoftDeleteEventAsync(id, ip, adminId);
        if (success) TempData["Success"] = "Proceso electoral eliminado (lógico) correctamente.";
        else TempData["Error"] = "No se pudo eliminar el proceso electoral.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Permite al administrador agregar un candidato manualmente en eventos en estado PROGRAMADA.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCandidate(uint eventId, uint voterId, string? slogan, string? photoUrl)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        try
        {
            var ev = await _eventService.GetEventByIdAsync(eventId);
            if (ev == null) return NotFound();
            if (ev.Status == "FINALIZADA")
            {
                TempData["Error"] = "No se pueden gestionar candidatos en una elección FINALIZADA (RN-7.2).";
                return RedirectToAction("Edit", new { id = eventId });
            }

            await _eventService.AddCandidateAsync(eventId, voterId, slogan, photoUrl, ip);
            TempData["Success"] = "Candidato añadido correctamente.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = GetErrorMessage(ex);
        }
        return RedirectToAction("Edit", new { id = eventId });
    }

    /// <summary>
    /// Agrega una opción de votación temática (legado para eventos de tipo TEMAS).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddProposalOption(uint eventId, string name, string? slogan, string? photoUrl)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        try
        {
            var ev = await _eventService.GetEventByIdAsync(eventId);
            if (ev == null) return NotFound();
            if (ev.Status == "FINALIZADA")
            {
                TempData["Error"] = "No se pueden gestionar opciones en una elección FINALIZADA (RN-7.2).";
                return RedirectToAction("Edit", new { id = eventId });
            }

            await _eventService.AddProposalOptionAsync(eventId, name, slogan, photoUrl, ip);
            TempData["Success"] = "Opción temática añadida correctamente.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = GetErrorMessage(ex);
        }
        return RedirectToAction("Edit", new { id = eventId });
    }

    /// <summary>
    /// Endpoint AJAX para autocompletado de electores activos por nombre o documento.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> SearchVoter(string term)
    {
        var results = await _eventService.SearchVoterAsync(term);
        return Json(results);
    }

    /// <summary>
    /// Obtiene el ID del administrador autenticado (o un respaldo válido) para registrar el creador del evento.
    /// </summary>
    private async Task<uint> GetValidAdminVoterIdAsync()
    {
        if (uint.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out uint parsedId))
        {
            if (await _context.Voters.AnyAsync(v => v.Id == parsedId))
                return parsedId;
        }

        var anyVoter = await _context.Voters.FirstOrDefaultAsync(v => v.Status != "ELIMINADO");
        if (anyVoter != null)
            return anyVoter.Id;

        throw new InvalidOperationException("No existe ninguna cuenta de usuario en la base de datos para asociar como creador del evento.");
    }

    private static string GetErrorMessage(Exception ex)
    {
        var baseEx = ex.GetBaseException();
        return baseEx.Message;
    }
}

public class RequirementInputDto
{
    public uint Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsMandatory { get; set; } = true;
}

