# -*- coding: utf-8 -*-
"""
Módulo para construir el Capítulo 10: CONSTRUCCIÓN DEL SOFTWARE
bajo Normas APA 7ma Edición.
"""

from docx.shared import Inches, Pt
from generate_apa_report import (
    add_body_p, add_bullet_p, add_heading_level_1, add_heading_level_2,
    add_heading_level_3, add_heading_level_4, add_apa_table, add_code_block
)

def build_section_10(doc):
    add_heading_level_1(doc, "10. CONSTRUCCIÓN DEL SOFTWARE")
    
    add_heading_level_2(doc, "10.1. BASE DE DATOS PARA EL SOFTWARE A PARTIR DEL MODELO DE DATOS")
    add_body_p(doc,
        "La base de datos wahl_mirai_db fue materializada en el motor MySQL Server 8.0+ aplicando el script consolidado "
        "docs/wahl_mirai_db_v3_0_completo.sql. La persistencia opera bajo el juego de caracteres utf8mb4 y el cotejo "
        "utf8mb4_unicode_ci, asegurando compatibilidad completa con caracteres especiales, acentos y nombres internacionales.")

    add_heading_level_3(doc, "10.1.1. Objetos de la Base de Datos (Procedimientos Almacenados, Vistas, Disparadores)")
    add_body_p(doc,
        "El diseño de objetos en base de datos responde a un análisis de ingeniería de software sobre el balance entre "
        "lógica de base de datos y servicios de dominio en la aplicación:")
    
    add_heading_level_4(doc, "Vistas Optimizadas SQL Mapeadas en Entity Framework Core.")
    add_body_p(doc,
        "El sistema implementa 5 vistas SQL keyless (.HasNoKey()) registradas formalmente en WahlMiraiDbContext para optimizar "
        "consultas frecuentes y complejas directamente en el motor:")
    
    views_headers = ["Nombre de Vista SQL", "Entidad C# Mapeada", "Propósito y Optimización Implementada"]
    views_data = [
        ["vw_vote_counts", "VwVoteCount.cs", "Precalcula votos absolutos y porcentajes relativos por candidato en tiempo real mediante funciones de ventana SUM(...) OVER (PARTITION BY ve.id). Excluye procesos con soft-delete (status!='ELIMINADO', RN-7.1) y solo contabiliza candidatos APROBADOS o voto en blanco."],
        ["vw_active_census", "VwActiveCensu.cs", "Optimiza la consulta paginada de electores en estado ACTIVO e INACTIVO en M02, resolviendo el nombre legible del grado escolar (grades.name) mediante un JOIN interno directo en MySQL."],
        ["vw_pending_whitelist", "VwPendingWhitelist.cs", "Proyecta las entradas de lista blanca aún no reclamadas (claimed_at IS NULL), visualizando el correo preautorizado contact_email para la administración y seguimiento de M02."],
        ["vw_pending_email_queue", "VwPendingEmailQueue.cs", "Filtra los correos encolados en estado PENDIENTE uniendo datos del destinatario (users.contact_email, users.full_name) para el consumo progresivo del background worker."],
        ["vw_pending_candidacies", "VwPendingCandidacy.cs", "Proyecta las postulaciones pendientes (M04), calculando en subconsultas los requisitos obligatorios del cargo y los documentos ya subidos para determinar elegibilidad de aprobación directa."]
    ]
    add_apa_table(doc, "Tabla 11", "Vistas SQL Optimizadas del Esquema wahl_mirai_db Mapeadas en Entity Framework Core", views_headers, views_data, [1.4, 1.4, 3.7])

    add_heading_level_4(doc, "Decisión de Diseño Arquitectónico: Servicios de Dominio vs Procedimientos y Disparadores.")
    add_body_p(doc,
        "En la ingeniería moderna sobre .NET 9 y Entity Framework Core, la delegación masiva de lógica a Procedimientos Almacenados "
        "(Stored Procedures) o Disparadores (Triggers) presenta graves desventajas de testabilidad, portabilidad y observabilidad. "
        "En Wahl Mirai se adoptó un enfoque de Arquitectura Limpia donde:")
    add_bullet_p(doc, "Las restricciones relacionales de base de datos (FOREIGN KEY con ON UPDATE CASCADE y ON DELETE RESTRICT/CASCADE, UNIQUE KEY, restricciones NOT NULL y tipos ENUM) garantizan la integridad referencial inviolable en el motor.", "Integridad en Base de Datos: ")
    add_bullet_p(doc, "La lógica de negocio compleja (como el avance secuencial de grado en PromotionService, el hash criptográfico del voto en VotingService, la validación OTP con tickets señuelo en WhitelistService y el control de sesiones en ActiveSessionStore) reside en Servicios de Dominio en C#.", "Lógica en Servicios de Dominio: ")
    add_bullet_p(doc, "Esta decisión permite que el 100% de las reglas comiciales sean validadas mediante pruebas unitarias e integradas automatizadas (suite xUnit con 17 archivos de prueba en WahlMirai.Tests) sin requerir un servidor de base de datos activo en pipelines de integración continua (CI/CD).", "Testabilidad Total con xUnit: ")

    add_heading_level_3(doc, "10.1.2. Esquemas de Seguridad de los Datos")
    add_body_p(doc,
        "La base de datos cuenta con controles de acceso por niveles:")
    add_bullet_p(doc, "La aplicación web se conecta a MySQL utilizando una cuenta dedicada con privilegios limitados a sentencias SELECT, INSERT, UPDATE en tablas transaccionales, sin permisos DDL (DROP, ALTER) en tiempo de ejecución ordinario.", "Principio de Menores Privilegios: ")
    add_bullet_p(doc, "La totalidad de las operaciones de lectura y escritura ejecutadas por Pomelo EF Core utilizan sentencias preparadas parametrizadas en el driver MySQL, erradicando cualquier vector de inyección SQL (SQL Injection).", "Parametrización Obligatoria: ")
    add_bullet_p(doc, "Auto-cifrado idempotente al arranque del servidor (Program.cs) mediante IDocumentEncryptionService, detectando cualquier documento con prefijo PENDIENTE_CIFRAR:... y cifrándolo con AES-256 en reposo.", "Auto-cifrado Idempotente al Arranque: ")

    add_heading_level_2(doc, "10.2. CODIFICACIÓN DEL SOFTWARE DE ACUERDO CON EL DISEÑO ESTABLECIDO")
    
    add_heading_level_3(doc, "10.2.1. Front End (HTML, CSS, JavaScript, Responsive)")
    add_body_p(doc,
        "La interfaz web fue construida utilizando Razor Views (.cshtml) estilizadas con Tailwind CSS v4, compilado directamente "
        "en cada build de MSBuild mediante la ejecución local de tailwindcss.exe desde Styles/input.css hacia wwwroot/css/site.css. "
        "El código JavaScript se estructuró en módulos nativos ES6 sin dependencias de frameworks externos pesados:")
    add_bullet_p(doc, "auth-completar.js evalúa en tiempo real los requisitos de complejidad de la contraseña (longitud mínima 8, mayúscula, símbolo especial) proporcionando retroalimentación visual al estudiante.", "Validación Interactiva en Cliente: ")
    add_bullet_p(doc, "locale-core.js intercepta nativamente los métodos window.alert y window.confirm para traducirlos al vuelo según el diccionario activo, manteniendo la experiencia inmersiva en los 6 idiomas soportados.", "Intercepción Global i18n: ")

    add_heading_level_3(doc, "10.2.2. Estándar de Codificación (Documentación del Código y Pruebas Unitarias)")
    add_body_p(doc,
        "El desarrollo del código fuente en C# se rige por las directrices oficiales de Microsoft C# Coding Conventions:")
    add_bullet_p(doc, "PascalCase para clases, interfaces, métodos y propiedades públicas; camelCase con prefijo de guion bajo (_context, _logger) para campos privados inyectados.", "Nomenclatura Estricta: ")
    add_bullet_p(doc, "Documentación XML estándar (/// <summary>) en todas las interfaces públicas de servicios y modelos de transferencia de datos (DTOs).", "Documentación XML: ")
    add_bullet_p(doc, "El proyecto WahlMirai.Tests implementa 17 suites de pruebas unitarias automatizadas basadas en xUnit, Moq y FluentAssertions, cubriendo escenarios críticos como bloqueo escalonado de login, persistencia de sesión única, flujo decoy de auto-registro y control anti-doble voto.", "Cobertura de Pruebas Automatizadas: ")

    add_heading_level_3(doc, "10.2.3. Código Fuente de los Módulos del Software Web y Móvil")
    add_body_p(doc,
        "A continuación se documentan fragmentos representativos de la implementación real de los servicios y controladores centrales:")
    
    add_heading_level_4(doc, "A. Flujo de Auto-registro en Tres Pasos con Mitigación Señuelo (AuthController.cs).")
    code_auth = """// POST: /Auth/Registro — Paso 1 del Auto-registro con mitigación señuelo (RN-1, RN-15)
[HttpPost]
[ValidateAntiForgeryToken]
[EnableRateLimiting("AuthRegister")]
public async Task<IActionResult> Registro(RegistroStep1ViewModel model)
{
    var clientIpKey = ClientIpKey.From(HttpContext);
    if (_loginAttemptStore.IsRegisterLockedOut(clientIpKey))
    {
        ModelState.AddModelError(string.Empty, "Demasiados intentos fallidos. Espere unos minutos.");
        return View(model);
    }
    
    var documentHash = _authService.ComputeDocumentHash(model.DocumentNumber.Trim());
    var whitelistEntry = await _whitelistService.GetUnclaimedEntryByDocumentHashAsync(documentHash);
    
    // Verificación estricta: existencia, no reclamado y correo obligatorio
    if (whitelistEntry != null && !string.IsNullOrWhiteSpace(whitelistEntry.ContactEmail))
    {
        var (ticketId, otpCode) = await _otpStore.CreateTicketAsync(
            whitelistEntry.Id, documentHash, whitelistEntry.ContactEmail, isDecoy: false);
            
        await _emailSender.SendEmailAsync(whitelistEntry.ContactEmail, "Código de Verificación - Wahl Mirai",
            $"Su código de un solo uso para activar su cuenta es: {otpCode}. Válido por 15 minutos.");
            
        Response.Cookies.Append("wm_reg_ticket", ticketId, new CookieOptions {
            HttpOnly = true, SameSite = SameSiteMode.Strict, MaxAge = TimeSpan.FromMinutes(15),
            Secure = Request.IsHttps, Path = "/Auth"
        });
        return RedirectToAction(nameof(VerificarCodigo));
    }
    
    // RUTA SEÑUELO (DECOY): Emisión de ticket señuelo con respuesta HTTP 302 indistinguible
    _loginAttemptStore.RegisterFailedRegisterAttempt(clientIpKey);
    var decoyTicketId = await _otpStore.CreateDecoyTicketAsync();
    Response.Cookies.Append("wm_reg_ticket", decoyTicketId, new CookieOptions {
        HttpOnly = true, SameSite = SameSiteMode.Strict, MaxAge = TimeSpan.FromMinutes(15),
        Secure = Request.IsHttps, Path = "/Auth"
    });
    return RedirectToAction(nameof(VerificarCodigo));
}"""
    add_code_block(doc, code_auth)

    add_heading_level_4(doc, "B. Emisión Atómica del Voto Anónimo (VotingService.cs).")
    code_vote = """// Emisión segura del voto con separación estricta entre participación y sufragio (RN-3)
public async Task<bool> CastVoteAsync(uint userId, int eventId, int candidateId)
{
    // 1. Validar que la elección se encuentre en etapa ACTIVA
    var votingEvent = await _context.VotingEvents.FindAsync(eventId);
    if (votingEvent == null || votingEvent.Status != "ACTIVA")
        throw new InvalidOperationException("La elección no se encuentra activa para votación.");

    // 2. Control de Voto Único mediante event_participations
    var alreadyVoted = await _context.EventParticipations
        .AnyAsync(ep => ep.UserId == userId && ep.VotingEventId == eventId);
    if (alreadyVoted)
        return false;

    using var transaction = await _context.Database.BeginTransactionAsync();
    try
    {
        // a. Asentar participación del elector (impide segundo voto)
        var participation = new EventParticipation {
            UserId = userId,
            VotingEventId = eventId,
            ParticipatedAt = DateTime.UtcNow
        };
        _context.EventParticipations.Add(participation);

        // b. Asentar voto anónimo con hash criptográfico SHA-256 (SIN clave foránea a users)
        var voteHash = Convert.ToHexString(SHA256.HashData(Guid.NewGuid().ToByteArray()));
        var vote = new Vote {
            VotingEventId = eventId,
            CandidateId = candidateId,
            VoteHash = voteHash,
            VotedAt = DateTime.UtcNow
        };
        _context.Votes.Add(vote);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        // c. Notificación reactiva en tiempo real mediante WebSockets SignalR
        await _resultsHubContext.Clients.Group(eventId.ToString()).SendAsync("ReceiveResultsUpdate");
        return true;
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}"""
    add_code_block(doc, code_vote)

    add_heading_level_4(doc, "C. Sesión Única en Memoria e Invalidación Inmediata (ActiveSessionStore.cs).")
    code_session = """// Almacén Singleton en RAM de Sesión Única Activa (RN-14)
public class ActiveSessionStore : IActiveSessionStore
{
    private readonly ConcurrentDictionary<uint, SessionEntry> _sessions = new();

    public string RegisterSession(uint userId)
    {
        var newStamp = Guid.NewGuid().ToString("N");
        _sessions.AddOrUpdate(userId,
            _ => new SessionEntry(newStamp, DateTime.UtcNow),
            (_, existing) => new SessionEntry(newStamp, DateTime.UtcNow));
        return newStamp;
    }

    public (bool IsValid, SessionInvalidationReason Reason) ValidateSession(uint userId, string sessionStamp)
    {
        if (!_sessions.TryGetValue(userId, out var entry))
            return (false, SessionInvalidationReason.LoggedOut);

        if (entry.SessionStamp != sessionStamp)
            return (false, SessionInvalidationReason.ReplacedByNewDevice);

        return (true, SessionInvalidationReason.None);
    }

    public void InvalidateUser(uint userId, SessionInvalidationReason reason) =>
        _sessions.TryRemove(userId, out _);
}"""
    add_code_block(doc, code_session)

    add_heading_level_3(doc, "10.2.4. Servicios Web")
    add_body_p(doc,
        "La solución integra servicios web internos y APIs RESTful para la interoperabilidad entre vistas AJAX y componentes de tiempo real:")
    add_bullet_p(doc, "Devuelve las estadísticas actualizadas en JSON para consumidores asíncronos o fallback en navegadores sin soporte de WebSockets.", "GET /Results/GetLiveData/{id}: ")
    add_bullet_p(doc, "Servicio seguro con autenticación de rol para descifrar al vuelo y servir binarios de planes de gobierno y fotos (.enc) almacenados fuera de wwwroot.", "GET /AdminCandidates/ServeDocument?path=...: ")
    add_bullet_p(doc, "Servicio web de consulta paginada de tickets con parámetros status, search, page, pageSize, devolviendo el contrato estructurado PagedResult<T>.", "GET /Pqr/List: ")
    add_bullet_p(doc, "Canal WebSocket bidireccional que transmite eventos ReceiveResultsUpdate para actualizar los paneles de escrutinio comicial de forma instantánea.", "ASP.NET Core SignalR /hubs/resultsHub: ")

    add_heading_level_3(doc, "10.2.5. Control de Versiones")
    add_body_p(doc,
        "La gestión del ciclo de vida del código se llevó a cabo bajo el sistema de control de versiones distribuido Git:")
    add_bullet_p(doc, "Uso de rama principal (main) para versiones consolidadas, ramas de características (feature/*) para el desarrollo de módulos independientes y ramas de estabilización para parches.", "Estrategia de Ramificación: ")
    add_bullet_p(doc, "Mensajes estructurados bajo el estándar Conventional Commits (feat:, fix:, docs:, chore(graphify):), facilitando la trazabilidad de cambios.", "Políticas de Commits Semánticos: ")
    add_bullet_p(doc, "El repositorio documenta la maduración sistemática del software a través de los registros de cambios REGISTRO_CAMBIOS_kevin.md, REGISTRO_CAMBIOS_Cam.md y REGISTRO_CAMBIOS_Dev2.md, transitando desde la versión inicial en memoria (v1.0), el esquema relacional normalizado (v2.2 a v2.7), la lista blanca y jerarquía administrativa (v2.8), la sesión única activa y bloqueo escalonado (v2.9), hasta la integración final del auto-registro con código OTP y tickets señuelo en la versión definitiva v3.0.", "Evolución Histórica Documentada: ")

    print("Capítulo 10 generado.")
