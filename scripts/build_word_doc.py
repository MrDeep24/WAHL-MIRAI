# -*- coding: utf-8 -*-
"""
Script maestro para compilar el documento Word completo bajo Normas APA 7ma Edición
para el proyecto Wahl Mirai v3.0, estructurado fielmente con los 10 capítulos solicitados.
"""

import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH

# Importar helpers y constructores de sección
from generate_apa_report import (
    add_header_page_number, style_paragraph, add_body_p, add_bullet_p,
    add_heading_level_1, add_heading_level_2, add_heading_level_3, add_heading_level_4,
    add_apa_table, add_apa_figure, add_code_block
)

from section6_elicitacion import build_section_6
from section7_reglas import build_section_7
from section8_analisis import build_section_8
from section9_diseno import build_section_9
from section10_construccion import build_section_10

def build_full_document():
    doc = docx.Document()
    
    # Configuración de estilos base APA 7
    style_normal = doc.styles['Normal']
    font = style_normal.font
    font.name = 'Times New Roman'
    font.size = Pt(12)
    font.color.rgb = RGBColor(0, 0, 0)
    
    # Encabezado con número de página en esquina superior derecha
    add_header_page_number(doc)
    
    base_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
    web_dir = os.path.join(base_dir, "WahlMirai.Web")
    docs_dir = os.path.join(base_dir, "docs")
    output_docx = os.path.join(docs_dir, "Informe_Tecnico_Wahl_Mirai_APA7.docx")

    print("Construyendo Capítulo 1: Portada APA 7...")
    # =========================================================================
    # 1. PORTADA (Normas APA 7ma Edición)
    # =========================================================================
    for _ in range(3):
        doc.add_paragraph()
        
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    style_paragraph(p_title, space_before=18, space_after=12, line_spacing=1.5, indent=0, align=WD_ALIGN_PARAGRAPH.CENTER)
    r_tit = p_title.add_run("SISTEMA DE VOTACIONES DIGITALES ESTUDIANTILES: WAHL MIRAI")
    r_tit.font.name = "Times New Roman"
    r_tit.font.size = Pt(16)
    r_tit.bold = True
    
    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    style_paragraph(p_sub, space_before=0, space_after=36, line_spacing=1.5, indent=0, align=WD_ALIGN_PARAGRAPH.CENTER)
    r_sub = p_sub.add_run("Informe Técnico de Análisis, Especificación de Requerimientos, Diseño de Arquitectura y Construcción de Software — Versión 3.0")
    r_sub.font.name = "Times New Roman"
    r_sub.font.size = Pt(13)
    r_sub.italic = True
    
    # Logo institucional si existe
    logo_path = os.path.join(web_dir, "wwwroot", "images", "logo.png")
    if os.path.exists(logo_path):
        p_logo = doc.add_paragraph()
        p_logo.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_logo.paragraph_format.space_after = Pt(36)
        p_logo.add_run().add_picture(logo_path, width=Inches(1.8))
        
    for _ in range(2):
        doc.add_paragraph()

    p_meta = doc.add_paragraph()
    p_meta.alignment = WD_ALIGN_PARAGRAPH.CENTER
    style_paragraph(p_meta, space_before=12, space_after=6, line_spacing=1.5, indent=0, align=WD_ALIGN_PARAGRAPH.CENTER)
    
    runs_meta = [
        ("Equipo de Desarrollo Wahl Mirai\n", True, 12),
        ("Programa: Análisis y Desarrollo de Software (ADSO)\n", False, 12),
        ("Ficha: 228118\n\n", False, 12),
        ("Servicio Nacional de Aprendizaje — SENA\n", True, 12),
        ("Centro de Diseño y Metrología / Tecnologías de la Información\n", False, 12),
        ("Bogotá D.C., Colombia\n", False, 12),
        ("2026", False, 12)
    ]
    for text, bold, size in runs_meta:
        r = p_meta.add_run(text)
        r.font.name = "Times New Roman"
        r.font.size = Pt(size)
        r.bold = bold

    doc.add_page_break()

    print("Construyendo Capítulo 2: Resumen...")
    # =========================================================================
    # 2. RESUMEN (Informe técnico sobre el proyecto, máximo 300 palabras)
    # =========================================================================
    add_heading_level_1(doc, "2. Resumen")
    
    resumen_text = (
        "El proyecto Wahl Mirai constituye una plataforma web integral de votaciones institucionales y gobierno escolar "
        "desarrollada bajo el ecosistema tecnológico ASP.NET Core 9.0 MVC, Entity Framework Core y MySQL 8.0+. Su propósito "
        "primordial es digitalizar los comicios estudiantiles de personerías, contralorías y representaciones de curso, "
        "eliminando la intermediación burocrática y garantizando los principios democráticos de secreto inquebrantable del voto, "
        "unicidad del sufragio y transparencia auditada. La arquitectura técnica implementa un modelo de censo cerrado persistente "
        "basado en una lista blanca precargada (census_whitelist) y un flujo de auto-registro en tres pasos protegido mediante código "
        "de verificación numérico de un solo uso (OTP) despachado directamente al correo electrónico preautorizado de la matrícula. "
        "Para contrarrestar vectores de enumeración de usuarios y minería de censo, el sistema incorpora respuestas indistinguibles "
        "mediante la emisión de tickets criptográficos señuelo (decoy). La solución ofrece parametrización de elecciones por ventanas "
        "cronológicas secuenciales e independientes (Inscripción de Candidatos, Consulta de Propuestas y Votación), con transición "
        "automática de estados. Los aspirantes se autopostulan cargando planes de gobierno y soportes documentales que se almacenan "
        "bajo cifrado reversible AES-256 fuera del directorio público web, requiriendo revisión y aprobación administrativa obligatoria. "
        "La seguridad criptográfica comprende hashing BCrypt con factor de costo 11 para contraseñas, hashes determinísticos SHA-256 "
        "para búsquedas indexadas de documentos, sesiones únicas activas en memoria RAM con revocación inmediata (IActiveSessionStore), "
        "defensas contra fuerza bruta con escalamiento progresivo y limitación de tasa por IP. La visualización de escrutinio opera en "
        "tiempo real mediante WebSockets asistidos por SignalR, complementándose con un diseño frontend adaptable en Tailwind CSS v4, "
        "internacionalización en seis idiomas y canal de asistencia con chatbot basado en reglas y gestión de peticiones, quejas y reclamos (PQR)."
    )
    add_body_p(doc, resumen_text)
    
    p_kw = doc.add_paragraph()
    style_paragraph(p_kw, space_before=12, space_after=12, line_spacing=1.5, indent=0.5)
    r_kw_lbl = p_kw.add_run("Palabras clave: ")
    r_kw_lbl.font.name = "Times New Roman"
    r_kw_lbl.font.size = Pt(12)
    r_kw_lbl.italic = True
    r_kw_txt = p_kw.add_run("Votación digital estudiantil, ASP.NET Core 9.0 MVC, lista blanca, auto-registro OTP, seguridad criptográfica, escrutinio en tiempo real, anonimato electoral.")
    r_kw_txt.font.name = "Times New Roman"
    r_kw_txt.font.size = Pt(12)

    doc.add_page_break()

    print("Construyendo Capítulo 3: Abstract...")
    # =========================================================================
    # 3. ABSTRACT (Informe técnico sobre el proyecto en inglés)
    # =========================================================================
    add_heading_level_1(doc, "3. Abstract")
    
    abstract_text = (
        "The Wahl Mirai project is a comprehensive institutional web platform for student elections and school governance "
        "engineered on ASP.NET Core 9.0 MVC, Entity Framework Core, and MySQL 8.0+. Its core mission is to digitize student "
        "elections (student council ombudsman, comptroller, and classroom delegates), eliminating administrative friction while "
        "strictly enforcing the fundamental democratic principles of absolute ballot secrecy, single voting integrity, and auditable "
        "transparency. The technical architecture establishes a persistent closed census model anchored on a preloaded whitelist "
        "(census_whitelist) alongside a secure three-step self-registration flow validated through a single-use numerical verification "
        "code (OTP) dispatched directly to pre-authorized institutional or guardian email addresses. To neutralize census enumeration "
        "and account harvesting vectors, the system delivers indistinguishable responses through cryptographic decoy tickets. The platform "
        "provides flexible election scheduling governed by three independent sequential chronological windows (Candidate Registration, "
        "Proposal Review, and Voting), driven by automated server-side state transitions. Eligible students self-register their candidacies "
        "by uploading comprehensive governance manifestos and compliance credentials, securely stored using AES-256 encryption outside "
        "the public web root and subjected to mandatory administrative review. Enterprise-grade security combines BCrypt password hashing "
        "(work factor 11), deterministic SHA-256 hashing for indexed document lookups without plaintext exposure, volatile in-memory single "
        "active session enforcement with immediate revocation (IActiveSessionStore), progressive brute-force lockout ladders, and IP-based rate "
        "limiting. Live tallying updates stream instantaneously via SignalR WebSockets, coupled with a responsive Tailwind CSS v4 user "
        "interface, client-side internationalization across six languages, and a rule-based assistance chatbot with integrated ticketing (PQR)."
    )
    add_body_p(doc, abstract_text)
    
    p_akw = doc.add_paragraph()
    style_paragraph(p_akw, space_before=12, space_after=12, line_spacing=1.5, indent=0.5)
    r_akw_lbl = p_akw.add_run("Keywords: ")
    r_akw_lbl.font.name = "Times New Roman"
    r_akw_lbl.font.size = Pt(12)
    r_akw_lbl.italic = True
    r_akw_txt = p_akw.add_run("Digital student voting, ASP.NET Core 9.0 MVC, census whitelist, OTP self-registration, cryptographic security, real-time vote tallying, ballot anonymity.")
    r_akw_txt.font.name = "Times New Roman"
    r_akw_txt.font.size = Pt(12)

    doc.add_page_break()

    print("Construyendo Capítulo 4: Introducción...")
    # =========================================================================
    # 4. INTRODUCCIÓN (Al documento)
    # =========================================================================
    add_heading_level_1(doc, "4. INTRODUCCIÓN")
    
    add_body_p(doc, 
        "En el marco del fortalecimiento de la cultura democrática y la participación ciudadana en los entornos formativos, "
        "la legislación educativa colombiana —amparada en la Ley General de Educación (Ley 115 de 1994) y el Decreto Reglamentario "
        "1860 de 1994— consagra la obligatoriedad de conformar anualmente el Gobierno Escolar en todos los establecimientos educativos "
        "del país. Este ejercicio cívico demanda la elección popular del Personero de los Estudiantes, el Contralor Escolar y los "
        "representantes de grupo al Consejo Estudiantil, constituyéndose en el primer escenario vivencial donde los niños, niñas y "
        "jóvenes ejercen sus derechos y deberes constitucionales de sufragio.")
    
    add_body_p(doc,
        "Históricamente, la ejecución de las jornadas electorales escolares se ha llevado a cabo mediante mecanismos físicos basados "
        "en papeletas de papel y urnas tradicionales. Esta modalidad analógica presenta serias falencias de eficiencia, sostenibilidad y "
        "seguridad: incurre en elevados costos de fotocopiado y consumo de papel, insume extensas jornadas de interrupción de actividades "
        "académicas para el conteo manual, está expuesta a errores humanos de digitación o adulteración de tarjetones, y resulta vulnerable "
        "a la pérdida del secreto del voto en recintos cerrados. Adicionalmente, las experiencias previas de sistematización precaria "
        "—como formularios genéricos en línea o bases de datos sin controles criptográficos— han demostrado graves debilidades en la "
        "protección de datos de menores de edad, facilitando suplantaciones de identidad y careciendo de mecanismos formales de auditoría forense.")
    
    add_body_p(doc,
        "El presente informe técnico expone la concepción, análisis de requerimientos, diseño arquitectónico, especificación de base de "
        "datos, implementación y verificación del sistema de información web Wahl Mirai en su versión consolidada 3.0. La plataforma "
        "ha sido concebida bajo rigurosos estándares de la ingeniería de software y directrices formativas del Servicio Nacional de "
        "Aprendizaje (SENA) en el programa de Análisis y Desarrollo de Software (ADSO). A lo largo de diez capítulos estructurados conforme "
        "al estándar de redacción y citación APA 7ma Edición, se desglosan los procesos de elicitación de necesidades del cliente, la "
        "definición formal de reglas de negocio, los modelos estáticos y dinámicos en UML, el diseño de interfaces de usuario adaptables, "
        "el modelo relacional normalizado en MySQL y los módulos de codificación en C# sobre ASP.NET Core 9.0 MVC.")

    print("Construyendo Capítulo 5: Planteamiento del Problema...")
    # =========================================================================
    # 5. PLANTEAMIENTO DEL PROBLEMA
    # =========================================================================
    add_heading_level_1(doc, "5. PLANTEAMIENTO DEL PROBLEMA")
    
    add_heading_level_2(doc, "5.1. DESCRIPCIÓN DEL PROBLEMA")
    add_body_p(doc,
        "Las instituciones educativas colombianas se enfrentan a desafíos estructurales recurrentes al momento de coordinar sus "
        "comicios de gobierno escolar. La problemática central radica en la falta de un ecosistema digital especializado, seguro y "
        "accesible que permita administrar todo el ciclo de vida electoral con garantías plenas de confidencialidad, autenticidad e "
        "inmutabilidad. En el esquema físico tradicional, se presentan las siguientes fricciones críticas:")
    
    add_bullet_p(doc, "Elevado costo económico y ambiental derivado de la impresión masiva de miles de papeletas y certificados que son descartados tras pocas horas de uso.", "Impacto ambiental y presupuestal: ")
    add_bullet_p(doc, "El escrutinio manual por mesas de votación prolonga la entrega de resultados oficiales, generando sospechas de fraude, conteos inconsistentes y conflictos entre listas de candidatos.", "Lentitud e inexactitud en el escrutinio: ")
    add_bullet_p(doc, "La proximidad física de los jurados de mesa y la manipulación de listas en papel exponen la elección del estudiante, quebrando el derecho constitucional al voto secreto consagrado en el Artículo 258 de la Constitución Política de Colombia.", "Vulneración del secreto del sufragio: ")
    add_bullet_p(doc, "En sistemas informáticos rudimentarios anteriores, los administradores creaban las cuentas asignando contraseñas que ellos mismos conocían en texto claro, posibilitando la suplantación de votos desde los propios equipos docentes o administrativos.", "Brechas de seguridad en software previo: ")
    add_bullet_p(doc, "Dificultad de los estudiantes para consultar a fondo los planes de gobierno y propuestas programáticas de los aspirantes, reduciendo la votación a un concurso de simpatía sin debate democrático fundamentado.", "Desconocimiento programático: ")

    add_heading_level_2(doc, "5.2. OBJETIVO GENERAL")
    add_body_p(doc,
        "Desarrollar e implementar el sistema de información web institucional Wahl Mirai versión 3.0 para la gestión integral, "
        "automatizada, segura y anónima de las elecciones escolares en instituciones educativas, garantizando el principio de voto "
        "único inviolable, la activación de cuentas por auto-registro controlado mediante lista blanca y código OTP, y la visualización "
        "del escrutinio en tiempo real a través de tecnologías modernas sobre la plataforma ASP.NET Core 9.0 y MySQL 8.0.")

    add_heading_level_2(doc, "5.3. OBJETIVOS ESPECIFICOS")
    add_bullet_p(doc, "Diseñar e implementar el modelo de censo cerrado persistente con lista blanca institucional (census_whitelist) y auto-registro seguro en tres etapas mediante verificación de código numérico de un solo uso (OTP) y ticket criptográfico en cookie.", "1. Gestión de Identidad y Censo: ")
    add_bullet_p(doc, "Construir el motor de parametrización electoral con catálogo modular de cargos (election_positions), requisitos de elegibilidad documentales y tres ventanas cronológicas independientes (Inscripción, Propuestas y Votación) con transición automatizada de estados.", "2. Parametrización y Etapas Electorales: ")
    add_bullet_p(doc, "Desarrollar el subsistema de autopostulación de candidaturas estudiantiles con soporte para carga cifrada de planes de gobierno y soportes normativos fuera del directorio raíz web, sujeto a dictamen administrativo obligatorio.", "3. Autopostulación y Revisión Documental: ")
    add_bullet_p(doc, "Implementar el mecanismo de emisión de voto anónimo desacoplado mediante hash criptográfico (vote_hash), separando la participación del elector (event_participations) del sufragio efectivo (votes) para garantizar matemáticamente el secreto electoral.", "4. Voto Único y Anonimato Criptográfico: ")
    add_bullet_p(doc, "Diseñar el panel de escrutinio en vivo utilizando WebSockets mediante ASP.NET Core SignalR, condicionando la visualización del avance electoral al ejercicio previo del voto para mitigar sesgos de arrastre en los sufragantes.", "5. Escrutinio en Tiempo Real: ")
    add_bullet_p(doc, "Integrar una arquitectura de ciberseguridad robusta que incorpore hashing BCrypt, cifrado AES-256 Data Protection, control de sesión única en memoria RAM (IActiveSessionStore), mitigación escalonada contra fuerza bruta y límites de tasa por IP.", "6. Ciberseguridad y Protección de Datos: ")
    add_bullet_p(doc, "Implementar un canal de atención integral al usuario que combine infografías pedagógicas interactivas, un chatbot guiado por reglas y un módulo de radicación y resolución de peticiones, quejas y reclamos (PQR).", "7. Usabilidad y Soporte al Usuario: ")

    add_heading_level_2(doc, "5.4. JUSTIFICACIÓN DEL PROYECTO")
    add_body_p(doc,
        "La materialización del proyecto Wahl Mirai se fundamenta en cuatro pilares cardinales:")
    add_body_p(doc,
        "Pilar Institucional y Democrático: Otorga a la institución educativa una herramienta que moderniza y dignifica el "
        "gobierno escolar, educando a las nuevas generaciones en el uso responsable de la tecnología para la toma de decisiones "
        "colectivas transparentes y auditables.")
    add_body_p(doc,
        "Pilar Tecnológico y de Seguridad: Resuelve las vulnerabilidades históricas de privacidad mediante la implementación "
        "de patrones de vanguardia como la segregación relacional de votos, el encriptamiento simétrico y asimétrico de documentos "
        "y la validación OTP con tickets señuelo, posicionando al colegio a la vanguardia de la ciberseguridad educativa.")
    add_body_p(doc,
        "Pilar Económico y Operativo: Suprime por completo los costos de papelería e insumos electorales, reduciendo el tiempo de "
        "conteo de votos de varias horas a escasos milisegundos una vez cerradas las mesas de votación.")
    add_body_p(doc,
        "Pilar Pedagógico y de Inclusión: Fomenta el voto programático consciente gracias a la obligatoriedad de consultar las "
        "propuestas y planes de gobierno antes de emitir el sufragio, respaldado por un sistema multilingüe (6 idiomas) que incluye "
        "a estudiantes de programas de intercambio o comunidades multiculturales.")

    add_heading_level_2(doc, "5.5. ALCANCE DEL PROYECTO")
    add_body_p(doc,
        "El alcance del sistema abarca todo el ciclo de vida comicial en instituciones de educación básica y media:")
    add_bullet_p(doc, "Módulo de Acceso, Auto-registro y Sesión (M01): Validación de documento contra lista blanca, generación y validación de OTP por correo, emisión de ticket efímero, definición de credenciales seguras, login por documento y recuperación de contraseña.", "Límites Funcionales Incluidos: ")
    add_bullet_p(doc, "Gestión de Censo Electoral (M02): Carga masiva por CSV con parser RFC 4180, edición de entradas, borrado lógico, promoción automática anual de grado lectivo y control de egresados.", "")
    add_bullet_p(doc, "Configuración Electoral (M03): Catálogo de cargos institucionales, definición de requisitos obligatorios y optativos, delimitación de grados habilitados y calendario de etapas cronológicas.", "")
    add_bullet_p(doc, "Candidaturas y Planes de Gobierno (M04): Autopostulación de estudiantes, carga de archivos PDF cifrados, revisión administrativa con flujo de aprobación directa, aprobación con excepción o rechazo justificado con opción de subsanación.", "")
    add_bullet_p(doc, "Tarjetón Digital y Voto Único (M05): Tarjetón interactivo responsivo, modal de visualización de propuestas, confirmación explícita de dos pasos y registro atómico de voto con voto en blanco reglamentario.", "")
    add_bullet_p(doc, "Escrutinio y Transmisión en Tiempo Real (M06): Transmisión instantánea de porcentajes y conteos mediante canal SignalR, con reglas de acceso condicionado para electores y libre para administradores.", "")
    add_bullet_p(doc, "Perfil y Autogestión (M07): Consulta de datos institucionales, cambio de correo de contacto y cambio de contraseña con validación de contraseña actual y control de throttling.", "")
    add_bullet_p(doc, "Centro de Ayuda, Chatbot y PQR (M08): Infografías SVG temáticas, motor conversacional por árbol de decisiones sin IA generativa y ciclo de vida de tickets de soporte con respuesta oficial.", "")
    add_bullet_p(doc, "Administración Jerárquica (M09): Gestión exclusiva de cuentas ADMIN y SUPER_ADMIN con asignación de cargo institucional descriptivo y protección contra auto-eliminación.", "")
    add_bullet_p(doc, "El sistema no efectúa biometría dactilar ni reconocimiento facial por limitaciones de infraestructura escolar, no se conecta a bases externas de la Registraduría Nacional del Estado Civil (opera como sistema cerrado institucional) y no reemplaza la deliberación disciplinaria del Consejo Directivo.", "Exclusiones del Alcance: ")

    add_heading_level_2(doc, "5.6. MATRIZ DE RIESGO")
    add_body_p(doc,
        "La gestión proactiva de riesgos del proyecto Wahl Mirai se estructuró a partir del análisis de vulnerabilidades técnicas, "
        "operativas, de ciberseguridad y de infraestructura, aplicando metodologías estándar de valoración de probabilidad e impacto:")
    
    riesgo_headers = ["ID", "Descripción del Riesgo", "Cat.", "Prob.", "Imp.", "Nivel", "Estrategia de Mitigación Implementada"]
    riesgo_data = [
        ["R-01", "Enumeración de censo y extracción de datos mediante fuerza bruta en auto-registro.", "Seg.", "Media", "Alta", "Alto", "Ticket señuelo (decoy), respuestas indistinguibles, rate limiting AuthRegister (180/m) y bucket IP (30 fallos)."],
        ["R-02", "Vulneración del secreto electoral por asociación relacional entre usuario y voto emitido.", "Seg.", "Baja", "Crítica", "Crítico", "Disociación matemática absoluta: event_participations rastrea al votante; votes almacena el voto anónimo con vote_hash SHA-256."],
        ["R-03", "Concurrencia masiva y saturación de peticiones durante la hora pico de votación.", "Téc.", "Media", "Alta", "Alto", "Optimización de consultas EF Core con AsNoTracking(), SplitQuery, índices MySQL B-Tree y transporte ligero SignalR."],
        ["R-04", "Uso compartido de credenciales o sesiones simultáneas en múltiples equipos.", "Seg.", "Media", "Media", "Medio", "Control de Sesión Única en memoria RAM (IActiveSessionStore) mediante SessionStamp en OnValidatePrincipal (RN-14)."],
        ["R-05", "Saturación del servidor SMTP institucional por despacho simultáneo de notificaciones.", "Op.", "Media", "Media", "Medio", "Cola de despacho progresivo en background (email_queue) con control de tasa acotado a 1-60 correos/minuto (RN-9)."],
        ["R-06", "Ataques de temporización (timing attacks) para deducir existencia de usuarios en login.", "Seg.", "Baja", "Media", "Medio", "Ejecución de validación dummy con BCrypt ante cuentas no encontradas o bloqueadas, manteniendo tiempo de respuesta plano."],
        ["R-07", "Fuga de documentos privados y planes de gobierno de candidatos postulados.", "Seg.", "Media", "Alta", "Alto", "Cifrado reversible AES-256 en disco fuera de wwwroot (.enc) y servicio seguro condicionado /AdminCandidates/ServeDocument."],
        ["R-08", "Reinicio fortuito del servidor perdiendo sesiones y tickets OTP en memoria.", "Inf.", "Baja", "Media", "Medio", "Diseño fail-closed: expiración limpia de tickets efímeros; el usuario reinicia el paso sin comprometer la persistencia en base de datos."]
    ]
    add_apa_table(doc, "Tabla 1", "Matriz de Identificación, Valoración y Mitigación de Riesgos del Sistema Wahl Mirai", riesgo_headers, riesgo_data, [0.5, 1.8, 0.5, 0.6, 0.6, 0.6, 1.9], "Nota. Cat. = Categoría (Seguridad, Técnica, Operativa, Infraestructura). Prob. = Probabilidad. Imp. = Impacto. Niveles calculados conforme a matrices de riesgo ISO 27005.")

    print("Construyendo Capítulo 6: Elicitación de Requisitos...")
    build_section_6(doc)

    print("Construyendo Capítulo 7: Reglas del Negocio...")
    build_section_7(doc)

    print("Construyendo Capítulo 8: Análisis de Requisitos y Modelos...")
    build_section_8(doc)

    print("Construyendo Capítulo 9: Diseño de la Solución...")
    build_section_9(doc)

    print("Construyendo Capítulo 10: Construcción del Software...")
    build_section_10(doc)

    print(f"Guardando documento final en: {output_docx} ...")
    doc.save(output_docx)
    print("¡DOCUMENTO GUARDADO EXITOSAMENTE!")
    return output_docx

if __name__ == "__main__":
    build_full_document()
