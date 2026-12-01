# -*- coding: utf-8 -*-
"""
Script maestro para generar el Manual de Instalación oficial del proyecto Wahl Mirai v3.1
en formato Microsoft Word (.docx), estructurado fielmente según el modelo institucional
(Control del documento, 1. Introducción, 2. Requisitos previos, 3. Preparación del entorno,
4. Procedimiento de instalación, 5. Configuración inicial, 6. Verificación de la instalación,
7. Actualización y desinstalación, 8. Solución de problemas comunes, 9. Soporte y Aprobaciones).
"""

import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn

# Paleta de Colores Institucional
COLOR_NAVY_HEX = "1B365D"       # Azul Marino Principal (Encabezados de tabla, Título)
COLOR_BLUE_HEX = "2563EB"       # Azul Real (Títulos nivel 2, acentos)
COLOR_TEXT_HEX = "1E293B"       # Slate oscuro (Texto de cuerpo)
COLOR_MUTED_HEX = "64748B"      # Slate medio (Subtítulo, pie de página)
COLOR_LABEL_HEX = "F1F5F9"      # Slate muy claro (Encabezados de fila en tablas clave-valor)
COLOR_ZEBRA_HEX = "F8FAFC"      # Blanco grisáceo para filas alternadas
COLOR_BORDER_HEX = "CBD5E1"     # Gris suave para bordes de tabla
COLOR_CODE_HEX = "0F172A"       # Texto para código / comandos
COLOR_LINE_HEX = "2563EB"       # Línea divisoria azul institucional

COLOR_NAVY = RGBColor(0x1B, 0x36, 0x5D)
COLOR_BLUE = RGBColor(0x25, 0x63, 0xEB)
COLOR_TEXT = RGBColor(0x1E, 0x29, 0x3B)
COLOR_MUTED = RGBColor(0x64, 0x74, 0x8B)
COLOR_CODE = RGBColor(0x0F, 0x17, 0x2A)

def set_cell_margins(cell, top=90, bottom=90, left=130, right=130):
    """Establece márgenes internos (padding) de una celda en dxa (1 pt = 20 dxa)."""
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = parse_xml(
        f'<w:tcMar {nsdecls("w")}>'
        f'<w:top w:w="{top}" w:type="dxa"/>'
        f'<w:bottom w:w="{bottom}" w:type="dxa"/>'
        f'<w:left w:w="{left}" w:type="dxa"/>'
        f'<w:right w:w="{right}" w:type="dxa"/>'
        f'</w:tcMar>'
    )
    tcPr.append(tcMar)

def set_cell_borders(cell, top="single", bottom="single", left="single", right="single", sz="4", color=COLOR_BORDER_HEX):
    """Aplica bordes sutiles y profesionales a una celda."""
    tcPr = cell._tc.get_or_add_tcPr()
    tcBorders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="{top}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:bottom w:val="{bottom}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:left w:val="{left}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'<w:right w:val="{right}" w:sz="{sz}" w:space="0" w:color="{color}"/>'
        f'</w:tcBorders>'
    )
    tcPr.append(tcBorders)

def set_cell_shading(cell, color_hex):
    """Aplica sombreado de fondo a una celda."""
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:val="clear" w:color="auto" w:fill="{color_hex}"/>')
    tcPr.append(shd)

def make_table_robust(table):
    """Configura la tabla para que no divida filas a mitad de página y repita encabezados."""
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(table.rows):
        trPr = row._tr.get_or_add_trPr()
        trPr.append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        if i == 0:
            trPr.append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))

def format_cell_text(cell, text, bold=False, italic=False, size_pt=9.5, color=COLOR_TEXT, align=WD_ALIGN_PARAGRAPH.LEFT, space_after=0, is_code=False):
    """Agrega texto formateado dentro de una celda."""
    p = cell.paragraphs[0]
    p.alignment = align
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = 1.15
    run = p.add_run(text)
    run.font.name = "Consolas" if is_code else "Calibri"
    run.font.size = Pt(size_pt)
    run.bold = bold
    run.italic = italic
    run.font.color.rgb = COLOR_CODE if is_code else color
    return p

def format_cell_multiline_code(cell, text, size_pt=8.5):
    """Formatea bloques de comandos dentro de una celda con fuentes monoespaciadas y saltos de línea."""
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.15
    
    lines = text.split("\n")
    for i, line in enumerate(lines):
        if i > 0:
            p = cell.add_paragraph()
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
        
        is_comment = line.strip().startswith("#")
        run = p.add_run(line)
        if is_comment:
            run.font.name = "Calibri"
            run.font.size = Pt(size_pt)
            run.italic = True
            run.font.color.rgb = COLOR_MUTED
        else:
            run.font.name = "Consolas"
            run.font.size = Pt(size_pt)
            run.font.color.rgb = COLOR_CODE

def add_footer_with_page_number(doc):
    """Agrega pie de página centrado: 'Manual de instalación · Página X'."""
    for section in doc.sections:
        section.top_margin = Inches(0.9)
        section.bottom_margin = Inches(0.9)
        section.left_margin = Inches(0.9)
        section.right_margin = Inches(0.9)
        
        footer = section.footer
        p = footer.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(6)
        p.paragraph_format.space_after = Pt(0)
        
        r1 = p.add_run("Manual de instalación · Página ")
        r1.font.name = "Calibri"
        r1.font.size = Pt(9)
        r1.font.color.rgb = COLOR_MUTED
        
        fldSimple = OxmlElement('w:fldSimple')
        fldSimple.set(qn('w:instr'), 'PAGE')
        p._p.append(fldSimple)

def add_horizontal_rule(doc, color_hex=COLOR_LINE_HEX, sz="12"):
    """Agrega una línea horizontal decorativa."""
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(8)
    pPr = p._p.get_or_add_pPr()
    pBdr = parse_xml(
        f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="{sz}" w:space="1" w:color="{color_hex}"/></w:pBdr>'
    )
    pPr.append(pBdr)

def add_heading_1(doc, text):
    """Encabezado de sección principal Nivel 1."""
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    run = p.add_run(text)
    run.font.name = "Calibri"
    run.font.size = Pt(14.5)
    run.bold = True
    run.font.color.rgb = COLOR_NAVY
    return p

def add_heading_2(doc, text):
    """Subencabezado Nivel 2."""
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(10)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    run = p.add_run(text)
    run.font.name = "Calibri"
    run.font.size = Pt(12)
    run.bold = True
    run.font.color.rgb = COLOR_BLUE
    return p

def add_body_paragraph(doc, text, bold_prefix="", space_after=4):
    """Párrafo de cuerpo de texto."""
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = 1.15
    if bold_prefix:
        r_pre = p.add_run(bold_prefix)
        r_pre.font.name = "Calibri"
        r_pre.font.size = Pt(10.5)
        r_pre.bold = True
        r_pre.font.color.rgb = COLOR_TEXT
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(10.5)
    r.font.color.rgb = COLOR_TEXT
    return p

def add_note_box(doc, note_text):
    """Caja de nota aclaratoria con fondo suave y borde izquierdo resaltado."""
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.7)
    set_cell_shading(cell, "F1F5F9")
    set_cell_margins(cell, top=100, bottom=100, left=160, right=160)
    set_cell_borders(cell, top="none", bottom="none", left="single", right="none", sz="18", color=COLOR_BLUE_HEX)
    p = cell.paragraphs[0]
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.15
    r_bold = p.add_run("Nota: ")
    r_bold.font.name = "Calibri"
    r_bold.font.size = Pt(9.5)
    r_bold.bold = True
    r_bold.font.color.rgb = COLOR_NAVY
    r = p.add_run(note_text)
    r.font.name = "Calibri"
    r.font.size = Pt(9.5)
    r.font.color.rgb = COLOR_TEXT
    doc.add_paragraph().paragraph_format.space_after = Pt(3)

def generate_installation_manual():
    doc = docx.Document()
    add_footer_with_page_number(doc)
    
    # =========================================================================
    # TÍTULO PRINCIPAL Y SUBTÍTULO
    # =========================================================================
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_title.paragraph_format.space_before = Pt(6)
    p_title.paragraph_format.space_after = Pt(2)
    r_tit = p_title.add_run("Manual de Instalación")
    r_tit.font.name = "Calibri"
    r_tit.font.size = Pt(24)
    r_tit.bold = True
    r_tit.font.color.rgb = COLOR_NAVY

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_before = Pt(0)
    p_sub.paragraph_format.space_after = Pt(4)
    r_sub = p_sub.add_run("Guía paso a paso para instalar y configurar el software")
    r_sub.font.name = "Calibri"
    r_sub.font.size = Pt(11)
    r_sub.italic = True
    r_sub.font.color.rgb = COLOR_MUTED

    add_horizontal_rule(doc, color_hex="2563EB", sz="8")

    # =========================================================================
    # CONTROL DEL DOCUMENTO
    # =========================================================================
    p_ctrl = doc.add_paragraph()
    p_ctrl.paragraph_format.space_before = Pt(2)
    p_ctrl.paragraph_format.space_after = Pt(4)
    p_ctrl.paragraph_format.keep_with_next = True
    r_ctrl = p_ctrl.add_run("Control del documento")
    r_ctrl.font.name = "Calibri"
    r_ctrl.font.size = Pt(13)
    r_ctrl.bold = True
    r_ctrl.font.color.rgb = COLOR_BLUE

    # Tabla 1: Metadatos del documento
    meta_data = [
        ("Proyecto / Software", "Sistema de Votaciones Digitales Estudiantiles Wahl Mirai"),
        ("Versión del documento", "1.0 (Sincronizada con Arquitectura y ERS v3.1)"),
        ("Fecha", "4 de noviembre de 2026"),
        ("Elaborado por", "Equipo de Desarrollo Wahl Mirai"),
        ("Revisado por", "Líder Técnico de Arquitectura de Software"),
        ("Aprobado por", "Coordinación Electoral / Dirección de Tecnologías de la Información")
    ]
    
    t_meta = doc.add_table(rows=len(meta_data), cols=2)
    make_table_robust(t_meta)
    col_widths_meta = [Inches(2.3), Inches(4.4)]
    
    for row_idx, (k, v) in enumerate(meta_data):
        row = t_meta.rows[row_idx]
        for c_idx, cell in enumerate(row.cells):
            cell.width = col_widths_meta[c_idx]
            set_cell_margins(cell, top=75, bottom=75, left=120, right=120)
            set_cell_borders(cell)
            if c_idx == 0:
                set_cell_shading(cell, COLOR_LABEL_HEX)
                format_cell_text(cell, k, bold=True, size_pt=9.5, color=COLOR_TEXT)
            else:
                shd = COLOR_ZEBRA_HEX if row_idx % 2 == 1 else "FFFFFF"
                set_cell_shading(cell, shd)
                format_cell_text(cell, v, bold=False, size_pt=9.5, color=COLOR_TEXT)
    
    p_space = doc.add_paragraph()
    p_space.paragraph_format.space_before = Pt(4)
    p_space.paragraph_format.space_after = Pt(2)

    # Tabla 2: Control de versiones
    ver_headers = ["Versión", "Fecha", "Descripción del cambio", "Autor"]
    ver_rows = [
        ("0.1", "24/09/2026", "Borrador inicial: requisitos de hardware/software, dependencias y procedimiento de instalación base.", "Equipo de Desarrollo"),
        ("2.8", "10/10/2026", "Actualización de requisitos: incorporación de auto-postulación de candidatos, motor de reglas para Chatbot y jerarquía SUPER_ADMIN.", "Equipo de Desarrollo"),
        ("3.0", "20/10/2026", "Consolidación de base de datos MySQL (DDL v3.0: 17 tablas y 5 vistas), auto-cifrado AES-256 en arranque y cola MailKit.", "Equipo de Desarrollo"),
        ("1.0", "04/11/2026", "Versión liberada para producción: auto-registro con verificación OTP, sesión única en memoria (RN-14), manual completo de instalación en Windows y Linux, verificación, contingencia y soporte.", "Equipo de Desarrollo")
    ]
    
    t_ver = doc.add_table(rows=len(ver_rows) + 1, cols=4)
    make_table_robust(t_ver)
    col_widths_ver = [Inches(0.8), Inches(1.1), Inches(3.4), Inches(1.4)]
    
    hdr_row = t_ver.rows[0]
    for c_idx, text in enumerate(ver_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_ver[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=80, bottom=80, left=100, right=100)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(ver_rows):
        row = t_ver.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_ver[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=65, bottom=65, left=100, right=100)
            set_cell_borders(cell)
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=9.0, color=COLOR_TEXT)

    # =========================================================================
    # 1. INTRODUCCIÓN
    # =========================================================================
    add_heading_1(doc, "1. Introducción")
    
    intro_data = [
        ("Nombre del software", "Wahl Mirai — Sistema de Votaciones Digitales Estudiantiles"),
        ("Versión", "3.1.0 (Arquitectura ERS v3.1 / Base de Datos DDL v3.0)"),
        ("Propósito del manual", "Guiar paso a paso la instalación, configuración inicial, aseguramiento y verificación del sistema Wahl Mirai en servidores de producción y entornos operativos (Windows Server con IIS / Kestrel o Linux con Nginx / systemd), así como sus procedimientos de actualización, contingencia y desinstalación controlada."),
        ("Dirigido a", "Administradores de sistemas, ingenieros de infraestructura TI, directores de tecnología y técnicos de instalación.")
    ]
    
    t_intro = doc.add_table(rows=len(intro_data), cols=2)
    make_table_robust(t_intro)
    col_widths_intro = [Inches(2.3), Inches(4.4)]
    
    for r_idx, (k, v) in enumerate(intro_data):
        row = t_intro.rows[r_idx]
        for c_idx, cell in enumerate(row.cells):
            cell.width = col_widths_intro[c_idx]
            set_cell_margins(cell, top=75, bottom=75, left=120, right=120)
            set_cell_borders(cell)
            if c_idx == 0:
                set_cell_shading(cell, COLOR_LABEL_HEX)
                format_cell_text(cell, k, bold=True, size_pt=9.5, color=COLOR_TEXT)
            else:
                shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
                set_cell_shading(cell, shd)
                format_cell_text(cell, v, bold=False, size_pt=9.5, color=COLOR_TEXT)

    # =========================================================================
    # 2. REQUISITOS PREVIOS
    # =========================================================================
    add_heading_1(doc, "2. Requisitos previos")
    
    # 2.1 Requisitos de hardware
    add_heading_2(doc, "2.1 Requisitos de hardware")
    
    hw_headers = ["Componente", "Mínimo", "Recomendado"]
    hw_rows = [
        ("Procesador", "2 vCPU a 2,4 GHz o superior (arquitectura x86-64)", "4 a 8 vCPU a 3,0 GHz o superior (adecuado para jornadas electorales con más de 2.000 usuarios concurrentes)"),
        ("Memoria RAM", "4 GB (2 GB para runtime .NET y 2 GB para MySQL Server)", "8 GB a 16 GB (32 GB para instituciones de más de 3.500 electores con escrutinio en tiempo real)"),
        ("Almacenamiento", "20 GB SSD libres (runtime .NET, base de datos MySQL, llaves criptográficas y documentos)", "100 GB NVMe en configuración RAID 1, más volumen de almacenamiento independiente para respaldos"),
        ("Red", "100 Mbps, dirección IP fija en red institucional y resolución DNS local", "1 Gbps, IP pública fija, FQDN con certificado SSL/TLS y salida a Internet/SMTP por puertos 80/443 y 587")
    ]
    
    t_hw = doc.add_table(rows=len(hw_rows) + 1, cols=3)
    make_table_robust(t_hw)
    col_widths_hw = [Inches(1.8), Inches(2.4), Inches(2.5)]
    
    hdr_row = t_hw.rows[0]
    for c_idx, text in enumerate(hw_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_hw[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=100, right=100)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(hw_rows):
        row = t_hw.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_hw[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=65, bottom=65, left=100, right=100)
            set_cell_borders(cell)
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=9.0, color=COLOR_TEXT)

    # 2.2 Requisitos de software
    add_heading_2(doc, "2.2 Requisitos de software")
    
    sw_headers = ["Software", "Versión", "Observación"]
    sw_rows = [
        ("Sistema operativo", "Windows Server 2022 / Windows 10 u 11 (64 bits) o Ubuntu Server 22.04 / 24.04 LTS (64 bits)", "Con parches de seguridad al día; acceso administrativo vía RDP o SSH mediante llaves criptográficas."),
        ("Servidor web / Proxy inverso", "Microsoft IIS 10+ (con ARR y URL Rewrite) o Nginx 1.24+", "Gestiona la terminación TLS/SSL, compresión HTTP y reenvío de tráfico web y WebSockets hacia Kestrel."),
        ("Base de datos", "MySQL Server 8.0+ o MariaDB 10.5+ (o entorno local XAMPP)", "Requiere motor de almacenamiento InnoDB, juego de caracteres utf8mb4 y collation utf8mb4_unicode_ci."),
        ("Lenguaje / Entorno de ejecución", ".NET 9.0 Runtime & ASP.NET Core Hosting Bundle", "Proceso Kestrel interno de alto rendimiento para ASP.NET Core 9.0 MVC. Si se compila desde código fuente, .NET 9.0 SDK."),
        ("Compilación de estilos (Build)", "Tailwind CSS v4 Standalone CLI (v4.3.3)", "Binario nativo independiente descargado automáticamente por MSBuild. Compila Styles/input.css sin requerir Node.js."),
        ("Navegador (cliente)", "Google Chrome 110+, Edge 110+, Firefox 110+, Safari 16+", "Con JavaScript ES6 habilitado, soporte nativo de WebSockets y aceptación estricta de cookies de sesión.")
    ]
    
    t_sw = doc.add_table(rows=len(sw_rows) + 1, cols=3)
    make_table_robust(t_sw)
    col_widths_sw = [Inches(1.8), Inches(2.2), Inches(2.7)]
    
    hdr_row = t_sw.rows[0]
    for c_idx, text in enumerate(sw_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_sw[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=100, right=100)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(sw_rows):
        row = t_sw.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_sw[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=65, bottom=65, left=100, right=100)
            set_cell_borders(cell)
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=9.0, color=COLOR_TEXT)

    # 2.3 Permisos y accesos necesarios
    add_heading_2(doc, "2.3 Permisos y accesos necesarios")
    
    perm_items = [
        ("Cuentas de sistema operativo: ", "Usuario con privilegios administrativos (Administrator en Windows o miembro del grupo sudo en Linux) para la instalación inicial. En producción se utiliza una cuenta de servicio dedicada (ej. wahlmirai o IIS_IUSRS) sin inicio de sesión interactivo, propietaria del directorio de la aplicación (/opt/wahlmirai o C:\\inetpub\\wahlmirai) con permisos de lectura y escritura exclusivos en keys/, logs/ y App_Data/candidacy-uploads/."),
        ("Puertos de red: ", "Abiertos hacia el exterior exclusivamente el puerto 80 TCP (HTTP, para redirección mandatoria a HTTPS) y el puerto 443 TCP (HTTPS, para tráfico web cifrado y WebSockets wss:// hacia /hubs/resultsHub). Los puertos 3306 (MySQL Server) y 5000/5166 (Kestrel local) son de consumo interno y NUNCA deben exponerse a redes públicas."),
        ("Credenciales de base de datos: ", "Cuenta administrativa de despliegue (root o dba_admin) únicamente para ejecutar el script DDL consolidado de inicialización. Para la operación cotidiana se genera el usuario de aplicación wahlmirai_app con permisos DML mínimos indispensables (SELECT, INSERT, UPDATE, DELETE) sobre la base wahl_mirai_db."),
        ("Certificados de seguridad: ", "Certificado TLS/SSL válido para el dominio institucional (ej. votaciones.colegio.edu.co), emitido por una Autoridad de Certificación reconocida o Let's Encrypt / Certbot."),
        ("Otros accesos y servicios auxiliares: ", "Servidor de correo SMTP institucional con soporte STARTTLS (puerto 587) o cuenta institucional de Google Workspace / Gmail con Contraseña de Aplicación de 16 caracteres para el despacho transaccional de códigos OTP y restablecimiento de contraseñas.")
    ]
    for bold_pfx, text in perm_items:
        add_body_paragraph(doc, text, bold_prefix=bold_pfx, space_after=3)

    # =========================================================================
    # 3. PREPARACIÓN DEL ENTORNO
    # =========================================================================
    add_heading_1(doc, "3. Preparación del entorno")
    
    prep_steps = [
        ("1. Verificación de especificaciones de hardware y software: ", "Comprobar que el servidor cumpla con los requisitos mínimos de CPU, memoria y almacenamiento mediante comandos diagnósticos (en Linux: nproc, free -h, df -h; en Windows: Get-CimInstance Win32_OperatingSystem). Verificar que .NET 9 y MySQL se encuentren instalados ejecutando dotnet --info y mysql --version."),
        ("2. Realización de respaldo previo: ", "En una instalación nueva este paso no aplica. En caso de actualización, migración o reinstalación sobre un entorno previo, ejecutar el procedimiento de respaldo completo descrito en la sección 7.1 (volcado de base de datos wahl_mirai_db con mysqldump, resguardo de la carpeta de llaves keys/, repositorio de documentos App_Data/candidacy-uploads/ y configuración appsettings.Production.json)."),
        ("3. Descarga y obtención del paquete de instalación: ", "Obtener el archivo de release oficial (ej. wahlmirai-v3.1.0.tar.gz o clonación del repositorio institucional de Git mediante git clone <URL_REPOSITORIO>)."),
        ("4. Verificación de integridad del instalador: ", "Validar la suma de verificación SHA-256 del archivo descargado utilizando el comando sha256sum -c SHA256SUMS (Linux) o Get-FileHash -Algorithm SHA256 (PowerShell). No continuar con la instalación si la suma criptográfica no coincide exactamente con la publicada por el equipo de desarrollo.")
    ]
    for bold_pfx, text in prep_steps:
        add_body_paragraph(doc, text, bold_prefix=bold_pfx, space_after=3)

    # =========================================================================
    # 4. PROCEDIMIENTO DE INSTALACIÓN
    # =========================================================================
    add_heading_1(doc, "4. Procedimiento de instalación")
    add_body_paragraph(doc, "Ejecute los siguientes pasos en orden secuencial estricto, un paso por acción, desde una consola con privilegios elevados (SSH con usuario sudo en Linux o PowerShell como Administrador en Windows). Los textos delimitados entre < > deben sustituirse por los parámetros específicos de su institución.")

    inst_headers = ["Paso", "Acción", "Comando / Pantalla", "Resultado esperado"]
    inst_rows = [
        ("1", "Actualizar el sistema e instalar utilidades básicas",
         "sudo apt update && sudo apt -y upgrade && sudo apt -y install ca-certificates curl git ufw unzip jq",
         "Paquetes del sistema base actualizados sin errores."),
        ("2", "Instalar .NET 9.0 Runtime y MySQL Server",
         "sudo apt install -y dotnet-runtime-9.0 aspnetcore-runtime-9.0 mysql-server\n# En Windows: Ejecutar instaladores oficiales de .NET 9 Hosting Bundle y MySQL 8.0+",
         "dotnet --info muestra .NET 9.0 instalado; mysql --version muestra MySQL 8.0+."),
        ("3", "Crear usuario de servicio y directorios de la app",
         "sudo adduser --system --group wahlmirai && sudo mkdir -p /opt/wahlmirai/{keys,logs,App_Data/candidacy-uploads/candidacies} && sudo chown -R wahlmirai:wahlmirai /opt/wahlmirai && sudo chmod 750 /opt/wahlmirai",
         "Directorio /opt/wahlmirai creado y asignado con permisos al usuario «wahlmirai»."),
        ("4", "Desplegar / Publicar los binarios de Wahl Mirai",
         "# Si se compila desde fuentes:\ndotnet publish WahlMirai.Web/WahlMirai.Web.csproj -c Release -o /opt/wahlmirai\n# O descomprimir el paquete release directamente en /opt/wahlmirai",
         "Binarios WahlMirai.Web.dll, assets en wwwroot/ y ejecutables desplegados."),
        ("5", "Inicializar la base de datos MySQL consolidada",
         "mysql -u root -p < docs/wahl_mirai_db_v3_0_completo.sql",
         "Base de datos wahl_mirai_db creada con 17 tablas, 5 vistas y datos semilla."),
        ("6", "Crear el usuario de base de datos de aplicación",
         "mysql -u root -p -e \"CREATE USER 'wahlmirai_app'@'localhost' IDENTIFIED BY '<CLAVE_SEGURA>'; GRANT SELECT, INSERT, UPDATE, DELETE ON wahl_mirai_db.* TO 'wahlmirai_app'@'localhost'; FLUSH PRIVILEGES;\"",
         "Usuario «wahlmirai_app» configurado con privilegios DML estrictos sobre la BD."),
        ("7", "Configurar parámetros y secretos en appsettings",
         "sudo -u wahlmirai nano /opt/wahlmirai/appsettings.Production.json\n# Registrar ConnectionStrings, EmailSettings y DataProtection (ver sección 5)",
         "Archivo appsettings.Production.json configurado y con permisos chmod 600."),
        ("8", "Asegurar permisos del almacén de llaves Data Protection",
         "sudo chmod 700 /opt/wahlmirai/keys && sudo chown -R wahlmirai:wahlmirai /opt/wahlmirai/keys",
         "Carpeta keys/ aislada para la persistencia de llaves XML AES-256 de Data Protection."),
        ("9", "Obtener el certificado TLS/SSL institucional",
         "sudo certbot certonly --standalone -d <dominio_institucional>\n# O instalar certificado SSL comercial / PFX en IIS",
         "Certificados fullchain.pem y privkey.pem emitidos y vigentes."),
        ("10", "Configurar el servicio de sistema (Systemd en Linux)",
         "sudo nano /etc/systemd/system/wahlmirai.service\n# Definir ExecStart=/usr/bin/dotnet /opt/wahlmirai/WahlMirai.Web.dll y Restart=always\nsudo systemctl daemon-reload && sudo systemctl enable wahlmirai",
         "Servicio «wahlmirai» registrado y habilitado para inicio automático en el arranque."),
        ("11", "Configurar el proxy inverso (Nginx / IIS) con WebSockets",
         "sudo nano /etc/nginx/sites-available/wahlmirai\n# Configurar proxy_pass a http://127.0.0.1:5000 con Upgrade WebSocket hacia /hubs/resultsHub\nsudo ln -s /etc/nginx/sites-available/wahlmirai /etc/nginx/sites-enabled/ && sudo nginx -t && sudo systemctl restart nginx",
         "Nginx configurado con soporte de WebSockets y proxy inverso validado sin errores."),
        ("12", "Iniciar la aplicación y verificar auto-cifrado",
         "sudo systemctl start wahlmirai && sudo systemctl status wahlmirai",
         "Servicio en estado «active (running)». Program.cs auto-cifra documentos semilla."),
        ("13", "Configurar el cortafuegos perimetral",
         "sudo ufw allow 22/tcp && sudo ufw allow 80,443/tcp && sudo ufw --force enable",
         "ufw status muestra activos exclusivamente puertos 22, 80 y 443; 3306 bloqueado."),
        ("14", "Comprobar respuesta y salud del servicio web",
         "curl -I https://<dominio_institucional>/Auth/Login",
         "Respuesta HTTP 200 OK con cabeceras de seguridad y certificado TLS válido.")
    ]
    
    t_inst = doc.add_table(rows=len(inst_rows) + 1, cols=4)
    make_table_robust(t_inst)
    col_widths_inst = [Inches(0.5), Inches(1.8), Inches(2.7), Inches(1.7)]
    
    hdr_row = t_inst.rows[0]
    for c_idx, text in enumerate(inst_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_inst[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=90, right=90)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(inst_rows):
        row = t_inst.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_inst[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=55, bottom=55, left=90, right=90)
            set_cell_borders(cell)
            if c_idx == 2:
                format_cell_multiline_code(cell, text, size_pt=8.0)
            else:
                format_cell_text(cell, text, bold=(c_idx == 0), size_pt=8.5, color=COLOR_TEXT)

    add_note_box(doc, "En entornos Windows Server con IIS, los pasos 10 y 11 se ejecutan a través de la consola de IIS creando un Sitio Web que apunte a la carpeta de publicación y asignando el Application Pool en modo «Sin código administrado» (No Managed Code) junto al módulo ASP.NET Core Hosting Bundle.")

    # =========================================================================
    # 5. CONFIGURACIÓN INICIAL
    # =========================================================================
    add_heading_1(doc, "5. Configuración inicial")
    add_body_paragraph(doc, "Los parámetros de configuración se definen en el archivo appsettings.Production.json o mediante variables de entorno del sistema con la convención estándar Sección__Clave. A continuación se detallan los parámetros mandatorios:")

    cfg_headers = ["Parámetro", "Archivo / Ubicación", "Valor por defecto", "Descripción"]
    cfg_rows = [
        ("Cadena de conexión a base de datos",
         "appsettings.Production.json (ConnectionStrings:WahlMiraiDb)",
         "Server=localhost;Port=3306;Database=wahl_mirai_db;User=wahlmirai_app;Password=<clave>;AllowUserVariables=True;",
         "Cadena de conexión MySQL/MariaDB para Pomelo EF Core. AllowUserVariables=True es obligatorio para scripts analíticos."),
        ("URL canónica institucional (BaseUrl)",
         "appsettings.Production.json (EmailSettings:BaseUrl)",
         "https://<dominio_institucional>",
         "URL pública absoluta bajo la cual opera el sistema. Indispensable para generar los enlaces en correos de recuperación y OTP."),
        ("Correo emisor de notificaciones",
         "appsettings.Production.json (EmailSettings:SenderEmail)",
         "notificaciones@institucion.edu.co",
         "Dirección autorizada en el servidor SMTP para el despacho de correos transaccionales."),
        ("Contraseña / Secreto SMTP",
         "appsettings.Production.json (EmailSettings:SenderPassword)",
         "<Contraseña de Aplicación o SMTP>",
         "Contraseña de autenticación SMTP. Si se utiliza Gmail, requiere Contraseña de Aplicación de 16 caracteres."),
        ("Servidor y puerto SMTP",
         "appsettings.Production.json (EmailSettings:SmtpHost y SmtpPort)",
         "smtp.gmail.com / 587",
         "Servidor saliente de correo y puerto con soporte para negociación STARTTLS."),
        ("Tasa de despacho por minuto",
         "appsettings.Production.json (EmailSettings:RateLimitPerMinute)",
         "20 (rango admitido: 1 a 60)",
         "Tasa máxima de correos despachados por minuto por el worker en segundo plano (RN-9)."),
        ("Almacén de llaves Data Protection",
         "appsettings.Production.json (DataProtection:KeysPath)",
         "keys",
         "Ruta física donde se custodian las llaves XML de cifrado AES-256. En clusters debe ser un volumen compartido."),
        ("Almacén de documentos de candidaturas",
         "appsettings.Production.json (CandidacyUploads:BasePath)",
         "App_Data/candidacy-uploads",
         "Directorio privado fuera de wwwroot para alojar fotos y propuestas cifradas (.enc)."),
        ("Límite de solicitudes de inicio de sesión",
         "appsettings.Production.json (RateLimiting:LoginPermitPerMinute)",
         "180",
         "Límite de peticiones de login por minuto particionado por clave IP (RN-15)."),
        ("Usuario Súper Administrador inicial",
         "Script wahl_mirai_db_v3_0_completo.sql (tabla users)",
         "Documento: 1020304050\nClave: Admin#2026!",
         "Cuenta con rol SUPER_ADMIN y privilegios totales. Obligatorio cambiar contraseña en el primer acceso."),
        ("Usuario Elector de prueba ya registrado",
         "Script wahl_mirai_db_v3_0_completo.sql (tabla users)",
         "Documento: 1001234567\nClave: 1001234567.2026",
         "Estudiante de grado 6° para verificar login de elector y visualización de elecciones activas."),
        ("Usuario Elector en Lista Blanca",
         "Script wahl_mirai_db_v3_0_completo.sql (tabla census_whitelist)",
         "Documento: 1015998877\n(Nombre: Sofía Ramírez)",
         "Estudiante precargado para probar el flujo de auto-registro con validación OTP.")
    ]
    
    t_cfg = doc.add_table(rows=len(cfg_rows) + 1, cols=4)
    make_table_robust(t_cfg)
    col_widths_cfg = [Inches(1.7), Inches(1.8), Inches(1.8), Inches(1.4)]
    
    hdr_row = t_cfg.rows[0]
    for c_idx, text in enumerate(cfg_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_cfg[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=90, right=90)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(cfg_rows):
        row = t_cfg.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_cfg[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=55, bottom=55, left=90, right=90)
            set_cell_borders(cell)
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=8.5, color=COLOR_TEXT)

    # =========================================================================
    # 6. VERIFICACIÓN DE LA INSTALACIÓN
    # =========================================================================
    add_heading_1(doc, "6. Verificación de la instalación")
    add_body_paragraph(doc, "Una vez completado el procedimiento de instalación, ejecute la siguiente lista de comprobaciones para validar el correcto funcionamiento de todos los componentes:")

    chk_headers = ["Verificación", "Resultado esperado", "Cumple"]
    chk_rows = [
        ("La aplicación inicia sin errores",
         "Servicio web activo: «systemctl status wahlmirai» (o servicio de Windows) en estado «active (running)». No hay excepciones de arranque en logs.",
         "[   ]"),
        ("Se accede a la pantalla de inicio de sesión",
         "Se muestra correctamente la interfaz en https://<dominio>/Auth/Login con estilos Tailwind compilados, selector de idioma y certificado TLS válido.",
         "[   ]"),
        ("Conexión con la base de datos MySQL",
         "Inicio de sesión exitoso con documento 1020304050 y clave Admin#2026!. Pomelo EF Core consulta las tablas y valida el hash BCrypt correctamente.",
         "[   ]"),
        ("Auto-cifrado de documentos en arranque",
         "Consulta en base de datos confirma que los registros de users ya no poseen el prefijo PENDIENTE_CIFRAR: y están cifrados con AES-256.",
         "[   ]"),
        ("Transmisión en tiempo real vía WebSockets",
         "Al ingresar al escrutinio en /AdminEvents/Results, la consola del navegador reporta conexión SignalR establecida exitosamente hacia /hubs/resultsHub.",
         "[   ]"),
        ("Despacho de correos en segundo plano",
         "Al solicitar recuperación de contraseña, el worker EmailQueueBackgroundService procesa la fila en email_queue y pasa a estado ENVIADO.",
         "[   ]"),
        ("Custodia de llaves Data Protection",
         "La carpeta keys/ contiene al menos un archivo XML de llaves criptográficas (key-*.xml) generado por ASP.NET Core.",
         "[   ]"),
        ("Revisión de logs estructurados",
         "Sin errores críticos: el archivo logs/log-*.txt no contiene entradas de nivel Fatal o Error tras la navegación inicial.",
         "[   ]"),
        ("Prueba de función básica de elector",
         "El elector 1001234567 ingresa, consulta las elecciones activas y visualiza las propuestas y candidatos postulados.",
         "[   ]")
    ]
    
    t_chk = doc.add_table(rows=len(chk_rows) + 1, cols=3)
    make_table_robust(t_chk)
    col_widths_chk = [Inches(2.0), Inches(4.0), Inches(0.7)]
    
    hdr_row = t_chk.rows[0]
    for c_idx, text in enumerate(chk_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_chk[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=90, right=90)
        set_cell_borders(cell, color="1E3A8A")
        align = WD_ALIGN_PARAGRAPH.CENTER if c_idx == 2 else WD_ALIGN_PARAGRAPH.LEFT
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255), align=align)
        
    for r_idx, r_data in enumerate(chk_rows):
        row = t_chk.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_chk[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=55, bottom=55, left=90, right=90)
            set_cell_borders(cell)
            align = WD_ALIGN_PARAGRAPH.CENTER if c_idx == 2 else WD_ALIGN_PARAGRAPH.LEFT
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=8.5, color=COLOR_TEXT, align=align)

    # =========================================================================
    # 7. ACTUALIZACIÓN Y DESINSTALACIÓN
    # =========================================================================
    add_heading_1(doc, "7. Actualización y desinstalación")
    
    # 7.1 Actualización
    add_heading_2(doc, "7.1 Actualización")
    upd_steps = [
        ("1) Preparar: ", "Revisar las notas de versión (REGISTRO_CAMBIOS.md) para identificar cambios en la base de datos o nuevas variables de configuración. Programar una ventana de mantenimiento fuera del horario de comicios electorales y notificar con antelación a los usuarios y administradores."),
        ("2) Respaldar: ", "Generar un volcado físico de la base de datos MySQL mediante mysqldump (mysqldump -u wahlmirai_app -p wahl_mirai_db > /var/backups/wahlmirai_$(date +%Y%m%d).sql). Copiar a un directorio seguro externo el archivo appsettings.Production.json, la carpeta de llaves keys/ y el directorio de adjuntos App_Data/candidacy-uploads/."),
        ("3) Descargar y verificar: ", "Obtener el paquete con la nueva versión del software y comprobar su suma SHA-256 según se indica en la sección 3. Descomprimir los archivos en una carpeta temporal (/opt/wahlmirai-nueva) sin sobreescribir la instalación activa."),
        ("4) Aplicar: ", "Detener temporalmente el servicio web (sudo systemctl stop wahlmirai). Copiar los nuevos binarios a /opt/wahlmirai, preservando las carpetas keys/, logs/, App_Data/ y el archivo appsettings.Production.json. Si la versión incluye migraciones SQL diferenciales, ejecutarlas con el usuario administrativo. Reiniciar el servicio (sudo systemctl start wahlmirai)."),
        ("5) Verificar: ", "Ejecutar íntegramente la lista de verificación de la sección 6."),
        ("Reversa (Rollback): ", "Si la verificación falla o se detectan errores críticos no recuperables, detener el servicio (sudo systemctl stop wahlmirai), restaurar la copia previa de los archivos de la aplicación, restaurar el volcado de la base de datos con mysql -u wahlmirai_app -p wahl_mirai_db < /var/backups/wahlmirai_$(date +%Y%m%d).sql y volver a levantar el servicio con sudo systemctl start wahlmirai.")
    ]
    for bold_pfx, text in upd_steps:
        add_body_paragraph(doc, text, bold_prefix=bold_pfx, space_after=3)

    # 7.2 Desinstalación
    add_heading_2(doc, "7.2 Desinstalación")
    add_body_paragraph(doc, "Advertencia: este procedimiento elimina datos y registros electorales de forma permanente e irreversible. Genere obligatoriamente un respaldo final y obtenga la autorización formal por escrito de la Rectoría y la Coordinación Electoral.", bold_prefix="¡ADVERTENCIA CRÍTICA! ")

    uninst_steps = [
        ("1) Detener y deshabilitar servicios: ", "Detener la ejecución del sistema y remover el servicio de inicio automático: sudo systemctl stop wahlmirai && sudo systemctl disable wahlmirai && sudo rm /etc/systemd/system/wahlmirai.service && sudo systemctl daemon-reload."),
        ("2) Generar archivo histórico final: ", "Exportar el volcado definitivo de la base de datos y archivar los documentos de candidaturas en un medio de almacenamiento secundario fuera de línea para dar cumplimiento a las políticas institucionales de retención documental."),
        ("3) Eliminar base de datos y usuario: ", "Conectarse al gestor MySQL con privilegios administrativos y ejecutar: DROP DATABASE wahl_mirai_db; DROP USER 'wahlmirai_app'@'localhost'; FLUSH PRIVILEGES;."),
        ("4) Eliminar archivos de la aplicación: ", "Eliminar por completo el árbol de directorios de la solución: sudo rm -rf /opt/wahlmirai (o eliminar la carpeta C:\\inetpub\\wahlmirai en Windows)."),
        ("5) Limpiar certificados y reglas de red: ", "Revocar o remover el certificado TLS con sudo certbot delete --cert-name <dominio_institucional> y eliminar la configuración del sitio en Nginx (/etc/nginx/sites-enabled/wahlmirai). Ajustar el cortafuegos con sudo ufw delete allow 80,443/tcp si el servidor no alojará otros servicios web."),
        ("6) Eliminar usuario de servicio: ", "Eliminar la cuenta de sistema creada con sudo deluser --system wahlmirai.")
    ]
    for bold_pfx, text in uninst_steps:
        add_body_paragraph(doc, text, bold_prefix=bold_pfx, space_after=3)

    # =========================================================================
    # 8. SOLUCIÓN DE PROBLEMAS COMUNES
    # =========================================================================
    add_heading_1(doc, "8. Solución de problemas comunes")
    add_body_paragraph(doc, "A continuación se presentan los incidentes técnicos más frecuentes durante la instalación y puesta en marcha, junto con sus causas probables y acciones de solución:")

    tb_headers = ["Problema / Mensaje de error", "Causa probable", "Solución"]
    tb_rows = [
        ("Unable to connect to any of the specified MySQL hosts o Access denied",
         "El servicio MySQL Server está detenido, el puerto 3306 está bloqueado localmente o las credenciales de ConnectionStrings son incorrectas.",
         "Verificar estado con «systemctl status mysql». Comprobar usuario, clave y base en appsettings.Production.json. Otorgar permisos con GRANT ALL en wahl_mirai_db."),
        ("Error SMTP 5.7.8 (Authentication failed / Username and Password not accepted)",
         "Se suministró la contraseña personal estándar de Gmail en vez de una Contraseña de Aplicación, o la cuenta no tiene verificación en dos pasos (2FA).",
         "Activar 2FA en la cuenta Google institucional, generar una Contraseña de Aplicación de 16 caracteres y registrarla en EmailSettings:SenderPassword."),
        ("Fila en cola de correo en estado FALLIDO por BaseUrl",
         "EmailSettings:BaseUrl está vacía, no es una URL absoluta válida o no utiliza un protocolo seguro HTTPS.",
         "Configurar EmailSettings:BaseUrl con el FQDN exacto (ej. https://votaciones.colegio.edu.co) y reiniciar el servicio wahlmirai para cargar el nuevo valor."),
        ("El enlace de restablecimiento de clave o confirmación no abre o da error",
         "Discrepancia entre la URL definida en EmailSettings:BaseUrl y el puerto o esquema en el que atiende efectivamente el servidor web.",
         "Ajustar EmailSettings:BaseUrl para que coincida fielmente con el esquema (HTTPS) y puerto público del proxy inverso. Reiniciar la aplicación web."),
        ("El navegador muestra «Su conexión no es privada» o advertencia de certificado",
         "Certificado TLS autofirmado, caducado o configurado sin la cadena completa de certificados intermedios (fullchain.pem).",
         "Renovar el certificado mediante «sudo certbot renew», verificar que el bloque de Nginx/IIS apunte a fullchain.pem y reiniciar el proxy inverso."),
        ("Error 502 Bad Gateway al acceder al dominio institucional",
         "El proceso Kestrel (.NET) no está en ejecución, falló durante el arranque o el proxy inverso no logra conectarse al puerto local 5000/5166.",
         "Comprobar estado con «systemctl status wahlmirai». Inspeccionar logs en /opt/wahlmirai/logs/ para identificar excepciones durante la inicialización."),
        ("El escrutinio en vivo no actualiza los votos en tiempo real (SignalR desconectado)",
         "El proxy inverso (Nginx / IIS) no tiene habilitado el soporte de WebSockets y rechaza la negociación de cabeceras Upgrade.",
         "Agregar directivas «proxy_set_header Upgrade $http_upgrade; proxy_set_header Connection \"upgrade\";» en el bloque de Nginx o habilitar WebSocket en IIS."),
        ("Error de acceso denegado al postular candidatos (subida de archivos)",
         "La cuenta de servicio wahlmirai no dispone de permisos de escritura en la carpeta App_Data/candidacy-uploads/.",
         "Ejecutar «sudo chown -R wahlmirai:wahlmirai /opt/wahlmirai/App_Data» y conceder permisos con «sudo chmod -R 750 /opt/wahlmirai/App_Data»."),
        ("Cooldown de recuperación de contraseña (temporizador de 5 minutos en memoria)",
         "Mecanismo de mitigación contra saturación que retiene en memoria (IMemoryCache) solicitudes sucesivas para un mismo documento.",
         "Esperar 5 minutos entre intentos para el mismo documento, o reiniciar el servicio web si se realizan pruebas controladas de QA."),
        ("Fallo en la compilación por descarga de Tailwind CLI (EnsureTailwindCli)",
         "El servidor no dispone de conexión a Internet durante la primera compilación desde fuentes y no puede descargar tailwindcss.exe.",
         "Conectar temporalmente el equipo a Internet para la descarga inicial por MSBuild, o copiar manualmente el ejecutable standalone a la carpeta WahlMirai.Web.")
    ]
    
    t_tb = doc.add_table(rows=len(tb_rows) + 1, cols=3)
    make_table_robust(t_tb)
    col_widths_tb = [Inches(2.0), Inches(2.3), Inches(2.4)]
    
    hdr_row = t_tb.rows[0]
    for c_idx, text in enumerate(tb_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_tb[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=90, right=90)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(tb_rows):
        row = t_tb.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_tb[c_idx]
            set_cell_shading(cell, shd)
            set_cell_margins(cell, top=55, bottom=55, left=90, right=90)
            set_cell_borders(cell)
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=8.5, color=COLOR_TEXT)

    # =========================================================================
    # 9. SOPORTE Y CANALES DE ATENCIÓN
    # =========================================================================
    add_heading_1(doc, "9. Soporte")
    
    soporte_data = [
        ("Contacto de soporte técnico", "Correo institucional: soporte.sistemas@colegio.edu.co · Mesa de Ayuda TI: (+57) 601 555-0199, Ext. 104 · Portal de Solicitudes y Tickets PQR: https://soporte.colegio.edu.co"),
        ("Horario de atención", "Lunes a viernes de 7:00 a 17:00 (Hora de Colombia, UTC-5); Atención y guardia crítica en producción 24/7 durante jornadas de comicios electorales institucionales."),
        ("Documentación técnica relacionada", "Manual de Usuario de Wahl Mirai (Manual_de_Usuario_Wahl_Mirai.docx), Especificación de Requerimientos de Software (ERS v3.1), Documento de Arquitectura y Diseño v3.1, Diccionario de Datos del Sistema.")
    ]
    
    t_sop = doc.add_table(rows=len(soporte_data), cols=2)
    make_table_robust(t_sop)
    col_widths_sop = [Inches(2.3), Inches(4.4)]
    
    for r_idx, (k, v) in enumerate(soporte_data):
        row = t_sop.rows[r_idx]
        for c_idx, cell in enumerate(row.cells):
            cell.width = col_widths_sop[c_idx]
            set_cell_margins(cell, top=75, bottom=75, left=120, right=120)
            set_cell_borders(cell)
            if c_idx == 0:
                set_cell_shading(cell, COLOR_LABEL_HEX)
                format_cell_text(cell, k, bold=True, size_pt=9.5, color=COLOR_TEXT)
            else:
                shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
                set_cell_shading(cell, shd)
                format_cell_text(cell, v, bold=False, size_pt=9.5, color=COLOR_TEXT)

    # =========================================================================
    # APROBACIONES
    # =========================================================================
    p_aprob = doc.add_paragraph()
    p_aprob.paragraph_format.space_before = Pt(14)
    p_aprob.paragraph_format.space_after = Pt(4)
    p_aprob.paragraph_format.keep_with_next = True
    r_aprob = p_aprob.add_run("Aprobaciones")
    r_aprob.font.name = "Calibri"
    r_aprob.font.size = Pt(13)
    r_aprob.bold = True
    r_aprob.font.color.rgb = COLOR_BLUE

    aprob_headers = ["Rol", "Nombre", "Firma", "Fecha"]
    aprob_rows = [
        ("Elaboró", "Equipo de Desarrollo Wahl Mirai", "", "04/11/2026"),
        ("Revisó", "Líder Técnico de Arquitectura de Software", "", "04/11/2026"),
        ("Aprobó", "Coordinación Electoral / Dirección de TI", "", "04/11/2026")
    ]
    
    t_aprob = doc.add_table(rows=len(aprob_rows) + 1, cols=4)
    make_table_robust(t_aprob)
    col_widths_aprob = [Inches(1.2), Inches(2.6), Inches(1.7), Inches(1.2)]
    
    hdr_row = t_aprob.rows[0]
    for c_idx, text in enumerate(aprob_headers):
        cell = hdr_row.cells[c_idx]
        cell.width = col_widths_aprob[c_idx]
        set_cell_shading(cell, COLOR_NAVY_HEX)
        set_cell_margins(cell, top=75, bottom=75, left=100, right=100)
        set_cell_borders(cell, color="1E3A8A")
        format_cell_text(cell, text, bold=True, size_pt=9.5, color=RGBColor(255, 255, 255))
        
    for r_idx, r_data in enumerate(aprob_rows):
        row = t_aprob.rows[r_idx + 1]
        shd = COLOR_ZEBRA_HEX if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, text in enumerate(r_data):
            cell = row.cells[c_idx]
            cell.width = col_widths_aprob[c_idx]
            set_cell_shading(cell, shd)
            # Damos altura extra a la columna de Firma para firma física o digital
            set_cell_margins(cell, top=80, bottom=80, left=100, right=100)
            set_cell_borders(cell)
            format_cell_text(cell, text, bold=(c_idx == 0), size_pt=9.0, color=COLOR_TEXT)

    # Guardar documento
    output_path = os.path.join(os.path.dirname(__file__), "..", "docs", "Manual_de_Instalacion_Wahl_Mirai.docx")
    output_path = os.path.abspath(output_path)
    doc.save(output_path)
    print(f"Manual de instalación generado exitosamente en: {output_path}")

if __name__ == "__main__":
    generate_installation_manual()
