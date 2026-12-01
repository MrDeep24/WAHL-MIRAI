# -*- coding: utf-8 -*-
"""
Módulo para construir el Capítulo 8: ANÁLISIS DE LA ESPECIFICACIÓN DE REQUISITOS DEL SOFTWARE
bajo Normas APA 7ma Edición.
"""

import os
from docx.shared import Inches, Pt
from generate_apa_report import (
    add_body_p, add_bullet_p, add_heading_level_1, add_heading_level_2,
    add_heading_level_3, add_heading_level_4, add_apa_table, add_apa_figure, add_code_block
)

def build_section_8(doc):
    base_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
    mockups_dir = os.path.join(base_dir, "Mockups")
    docs_dir = os.path.join(base_dir, "docs")

    add_heading_level_1(doc, "8. ANÁLISIS DE LA ESPECIFICACIÓN DE REQUISITOS DEL SOFTWARE")
    
    add_heading_level_2(doc, "8.1. ALTERNATIVAS DE SOLUCIÓN (PROTOTIPO O PROTOTIPOS DEL SISTEMA, MOCKUPS)")
    add_body_p(doc,
        "En la etapa de concepción del proyecto se evaluaron tres alternativas tecnológicas para resolver las necesidades "
        "comiciales de las instituciones educativas, analizando variables de costo, seguridad criptográfica, privacidad de datos "
        "y adaptabilidad al marco normativo escolar:")
    
    alt_headers = ["Criterio Evaluado", "Alternativa A: Papel Tradicional", "Alternativa B: Formularios Nube (Google/MS Forms)", "Alternativa C: Sistema Wahl Mirai v3.0 (Seleccionada)"]
    alt_data = [
        ["Costo Operativo", "Alto: impresión de miles de papeletas, certificados y urnas.", "Bajo: uso de cuentas institucionales gratuitas.", "Mínimo: infraestructura local existente o servidor escolar liviano."],
        ["Secreto del Voto", "Bajo: vulneración en mesa de votación y conteo manual.", "Nulo: las respuestas quedan vinculadas al correo de la cuenta.", "Absoluto: desvinculación relacional estricta entre elector y papeleta."],
        ["Control de Censo", "Manual: listas impresas propensas a suplantación.", "Deficiente: exige que cada estudiante posea correo institucional activo.", "Robusto: censo cerrado por lista blanca con auto-registro seguro y OTP."],
        ["Escrutinio", "Muy lento: 3 a 5 horas de conteo manual con interrupciones.", "Inmediato pero estático en hojas de cálculo.", "Tiempo real: WebSockets SignalR condicionado a haber votado."],
        ["Auditoría y Trazabilidad", "Inexistente: actas en papel susceptibles de extravío.", "Básica: registro de marcas temporales de envío.", "Forense: audit_log con IP, usuario, valor anterior/nuevo y contexto JSON."],
        ["Postulación y Propuestas", "Dispersa: afiches en carteleras escolares sin verificación.", "Inexistente: el formulario solo recopila opciones de votación.", "Integral: catálogo de cargos, soportes cifrados (.enc) y planes de gobierno."]
    ]
    add_apa_table(doc, "Tabla 6", "Matriz Comparativa de Alternativas de Solución Tecnológica para el Gobierno Escolar", alt_headers, alt_data, [1.2, 1.6, 1.8, 1.9])

    add_body_p(doc,
        "A partir de la selección de la Alternativa C, se diseñó un sistema completo de prototipos navegables y mockups "
        "de alta fidelidad que sirvieron como referencia para el maquetado frontend en Tailwind CSS v4. A continuación se presentan "
        "las interfaces centrales del sistema:")

    # Figura: Pantalla de Bienvenida
    img_bienvenida = os.path.join(mockups_dir, "pagina inicial de bienvenida", "screen.png")
    add_apa_figure(doc, "Figura 1", "Pantalla de Bienvenida e Inicio del Ecosistema Electoral Wahl Mirai", img_bienvenida, 5.5,
                   "Interfaz inicial de orientación para la comunidad escolar con acceso directo a módulos comiciales y canal de soporte.")

    # Figura: Acceso y Seguridad
    img_login = os.path.join(mockups_dir, "acceso_y_seguridad", "screen.png")
    add_apa_figure(doc, "Figura 2", "Pantalla de Acceso Seguro al Sistema por Documento de Identidad", img_login, 5.5,
                   "Formulario de autenticación por documento de identidad y contraseña con enlaces a auto-registro y recuperación de acceso.")

    # Figura: Dashboard del Votante
    img_voter = os.path.join(mockups_dir, "dashboard_del_votante", "screen.png")
    add_apa_figure(doc, "Figura 3", "Panel de Control del Elector con Procesos Comiciales Habilitados", img_voter, 5.5,
                   "Vista adaptativa para el estudiante que exhibe las elecciones abiertas para su grado escolar y el estado de su participación.")

    # Figura: Tarjetón de Votación
    img_tarjeton = os.path.join(mockups_dir, "tarjet_n_de_votaci_n", "screen.png")
    add_apa_figure(doc, "Figura 4", "Tarjetón Electoral Digital con Tarjetas de Candidatos y Voto en Blanco", img_tarjeton, 5.5,
                   "Interfaz táctil e interactiva para la selección del candidato de preferencia o sufragio en blanco reglamentario.")

    # Figura: Propuestas y Confirmación
    img_propuestas = os.path.join(mockups_dir, "ventana_de_propuestas_y_confirmaci_n_de_voto", "screen.png")
    add_apa_figure(doc, "Figura 5", "Modal de Consulta de Propuestas y Confirmación Inviolable del Voto", img_propuestas, 5.5,
                   "Ventana emergente que obliga al elector a revisar las propuestas antes de ratificar de forma irreversible su voto.")

    # Figura: Resultados en Tiempo Real
    img_resultados = os.path.join(mockups_dir, "resultados_en_tiempo_real", "screen.png")
    add_apa_figure(doc, "Figura 6", "Panel de Escrutinio y Transmisión de Resultados en Tiempo Real", img_resultados, 5.5,
                   "Visualización dinámica de barras de porcentaje y conteo de votos transmitidos mediante WebSockets asistidos por SignalR.")

    # Figura: Dashboard Administrador
    img_admin = os.path.join(mockups_dir, "dashboard_administrador", "screen.png")
    add_apa_figure(doc, "Figura 7", "Panel de Gestión y Monitoreo del Administrador Electoral", img_admin, 5.5,
                   "Mesa de control administrativa con indicadores comiciales, accesos a censo, eventos, candidatos y reporte de colas.")

    # Figura: Centro de Ayuda y Chatbot
    img_ayuda = os.path.join(mockups_dir, "m08 ayuda-pqr", "centro_de_ayuda_votante_m08", "screen.png")
    add_apa_figure(doc, "Figura 8", "Centro de Ayuda al Usuario con Chatbot Asistido y Radicación de PQR", img_ayuda, 5.5,
                   "Canal de asistencia guiado por reglas con infografías ilustrativas y módulo de radicación formal de peticiones.")

    # Figura: Mi Perfil
    img_perfil = os.path.join(mockups_dir, "mi perfil", "mi_perfil_wahl_mirai", "screen.png")
    add_apa_figure(doc, "Figura 9", "Módulo de Perfil de Usuario y Autogestión de Contraseña en Dos Pasos", img_perfil, 5.5,
                   "Pantalla de consulta de datos del elector y modal interactivo para cambio de contraseña y actualización de contacto.")

    add_heading_level_2(doc, "8.2. DIAGRAMA DE CASOS DE USO Y EXTENSIBILIDAD DE ESTOS")
    add_body_p(doc,
        "El modelado funcional de casos de uso describe las interacciones entre los actores reconocidos por el sistema y "
        "los objetivos del negocio comicial. Los actores identificados corresponden a: Elector (estudiante habilitado), "
        "Administrador (personal institucional con rol ADMIN), Súper Administrador (gestor superior con rol SUPER_ADMIN) y "
        "el Servicio en Segundo Plano (EmailQueueBackgroundService).")
    
    cu_headers = ["Código CU", "Nombre del Caso de Uso", "Actor Principal", "Relación Inclusión/Extensión", "Objetivo / Flujo Resumido"]
    cu_data = [
        ["CU-01", "Auto-registrarse en el Sistema", "Elector", "include CU-01.1 (Validar OTP)", "Validar documento en lista blanca, recibir código OTP por correo y definir contraseña."],
        ["CU-02", "Iniciar Sesión en el Sistema", "Elector / Admin", "extend CU-03 (Bloqueo Fuerza Bruta)", "Autenticarse con documento y contraseña; genera sesión única en memoria."],
        ["CU-03", "Recuperar Acceso a la Cuenta", "Elector / Admin", "include CU-03.1 (Token Efímero)", "Solicitar enlace por correo y redefinir contraseña sin intervención técnica."],
        ["CU-04", "Cargar y Gestionar Lista Blanca", "Administrador", "extend CU-04.1 (Importar CSV)", "Alimentar census_whitelist individualmente o mediante archivo CSV RFC 4180."],
        ["CU-05", "Ejecutar Promoción de Año Lectivo", "Administrador", "include CU-05.1 (Actualizar Grados)", "Avanzar masivamente el grado escolar al inicio del periodo lectivo."],
        ["CU-06", "Configurar Proceso Comicial", "Administrador", "include CU-06.1 (Asignar Cargo y Fechas)", "Establecer ventanas de Inscripción, Propuestas y Votación con requisitos."],
        ["CU-07", "Autopostularse a Candidatura", "Elector", "include CU-07.1 (Subir Soportes Cifrados)", "Cargar propuestas, plan de gobierno y documentos en etapa de Inscripción."],
        ["CU-08", "Dictaminar Candidatura", "Administrador", "extend CU-08.1 (Aprobar con Excepción)", "Revisar postulaciones pendientes; emitir aprobación o rechazo justificado."],
        ["CU-09", "Emitir Voto en Tarjetón Digital", "Elector", "include CU-09.1 (Revisar Propuestas)", "Seleccionar candidato o voto en blanco y ratificar voto único irrevocable."],
        ["CU-10", "Consultar Escrutinio en Vivo", "Elector / Admin", "include CU-10.1 (WebSockets SignalR)", "Visualizar resultados en tiempo real condicionado a haber sufragado."],
        ["CU-11", "Consultar FAQ y Radicar PQR", "Elector", "extend CU-11.1 (Chatbot por Reglas)", "Interactuar con el asistente interactivo o crear ticket formal de soporte."],
        ["CU-12", "Administrar Cuentas Directivas", "Súper Admin", "include CU-12.1 (Asignar Cargo Texto)", "Crear y dar de baja lógica a cuentas ADMIN con control de auto-eliminación."]
    ]
    add_apa_table(doc, "Tabla 7", "Especificación Formal de Casos de Uso del Sistema Wahl Mirai v3.0", cu_headers, cu_data, [0.8, 1.8, 1.2, 1.5, 1.9])

    add_heading_level_2(doc, "8.3. DIAGRAMAS DE ACTIVIDADES, Y SECUENCIAS")
    add_body_p(doc,
        "La dinámica operativa de los flujos críticos del sistema se modeló mediante diagramas de secuencias que capturan "
        "el paso ordenado de mensajes entre las capas de presentación, aplicación, dominio, persistencia y seguridad:")
    
    add_heading_level_3(doc, "8.3.1. Flujo de Auto-registro Protegido con Código OTP y Mitigación Señuelo (RF-M01-00)")
    add_body_p(doc,
        "El proceso de auto-registro en tres pasos asegura que únicamente los estudiantes legalmente matriculados activen cuentas, "
        "impidiendo la enumeración de la base de datos:")
    
    seq_otp_code = """1. Elector -> GET /Auth/Registro -> Muestra formulario público de validación de documento.
2. Elector -> POST /Auth/Registro (Documento) -> AuthController invoca WhitelistService.
3. WhitelistService -> Consulta census_whitelist por document_hash SHA-256.
   * Si existe, no está reclamado y posee correo preautorizado:
     - IRegistrationOtpStore genera ticket criptográfico (32 bytes) y código OTP (6 dígitos, TTL 15 min).
     - IEmailSender despacha síncronamente el OTP al correo preautorizado.
     - AuthController emite cookie segura 'wm_reg_ticket' y redirige a /Auth/VerificarCodigo (HTTP 302).
   * Si el documento no existe, fue reclamado o carece de buzón (Ruta Señuelo):
     - IRegistrationOtpStore emite un ticket decoy (señuelo) idéntico en forma.
     - No envía correo SMTP (diferencia de tiempo residual mitigada por bucket IP).
     - Emite cookie 'wm_reg_ticket' con idéntico status HTTP 302 a /Auth/VerificarCodigo.
4. Elector -> POST /Auth/VerificarCodigo (OtpCode) -> Se valida en tiempo constante.
   * Si el código es correcto y el ticket es real, se marca como verificado y avanza a /Auth/Completar.
   * Si el código es incorrecto, expiró o es decoy, retorna HTTP 200 genérico sin revelar la causa.
5. Elector -> GET /Auth/Completar -> Carga datos personales (Nombre y Grado) en solo lectura.
6. Elector -> POST /Auth/Completar (Password) -> Consume ticket, crea registro en users, reclama
   entrada en census_whitelist (claimed_at, claimed_by_user_id), audita SELF_REGISTER e inicia sesión."""
    add_code_block(doc, seq_otp_code)

    add_heading_level_3(doc, "8.3.2. Flujo de Emisión de Voto Único y Notificación WebSockets (RF-M05-02, RF-M06-02)")
    add_body_p(doc,
        "La emisión del voto desacopla la identidad del estudiante de su papeleta de votación para blindar el secreto electoral:")
    
    seq_vote_code = """1. Elector -> GET /Elector/Votar/{eventId} -> ElectorController valida etapa ACTIVA y HasVotedAsync.
2. Elector -> POST /Elector/EmitirVoto (eventId, candidateId) -> Invocación a VotingService.CastVoteAsync.
3. VotingService -> Inicia Transacción ACID en MySQL:
   a. Inserta en 'event_participations' (user_id, voting_event_id, participated_at).
   b. Inserta en 'votes' (voting_event_id, candidate_id, vote_hash SHA-256 criptográfico) [SIN user_id].
   c. Confirma transacción (Commit).
4. VotingService -> Notifica a ResultsHub (SignalR): Clients.Group(eventId).ReceiveResultsUpdate().
5. ResultsHub -> Envía evento WebSockets a todos los navegadores conectados a la pantalla de resultados.
6. ElectorController -> Redirige a /Elector/ConfirmacionVoto/{eventId} con acuse de participación."""
    add_code_block(doc, seq_vote_code)

    add_heading_level_2(doc, "8.4. CONSTRUIR EL MODELO DE DOMINIO DEL SISTEMA (DIAGRAMA DE CLASES)")
    add_body_p(doc,
        "El modelo de dominio representa las entidades del negocio comicial y su encapsulamiento orientado a objetos en C# 13, "
        "organizado bajo la arquitectura limpia de ASP.NET Core 9.0:")
    
    clases_headers = ["Entidad de Dominio", "Mapeo MySQL", "Atributos Principales", "Responsabilidad en el Dominio"]
    clases_data = [
        ["Voter / User", "users", "Id, RoleId, GradeId, DocumentHash, EncryptedDocument, FullName, ContactEmail, PasswordHash, Status", "Modela a electores y cuentas administrativas con soporte de claims de seguridad."],
        ["CensusWhitelist", "census_whitelist", "Id, DocumentHash, EncryptedDocument, FullName, ContactEmail, GradeId, ClaimedAt, ClaimedByUserId", "Gestiona las autorizaciones censales precargadas requeridas para el auto-registro."],
        ["VotingEvent", "voting_events", "Id, PositionId, Title, RegistrationStartDate/Time, ProposalsStartDate/Time, VotingStartDate/Time, Status", "Controla el ciclo de vida del comicio y calcula dinámicamente las etapas."],
        ["ElectionPosition", "election_positions", "Id, Name, Description, Status, PositionRequirements", "Catálogo institucional de dignidades escolares (Personero, Contralor, Representante)."],
        ["PositionRequirement", "position_requirements", "Id, PositionId, Description, IsMandatory, DisplayOrder", "Especifica los certificados y documentos de elegibilidad requeridos por cada cargo."],
        ["Candidate", "candidates", "Id, VotingEventId, UserId, Name, Slogan, PhotoUrl, GovernmentPlanUrl, Status, ApprovedWithExceptions", "Representa las postulaciones de estudiantes con propuestas y planes de gobierno."],
        ["CandidateProposal", "candidate_proposals", "Id, CandidateId, Content, DisplayOrder", "Propuestas sintéticas de campaña expuestas en el tarjetón y modal de votación."],
        ["CandidacyDocument", "candidacy_documents", "Id, CandidateId, RequirementId, FileUrl, UploadedAt", "Soportes documentales cifrados en reposo asociados a los requisitos del cargo."],
        ["EventParticipation", "event_participations", "Id, UserId, VotingEventId, ParticipatedAt", "Garantiza matemáticamente el voto único registrando qué estudiantes ya sufragaron."],
        ["Vote", "votes", "Id, VotingEventId, CandidateId, VoteHash, VotedAt", "Almacena los sufragios de forma 100% anónima sin relación foránea hacia el usuario."],
        ["AuditLog", "audit_log", "Id, UserId, Action, TargetEntity, TargetId, FieldName, OldValue, NewValue, Details, IpAddress, OccurredAt", "Bitácora forense inmutable de todas las operaciones administrativas críticas (RN-8)."],
        ["PqrTicket", "pqr_tickets", "Id, UserId, Subject, Message, Status, AdminResponse, RespondedByUserId, RespondedAt", "Gestiona peticiones, quejas y reclamos con ciclo de vida Abierto/Resuelto."]
    ]
    add_apa_table(doc, "Tabla 8", "Entidades Principales del Modelo de Dominio de Wahl Mirai", clases_headers, clases_data, [1.1, 1.1, 2.3, 2.0])

    add_heading_level_2(doc, "8.5. ELABORAR EL MODELO ENTIDAD RELACIÓN")
    add_body_p(doc,
        "El diseño conceptual y lógico del modelo de datos relacional garantiza la integridad referencial, el óptimo rendimiento "
        "mediante indexación B-Tree y la separación cardinal entre electores y votos para salvaguardar el secreto electoral:")
    
    erd_img = os.path.join(docs_dir, "documentos antiguos", "2.8", "ERD_V2.8.1.png")
    add_apa_figure(doc, "Figura 10", "Diagrama Entidad-Relación Consolidado del Sistema Electoral Wahl Mirai (17 Tablas)", erd_img, 6.0,
                   "Estructura relacional con normalización en Tercera Forma Normal (3FN), segregación de votos anónimos y trazabilidad de censo.")

    print("Capítulo 8 generado.")
