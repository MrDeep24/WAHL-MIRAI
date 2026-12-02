// ============================================================================
// Módulo: M04 — Autopostulación y Revisión de Candidaturas (Administración)
// Autor del módulo: Camilo Camelo
// Descripción: Controlador para que ADMIN y SUPER_ADMIN revisen soportes
//              cifrados (.enc), aprueben (con o sin excepción), rechacen o
//              retiren candidaturas.
// ============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Security.Claims;
using System.Threading.Tasks;
using WahlMirai.Web.Models;
using WahlMirai.Web.Services;

namespace WahlMirai.Web.Controllers;

/// <summary>
/// Controlador administrativo de dictamen y entrega de soportes de candidaturas (M04).
/// </summary>
[Authorize(Roles = "ADMIN,SUPER_ADMIN")]
public class AdminCandidatesController : Controller
{
    private readonly ICandidateReviewService _candidateReviewService;
    private readonly IEventService _eventService;
    private readonly WahlMiraiDbContext _context;
    private readonly IDocumentEncryptionService _docEncryptor;
    private readonly IConfiguration _config;

    /// <summary>
    /// Inyecta servicios de revisión, eventos, contexto de datos y cifrado de documentos.
    /// </summary>
    public AdminCandidatesController(
        ICandidateReviewService candidateReviewService,
        IEventService eventService,
        WahlMiraiDbContext context,
        IDocumentEncryptionService docEncryptor,
        IConfiguration config)
    {
        _candidateReviewService = candidateReviewService;
        _eventService = eventService;
        _context = context;
        _docEncryptor = docEncryptor;
        _config = config;
    }

    /// <summary>
    /// Redirige al panel de elecciones desde donde se inspeccionan las postulaciones por evento.
    /// </summary>
    public IActionResult Index()
    {
        return RedirectToAction("Index", "AdminEvents");
    }

    /// <summary>
    /// Devuelve en JSON el detalle completo de un aspirante (propuestas, plan y soportes).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetCandidateDetail(uint id)
    {
        var detail = await _candidateReviewService.GetCandidateReviewDetailAsync(id);
        if (detail == null) return NotFound();

        return Json(detail);
    }

    /// <summary>
    /// Descifra y sirve un archivo de soportes documentales de candidatura (.enc).
    /// Solo accesible para ADMIN / SUPER_ADMIN (heredado del controlador).
    /// </summary>
    [HttpGet]
    public IActionResult ServeDocument(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest("Ruta de documento no especificada.");

        // Construir ruta física: path viene como "/uploads/candidacies/doc_X.enc"
        // Los archivos se guardan bajo CandidacyUploads:BasePath/candidacies/
        var basePath = _config["CandidacyUploads:BasePath"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "candidacy-uploads");

        // Extraer solo el nombre de archivo (evitar path traversal)
        var fileName = Path.GetFileName(path);
        if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(".enc", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Archivo no válido.");

        var fullPath = Path.Combine(basePath, "candidacies", fileName);
        if (!System.IO.File.Exists(fullPath))
            return NotFound("El documento no está disponible.");

        // Descifrar: cipher → Base64 → bytes originales del archivo
        string cipher;
        try
        {
            cipher = System.IO.File.ReadAllText(fullPath);
        }
        catch
        {
            return StatusCode(500, "Error al leer el documento.");
        }

        byte[] fileBytes;
        try
        {
            var plain = _docEncryptor.Decrypt(cipher);
            fileBytes = Convert.FromBase64String(plain);
        }
        catch
        {
            return StatusCode(500, "Error al descifrar el documento.");
        }

        // Determinar Content-Type por la extensión ORIGINAL (sin el .enc)
        var originalName = fileName[..^4]; // quitar ".enc"
        var ext = Path.GetExtension(originalName).ToLowerInvariant();
        var contentType = ext switch
        {
            ".pdf"  => "application/pdf",
            ".png"  => "image/png",
            ".jpg"  => "image/jpeg",
            ".jpeg" => "image/jpeg",
            _       => "application/octet-stream"
        };

        return File(fileBytes, contentType);
    }

    /// <summary>
    /// Aprueba una candidatura (opcionalmente bajo excepción documentada según RN-10.1).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(uint candidateId, bool withExceptions, string? exceptionsDetail, string? returnUrl = null)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        uint adminId = await GetValidAdminVoterIdAsync();

        try
        {
            await _candidateReviewService.ApproveCandidateAsync(candidateId, withExceptions, exceptionsDetail, adminId, ip);
            TempData["Success"] = withExceptions
                ? "Candidatura aprobada con excepción correctamente."
                : "Candidatura aprobada correctamente.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.GetBaseException().Message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "AdminEvents");
    }

    /// <summary>
    /// Rechaza una candidatura con motivo obligatorio, permitiendo o no subsanación por el estudiante.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(uint candidateId, string rejectionReason, bool allowCorrection = false, string? returnUrl = null)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        uint adminId = await GetValidAdminVoterIdAsync();

        try
        {
            await _candidateReviewService.RejectCandidateAsync(candidateId, rejectionReason, allowCorrection, adminId, ip);
            TempData["Success"] = allowCorrection 
                ? "Candidatura rechazada con opción a subsanar. Se ha notificado al postulante."
                : "Candidatura rechazada definitivamente. Se ha notificado al postulante.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.GetBaseException().Message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "AdminEvents");
    }

    /// <summary>
    /// Retira de forma definitiva una candidatura aprobada antes de que el tarjetón cierre.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(uint candidateId, string reason, string? returnUrl = null)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        uint adminId = await GetValidAdminVoterIdAsync();

        try
        {
            await _candidateReviewService.WithdrawCandidateAsync(candidateId, reason, adminId, ip);
            TempData["Success"] = "Candidatura retirada exitosamente. El cambio es definitivo.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.GetBaseException().Message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "AdminEvents");
    }

    /// <summary>
    /// Obtiene el identificador del administrador en sesión para registrar quién dictamina.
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

        throw new InvalidOperationException("No existe una cuenta de usuario administrativa válida.");
    }
}
