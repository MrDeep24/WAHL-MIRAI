// ============================================================================
// Módulo: Transversal — Manejo Amigable de Errores HTTP (400–500)
// Descripción: Presenta páginas de error amigables y respuestas JSON limpias
//              para solicitudes AJAX sin filtrar trazas técnicas al cliente.
// ============================================================================

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WahlMirai.Web.ViewModels;

namespace WahlMirai.Web.Controllers;

/// <summary>
/// Controlador encargado de renderizar vistas de error HTTP y respuestas AJAX genéricas.
/// </summary>
public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    /// <summary>Inicializa el controlador con el logger de eventos HTTP.</summary>
    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    /// <summary>Atiende códigos de estado HTTP (400, 401, 403, 404, 500) y registra advertencias.</summary>
    [Route("Error/{code:int?}")]
    public IActionResult Index(int? code)
    {
        var statusCode = code ?? 500;
        var path = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath ?? HttpContext.Request.Path.Value;

        var model = new ErrorViewModel
        {
            StatusCode = statusCode,
            ShowHomeButton = true,
            ShowHelpButton = true
        };

        switch (statusCode)
        {
            case 400:
                model.Title = "Solicitud incorrecta";
                model.Message = "El servidor no pudo procesar la solicitud debido a una sintaxis no válida.";
                break;
            case 401:
                model.Title = "No autorizado";
                model.Message = "Debe iniciar sesión para acceder a este recurso.";
                _logger.LogWarning("Status {StatusCode} at {Path} at {Timestamp}", statusCode, path, DateTimeOffset.UtcNow);
                break;
            case 403:
                model.Title = "Prohibido";
                model.Message = "No tiene los permisos necesarios para acceder a este recurso.";
                _logger.LogWarning("Status {StatusCode} at {Path} at {Timestamp}", statusCode, path, DateTimeOffset.UtcNow);
                break;
            case 404:
                model.Title = "No encontrado";
                model.Message = "El recurso solicitado no existe o ha sido movido.";
                _logger.LogWarning("Status {StatusCode} at {Path} at {Timestamp}", statusCode, path, DateTimeOffset.UtcNow);
                break;
            default:
                model.Title = "Error interno del servidor";
                model.Message = "Ha ocurrido un error inesperado. Por favor, inténtelo de nuevo más tarde.";
                break;
        }

        return View("Index", model);
    }

    [Route("Error/500")]
    public IActionResult Error500()
    {
        var exceptionHandlerPathFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        var path = exceptionHandlerPathFeature?.Path ?? HttpContext.Request.Path.Value;
        var error = exceptionHandlerPathFeature?.Error;

        _logger.LogError(error, "Unhandled exception at {Path} at {Timestamp}", path, DateTimeOffset.UtcNow);

        var model = new ErrorViewModel
        {
            StatusCode = 500,
            Title = "Error interno del servidor",
            Message = "Ha ocurrido un error inesperado. Nuestro equipo técnico ha sido notificado.",
            ShowHomeButton = true,
            ShowHelpButton = true
        };

        // Las solicitudes AJAX o que aceptan JSON reciben un error genérico sin detalles técnicos.
        var acceptsJson = Request.GetTypedHeaders().Accept?.Any(header =>
            string.Equals(header.MediaType.Value, "application/json", StringComparison.OrdinalIgnoreCase)) == true;
        var isAjaxRequest = string.Equals(
            Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        if (acceptsJson || isAjaxRequest)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = model.Message });
        }

        return View("Index", model);
    }
}
