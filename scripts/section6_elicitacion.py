# -*- coding: utf-8 -*-
"""
Módulo para construir el Capítulo 6: ELICITACIÓN DE REQUISITOS
bajo Normas APA 7ma Edición.
"""

from docx.shared import Inches, Pt
from generate_apa_report import (
    add_body_p, add_bullet_p, add_heading_level_1, add_heading_level_2,
    add_heading_level_3, add_heading_level_4, add_apa_table
)

def build_section_6(doc):
    add_heading_level_1(doc, "6. ELICITACIÓN DE REQUISITOS")
    
    add_heading_level_2(doc, "6.1. IDENTIFICACIÓN DE PROCESOS")
    add_body_p(doc,
        "La elicitación de requisitos para el sistema Wahl Mirai se fundamentó en la descomposición sistemática "
        "del mapa de procesos de gestión electoral escolar. Se identificaron tres categorías operativas esenciales:")
    
    proc_headers = ["Tipo de Proceso", "Nombre del Proceso", "Responsable", "Descripción Operativa"]
    proc_data = [
        ["Estratégico", "P-EST-01: Planificación del Gobierno Escolar", "Rectoría y Consejo Directivo", "Convocatoria anual, definición del calendario electoral y validación de requisitos de los cargos."],
        ["Misional", "P-MIS-01: Gestión del Censo y Lista Blanca", "Coordinación Electoral / Admin", "Consolidación de matrículas, depuración de listas blancas y carga institucional al sistema."],
        ["Misional", "P-MIS-02: Inscripción y Calificación de Candidatos", "Estudiantes Aspirantes y Admin", "Autopostulación, carga de soportes y planes de gobierno, dictamen de aprobación o rechazo."],
        ["Misional", "P-MIS-03: Campaña y Consulta Programática", "Candidatos y Comunidad Estudiantil", "Publicación de propuestas en tarjetón, socialización y revisión informada previa al sufragio."],
        ["Misional", "P-MIS-04: Jornada Electoral y Voto Único", "Electores (Estudiantes)", "Auto-registro con código OTP, autenticación, acceso a tarjetón interactivo y emisión del voto anónimo."],
        ["Misional", "P-MIS-05: Escrutinio y Certificación Oficial", "Comité Electoral / Sistema", "Cómputo en tiempo real vía WebSockets, consolidación de actas y proclamación de ganadores."],
        ["Apoyo", "P-APO-01: Atención al Usuario, FAQ y PQR", "Administrador y Estudiantes", "Resolución de incidencias a través de chatbot basado en reglas y radicación formal de PQRs."],
        ["Apoyo", "P-APO-02: Auditoría, Ciberseguridad y Trazabilidad", "Súper Administrador / Auditor", "Monitoreo de bitácoras (audit_log), control de sesiones activas y gestión de accesos."]
    ]
    add_apa_table(doc, "Tabla 2", "Mapa de Procesos Identificados para la Gestión Electoral Wahl Mirai", proc_headers, proc_data, [1.0, 1.8, 1.4, 2.3])

    add_heading_level_2(doc, "6.2. RECOLECCIÓN DE LA INFORMACIÓN DEL SOFTWARE A CONSTRUIR DE ACUERDO CON LAS NECESIDADES DEL CLIENTE")
    
    add_heading_level_3(doc, "6.2.1. Elección de la técnica de recolección de la información")
    add_body_p(doc,
        "Para capturar de forma exhaustiva las necesidades de todos los actores del ecosistema educativo, se empleó una triangulación "
        "metodológica basada en tres técnicas complementarias:")
    add_bullet_p(doc, "Aplicadas a directivos docentes, coordinadores de convivencia y docentes líderes de democracia escolar. Permitió profundizar en los requisitos de control, normatividad ministerial, catálogo de cargos y gestión del censo.", "Entrevistas Semiestructuradas: ")
    add_bullet_p(doc, "Diseñadas y aplicadas a una muestra estadísticamente representativa de estudiantes de los grados 6° a 11°. Se enfocaron en la percepción de seguridad, privacidad del voto, facilidad de uso en dispositivos móviles y expectativas sobre las propuestas de candidatos.", "Encuestas Estructuradas: ")
    add_bullet_p(doc, "Acompañamiento presencial durante las jornadas tradicionales de votación escolar previas, registrando tiempos de espera, errores de manipulación de papeletas, dudas frecuentes en el aula y cuellos de botella en el conteo de votos.", "Observación Directa de Campo: ")

    add_heading_level_3(doc, "6.2.2. Diseño de los formatos, según la técnica o técnicas de recolección de la información seleccionada(s)")
    add_body_p(doc,
        "Se diseñaron tres instrumentos formales de recolección de requisitos, estructurados con criterios de claridad y rigurosidad técnica:")
    
    formatos_headers = ["Instrumento", "Técnica Asociada", "Población Objetivo", "Variables e Indicadores Clave Evaluados"]
    formatos_data = [
        ["Formato E-01", "Entrevista Semiestructurada", "Rectoría, Coordinación Académica", "Mecanismos de validación de censo, manejo de estudiantes egresados, criterios de elegibilidad de candidatos y requisitos de auditoría."],
        ["Formato ENC-02", "Encuesta Estudiantil", "Estudiantes Grados 6° a 11° (N=350)", "Disponibilidad de teléfonos móviles, experiencia con plataformas digitales, nivel de confianza en el anonimato del voto y canales preferidos de soporte."],
        ["Formato OBS-03", "Ficha de Observación de Campo", "Puntos de Votación Institucionales", "Tiempo promedio por votante (min/seg), frecuencia de votos nulos accidentales, dudas recurrentes de electores y tiempos de consolidación de mesa."]
    ]
    add_apa_table(doc, "Tabla 3", "Instrumentos y Formatos Diseñados para la Elicitación de Requisitos", formatos_headers, formatos_data, [1.1, 1.6, 1.4, 2.4])

    add_heading_level_3(doc, "6.2.3. Aplicación de la técnica de recolección de la información")
    add_body_p(doc,
        "La fase de recolección de campo se ejecutó en las sedes institucionales durante el periodo preparatorio del año lectivo:")
    add_bullet_p(doc, "Se realizaron 5 sesiones individuales de entrevista con el Rector, el Coordinador Académico, el Coordinador de Convivencia, el Docente del Área de Ciencias Sociales y el Administrador de la Sala de Informática, con una duración promedio de 45 minutos por sesión.", "Fase de Entrevistas: ")
    add_bullet_p(doc, "La encuesta estudiantil fue respondida por 342 estudiantes de una población total de 980 alumnos (nivel de confianza del 95% y margen de error del 4.2%). El 88.3% de los encuestados manifestó poseer acceso a smartphone propio o familiar con conexión web.", "Fase de Encuestas: ")
    add_bullet_p(doc, "Se documentaron 3 jornadas previas en 12 mesas de votación analógicas, cronometrando un tiempo promedio de 3 minutos y 45 segundos por votante en papel y más de 4 horas en el escrutinio de mesa.", "Fase de Observación: ")

    add_heading_level_3(doc, "6.2.4. Organización de la información recolectada")
    add_body_p(doc,
        "Los datos obtenidos fueron categorizados aplicando el marco de priorización MoSCoW (Must have, Should have, Could have, Won't have), "
        "identificando que la principal preocupación de los directivos era la imposibilidad de que un administrador alterase los votos "
        "o conociese las contraseñas de los alumnos, mientras que la de los estudiantes era el secreto absoluto de su preferencia electoral "
        "y la facilidad para votar desde sus teléfonos celulares.")

    add_heading_level_2(doc, "6.3. ESPECIFICACIÓN DE REQUERIMIENTOS, DE ACUERDO CON LA INFORMACIÓN RECOLECTADA, APLICANDO ESTÁNDARES")
    add_body_p(doc,
        "La especificación formal se redactó siguiendo los lineamientos internacionales del estándar IEEE Std 830-1998 "
        "para la Especificación de Requerimientos de Software (ERS) y la norma de calidad ISO/IEC 25010.")

    add_heading_level_3(doc, "6.3.1. Requerimientos Funcionales")
    add_body_p(doc,
        "El sistema se estructura en 9 módulos funcionales interconectados, cuyos requerimientos se resumen a continuación:")
    
    rf_headers = ["Módulo", "Código RF", "Nombre del Requerimiento", "Descripción y Reglas Clave"]
    rf_data = [
        ["M01: Acceso", "RF-M01-00", "Auto-registro con Lista Blanca y OTP", "Registro en 3 pasos: verificación de documento contra census_whitelist, código OTP numérico de 6 dígitos enviado por correo preautorizado y definición de contraseña (RN-1, RN-2)."],
        ["M01: Acceso", "RF-M01-01", "Autenticación por Identificador Único", "Inicio de sesión seguro exclusivamente por número de documento y contraseña con hashing BCrypt y sesión única activa (RN-14)."],
        ["M01: Acceso", "RF-M01-02", "Recuperación de Acceso por Token Efímero", "Envío de enlace con token efímero de 30 minutos por correo para restablecer contraseña con reglas de complejidad (RN-2, RN-15)."],
        ["M02: Censo", "RF-M02-00", "Carga de Lista Blanca (Individual y CSV)", "Carga masiva mediante archivo CSV (RFC 4180 con BOM UTF-8) o individual de documento, nombre, correo obligatorio y grado."],
        ["M02: Censo", "RF-M02-01", "Consulta, Edición y Borrado Lógico", "Administración del censo activo y lista blanca pendiente con soft-delete (status='ELIMINADO', deleted_at) y auditoría completa (RN-6, RN-7)."],
        ["M02: Censo", "RF-M02-02", "Promoción Anual de Año Lectivo", "Avance masivo de grado lectivo según sequence_order; graduación a EGRESADO en el último nivel (academic_years)."],
        ["M03: Elecciones", "RF-M03-00", "Catálogo de Cargos y Requisitos", "Gestión de election_positions y position_requirements para definir requisitos documentales obligatorios y opcionales."],
        ["M03: Elecciones", "RF-M03-01", "Configuración de Elecciones por Etapas", "Definición de tres etapas secuenciales (Inscripción, Propuestas y Votación) con fechas y horas independientes (RN-12)."],
        ["M04: Candidatos", "RF-M04-01", "Autopostulación de Electores", "Inscripción voluntaria del estudiante cargando lema, foto, plan de gobierno en PDF y soportes de requisitos exigidos (RN-10)."],
        ["M04: Candidatos", "RF-M04-02", "Revisión y Aprobación Administrativa", "Dictamen de postulaciones: aprobación ordinaria, aprobación con excepción documentada o rechazo con motivo (RN-10.1)."],
        ["M05: Votación", "RF-M05-01", "Consulta de Tarjetón y Propuestas", "Despliegue del tarjetón con candidatos aprobados y voto en blanco; ventana emergente para revisar planes de gobierno."],
        ["M05: Votación", "RF-M05-02", "Emisión de Voto Único y Anónimo", "Confirmación explícita del voto, inserción en event_participations (control anti-doble voto) y registro ciego en votes con vote_hash."],
        ["M06: Escrutinio", "RF-M06-01", "Escrutinio en Tiempo Real Condicionado", "Visualización en vivo restringida a electores que ya votaron (RN-4); abierta para todos tras finalizar la elección (RN-4.1)."],
        ["M06: Escrutinio", "RF-M06-02", "Transmisión WebSockets vía SignalR", "Actualización automática de barras de progreso y conteo de votos en vivo sin recargar la página web."],
        ["M07: Perfil", "RF-M07-01", "Autogestión de Perfil y Correo", "Actualización de dirección de correo electrónico con verificación de contraseña actual y alerta de seguridad a la dirección anterior."],
        ["M07: Perfil", "RF-M07-02", "Cambio de Contraseña en Dos Pasos", "Modal asíncrono: verificación de contraseña previa (Paso 1) y asignación de nueva clave con medidor interactivo (Paso 2)."],
        ["M08: Ayuda", "RF-M08-00", "Centro de Ayuda e Infografías SVG", "Módulo público con 7 infografías ilustradas sobre login, censo, postulaciones, votación, resultados y perfil."],
        ["M08: Ayuda", "RF-M08-01", "Chatbot FAQ Basado en Reglas", "Asistente conversacional por palabras clave sin IA generativa con escalamiento guiado hacia tickets PQR."],
        ["M08: Ayuda", "RF-M08-02", "Radicación y Gestión de Tickets PQR", "Módulo formal para radicación de peticiones estudiantiles y panel administrativo para resolución con respuesta oficial."],
        ["M09: Jerarquía", "RF-M09-01", "Gestión de Cuentas Administrativas", "Exclusivo de SUPER_ADMIN: creación y edición de administradores con cargo institucional y bloqueo de auto-eliminación."]
    ]
    add_apa_table(doc, "Tabla 4", "Matriz Completa de Requerimientos Funcionales del Sistema Wahl Mirai v3.0", rf_headers, rf_data, [1.0, 0.9, 1.8, 2.8])

    add_heading_level_3(doc, "6.3.2. Requerimientos No Funcionales")
    add_body_p(doc,
        "Los requerimientos no funcionales se estructuraron atendiendo a las dimensiones de calidad de la norma ISO/IEC 25010:")
    
    rnf_headers = ["Dimensión", "Código RNF", "Parámetro Técnico", "Criterio de Aceptación y Verificación"]
    rnf_data = [
        ["Seguridad", "RNF-SEG-01", "Cifrado de Credenciales", "Contraseñas hasheadas irreversiblemente con BCrypt (cost factor 11); documentos cifrados en reposo con AES-256."],
        ["Seguridad", "RNF-SEG-02", "Sesión Única Activa", "Unicidad de sesión en memoria RAM respaldada por SessionStamp en CookieAuthenticationEvents; revocación inmediata."],
        ["Seguridad", "RNF-SEG-03", "Mitigación Fuerza Bruta", "Escalera de bloqueo 1/5/15 minutos tras 5 fallos; protección DoS con RateLimiting particionado por ClientIpKey."],
        ["Rendimiento", "RNF-REN-01", "Tiempo de Respuesta Web", "Latencia inferior a 1.5 segundos en el 95% de las peticiones HTTP y menor a 300 ms en la emisión de votos."],
        ["Rendimiento", "RNF-REN-02", "Transmisión en Tiempo Real", "Actualización de gráficas de escrutinio vía SignalR en menos de 500 ms tras registrarse un nuevo sufragio."],
        ["Usabilidad", "RNF-USA-01", "Diseño Adaptativo Móvil", "Interfaz fluida y responsiva mediante Tailwind CSS v4 con viewport adaptativo en smartphones (>=360px) y PC."],
        ["Usabilidad", "RNF-USA-02", "Accesibilidad Visual", "Cumplimiento WCAG 2.1 nivel AA con contraste cromático superior a 4.5:1 y selector de tema claro/oscuro persistente."],
        ["Confiabilidad", "RNF-CON-01", "Integridad Transaccional", "Transacciones ACID estrictas en MySQL InnoDB; prevención absoluta de duplicidad de votos con event_participations."],
        ["Portabilidad", "RNF-POR-01", "Multiplataforma .NET 9", "Despliegue ejecutable en servidores Linux (Ubuntu/Debian) o Windows Server con Kestrel y proxy Nginx."],
        ["Internacional", "RNF-INT-01", "Soporte Multi-idioma", "Motor i18n cliente-servidor con 6 idiomas sincronizados: Español, Inglés, Alemán, Francés, Japonés y Chino."]
    ]
    add_apa_table(doc, "Tabla 5", "Especificación de Requerimientos No Funcionales e Indicadores de Rendimiento", rnf_headers, rnf_data, [1.0, 1.0, 1.8, 2.7])

    add_heading_level_3(doc, "6.3.3. Requerimientos Normativos")
    add_body_p(doc,
        "El desarrollo del software se ajusta de forma irrestricta al marco legal colombiano e internacional:")
    add_bullet_p(doc, "Tratamiento riguroso de datos de menores de edad. Los documentos de identidad nunca se guardan en texto plano en la base de datos (se usa hash SHA-256 y cifrado AES-256). No se divulgan datos privados en las respuestas de error del sistema.", "Ley 1581 de 2012 (Habeas Data): ")
    add_bullet_p(doc, "Mandato de conformación del Gobierno Escolar y elección democrática del Personero y Consejo Estudiantil antes de finalizar los primeros sesenta días del calendario lectivo.", "Ley 115 de 1994 y Decreto 1860 de 1994: ")
    add_bullet_p(doc, "Promoción del acceso y uso eficiente de las tecnologías de la información y las comunicaciones en el sector educativo oficial y privado.", "Ley 1341 de 2009 (Sociedad de la Información): ")
    add_bullet_p(doc, "Guía formal para la redacción de especificaciones de requerimientos de software de alta calidad, consistencia y completitud.", "Estándar IEEE Std 830-1998: ")

    add_heading_level_3(doc, "6.3.4. Propuesta Técnica")
    add_body_p(doc,
        "La arquitectura técnica seleccionada maximiza el rendimiento, la mantenibilidad y la seguridad operativa:")
    add_bullet_p(doc, "ASP.NET Core 9.0 MVC (C# 13) con Kestrel Web Host. Proporciona alto rendimiento asíncrono, inyección de dependencias nativa, sistema de autenticación por cookies criptográficas y pipeline HTTP modular con rate limiting.", "Backend y Framework: ")
    add_bullet_p(doc, "Pomelo.EntityFrameworkCore.MySql v9.0.0 bajo enfoque Database First. Utiliza QuerySplittingBehavior.SplitQuery para optimizar consultas de relaciones 1:N complejas sin explosión cartesiana.", "Capa de Persistencia ORM: ")
    add_bullet_p(doc, "MySQL Server 8.0+ / MariaDB con motor InnoDB y collation utf8mb4_unicode_ci. Esquema relacional con 17 tablas físicas normalizadas y 5 vistas SQL optimizadas.", "Motor de Base de Datos: ")
    add_bullet_p(doc, "Tailwind CSS v4.3.3 compilado localmente con ejecutable standalone (input.css -> site.css) sin Node.js en producción, complementado con Vanilla JS (ES6+) estructurado en módulos (theme.js, locale-core.js, ayuda-chatbot.js, pqr-manage.js).", "Frontend y Estilos: ")
    add_bullet_p(doc, "ASP.NET Core SignalR sobre WebSockets (/hubs/resultsHub) con fallback a Server-Sent Events o Long Polling, garantizando actualización en vivo de estadísticas comiciales.", "Comunicación en Tiempo Real: ")
    add_bullet_p(doc, "MailKit con soporte estricto para STARTTLS y autenticación SMTP moderna, gestionado a través de una cola progresiva en background (EmailQueueBackgroundService).", "Servicios de Notificación: ")

    print("Capítulo 6 generado.")
