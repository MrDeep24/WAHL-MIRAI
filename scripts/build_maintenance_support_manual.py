# -*- coding: utf-8 -*-
"""
Genera el documento Word institucional:
docs/Plan_Mantenimiento_y_Soporte_WAHL_MIRAI.docx
Guiado por ISO/IEC/IEEE 14764, ISO/IEC 25010 e ITIL para WAHL-MIRAI v3.2.
"""

import os
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn

COLOR_NAVY_HEX = "1B365D"
COLOR_BLUE_HEX = "2563EB"
COLOR_TEXT_HEX = "1E293B"
COLOR_MUTED_HEX = "64748B"
COLOR_LABEL_HEX = "F1F5F9"
COLOR_ZEBRA_HEX = "F8FAFC"
COLOR_BORDER_HEX = "CBD5E1"
COLOR_LINE_HEX = "2563EB"

COLOR_NAVY = RGBColor(0x1B, 0x36, 0x5D)
COLOR_BLUE = RGBColor(0x25, 0x63, 0xEB)
COLOR_TEXT = RGBColor(0x1E, 0x29, 0x3B)
COLOR_MUTED = RGBColor(0x64, 0x74, 0x8B)


def set_cell_margins(cell, top=80, bottom=80, left=120, right=120):
    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(
        f'<w:tcMar {nsdecls("w")}>'
        f'<w:top w:w="{top}" w:type="dxa"/>'
        f'<w:bottom w:w="{bottom}" w:type="dxa"/>'
        f'<w:left w:w="{left}" w:type="dxa"/>'
        f'<w:right w:w="{right}" w:type="dxa"/>'
        f'</w:tcMar>'
    ))


def set_cell_borders(cell, color=COLOR_BORDER_HEX, sz="4"):
    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:bottom w:val="single" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:left w:val="single" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:right w:val="single" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'</w:tcBorders>'
    ))


def set_cell_shading(cell, color_hex):
    tcPr = cell._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(f'<w:shd {nsdecls("w")} w:val="clear" w:color="auto" w:fill="{color_hex}"/>'))


def make_table_robust(table, repeat_header=True):
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(table.rows):
        trPr = row._tr.get_or_add_trPr()
        trPr.append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        if repeat_header and i == 0:
            trPr.append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))


def format_cell(cell, text, bold=False, size_pt=9.0, color=COLOR_TEXT):
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.15
    run = p.add_run(text)
    run.font.name = "Calibri"
    run.font.size = Pt(size_pt)
    run.bold = bold
    run.font.color.rgb = color
    return p


def add_kv_table(doc, rows, col_widths=(2.0, 4.7)):
    tbl = doc.add_table(rows=len(rows), cols=2)
    for idx, (k, v) in enumerate(rows):
        c0, c1 = tbl.rows[idx].cells[0], tbl.rows[idx].cells[1]
        c0.width = Inches(col_widths[0])
        c1.width = Inches(col_widths[1])
        set_cell_margins(c0)
        set_cell_margins(c1)
        set_cell_borders(c0)
        set_cell_borders(c1)
        set_cell_shading(c0, COLOR_LABEL_HEX)
        set_cell_shading(c1, "FFFFFF")
        format_cell(c0, k, bold=True, size_pt=9.0, color=COLOR_NAVY)
        format_cell(c1, v, bold=False, size_pt=9.0, color=COLOR_TEXT)
    make_table_robust(tbl, repeat_header=False)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_data_table(doc, headers, rows, col_widths):
    tbl = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    for j, h in enumerate(headers):
        cell = tbl.rows[0].cells[j]
        cell.width = Inches(col_widths[j])
        set_cell_margins(cell)
        set_cell_borders(cell, color=COLOR_NAVY_HEX)
        set_cell_shading(cell, COLOR_NAVY_HEX)
        format_cell(cell, h, bold=True, size_pt=9.0, color=RGBColor(0xFF, 0xFF, 0xFF))

    for i, row in enumerate(rows):
        bg = COLOR_ZEBRA_HEX if i % 2 == 1 else "FFFFFF"
        for j, val in enumerate(row):
            cell = tbl.rows[i + 1].cells[j]
            cell.width = Inches(col_widths[j])
            set_cell_margins(cell)
            set_cell_borders(cell)
            set_cell_shading(cell, bg)
            format_cell(cell, val, bold=(j == 0 and len(headers) <= 5), size_pt=8.7, color=COLOR_TEXT)

    make_table_robust(tbl, repeat_header=True)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_heading_1(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(12)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(14)
    r.bold = True
    r.font.color.rgb = COLOR_NAVY


def add_heading_2(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(9)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(11.5)
    r.bold = True
    r.font.color.rgb = COLOR_BLUE


def add_body(doc, text, space_after=4):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = 1.15
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(10)
    r.font.color.rgb = COLOR_TEXT


def add_subtitle_hint(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(4)
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(9.2)
    r.italic = True
    r.font.color.rgb = COLOR_MUTED


def add_bullet(doc, bold_prefix, text):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(2.5)
    p.paragraph_format.line_spacing = 1.15
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Calibri"
        rb.font.size = Pt(10)
        rb.bold = True
        rb.font.color.rgb = COLOR_TEXT
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(10)
    r.font.color.rgb = COLOR_TEXT


def add_footer(doc):
    for section in doc.sections:
        section.top_margin = Inches(0.8)
        section.bottom_margin = Inches(0.8)
        section.left_margin = Inches(0.85)
        section.right_margin = Inches(0.85)
        p = section.footer.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r1 = p.add_run("Plan de mantenimiento y soporte · WAHL-MIRAI · Página ")
        r1.font.name = "Calibri"
        r1.font.size = Pt(9)
        r1.font.color.rgb = COLOR_MUTED
        fldSimple = OxmlElement("w:fldSimple")
        fldSimple.set(qn("w:instr"), "PAGE")
        p._p.append(fldSimple)


def add_horizontal_rule(doc):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(8)
    pPr = p._p.get_or_add_pPr()
    pPr.append(parse_xml(
        f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="12" w:space="1" w:color="{COLOR_LINE_HEX}"/></w:pBdr>'
    ))


def build_document():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    doc = docx.Document()
    add_footer(doc)

    # Título principal
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_title.paragraph_format.space_after = Pt(2)
    rt = p_title.add_run("Plan de Mantenimiento y Soporte del Software")
    rt.font.name = "Calibri"
    rt.font.size = Pt(20)
    rt.bold = True
    rt.font.color.rgb = COLOR_NAVY

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_after = Pt(4)
    rs = p_sub.add_run("WAHL-MIRAI (v3.2) · Basado en ISO/IEC/IEEE 14764 (mantenimiento) e ITIL (gestión de servicios)")
    rs.font.name = "Calibri"
    rs.font.size = Pt(11)
    rs.italic = True
    rs.font.color.rgb = COLOR_MUTED

    add_horizontal_rule(doc)

    # Control del documento
    add_heading_1(doc, "Control del documento")
    add_kv_table(doc, [
        ("Proyecto / Software", "WAHL-MIRAI — Sistema de Votación Escolar Digital (v3.2)"),
        ("Versión del documento", "1.0"),
        ("Fecha", "01/12/2026"),
        ("Elaborado por", "Equipo Técnico WAHL-MIRAI (Camilo Camelo, Sneider Luligo, Kevin Santiago Rodríguez)"),
        ("Revisado por", "Líder Técnico / Coordinación Académica Institucional"),
        ("Aprobado por", "Dirección / Rectoría Institucional"),
    ])

    add_data_table(
        doc,
        ["Versión", "Fecha", "Descripción del cambio", "Autor"],
        [
            ["0.1", "20/11/2026", "Borrador inicial del plan (alcance, niveles de soporte, SLA y canales de atención).", "Equipo WAHL-MIRAI"],
            ["1.0", "01/12/2026", "Ajuste de SLA para jornadas electorales, calendario preventivo (backup-wahlmirai.ps1), RFCs, riesgos y costos; versión aprobada.", "Equipo WAHL-MIRAI"],
        ],
        [0.8, 1.0, 3.6, 1.3],
    )

    # 1. Introducción
    add_heading_1(doc, "1. Introducción")
    add_heading_2(doc, "1.1 Propósito")
    add_body(
        doc,
        "Este plan define cómo se mantendrá, soportará y evolucionará WAHL-MIRAI después de su puesta en producción, "
        "garantizando que el censo electoral, el auto-registro con OTP, la postulación de candidaturas, la votación "
        "secreta (web y app móvil .NET MAUI) y el escrutinio en tiempo real estén disponibles durante todo el calendario "
        "electoral e institucional. Está dirigido al equipo de desarrollo, a la mesa de ayuda/soporte, a la coordinación "
        "académica y a la dirección de la institución, quienes lo utilizan como referencia para atender incidentes, aprobar "
        "cambios y programar el mantenimiento preventivo."
    )

    add_heading_2(doc, "1.2 Alcance")
    add_body(
        doc,
        "Cubre los módulos de Acceso y Seguridad (auto-registro OTP, login, recuperación, sesión única RN-14), Gestión del "
        "Censo y Promoción (census_whitelist, users), Procesos Electorales y Candidaturas (voting_events, candidates, "
        "archivos .enc), Tarjetón de Votación y Escrutinio (votes, event_participations, vw_vote_counts), Mi Perfil, "
        "Módulo PQR (pqr_tickets), API Móvil (/api/mobile/*) y la App Móvil .NET MAUI (WahlMirai.Maui), en los ambientes "
        "de Desarrollo, Pruebas y Producción, para electores, administradores electorales y superadministradores. Queda "
        "fuera del alcance el soporte físico de equipos de cómputo, dispositivos personales, redes de aula y servicios "
        "externos de terceros (SMTP o Cloudflare), aunque las integraciones con ellos sí se atienden en el Nivel 2."
    )

    add_heading_2(doc, "1.3 Referencias")
    add_bullet(doc, "ISO/IEC/IEEE 14764: ", "Mantenimiento del software.")
    add_bullet(doc, "ISO/IEC 25010: ", "Modelo de calidad del producto software.")
    add_bullet(doc, "ITIL: ", "Gestión de incidentes, problemas y cambios.")

    # 2. Descripción del sistema
    add_heading_1(doc, "2. Descripción del sistema")
    add_kv_table(doc, [
        ("Nombre y versión", "WAHL-MIRAI, versión 3.2"),
        ("Tecnologías principales", "Backend Web/API: ASP.NET Core 9.0 (net9.0), EF Core 9.0.7 (Pomelo MySQL), Razor Views + Tailwind CSS v4.3.3, BCrypt, MailKit, Serilog, Data Protection (keys/). App Móvil: C# / .NET 10 MAUI (WahlMirai.Maui) + SQLite. BD: MySQL 8.0+ (wahl_mirai_db, InnoDB, utf8mb4_unicode_ci). Despliegue: Kestrel + Cloudflare Tunnel (https://wahl-mirai.lat/), Git/GitHub."),
        ("Ambientes", "Desarrollo (equipos locales) / Pruebas (staging con datos de prueba y suite WahlMirai.Tests) / Producción (servidor Windows institucional con respaldo diario cifrado vía scripts/backup-wahlmirai.ps1)."),
        ("Usuarios y volumen estimado", "Aprox. 1.500 – 3.000 estudiantes electores y 5 – 15 cuentas administrativas; picos de hasta 300+ usuarios simultáneos en jornadas de votación activa."),
        ("Criticidad del sistema", "Alta (Crítica durante jornadas electorales activas por secreto del voto y Ley 1581 de 2012)."),
    ])

    # 3. Tipos de mantenimiento
    add_heading_1(doc, "3. Tipos de mantenimiento")
    add_data_table(
        doc,
        ["Tipo", "Descripción", "Ejemplo en WAHL-MIRAI", "Responsable"],
        [
            ["Correctivo", "Corrige errores detectados en producción.", "Falla al descifrar PDF .enc en /api/mobile/media, error en transición de etapa (RN-12) o fallo SMTP en email_queue.", "Desarrollador"],
            ["Adaptativo", "Adapta el software a cambios del entorno.", "Actualización de .NET 9/10 MAUI para nuevos SDKs Android/iOS, nueva versión de MySQL 8.0+ o ajustes de Cloudflare Tunnel.", "Desarrollador / Infraestructura"],
            ["Perfectivo", "Mejora funcionalidad o desempeño.", "Optimización de consultas de escrutinio (vw_vote_counts), mejoras UI en app .NET MAUI o nuevos reportes por grado.", "Desarrollador / Analista"],
            ["Preventivo", "Evita fallas futuras.", "Actualización NuGet, limpieza de logs (WahlMirai.Web/logs/), depuración de email_queue y pruebas de restore de .7z.", "Desarrollador / DBA"],
        ],
        [1.1, 1.7, 2.55, 1.35],
    )

    # 4. Plan de soporte
    add_heading_1(doc, "4. Plan de soporte")
    add_heading_2(doc, "4.1 Niveles de soporte")
    add_data_table(
        doc,
        ["Nivel", "Quién atiende", "Qué atiende", "Tiempo máx. de escalamiento"],
        [
            ["Nivel 1", "Mesa de ayuda / Soporte institucional", "Consultas de uso, orientación en auto-registro OTP, restablecimiento de acceso, tickets PQR e incidentes conocidos.", "30 min sin solución (15 min en jornada electoral)"],
            ["Nivel 2", "Soporte técnico / DBA", "Fallas de configuración (appsettings.json, SMTP), inconsistencias en censo (census_whitelist), túnel Cloudflare y BD.", "2 horas sin solución"],
            ["Nivel 3", "Equipo de desarrollo", "Errores de código C# (WahlMirai.Web / WahlMirai.Maui), fallos en Data Protection (keys/), cambios en arquitectura o SQL.", "No escala: se atiende según el SLA de la severidad"],
        ],
        [0.85, 1.5, 2.8, 1.55],
    )

    add_heading_2(doc, "4.2 Canales de atención")
    add_data_table(
        doc,
        ["Canal", "Dato de contacto", "Horario"],
        [
            ["Correo electrónico", "soporte@wahl-mirai.lat / correo institucional asignado", "L–V 7:00 a. m. – 6:00 p. m."],
            ["Módulo PQR / Portal de tickets", "Módulo M08 Ayuda / PQR en https://wahl-mirai.lat/ (pqr_tickets)", "Registro 24/7; atención L–V 7:00 a. m. – 6:00 p. m."],
            ["Teléfono / WhatsApp", "Línea de soporte institucional / canal directo del equipo técnico", "L–V 7:00 a. m. – 6:00 p. m.; guardia continua en jornadas electorales"],
        ],
        [1.65, 2.65, 2.4],
    )

    add_heading_2(doc, "4.3 Acuerdos de nivel de servicio (SLA)")
    add_subtitle_hint(doc, "Los tiempos son referenciales; durante jornadas electorales activas se priorizan las severidades Crítica y Alta.")
    add_data_table(
        doc,
        ["Severidad", "Descripción", "Tiempo de respuesta", "Tiempo de solución"],
        [
            ["Crítica", "Sistema caído, bloqueo general de votación, falla en keys/ o pérdida de datos.", "30 min (15 min en jornada electoral)", "4 horas (2 h en jornada electoral)"],
            ["Alta", "Función principal afectada sin alternativa (fallo OTP, app .NET MAUI o emisión de voto).", "2 horas", "1 día hábil"],
            ["Media", "Función afectada con alternativa disponible (demora en cola de correo o reporte secundario).", "8 horas", "3 días hábiles"],
            ["Baja", "Consulta de uso, ajuste estético menor o solicitud de mejora no urgente.", "2 días hábiles", "Según planificación"],
        ],
        [0.95, 2.85, 1.45, 1.45],
    )

    # 5. Gestión de incidentes y cambios
    add_heading_1(doc, "5. Gestión de incidentes y cambios")
    add_heading_2(doc, "5.1 Procedimiento de atención de incidentes")
    for idx, step in enumerate([
        ("Registrar el incidente ", "(ID, fecha/hora, usuario o rol, módulo afectado, descripción y severidad)."),
        ("Clasificar y asignar ", "al nivel de soporte correspondiente (Nivel 1, 2 o 3)."),
        ("Diagnosticar y aplicar solución ", "o solución temporal revisando WahlMirai.Web/logs/ y audit_log."),
        ("Escalar al siguiente nivel ", "si se supera el tiempo máximo definido en la sección 4.1."),
        ("Verificar con el usuario ", "la resolución en web o app .NET MAUI y cerrar el incidente."),
        ("Documentar la causa raíz ", "y la solución en la base de conocimiento del equipo."),
    ], start=1):
        add_bullet(doc, f"{idx}. {step[0]}", step[1])

    add_heading_2(doc, "5.2 Procedimiento de solicitud de cambio")
    for idx, step in enumerate([
        ("Registrar la solicitud de cambio ", "(formato RFC)."),
        ("Analizar impacto, riesgo y esfuerzo ", "(compatibilidad con wahl_mirai_db, keys/ y app móvil)."),
        ("Aprobar o rechazar ", "en comité de cambios (Líder Técnico + Coordinación)."),
        ("Desarrollar y probar ", "en ambiente de pruebas ejecutando dotnet test (WahlMirai.Tests)."),
        ("Desplegar en producción ", "fuera de jornada electoral con respaldo previo y plan de reversa."),
        ("Actualizar documentación y versión ", "en el repositorio Git."),
    ], start=1):
        add_bullet(doc, f"{idx}. {step[0]}", step[1])

    add_data_table(
        doc,
        ["ID RFC", "Fecha", "Descripción del cambio", "Impacto", "Estado"],
        [
            ["RFC-1", "25/11/2026", "Migración de app móvil a .NET 10 MAUI (WahlMirai.Maui) con caché SQLite y actualización documental.", "Alto", "Aprobado / Implementado"],
            ["RFC-2", "28/11/2026", "Fortalecimiento de verificación en scripts/backup-wahlmirai.ps1 (separación db_*.7z / files_*.7z y 7z t).", "Medio", "Aprobado / Implementado"],
            ["RFC-3", "01/12/2026", "Ampliación de reportes de participación por grado y exportación para cierre de vigencia académica.", "Medio", "En análisis"],
        ],
        [0.75, 0.9, 3.05, 0.8, 1.2],
    )

    # 6. Mantenimiento preventivo programado
    add_heading_1(doc, "6. Mantenimiento preventivo programado")
    add_data_table(
        doc,
        ["Actividad", "Frecuencia", "Responsable", "Último / próximo"],
        [
            ["Respaldo cifrado y prueba de restauración (backup-wahlmirai.ps1)", "Diaria (1–2 h en elecciones) / Mensual (restore)", "Administrador de BD / Infraestructura", "Último: 25/11/2026 · Próximo: 25/12/2026"],
            ["Actualización de parches de seguridad (.NET 9/10, NuGet, SO)", "Mensual", "Desarrollador / Infraestructura", "Último: 20/11/2026 · Próximo: 20/12/2026"],
            ["Revisión de logs y rendimiento (WahlMirai.Web/logs/, backup.log)", "Semanal", "Analista de soporte", "Último: 27/11/2026 · Próximo: 04/12/2026"],
            ["Depuración de datos y optimización de BD (email_queue, índices)", "Trimestral", "Administrador de BD", "Último: 30/11/2026 · Próximo: 28/02/2027"],
            ["Revisión de vulnerabilidades y custodia de keys/", "Semestral", "Líder técnico / Desarrollador", "Último: 15/11/2026 · Próximo: 15/05/2027"],
        ],
        [2.15, 1.35, 1.45, 1.75],
    )

    # 7. Roles y responsabilidades
    add_heading_1(doc, "7. Roles y responsabilidades")
    add_data_table(
        doc,
        ["Rol", "Responsable", "Responsabilidades"],
        [
            ["Gerente de soporte", "Dirección / Coordinación Académica", "Aprueba el plan y los recursos; preside el comité de cambios; recibe el informe mensual de indicadores."],
            ["Líder técnico", "Líder Técnico (Equipo WAHL-MIRAI)", "Coordina al equipo de desarrollo, prioriza incidentes de Nivel 3, define la arquitectura y autoriza despliegues."],
            ["Analista de soporte", "Soporte Técnico / Mesa de Ayuda", "Atiende Niveles 1 y 2, gestiona tickets PQR (pqr_tickets), escala según SLA y mantiene la base de conocimiento."],
            ["Desarrollador", "Desarrollador Backend / .NET MAUI", "Corrige errores, implementa cambios aprobados, ejecuta pruebas (WahlMirai.Tests) y documenta versiones."],
        ],
        [1.35, 1.85, 3.5],
    )

    # 8. Indicadores de gestión
    add_heading_1(doc, "8. Indicadores de gestión")
    add_data_table(
        doc,
        ["Indicador", "Meta", "Frecuencia de medición"],
        [
            ["Cumplimiento del SLA", "≥ 95 %", "Mensual"],
            ["Incidentes resueltos en primer nivel", "≥ 70 %", "Mensual"],
            ["Disponibilidad del sistema", "≥ 99 % (≥ 99,9 % en jornadas electorales)", "Mensual"],
            ["Satisfacción del usuario", "≥ 4 / 5", "Trimestral / Post-jornada electoral"],
        ],
        [2.5, 2.3, 1.9],
    )

    # 9. Riesgos y costos
    add_heading_1(doc, "9. Riesgos y costos")
    add_data_table(
        doc,
        ["Riesgo", "Probabilidad", "Impacto", "Mitigación"],
        [
            ["Caída o saturación en jornada de votación activa", "Media", "Alto", "Pruebas de carga previas, monitoreo en tiempo real, guardia reforzada y respaldo inmediato."],
            ["Pérdida de datos o llaves keys/ por fallo de disco", "Baja", "Crítico", "Respaldo diario separado (db_*.7z + files_*.7z) en disco externo y prueba mensual de restauración."],
            ["Bloqueo de correos OTP por límites SMTP", "Media", "Medio", "Cola progresiva email_queue con control de tasa (RateLimitPerMinute) y monitoreo de reintentos."],
            ["Rotación del personal técnico de desarrollo", "Media", "Medio", "Documentación técnica en docs/, repositorio en GitHub y capacitación cruzada del equipo."],
        ],
        [1.9, 0.9, 0.8, 3.1],
    )

    add_data_table(
        doc,
        ["Concepto de costo", "Valor estimado", "Periodicidad"],
        [
            ["Hosting / servidor, dominio (wahl-mirai.lat) y certificado SSL/túnel", "$ 1.800.000 COP", "Anual"],
            ["Horas de soporte y mantenimiento (equipo técnico)", "$ 3.000.000 COP", "Mensual"],
            ["Herramientas de respaldo, almacenamiento externo y monitoreo", "$ 500.000 COP", "Semestral"],
        ],
        [3.6, 1.6, 1.5],
    )

    # Aprobaciones
    add_heading_1(doc, "Aprobaciones")
    add_data_table(
        doc,
        ["Rol", "Nombre", "Firma", "Fecha"],
        [
            ["Elaboró", "Equipo Técnico WAHL-MIRAI", "", "01/12/2026"],
            ["Revisó", "Líder Técnico / Coordinación Académica", "", ""],
            ["Aprobó", "Dirección / Rectoría Institucional", "", ""],
        ],
        [1.2, 2.5, 1.8, 1.2],
    )

    out_docx = os.path.join(root, "docs", "Plan_Mantenimiento_y_Soporte_WAHL_MIRAI.docx")
    doc.save(out_docx)
    print(f"OK: {out_docx}")


if __name__ == "__main__":
    build_document()
