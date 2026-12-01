# -*- coding: utf-8 -*-
"""
Módulo para construir el Capítulo 7: REGLAS DEL NEGOCIO
bajo Normas APA 7ma Edición.
"""

from docx.shared import Inches, Pt
from generate_apa_report import (
    add_body_p, add_bullet_p, add_heading_level_1, add_heading_level_2,
    add_heading_level_3, add_heading_level_4, add_apa_table
)

def build_section_7(doc):
    add_heading_level_1(doc, "7. REGLAS DEL NEGOCIO")
    
    add_body_p(doc,
        "Las reglas de negocio (RN) constituyen el conjunto de restricciones lógicas, operativas y normativas que gobiernan "
        "el comportamiento inalterable del sistema electoral Wahl Mirai. Estas directrices transversales están codificadas "
        "en los servicios de dominio de la aplicación y en las restricciones de integridad relacional de la base de datos:")

    # Lista detallada de las 15 Reglas de Negocio
    reglas = [
        ("RN-1 — Auto-registro Mediante Lista Blanca y Correo Preautorizado: ",
         "No existe alta directa de cuentas de acceso por parte del Administrador. El Administrador únicamente carga y mantiene "
         "una lista blanca del censo escolar autorizado (documento, nombre, correo de contacto, grado) mediante la entidad "
         "census_whitelist. Todo elector cuyo documento figure en la lista blanca con un correo preautorizado puede completar su "
         "propio auto-registro, validando su identidad mediante un código OTP de 6 dígitos enviado a dicho buzón y definiendo su "
         "contraseña personal. Las entradas de la lista blanca que carezcan de correo preautorizado (contact_email IS NULL o vacío) "
         "no pueden completar el auto-registro bajo ninguna circunstancia. Un documento que no figure en la lista blanca tampoco puede registrarse."),
        
        ("RN-1.1 — Unicidad del Auto-registro: ",
         "Cada entrada de la lista blanca solo puede reclamarse una única vez. Al culminar el auto-registro de forma exitosa, la "
         "entrada correspondiente en census_whitelist queda marcada de manera irreversible como reclamada (registrando claimed_at "
         "y claimed_by_user_id), impidiendo cualquier intento posterior de re-registro con el mismo documento."),
        
        ("RN-2 — Credenciales Definidas por el Propio Usuario: ",
         "El inicio de sesión continúa siendo estrictamente por identificador único (documento de identidad) y contraseña, nunca por "
         "correo electrónico. La contraseña inicial ya no es asignada por el sistema: el propio elector la define durante el último "
         "paso de su auto-registro (RF-M01-00), tras haber verificado exitosamente su código OTP, cumpliendo obligatoriamente las reglas "
         "de complejidad institucional (mínimo 8 caracteres, al menos una mayúscula y al menos un símbolo especial). El sistema conserva "
         "la generación aleatoria de contraseña exclusivamente para el flujo de reasignación administrativa forzada (RF-M07-02 y M09); "
         "la recuperación de acceso por olvido (RF-M01-02) no genera contraseñas sino un enlace seguro con token efímero de un solo uso."),
        
        ("RN-2.1 — Correo de Contacto Preautorizado en Lista Blanca: ",
         "El correo de contacto del elector no es digitado por este durante el auto-registro, sino que proviene exclusivamente del registro "
         "precargado por la institución en census_whitelist.contact_email, heredándose hacia users.contact_email al crear la cuenta. Si "
         "el elector requiere actualizar su dirección de contacto posteriormente, debe realizarlo mediante el módulo de perfil (RF-M07-01). "
         "Un mismo correo de contacto puede estar asociado a más de una entrada en la lista blanca o cuenta de usuario (por ejemplo, hermanos "
         "o acudientes compartidos); la unicidad del sistema se garantiza por documento (document_hash), no por correo. Este correo se usa "
         "para el despacho del código OTP de auto-registro, la recuperación de acceso y las notificaciones del sistema; en ningún caso se "
         "usa como identificador de inicio de sesión."),
        
        ("RN-3 — Voto Único y Bloqueo Seguro: ",
         "Cada elector habilitado puede votar únicamente una sola vez por cada proceso comicial (voting_events). Al confirmar el sufragio "
         "en el tarjetón digital, su participación se asienta irreversiblemente en event_participations y su estado para dicho evento se "
         "bloquea de forma definitiva en la capa de datos y en la interfaz de usuario."),
        
        ("RN-4 — Resultados en Tiempo Real Condicionados al Voto (Elección Activa): ",
         "Mientras la elección se encuentra en la etapa de Votación (estado ACTIVA) o en estado PROGRAMADA, los electores tienen "
         "estrictamente prohibido acceder a los gráficos y estadísticas de escrutinio en vivo a menos que hayan ejercido previamente "
         "su derecho al voto en dicha elección. Si no han votado, el acceso al panel de visualización estará bloqueado, previniendo el "
         "efecto psicológico de arrastre o voto influenciado por la tendencia parcial."),
        
        ("RN-4.1 — Apertura de Resultados al Finalizar la Elección: ",
         "En el instante en que el evento electoral pasa al estado FINALIZADA (por vencimiento de su ventana cronológica de votación o por "
         "cierre administrativo), el acceso al panel de escrutinio se habilita de forma universal e irrestricta para todos los electores "
         "cuyo grado pertenezca a los grados convocados en event_grades, sin exigir la condición previa de haber sufragado."),
        
        ("RN-5 — Excepción de Roles Administrativos en Escrutinio: ",
         "Tanto el Administrador (ADMIN) como el Súper Administrador (SUPER_ADMIN) poseen autorización para visualizar las estadísticas "
         "y gráficas de escrutinio en tiempo real en cualquier momento y en cualquier etapa del proceso comicial, sin necesidad de cumplir "
         "la condición de voto."),
        
        ("RN-6 — Persistencia del Censo Electoral: ",
         "Ningún registro de las tablas users ni census_whitelist se elimina físicamente de la base de datos MySQL. La identidad del elector "
         "(documento, nombre) se conserva de un año lectivo a otro de forma inmutable; el único dato académico que varía es el grado escolar, "
         "el cual se actualiza anualmente mediante el procedimiento de promoción automática (RF-M02-02)."),
        
        ("RN-7 — Edición Administrativa con Inmutabilidad del Voto: ",
         "El Administrador puede modificar los datos descriptivos de un elector (nombre, grado, estado) o darle de baja lógica (soft-delete). "
         "Sin embargo, los registros de votación ya emitidos y asentados en la tabla votes son absolutamente inmutables y no se ven "
         "afectados bajo ninguna circunstancia por ninguna modificación posterior del perfil del usuario."),
        
        ("RN-7.1 — Eliminación Lógica de Procesos Electorales: ",
         "El Administrador puede efectuar la eliminación lógica de cualquier proceso electoral asignándole el estado 'ELIMINADO' y "
         "asentando la fecha de baja en deleted_at. Sus candidatos, propuestas, documentos y votos emitidos se mantienen físicamente en "
         "la base de datos para preservar la trazabilidad histórica y auditoría forense, pero son excluidos de las vistas operativas."),
        
        ("RN-8 — Trazabilidad de Cambios Administrativos y Eventos Críticos: ",
         "Toda operación administrativa sensible (modificación de datos, eliminación lógica, restauración de cuentas, promoción masiva de "
         "censo, carga de listas blancas, aprobación o rechazo de candidatos, reseteo de claves y creación de cuentas administrativas) "
         "queda asentada de forma obligatoria en la tabla audit_log, registrando el usuario autor, tabla y registro afectado, valores previos "
         "y nuevos, contexto JSON, dirección IP y estampa de tiempo UTC."),
        
        ("RN-9 — Entrega de Notificaciones por Correo y Despacho Directo de OTP: ",
         "El despacho de correos masivos o diferidos (enlace de recuperación de acceso, reasignación de contraseña por admin, respuesta a "
         "PQRs y dictámenes de candidatura) se gestiona mediante una cola con control de tasa de entrega (email_queue) procesada en "
         "segundo plano por el servicio EmailQueueBackgroundService, evitando bloqueos por spam o límites del proveedor SMTP institucional. "
         "Como excepción técnica obligatoria, el código OTP de auto-registro (RF-M01-00) se despacha de forma síncrona e inmediata mediante "
         "IEmailSender sin pasar por email_queue, dado que en esa fase el usuario aún no existe en users y la tabla email_queue exige una clave "
         "foránea user_id NOT NULL."),
        
        ("RN-10 — Autopostulación y Aprobación Obligatoria de Candidaturas: ",
         "Cualquier elector habilitado para la elección puede postularse a sí mismo durante la ventana de Inscripción, sin intervención "
         "previa del Administrador. Ninguna candidatura es pública para los demás electores ni aparece en el tarjetón oficial hasta que "
         "el Administrador la revisa y aprueba formalmente. En caso de rechazo, el Administrador debe consignar obligatoriamente el motivo "
         "en texto libre, el cual se notifica al estudiante por correo electrónico, pudiendo habilitarle la opción de subsanación."),
        
        ("RN-10.1 — Aprobación con Excepción: ",
         "El Administrador cuenta con la potestad reglamentaria de aprobar una candidatura aunque falten documentos de soporte obligatorios "
         "del cargo, siempre y cuando deje constancia explícita en el sistema marcando approved_with_exceptions = 1 y detallando los motivos "
         "de la excepción en exceptions_detail, lo cual queda asentado en la auditoría del sistema."),
        
        ("RN-11 — Requisitos de Candidatura por Cargo Electoral: ",
         "Cada proceso comicial se clasifica bajo un cargo formal del catálogo institucional (election_positions), el cual define un "
         "conjunto preconfigurado de requisitos documentales de elegibilidad (position_requirements). El aspirante debe adjuntar un archivo "
         "de soporte en formato PDF o imagen por cada requisito obligatorio antes de poder radicar su postulación."),
        
        ("RN-12 — Etapas del Proceso Electoral: ",
         "Toda elección se estructura cronológicamente en tres etapas secuenciales y no superpuestas: (1) Inscripción de Candidatos, "
         "(2) Consulta de Propuestas y Planes de Gobierno, y (3) Votación Efectiva. Cada etapa cuenta con su propia ventana de fecha y hora "
         "de apertura y cierre configurada por el Administrador. El sistema transiciona de forma dinámica y automática el estado del proceso "
         "(PROGRAMADA -> INSCRIPCION -> PROPUESTAS -> ACTIVA -> FINALIZADA) comparando el reloj del servidor con dichas fechas."),
        
        ("RN-13 — Jerarquía de Roles Administrativos: ",
         "El sistema define dos roles con facultades de gestión: ADMIN y SUPER_ADMIN. Ambos poseen idénticos permisos operativos sobre censo, "
         "elecciones, candidaturas y PQRs. La distinción exclusiva radica en que únicamente SUPER_ADMIN puede crear, editar o eliminar lógicamente "
         "otras cuentas administrativas en M09, asignándoles opcionalmente un cargo institucional en texto libre (ej. 'Coordinador Académico', "
         "'Rector', 'Psicólogo Escolar'), el cual es estrictamente informativo y no altera los privilegios técnicos."),
        
        ("RN-14 — Sesión Única Activa e Invalidación Inmediata de Acceso: ",
         "Cada cuenta de usuario (elector o administrador) solo puede mantener una única sesión activa a la vez. Al iniciar sesión en un nuevo "
         "dispositivo o navegador, la sesión previa queda invalidada de inmediato en memoria RAM mediante el interceptor OnValidatePrincipal "
         "y el claim SessionStamp administrado por IActiveSessionStore. Asimismo, si un usuario deja de estar en estado ACTIVO o es dado de baja, "
         "su sesión abierta se revoca en la siguiente solicitud HTTP sin esperar la expiración de la cookie (2 horas). Al completar un restablecimiento "
         "de contraseña, se revocan de inmediato todas las sesiones previas."),
        
        ("RN-15 — Protección Contra Fuerza Bruta, Bloqueo Escalonado y Mitigación en Auto-registro: ",
         "Para salvaguardar las cuentas contra ataques de fuerza bruta y diccionario, el sistema implementa un almacén en memoria RAM "
         "(ILoginAttemptStore) con una ventana móvil de 15 minutos. Ante 5 fallos consecutivos de autenticación, la cuenta se bloquea por "
         "1 minuto; ante el 6to fallo, por 5 minutos; y a partir del 7mo fallo, por 15 minutos. En el flujo de auto-registro (RF-M01-00), se "
         "aplica un bucket en memoria por dirección IP (register:{clientIpKey}) con umbral de 30 fallos para contrarrestar ataques DoS y flooding. "
         "Para mitigar ataques de enumeración de censo, ante documentos inexistentes, ya reclamados o sin correo, el sistema emite un ticket "
         "criptográfico señuelo (decoy) en la cookie wm_reg_ticket y redirige a la pantalla de verificación de código con una apariencia y código "
         "HTTP 302 indistinguibles del flujo legítimo.")
    ]

    for title, desc in reglas:
        add_body_p(doc, desc, bold_prefix=title)

    print("Capítulo 7 generado.")
