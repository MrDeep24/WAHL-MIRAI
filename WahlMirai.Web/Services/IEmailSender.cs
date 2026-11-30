// ============================================================================
// Módulo: Notificaciones — Abstracción de Envío SMTP
// Descripción: Contrato único para el despacho de correos HTML (OTP directo
//              y cola progresiva EmailQueueBackgroundService).
// ============================================================================

namespace WahlMirai.Web.Services;

/// <summary>
/// Contrato de envío de correos electrónicos HTML.
/// </summary>
public interface IEmailSender
{
    /// <summary>Envía un correo electrónico HTML al destinatario indicado.</summary>
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
}
