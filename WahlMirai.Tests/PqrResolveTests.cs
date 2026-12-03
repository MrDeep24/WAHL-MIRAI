// Archivo:       PqrResolveTests.cs
// Módulo:        M08 — Ayuda, Tutorial, PQR y Chatbot
// Descripción:   Pruebas unitarias para verificar el desacoplamiento entre PqrController.Resolve
//                y el envío SMTP síncrono mediante encolamiento en email_queue (RF-M08-02).
// Requerimientos: RF-M08-02.

using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using WahlMirai.Web.Controllers;
using WahlMirai.Web.Models;
using WahlMirai.Web.Services;
using WahlMirai.Web.ViewModels;

namespace WahlMirai.Tests;

/// <summary>
/// Pruebas unitarias de <see cref="PqrController.Resolve"/> para validar respuesta rápida
/// y encolamiento desacoplado en <c>email_queue</c> con <c>email_type = 'RESPUESTA_PQR'</c>.
/// </summary>
public sealed class PqrResolveTests
{
    private sealed class DelayedSmtpEmailSenderMock : IEmailSender
    {
        public int CallCount { get; private set; }

        public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
        {
            CallCount++;
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
    }

    private static JsonElement UnpackJson(IActionResult result)
    {
        var jsonResult = Assert.IsType<JsonResult>(result);
        var json = JsonSerializer.Serialize(jsonResult.Value);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task Resolve_OpenTicketWith5SecondSmtpDelayMock_RespondsUnder500MsAndQueuesRespuestaPqr()
    {
        // Arrange: contenedor DI con mock SMTP de 5 segundos y contexto InMemory
        var smtpMock = new DelayedSmtpEmailSenderMock();
        var services = new ServiceCollection();
        services.AddSingleton<IEmailSender>(smtpMock);

        var options = new DbContextOptionsBuilder<WahlMiraiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        await using var serviceProvider = services.BuildServiceProvider();
        await using var context = new WahlMiraiDbContext(options);

        var elector = new Voter
        {
            Id = 10,
            FullName = "María Gómez",
            GradeId = 1,
            RoleId = 3,
            Status = "ACTIVO",
            DocumentHash = "hash-elector-10",
            EncryptedDocument = "enc-elector-10",
            ContactEmail = "maria.gomez@test.com",
            PasswordHash = "hash"
        };

        var openTicket = new PqrTicket
        {
            Id = 100,
            UserId = elector.Id,
            Voter = elector,
            Subject = "Problema con acceso",
            Message = "No pude ingresar al tarjetón.",
            Status = "ABIERTO",
            CreatedAt = DateTime.UtcNow
        };

        context.Voters.Add(elector);
        context.PqrTickets.Add(openTicket);
        await context.SaveChangesAsync();

        var controller = new PqrController(context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    RequestServices = serviceProvider,
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, "1"),
                        new Claim(ClaimTypes.Role, "ADMIN")
                    ], "TestAuth"))
                }
            }
        };

        var dto = new PqrResponseDto
        {
            AdminResponse = "Tu acceso fue restablecido correctamente."
        };

        // Act: invocar Resolve midiendo el tiempo de respuesta del controlador
        var stopwatch = Stopwatch.StartNew();
        var result = await controller.Resolve(openTicket.Id, dto);
        stopwatch.Stop();

        // Assert 1: responde inmediatamente (< 500 ms) sin quedar bloqueado por el SMTP (5 s)
        Assert.True(
            stopwatch.ElapsedMilliseconds < 500,
            $"Se esperaba respuesta < 500 ms, pero tardó {stopwatch.ElapsedMilliseconds} ms.");
        Assert.Equal(0, smtpMock.CallCount);

        var root = UnpackJson(result);
        Assert.True(root.GetProperty("ok").GetBoolean());

        var updatedTicket = await context.PqrTickets.SingleAsync(t => t.Id == openTicket.Id);
        Assert.Equal("RESUELTO", updatedTicket.Status);
        Assert.Equal("Tu acceso fue restablecido correctamente.", updatedTicket.AdminResponse);
        Assert.Equal((uint)1, updatedTicket.RespondedByVoterId);
        Assert.NotNull(updatedTicket.RespondedAt);

        // Assert 2: existe un registro pendiente en email_queue con email_type = 'RESPUESTA_PQR'
        var queuedEmails = await context.EmailQueues.ToListAsync();
        var queued = Assert.Single(queuedEmails);
        Assert.Equal(elector.Id, queued.VoterId);
        Assert.Equal(EmailType.RESPUESTA_PQR.ToString(), queued.EmailType);
        Assert.Equal("PENDIENTE", queued.Status);
        Assert.Equal((byte)0, queued.Attempts);
    }
}
