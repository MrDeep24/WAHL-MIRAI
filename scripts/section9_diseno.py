# -*- coding: utf-8 -*-
"""
Módulo para construir el Capítulo 9: DISEÑO DE LA SOLUCIÓN DEL SOFTWARE
bajo Normas APA 7ma Edición.
"""

from docx.shared import Inches, Pt
from generate_apa_report import (
    add_body_p, add_bullet_p, add_heading_level_1, add_heading_level_2,
    add_heading_level_3, add_heading_level_4, add_apa_table, add_apa_figure, add_code_block
)

def build_section_9(doc):
    add_heading_level_1(doc, "9. DISEÑO DE LA SOLUCIÓN DEL SOFTWARE DE ACUERDO CON LOS PROCEDIMIENTOS Y REQUISITOS TÉCNICOS")
    
    add_heading_level_2(doc, "9.1. ARQUITECTURA DEL SOFTWARE (DIAGRAMA DE COMPONENTES), Y PATRONES DE DISEÑO DE SOFTWARE")
    add_body_p(doc,
        "La arquitectura del sistema Wahl Mirai adopta el patrón arquitectónico multinivel estructurado en capas desacopladas, "
        "aprovechando el framework ASP.NET Core 9.0 MVC. Esta distribución garantiza una separación estricta de responsabilidades, "
        "alta cohesión, bajo acoplamiento y facilidad para la ejecución de pruebas unitarias automatizadas:")
    
    comp_headers = ["Capa Arquitectónica", "Componentes Principales", "Tecnología Base", "Responsabilidad en el Sistema"]
    comp_data = [
        ["Presentación (UI)", "Controllers (MVC), Razor Views (.cshtml), Hubs (SignalR)", "ASP.NET Core MVC, Razor Engine, SignalR", "Atención de peticiones HTTP, validación anti-falsificación (CSRF), renderizado HTML e interactividad."],
        ["Estilos y Frontend", "site.css compilado, Vanilla JS (ES6+), theme.js, locale-core.js", "Tailwind CSS v4 standalone, ES6 Modules", "Estética institucional, responsividad móvil, internacionalización multilingüe y soporte de temas."],
        ["Seguridad y Sesión", "IActiveSessionStore, ILoginAttemptStore, IRegistrationOtpStore", "C# In-Memory Concurrent Collections, CSPRNG", "Control de sesiones únicas en RAM, mitigación de fuerza bruta, manejo de tickets señuelo y OTP."],
        ["Servicios de Negocio", "AuthService, VotingService, CensusService, CandidacyService", "C# 13 Interfaces & Implementations", "Implementación pura de las 15 reglas de negocio transversales y orquestación de transacciones."],
        ["Persistencia (ORM)", "WahlMiraiDbContext, Entidades y Vistas Mapeadas", "Pomelo.EntityFrameworkCore.MySql v9.0", "Mapeo objeto-relacional, SplitQuery para mitigación cartesiana y parametrización SQL."],
        ["Infraestructura y Background", "EmailQueueBackgroundService, MailKitEmailSender", "Microsoft.Extensions.Hosting IHostedService", "Consumo progresivo y regulado de la cola de correos electrónicos institucional."],
        ["Almacenamiento Seguro", "IDocumentEncryptionService, Sistema de Llaves", "ASP.NET Core Data Protection API (AES-256)", "Cifrado reversible de documentos de identidad y expedientes de candidaturas (.enc)."]
    ]
    add_apa_table(doc, "Tabla 9", "Componentes y Capas Arquitectónicas del Sistema Wahl Mirai v3.0", comp_headers, comp_data, [1.3, 1.8, 1.6, 2.3])

    add_heading_level_3(doc, "9.1.1. Patrones de Diseño de Software Aplicados")
    add_body_p(doc,
        "En la construcción del código fuente se aplicaron patrones reconocidos de la ingeniería de software:")
    add_bullet_p(doc, "Configurada en Program.cs; desacopla completamente los controladores de las implementaciones concretas de servicios, facilitando el mocking en pruebas unitarias con xUnit y Moq.", "Inversión de Dependencias (Dependency Injection): ")
    add_bullet_p(doc, "Los controladores interactúan exclusivamente con interfaces de servicio de dominio (e.g. IVotingService, ICensusService), evitando exponer la capa de persistencia o DbContext a la capa web.", "Service Layer / Repository Pattern: ")
    add_bullet_p(doc, "Los almacenes de sesión activa (ActiveSessionStore), de intentos fallidos (LoginAttemptStore) y de tickets OTP (RegistrationOtpStore) se instancian como Singletons en memoria RAM para proveer acceso concurrente ultrarrápido sin recargar MySQL.", "Singleton Pattern: ")
    add_bullet_p(doc, "Implementado en ResultsHub para la difusión reactiva y bidireccional del escrutinio comicial hacia todos los navegadores suscritos al grupo del evento comicial.", "Observer / Publish-Subscribe (SignalR): ")
    add_bullet_p(doc, "En el auto-registro, el sistema genera tickets señuelo idénticos en forma ante peticiones inválidas, neutralizando los ataques de sondeo y enumeración de usuarios.", "Decoy Pattern (Patrón Señuelo): ")
    add_bullet_p(doc, "La validación OnValidatePrincipal intercepta cada petición HTTP autenticada verificando el SessionStamp activo contra la memoria RAM para revocar accesos en tiempo real.", "Interceptor / Filter Pattern: ")

    add_heading_level_2(doc, "9.2. DIAGRAMA DE DESPLIEGUE")
    add_body_p(doc,
        "El diagrama de despliegue modela la topología física y de red para la puesta en producción del sistema comicial escolar, "
        "garantizando redundancia, protección de perímetro y cumplimiento de políticas de proxy inverso seguro:")
    
    deploy_code = """+-----------------------------------------------------------------------------------+
|                           ZONA DE CLIENTES (RED ESCOLAR / WAN)                    |
|                                                                                   |
|  [ Dispositivo Móvil Estudiante ]          [ Estación de Cómputo Sala / Docente ]  |
|      (Navegador Chrome / Safari)                (Navegador Edge / Firefox)        |
+-----------------------------------------------------------------------------------+
                                          |
                                          | Peticiones HTTPS (Puerto 443 / TLS 1.3)
                                          v
+-----------------------------------------------------------------------------------+
|                        PERÍMETRO Y SERVIDOR DE ENTRADA (DMZ)                     |
|                                                                                   |
|  [ Proxy Inverso Nginx / Apache ]                                                  |
|    - Terminación SSL/TLS segura                                                   |
|    - Cabeceras reenviadas estrictas (ForwardLimit=1, X-Forwarded-For)             |
|    - Filtrado de paquetes y mitigación de saturación DoS inicial                  |
+-----------------------------------------------------------------------------------+
                                          |
                                          | Socket Local Seguro (Kestrel HTTP Pipeline)
                                          v
+-----------------------------------------------------------------------------------+
|                     NODO DE APLICACIÓN (.NET 9.0 RUNTIME HOST)                    |
|                                                                                   |
|  [ WahlMirai.Web (ASP.NET Core 9.0 MVC Web Host) ]                                 |
|    - Pipeline HTTP con RateLimiting (AuthLogin, AuthRegister, AuthRecovery)       |
|    - Memoria RAM Volátil: ActiveSessionStore, LoginAttemptStore, RegOtpStore      |
|    - Motor de Vistas Razor + MSBuild Standalone Tailwind CSS v4 Engine           |
|    - SignalR WebSockets Server (ResultsHub)                                       |
|    - BackgroundService de Envío Progresivo (EmailQueueBackgroundService)          |
|    - Sistema de Llaves Criptográficas Data Protection (keys/ en disco seguro)     |
|    - Carpeta de Cargas Cifradas fuera de wwwroot (App_Data/candidacy-uploads/)    |
+-----------------------------------------------------------------------------------+
                  |                                                  |
                  | Protocolo MySQL TCP (Puerto 3306)                | SMTP Seguro (587)
                  v                                                  v
+------------------------------------+           +----------------------------------+
|      SERVIDOR DE BASE DE DATOS     |           |     SERVIDOR DE CORREO SMTP      |
|                                    |           |                                  |
|  [ MySQL 8.0+ / MariaDB Server ]   |           |  [ Servidor SMTP Institucional ] |
|    - Base de Datos: wahl_mirai_db  |           |    - Protocolo STARTTLS          |
|    - 17 Tablas Físicas (InnoDB)    |           |    - Despacho de OTP síncrono    |
|    - 5 Vistas Optimizadas SQL      |           |    - Despacho de cola progresiva |
|    - Integridad Referencial ACID   |           +----------------------------------+
+------------------------------------+"""
    add_code_block(doc, deploy_code)

    add_heading_level_2(doc, "9.3. DISEÑO FRONT-END - INTERFACES GRÁFICAS DE USUARIO (HTML, CSS Y JS)")
    add_body_p(doc,
        "El desarrollo del frontend se guió por los principios de diseño semántico institucional estipulados en DESIGN.md, "
        "optimizando la carga a través de la compilación local de Tailwind CSS v4:")
    add_bullet_p(doc, "Estructuradas con HTML5 semántico, etiquetas descriptivas, jerarquía estricta de encabezados (h1 a h4), atributos aria-label para lectores de pantalla e inclusión de scripts con asp-append-version para prevenir problemas de caché.", "Plantillas Razor Views: ")
    add_bullet_p(doc, "Sistema de variables CSS centralizadas en Styles/input.css: color primario institucional #003466 (azul profundo de gobernanza), secundario #006d37 (verde cívico), fondo de superficie #f8f9ff y estados semánticos (status-active, status-deleted, status-voted).", "Tokens de Diseño Tailwind CSS v4: ")
    add_bullet_p(doc, "Selector de tema claro/oscuro accesible mediante theme.js con persistencia automática en localStorage y sincronización de media queries prefers-color-scheme.", "Persistencia de Modo Oscuro: ")
    add_bullet_p(doc, "Arquitectura dividida: locale-core.js gestiona las mutaciones del DOM y la intercepción global de alerts y confirms, mientras que el diccionario selectivo (locale.es.js, locale.en.js, locale.de.js, locale.fr.js, locale.ja.js, locale.zh.js) se carga según la cultura detectada en el servidor.", "Internacionalización en 6 Idiomas: ")
    add_bullet_p(doc, "ayuda-chatbot.js procesa las consultas de los usuarios mediante emparejamiento de expresiones regulares y árboles de decisión locales, integrando lightbox para infografías y enlace directo a radicación de PQR.", "Chatbot FAQ Asistente: ")

    add_heading_level_2(doc, "9.4. INTERFACES GRÁFICAS DE USUARIO MÓVILES")
    add_body_p(doc,
        "La experiencia móvil se diseñó bajo el paradigma Mobile-First, considerando que la mayoría de los estudiantes accede "
        "desde sus teléfonos personales:")
    add_bullet_p(doc, "Los botones de candidatos y el botón de voto en blanco cuentan con una altura mínima de 56px y márgenes táctiles generosos para evitar pulsaciones erróneas en pantallas táctiles pequeñas.", "Áreas Táctiles Optimizadas (Touch Targets): ")
    add_bullet_p(doc, "El menú lateral administrativo y los enlaces de navegación del elector se transforman en paneles deslizantes (drawers) ocultos mediante botones hamburguesa accesibles.", "Navegación Móvil Adaptativa: ")
    add_bullet_p(doc, "Tanto los formularios de inscripción como el tarjetón y las gráficas de resultados se reordenan automáticamente en una sola columna en pantallas menores a 768px (breakpoints sm y md).", "Diseño en Columna Única: ")

    add_heading_level_2(doc, "9.5. MAPA DE NAVEGACIÓN DE LA APLICACIÓN")
    add_body_p(doc,
        "El mapa de navegación delimita los accesos por contexto y rol de usuario, impidiendo la mezcla de acciones públicas y privadas:")
    
    nav_code = """MAPA DE RUTAS Y NAVEGACIÓN WAHL MIRAI:

1. ZONA PÚBLICA / ANÓNIMA:
   ├── / (Home/Index) -> Portada institucional y selección de rol
   ├── /Auth/Login -> Inicio de sesión por número de documento
   ├── /Auth/Registro -> Paso 1: Verificación de documento y envío de OTP
   ├── /Auth/VerificarCodigo -> Paso 2: Validación de OTP de 6 dígitos
   ├── /Auth/Completar -> Paso 3: Asignación de contraseña y auto-login
   ├── /RecuperacionAcceso/Recuperar -> Solicitud de enlace de recuperación
   ├── /RecuperacionAcceso/Restablecer -> Restablecimiento con token efímero
   └── /Ayuda (/Pqr) -> Centro de ayuda, infografías y chatbot FAQ

2. ZONA PRIVADA DEL ELECTOR (Rol ELECTOR - _ElectorLayout):
   ├── /Elector/Dashboard -> Elecciones disponibles para su grado
   ├── /Elector/Propuestas/{id} -> Consulta de planes de gobierno y propuestas
   ├── /Elector/Votar/{id} -> Tarjetón electoral y modal de confirmación
   ├── /Elector/ConfirmacionVoto/{id} -> Comprobante digital de sufragio
   ├── /Results/{id} -> Escrutinio en vivo (condicionado a haber votado)
   ├── /Candidacy/Apply/{id} -> Formulario de autopostulación con soportes
   ├── /Candidacy/Status/{id} -> Estado de postulación (Pendiente, Aprobada, Rechazada)
   ├── /Pqr/Create -> Radicación formal de peticiones o quejas
   ├── /Pqr/Mine -> Consulta del historial de PQRs y respuestas oficiales
   └── /Profile/Index -> Perfil, cambio de correo y cambio de contraseña

3. ZONA ADMINISTRATIVA (Roles ADMIN y SUPER_ADMIN - _AdminLayout):
   ├── /Voting/Index -> Mesa de control administrativo y métricas KPI
   ├── /AdminCensus/Index -> Consulta y edición de censo escolar activo
   ├── /AdminCensus/PendingWhitelist -> Gestión de lista blanca y carga CSV
   ├── /AdminCensus/PromocionAnual -> Ejecución de promoción masiva de grado
   ├── /AdminEvents/Index -> Gestión de elecciones, cargos y ventanas cronológicas
   ├── /AdminCandidates/Index -> Revisión y dictamen de candidaturas y soportes
   ├── /AdminCandidates/ServeDocument -> Servicio seguro de archivos .enc cifrados
   ├── /Pqr/Manage -> Bandeja de resolución y respuesta de tickets PQR
   ├── /AdminEmailReport/Index -> Monitoreo de cola de correos y reintentos
   └── /Results/{id} -> Consulta irrestricta de escrutinio en cualquier fase

4. ZONA EXCLUSIVA SÚPER ADMINISTRADOR (Rol SUPER_ADMIN):
   └── /AdminAccounts/Index -> Alta, edición y baja de cuentas administrativas (M09)"""
    add_code_block(doc, nav_code)

    add_heading_level_2(doc, "9.6. DETERMINAR TIPOS DE BASES DE DATOS")
    add_body_p(doc,
        "La determinación del tipo de base de datos se orientó hacia los motores relacionales (RDBMS) sobre las soluciones NoSQL, "
        "atendiendo a los requerimientos normativos y de seguridad electoral:")
    add_bullet_p(doc, "Un sistema de votaciones exige garantías matemáticas absolutas de consistencia. El motor MySQL con InnoDB provee transacciones ACID que garantizan que el voto se guarde exactamente una vez y la participación del elector quede registrada sin condiciones de carrera.", "Cumplimiento Estricto de ACID: ")
    add_bullet_p(doc, "La relación entre grados, procesos, cargos, requisitos, candidaturas y auditoría exige integridad referencial con claves foráneas, restricciones de unicidad y borrados lógicos coordinados.", "Integridad Referencial Firme: ")
    add_bullet_p(doc, "Frente a bases NoSQL orientadas a documentos, el modelo relacional normalizado elimina la redundancia de datos de censo y mitiga inconsistencias en el avance lectivo anual.", "Prevención de Inconsistencias: ")

    add_heading_level_2(doc, "9.7. MODELO DE DATOS DIAGRAMA ER (NORMALIZACIÓN BASE DE DATOS)")
    add_body_p(doc,
        "El esquema relacional wahl_mirai_db fue diseñado bajo las directrices formales de normalización de bases de datos, "
        "alcanzando el cumplimiento pleno de la Tercera Forma Normal (3FN):")
    add_bullet_p(doc, "Cada atributo contiene exclusivamente valores atómicos indivisibles; se eliminaron grupos repetitivos. Los datos de contacto, documentos cifrados y credenciales residen en columnas unitarias con tipos de datos estrictos (CHAR(64), VARCHAR, INT, ENUM).", "Primera Forma Normal (1FN): ")
    add_bullet_p(doc, "Cumple 1FN y todos los atributos que no forman parte de la clave primaria dependen funcionalmente de manera completa de la clave primaria. En tablas con claves compuestas o relaciones intermedias (como event_grades o position_requirements), ningún campo depende de un subconjunto de la clave.", "Segunda Forma Normal (2FN): ")
    add_bullet_p(doc, "Cumple 2FN y no existen dependencias transitivas entre atributos que no son clave. Las entidades auxiliares como roles, grades, academic_years y election_positions están segregadas en sus propias tablas independientes, evitando la propagación redundante de descripciones en las tablas transaccionales.", "Tercera Forma Normal (3FN): ")

    add_heading_level_2(doc, "9.8. DICCIONARIO DE DATOS")
    add_body_p(doc,
        "El diccionario de datos describe las 17 tablas físicas del esquema relacional wahl_mirai_db en MySQL 8.0:")
    
    dict_headers = ["Tabla", "Campo / Columna", "Tipo de Dato", "Nulo / Clave", "Descripción Técnica y Regla"]
    dict_data = [
        ["roles", "id", "TINYINT UNSIGNED", "NOT NULL, PK", "Identificador único del rol."],
        ["roles", "name", "VARCHAR(30)", "NOT NULL, UK", "Nombre del rol (ELECTOR, ADMIN, SUPER_ADMIN)."],
        ["roles", "description", "VARCHAR(100)", "NULL", "Descripción informativa de privilegios."],
        ["academic_years", "id", "SMALLINT UNSIGNED", "NOT NULL, PK", "Identificador único del registro de año lectivo."],
        ["academic_years", "year", "SMALLINT UNSIGNED", "NOT NULL, UK", "Año escolar vigente (ej. 2026)."],
        ["academic_years", "is_current", "TINYINT(1)", "NOT NULL", "1 = año activo, solo uno simultáneo (RF-M02-02)."],
        ["grades", "id", "TINYINT UNSIGNED", "NOT NULL, PK", "Identificador del grado escolar."],
        ["grades", "name", "VARCHAR(10)", "NOT NULL, UK", "Etiqueta visible del grado (6°, 7°, ..., 11°)."],
        ["grades", "sequence_order", "TINYINT UNSIGNED", "NOT NULL, UK", "Orden para promoción automática anual."],
        ["grades", "is_last_grade", "TINYINT(1)", "NOT NULL", "1 = grado terminal; al promover pasa a EGRESADO."],
        ["census_whitelist", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador de la entrada de lista blanca."],
        ["census_whitelist", "document_hash", "CHAR(64)", "NOT NULL, UK", "Hash SHA-256 del documento para validación sin texto claro."],
        ["census_whitelist", "encrypted_document", "VARCHAR(500)", "NOT NULL", "Documento cifrado reversible AES-256 Data Protection."],
        ["census_whitelist", "full_name", "VARCHAR(150)", "NOT NULL", "Nombre completo según lista de matrícula."],
        ["census_whitelist", "contact_email", "VARCHAR(150)", "NULL", "Correo preautorizado para código OTP (RN-1, RN-2.1)."],
        ["census_whitelist", "grade_id", "TINYINT UNSIGNED", "NOT NULL, FK", "Grado asignado según matrícula escolar."],
        ["census_whitelist", "claimed_at", "DATETIME", "NULL", "Fecha de reclamo por auto-registro; NULL = libre (RN-1.1)."],
        ["census_whitelist", "claimed_by_user_id", "INT UNSIGNED", "NULL, FK", "Usuario que reclamó la entrada al registrarse."],
        ["users", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador único de cuenta (antes voters)."],
        ["users", "role_id", "TINYINT UNSIGNED", "NOT NULL, FK", "Rol del usuario (ELECTOR, ADMIN, SUPER_ADMIN)."],
        ["users", "grade_id", "TINYINT UNSIGNED", "NULL, FK", "Grado escolar (NULL para cuentas directivas)."],
        ["users", "document_hash", "CHAR(64)", "NOT NULL, UK", "Hash SHA-256 determinístico para login seguro."],
        ["users", "encrypted_document", "VARCHAR(500)", "NOT NULL", "Cifrado AES-256 para visualización directiva."],
        ["users", "full_name", "VARCHAR(150)", "NOT NULL", "Nombre y apellido del usuario."],
        ["users", "contact_email", "VARCHAR(150)", "NOT NULL", "Buzón institucional o de acudiente para avisos."],
        ["users", "password_hash", "VARCHAR(255)", "NOT NULL", "Contraseña protegida mediante BCrypt (coste 11)."],
        ["users", "position_title", "VARCHAR(100)", "NULL", "Cargo directivo en texto libre para ADMIN/SUPER_ADMIN."],
        ["users", "status", "ENUM('ACTIVO','...')", "NOT NULL", "Estado de la cuenta: ACTIVO, INACTIVO, ELIMINADO, EGRESADO."],
        ["users", "deleted_at", "DATETIME", "NULL", "Marca temporal de borrado lógico (RN-6, RN-7)."],
        ["email_queue", "id", "BIGINT UNSIGNED", "NOT NULL, PK", "Consecutivo de correo encolado."],
        ["email_queue", "user_id", "INT UNSIGNED", "NOT NULL, FK", "Usuario destinatario del correo."],
        ["email_queue", "email_type", "ENUM('...')", "NOT NULL", "Tipo: RECUPERACION_ACCESO, REASIGNACION_ADMIN, PQR..."],
        ["email_queue", "status", "ENUM('PENDIENTE'..)", "NOT NULL", "Estado en cola: PENDIENTE, ENVIADO, FALLIDO."],
        ["election_positions", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador del cargo electoral."],
        ["election_positions", "name", "VARCHAR(100)", "NOT NULL", "Nombre del cargo (Personero, Contralor, etc.)."],
        ["position_requirements", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador del requisito de cargo."],
        ["position_requirements", "position_id", "INT UNSIGNED", "NOT NULL, FK", "Cargo al que pertenece el requisito."],
        ["position_requirements", "description", "VARCHAR(255)", "NOT NULL", "Detalle del requisito documental exigido."],
        ["position_requirements", "is_mandatory", "TINYINT(1)", "NOT NULL", "1 = soporte documental obligatorio para postulación."],
        ["voting_events", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador único de la elección."],
        ["voting_events", "position_id", "INT UNSIGNED", "NOT NULL, FK", "Cargo institucional a proveer en la elección."],
        ["voting_events", "title", "VARCHAR(200)", "NOT NULL", "Título oficial del comicio escolar."],
        ["voting_events", "registration_start/end", "DATE, TIME", "NOT NULL", "Ventana de Inscripción de Candidaturas (RN-12)."],
        ["voting_events", "proposals_start/end", "DATE, TIME", "NOT NULL", "Ventana de Consulta de Propuestas (RN-12)."],
        ["voting_events", "voting_start/end", "DATE, TIME", "NOT NULL", "Ventana de Votación y Sufragio Efectivo (RN-12)."],
        ["voting_events", "status", "ENUM('...')", "NOT NULL", "PROGRAMADA, INSCRIPCION, PROPUESTAS, ACTIVA, FINALIZADA."],
        ["candidates", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador de la postulación."],
        ["candidates", "voting_event_id", "INT UNSIGNED", "NOT NULL, FK", "Proceso electoral al que aspira."],
        ["candidates", "user_id", "INT UNSIGNED", "NULL, FK", "Estudiante que se autopostula (NULL = voto blanco)."],
        ["candidates", "government_plan_url", "VARCHAR(500)", "NULL", "Ruta al PDF cifrado del plan de gobierno."],
        ["candidates", "status", "ENUM('...')", "NOT NULL", "PENDIENTE, APROBADO, RECHAZADO, RETIRADO (RN-10)."],
        ["candidates", "approved_with_exceptions", "TINYINT(1)", "NOT NULL", "1 = aprobado con excepción documentada (RN-10.1)."],
        ["candidacy_documents", "id", "INT UNSIGNED", "NOT NULL, PK", "Identificador del soporte documental."],
        ["candidacy_documents", "candidate_id", "INT UNSIGNED", "NOT NULL, FK", "Candidato que adjunta el certificado."],
        ["candidacy_documents", "file_url", "VARCHAR(500)", "NOT NULL", "Ruta segura al archivo cifrado (.enc) en disco."],
        ["event_participations", "id", "INT UNSIGNED", "NOT NULL, PK", "Control de participación electoral."],
        ["event_participations", "user_id", "INT UNSIGNED", "NOT NULL, FK", "Usuario que ejerció el voto (control único)."],
        ["event_participations", "voting_event_id", "INT UNSIGNED", "NOT NULL, FK", "Elección en la que participó (RN-3)."],
        ["votes", "id", "BIGINT UNSIGNED", "NOT NULL, PK", "Identificador del voto anónimo depositado."],
        ["votes", "voting_event_id", "INT UNSIGNED", "NOT NULL, FK", "Elección asociada (SIN relación a users)."],
        ["votes", "candidate_id", "INT UNSIGNED", "NOT NULL, FK", "Candidato seleccionado o voto en blanco."],
        ["votes", "vote_hash", "VARCHAR(64)", "NOT NULL, UK", "Hash criptográfico verificador de integridad."],
        ["audit_log", "id", "BIGINT UNSIGNED", "NOT NULL, PK", "Identificador de la entrada de auditoría."],
        ["audit_log", "action", "VARCHAR(100)", "NOT NULL", "Acción: LOGIN, SELF_REGISTER, CANDIDACY_APPROVED..."],
        ["audit_log", "target_entity", "VARCHAR(200)", "NULL", "Tabla afectada por la acción administrativa."],
        ["audit_log", "ip_address", "VARCHAR(45)", "NULL", "Dirección IP cruda del cliente (IPv4 / IPv6)."],
        ["pqr_tickets", "id", "BIGINT UNSIGNED", "NOT NULL, PK", "Número de radicado del ticket PQR."],
        ["pqr_tickets", "user_id", "INT UNSIGNED", "NOT NULL, FK", "Usuario autenticado que crea el ticket."],
        ["pqr_tickets", "subject", "VARCHAR(200)", "NOT NULL", "Asunto sintetizado de la petición."],
        ["pqr_tickets", "status", "ENUM('ABIERTO'..)", "NOT NULL", "Ciclo de vida del ticket: ABIERTO, RESUELTO."]
    ]
    add_apa_table(doc, "Tabla 10", "Diccionario de Datos Estructurado del Esquema wahl_mirai_db (MySQL 8.0)", dict_headers, dict_data, [1.1, 1.4, 1.2, 1.1, 2.2])

    add_heading_level_2(doc, "9.9. POLÍTICAS DE SEGURIDAD DE LOS DATOS")
    add_body_p(doc,
        "La protección de la información en Wahl Mirai se articula en torno a estrictas políticas técnicas:")
    add_bullet_p(doc, "Toda contraseña de acceso se almacena mediante el algoritmo de hash adaptativo BCrypt con un factor de trabajo (work factor) calibrado en 11, el cual introduce un coste computacional suficiente para neutralizar ataques de diccionario basados en hardware acelerado (GPU). Las contraseñas nunca se transmiten ni persisten en texto plano.", "Política de Contraseñas y Hashing Irreversible: ")
    add_bullet_p(doc, "Para garantizar el mandato constitucional de voto secreto, la base de datos segrega físicamente la participación de la elección. La tabla event_participations rastrea la identidad del estudiante que ya votó para impedir el doble sufragio, mientras que la tabla votes registra el voto emitido con un hash no invertible (vote_hash), sin almacenar user_id, dirección IP ni marcas temporales correlacionables con el registro de participación.", "Política de Disociación Criptográfica del Voto: ")
    add_bullet_p(doc, "Los documentos de identidad se procesan mediante una doble capa: un hash determinístico SHA-256 (document_hash) para búsquedas directas e indexadas anti-duplicado sin exponer el número real, y un cifrado simétrico AES-256 (encrypted_document) gestionado por la API de Data Protection de ASP.NET Core, cuya clave reside en keys/ fuera de la base de datos.", "Política de Privacidad de Documentos Personales: ")
    add_bullet_p(doc, "Los archivos de soporte, certificados y planes de gobierno de los candidatos se almacenan bajo cifrado simétrico en la carpeta App_Data/candidacy-uploads/, aislados de la carpeta pública wwwroot. Su entrega se realiza exclusivamente a través del endpoint controlado /AdminCandidates/ServeDocument, previa autenticación y validación de rol directivo.", "Política de Cifrado en Reposo de Candidaturas: ")
    add_bullet_p(doc, "Control de sesión única respaldado por IActiveSessionStore y validado en OnValidatePrincipal mediante un SessionStamp único generado en cada inicio de sesión. Si el usuario inicia sesión en otro equipo, o si su cuenta es desactivada administrativamente, la sesión activa se invalida de forma inmediata en RAM en la siguiente petición HTTP sin esperar la expiración de la cookie.", "Política de Sesión Única y Revocación Inmediata: ")

    print("Capítulo 9 generado.")
