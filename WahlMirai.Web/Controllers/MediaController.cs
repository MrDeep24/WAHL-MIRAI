// ============================================================================
// Módulo: M04 — Autopostulación y Revisión de Candidaturas (Entrega de Media)
// Autor del módulo: Camilo Camelo
// Descripción: Sirve de forma segura fotografías y planes de gobierno cifrados
//              (.enc) almacenados fuera de wwwroot, verificando el rol del usuario.
// ============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using WahlMirai.Web.Services;

namespace WahlMirai.Web.Controllers;

/// <summary>
/// Controlador autenticado encargado de descifrar y entregar archivos multimedia
/// y planes de gobierno de candidaturas almacenados fuera del directorio público.
/// </summary>
[Authorize]
public class MediaController : Controller
{
    private readonly IDocumentEncryptionService _docEncryptor;
    private readonly IConfiguration _config;

    /// <summary>
    /// Inicializa el controlador con el servicio de descifrado AES-256 y la configuración.
    /// </summary>
    public MediaController(IDocumentEncryptionService docEncryptor, IConfiguration config)
    {
        _docEncryptor = docEncryptor;
        _config = config;
    }

    /// <summary>
    /// Descifra bajo demanda un archivo <c>.enc</c> desde <c>App_Data</c> y lo devuelve con su MIME original.
    /// </summary>
    [HttpGet]
    [Route("Media/Serve")]
    [Route("Media/ServeDocument")]
    public IActionResult Serve(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest("Ruta de documento no especificada.");

        // Resuelve la carpeta base configurada o usa App_Data/candidacy-uploads por defecto.
        var basePath = _config["CandidacyUploads:BasePath"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "candidacy-uploads");

        // Path.GetFileName neutraliza intentos de path traversal (../) y exige extensión .enc.
        var fileName = Path.GetFileName(path);
        if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(".enc", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Archivo no válido.");

        // Validar permisos: Electores solo pueden consultar fotos y planes de gobierno públicos
        if (!User.IsInRole("ADMIN") && !User.IsInRole("SUPER_ADMIN"))
        {
            if (!fileName.StartsWith("photo_", StringComparison.OrdinalIgnoreCase) &&
                !fileName.StartsWith("plan_", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }
        }

        var fullPath = Path.Combine(basePath, "candidacies", fileName);
        if (!System.IO.File.Exists(fullPath))
            return NotFound("El documento no está disponible.");

        // Lee el texto cifrado desde disco y luego lo descifra a bytes binarios (Base64 -> byte[]).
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

        // Remueve el sufijo ".enc" para deducir el Content-Type real de la imagen o PDF.
        var originalName = fileName[..^4];
        var ext = Path.GetExtension(originalName).ToLowerInvariant();
        var contentType = ext switch
        {
            ".pdf"  => "application/pdf",
            ".png"  => "image/png",
            ".jpg"  => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _       => "application/octet-stream"
        };

        return File(fileBytes, contentType);
    }
}
