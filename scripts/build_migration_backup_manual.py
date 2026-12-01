# -*- coding: utf-8 -*-
"""
Genera los diagramas PNG de Migración y Respaldo y construye el documento Word
institucional: docs/Manual_Migracion_y_Respaldo_WAHL_MIRAI.docx
"""

import os
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn
from PIL import Image, ImageDraw, ImageFont

# ==============================================================================
# PALETA DE COLORES INSTITUCIONAL (Alineada con build_installation_manual.py)
# ==============================================================================
COLOR_NAVY_HEX = "1B365D"
COLOR_BLUE_HEX = "2563EB"
COLOR_TEXT_HEX = "1E293B"
COLOR_MUTED_HEX = "64748B"
COLOR_LABEL_HEX = "F1F5F9"
COLOR_ZEBRA_HEX = "F8FAFC"
COLOR_BORDER_HEX = "CBD5E1"
COLOR_CODE_HEX = "0F172A"
COLOR_LINE_HEX = "2563EB"

COLOR_NAVY = RGBColor(0x1B, 0x36, 0x5D)
COLOR_BLUE = RGBColor(0x25, 0x63, 0xEB)
COLOR_TEXT = RGBColor(0x1E, 0x29, 0x3B)
COLOR_MUTED = RGBColor(0x64, 0x74, 0x8B)
COLOR_CODE = RGBColor(0x0F, 0x17, 0x2A)


# ==============================================================================
# GENERACIÓN DE DIAGRAMAS PNG CON PILLOW
# ==============================================================================
def _load_font(size: int, bold: bool = False):
    candidates = [
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\calibrib.ttf" if bold else r"C:\Windows\Fonts\calibri.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def _draw_box(draw, xy, title, body_lines, fill, outline, title_color, body_color,
              font_title, font_body, radius=16, outline_width=3):
    x1, y1, x2, y2 = xy
    draw.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=outline_width)
    cx = (x1 + x2) // 2
    y = y1 + 16
    if title:
        draw.text((cx, y), title, fill=title_color, font=font_title, anchor="ma")
        y += 32
    for line in body_lines:
        draw.text((cx, y), line, fill=body_color, font=font_body, anchor="ma")
        y += 24


def _draw_arrow(draw, start, end, color="#1B365D", width=4, head_len=14):
    x1, y1 = start
    x2, y2 = end
    draw.line([start, end], fill=color, width=width)
    # Determinar dirección para punta de flecha
    import math
    angle = math.atan2(y2 - y1, x2 - x1)
    p1 = (x2 - head_len * math.cos(angle - math.pi / 6), y2 - head_len * math.sin(angle - math.pi / 6))
    p2 = (x2 - head_len * math.cos(angle + math.pi / 6), y2 - head_len * math.sin(angle + math.pi / 6))
    draw.polygon([(x2, y2), p1, p2], fill=color)


def generate_migration_diagram(out_path: str):
    W, H = 1800, 1020
    img = Image.new("RGB", (W, H), "#FFFFFF")
    draw = ImageDraw.Draw(img)

    f_hdr = _load_font(28, bold=True)
    f_title = _load_font(22, bold=True)
    f_body = _load_font(18, bold=False)
    f_lbl = _load_font(17, bold=True)

    # Título del diagrama
    draw.rectangle([0, 0, W, 68], fill="#1B365D")
    draw.text((W // 2, 34), "DIAGRAMA A — FLUJO INTEGRAL DE MIGRACIÓN Y REVERSA (WAHL-MIRAI v3.2)",
              fill="#FFFFFF", font=f_hdr, anchor="mm")

    # Fila 1 (Pasos 1 -> 2 -> 3 -> 4)
    y_top, y_bot = 120, 270
    boxes_r1 = [
        ((60, y_top, 430, y_bot), "1. Notificación y Congelamiento",
         ["Aviso previo a usuarios", "Cierre de cambios en origen", "Fuera de jornada electoral"],
         "#FFFFFF", "#1B365D", "#1B365D", "#1E293B"),
        ((490, y_top, 870, y_bot), "2. Respaldo Pre-Migración",
         ["scripts/backup-wahlmirai.ps1", "db_*.7z + files_*.7z (AES-256)", "Verificación de integridad (7z t)"],
         "#1B365D", "#1B365D", "#FFFFFF", "#E2E8F0"),
        ((930, y_top, 1310, y_bot), "3. Limpieza en Origen",
         ["Depurar duplicados en censo", "Completar correos OTP", "Validar etapas y archivos .enc"],
         "#E8EEF5", "#64748B", "#1B365D", "#1E293B"),
        ((1370, y_top, 1740, y_bot), "4. Preparar Destino",
         [".NET 9.0 + MySQL 8.0 (utf8mb4)", "Crear wahlmirai_app y 'backup'", "Instalar 7-Zip y variables .env"],
         "#E8EEF5", "#64748B", "#1B365D", "#1E293B"),
    ]
    for b in boxes_r1:
        _draw_box(draw, *b, f_title, f_body)

    _draw_arrow(draw, (430, 195), (490, 195))
    _draw_arrow(draw, (870, 195), (930, 195))
    _draw_arrow(draw, (1310, 195), (1370, 195))

    # Conector Fila 1 -> Fila 2 (bajada por la derecha)
    draw.line([(1555, 270), (1555, 330), (245, 330)], fill="#1B365D", width=4)
    _draw_arrow(draw, (245, 330), (245, 370))

    # Fila 2 (Pasos 5 -> 6 -> 7)
    y2_top, y2_bot = 370, 530
    _draw_box(draw, (60, y2_top, 520, y2_bot), "5. Extracción y Traslado Seguro",
              ["mysqldump --single-transaction", "Copiar keys/ (Data Protection)", "Copiar App_Data/candidacy-uploads/*.enc"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)

    _draw_box(draw, (600, y2_top, 1080, y2_bot), "6. Carga y Despliegue en Destino",
              ["Importar SQL en wahl_mirai_db", "Restaurar keys/ + App_Data/", "Publicar WahlMirai.Web (net9.0)"],
              "#FFFFFF", "#1B365D", "#1B365D", "#1E293B", f_title, f_body)

    _draw_box(draw, (1160, y2_top, 1740, y2_bot), "7. Validación Integral (Sección 5)",
              ["Conteos 100 % en 17 tablas y 5 vistas", "Descifrado encrypted_document y .enc", "Login Web + App .NET MAUI (/api/mobile/*)"],
              "#FEF3C7", "#D97706", "#78350F", "#78350F", f_title, f_body)

    _draw_arrow(draw, (520, 450), (600, 450))
    _draw_arrow(draw, (1080, 450), (1160, 450))

    # Bifurcación desde Paso 7
    # Rama Verde (Sí -> Paso 8)
    _draw_arrow(draw, (1320, 530), (1320, 640), color="#059669")
    draw.text((1335, 580), "SÍ: 100 % APROBADO", fill="#059669", font=f_lbl, anchor="lm")

    _draw_box(draw, (1020, 640, 1740, 820), "8. Habilitación y Cutover (Producción)",
              ["Redirigir Cloudflare Tunnel (https://wahl-mirai.lat/)",
               "Verificar /api/mobile/health = 200 OK",
               "Comunicar habilitación y monitorear 2 semanas"],
              "#ECFDF5", "#059669", "#064E3B", "#064E3B", f_title, f_body)

    # Rama Naranja/Roja (No -> Rollback)
    _draw_arrow(draw, (1160, 490), (880, 640), color="#D97706")
    draw.text((920, 560), "NO: FALLA CRÍTICA", fill="#B45309", font=f_lbl, anchor="rm")

    _draw_box(draw, (60, 640, 920, 820), "PLAN DE REVERSA (ROLLBACK) — Límite: 2 h antes del cierre",
              ["1. Detener WahlMirai.Web en servidor destino",
               "2. Apuntar Cloudflare Tunnel nuevamente al servidor origen",
               "3. Restaurar respaldo pre-migración si hubo cambios y notificar"],
              "#FEF2F2", "#DC2626", "#991B1B", "#7F1D1D", f_title, f_body)

    # Nota al pie del diagrama
    draw.rounded_rectangle([60, 870, 1740, 975], radius=12, fill="#F1F5F9", outline="#CBD5E1", width=2)
    draw.text((900, 905), "REGLA CRÍTICA DE INTEGRIDAD CRIPTOGRÁFICA (WAHL-MIRAI)",
              fill="#1B365D", font=f_lbl, anchor="ma")
    draw.text((900, 940),
              "La carpeta keys/ (Data Protection) es indispensable: sin ella, encrypted_document, los archivos .enc y los tokens MAUI quedan irrecuperables.",
              fill="#1E293B", font=f_body, anchor="ma")

    img.save(out_path, "PNG", dpi=(200, 200))


def generate_backup_diagram(out_path: str):
    W, H = 1800, 1000
    img = Image.new("RGB", (W, H), "#FFFFFF")
    draw = ImageDraw.Draw(img)

    f_hdr = _load_font(28, bold=True)
    f_sec = _load_font(20, bold=True)
    f_title = _load_font(21, bold=True)
    f_body = _load_font(17, bold=False)

    # Encabezado
    draw.rectangle([0, 0, W, 68], fill="#1B365D")
    draw.text((W // 2, 34), "DIAGRAMA B — FLUJO DE RESPALDO Y SEPARACIÓN CRIPTOGRÁFICA (REGLA 3-2-1)",
              fill="#FFFFFF", font=f_hdr, anchor="mm")

    # Contenedor 1: Disparador y Credenciales
    draw.rounded_rectangle([50, 95, 1750, 245], radius=14, fill="#F8FAFC", outline="#CBD5E1", width=2)
    draw.text((75, 110), "1. DISPARADOR AUTOMÁTICO Y CREDENCIALES PROTEGIDAS", fill="#2563EB", font=f_sec)
    _draw_box(draw, (80, 145, 860, 230), "Programador de Tareas Windows (scripts/backup-wahlmirai.ps1)",
              ["Diario 02:00 AM | Cada 1-2 h en jornada electoral activa"],
              "#FFFFFF", "#1B365D", "#1B365D", "#1E293B", f_title, f_body)
    _draw_box(draw, (940, 145, 1720, 230), "C:\\wahl-backup\\ (NTFS restringido vía icacls)",
              ["7zpass.txt (DPAPI) + mysql.cnf (usuario 'backup' solo lectura)"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)
    _draw_arrow(draw, (860, 187), (940, 187))

    # Contenedor 2: Activos Críticos + Separación Criptográfica
    draw.rounded_rectangle([50, 275, 1750, 665], radius=14, fill="#F8FAFC", outline="#CBD5E1", width=2)
    draw.text((75, 290), "2. ACTIVOS CRÍTICOS Y SEPARACIÓN EN DOS ARCHIVOS CIFRADOS INDEPENDIENTES", fill="#2563EB", font=f_sec)

    # Rama A (Base de datos)
    _draw_box(draw, (80, 335, 560, 470), "Activo A: MySQL 8.0 (wahl_mirai_db)",
              ["17 tablas (users, votes, audit_log...)", "5 vistas (vw_vote_counts, etc.)"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)
    _draw_box(draw, (640, 335, 1140, 470), "Extracción mysqldump",
              ["--single-transaction --no-tablespaces", "--default-character-set=utf8mb4 -> .sql"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)
    _draw_box(draw, (1220, 335, 1720, 470), "Archivo 1: db_YYYYMMDD_HHmm.7z",
              ["7-Zip AES-256 (-mhe=on)", "Borra .sql temporal en bloque finally"],
              "#FFFFFF", "#1B365D", "#1B365D", "#1E293B", f_title, f_body)
    _draw_arrow(draw, (560, 402), (640, 402))
    _draw_arrow(draw, (1140, 402), (1220, 402))

    # Rama B (Llaves y Archivos)
    _draw_box(draw, (80, 505, 560, 640), "Activo B1: Llaves Data Protection",
              ["WahlMirai.Web\\keys\\ (*.xml)", "Descifra documentos, .enc y tokens"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)
    _draw_box(draw, (640, 505, 1140, 640), "Activo B2: Archivos Candidaturas",
              ["App_Data\\candidacy-uploads\\", "Fotos, planes PDF y soportes (*.enc)"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)
    _draw_box(draw, (1220, 505, 1720, 640), "Archivo 2: files_YYYYMMDD_HHmm.7z",
              ["7-Zip AES-256 (-mhe=on)", "Encabezados ocultos (keys\\ + App_Data\\)"],
              "#FFFFFF", "#1B365D", "#1B365D", "#1E293B", f_title, f_body)
    _draw_arrow(draw, (560, 572), (640, 572))
    _draw_arrow(draw, (1140, 572), (1220, 572))

    # Contenedor 3: Verificación, Copia Dual y Retención
    draw.rounded_rectangle([50, 695, 1750, 960], radius=14, fill="#F8FAFC", outline="#CBD5E1", width=2)
    draw.text((75, 710), "3. VERIFICACIÓN DE INTEGRIDAD, COPIA DUAL Y RETENCIÓN", fill="#2563EB", font=f_sec)

    _draw_box(draw, (80, 755, 560, 925), "Verificación Automática (7z t)",
              ["Valida db_*.7z y files_*.7z", "Verifica tamaño mínimo >= 10 KB", "Aborta limpieza si falla"],
              "#1B365D", "#1B365D", "#FFFFFF", "#E2E8F0", f_title, f_body)

    _draw_box(draw, (640, 755, 1140, 832), "Copia Local: D:\\Backups\\WahlMirai",
              ["Disco secundario (retención 30 días)"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)

    _draw_box(draw, (640, 848, 1140, 925), "Copia Externa / Repo Git Privado",
              ["E:\\WahlMirai-backups / RemoteRepo (7 días)"],
              "#E8EEF5", "#64748B", "#1B365D", "#1E293B", f_title, f_body)

    _draw_box(draw, (1220, 755, 1720, 925), "Bitácora y Estado Final",
              ["Registro en backup.log", "OK <timestamp> (db + files verificados)", "Cumple Regla 3-2-1 y Ley 1581/2012"],
              "#ECFDF5", "#059669", "#064E3B", "#064E3B", f_title, f_body)

    # Conector limpio desde Archivo 1 y Archivo 2 hacia Verificación (sin cruzar cajas ni títulos)
    draw.line([(1720, 402), (1765, 402), (1765, 680), (320, 680)], fill="#1B365D", width=4)
    draw.line([(1720, 572), (1765, 572)], fill="#1B365D", width=4)
    _draw_arrow(draw, (320, 680), (320, 755))
    _draw_arrow(draw, (560, 795), (640, 795))
    _draw_arrow(draw, (560, 885), (640, 885))
    _draw_arrow(draw, (1140, 795), (1220, 820))
    _draw_arrow(draw, (1140, 885), (1220, 860))

    img.save(out_path, "PNG", dpi=(200, 200))


# ==============================================================================
# UTILIDADES PYTHON-DOCX
# ==============================================================================
def set_cell_margins(cell, top=80, bottom=80, left=120, right=120):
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
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:val="clear" w:color="auto" w:fill="{color_hex}"/>')
    tcPr.append(shd)


def make_table_robust(table, repeat_header=True):
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(table.rows):
        trPr = row._tr.get_or_add_trPr()
        trPr.append(parse_xml(f'<w:cantSplit {nsdecls("w")}/>'))
        if repeat_header and i == 0:
            trPr.append(parse_xml(f'<w:tblHeader {nsdecls("w")}/>'))


def format_cell(cell, text, bold=False, italic=False, size_pt=9.0, color=COLOR_TEXT,
                align=WD_ALIGN_PARAGRAPH.LEFT, is_code=False):
    p = cell.paragraphs[0]
    p.alignment = align
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.15
    run = p.add_run(text)
    run.font.name = "Consolas" if is_code else "Calibri"
    run.font.size = Pt(size_pt)
    run.bold = bold
    run.italic = italic
    run.font.color.rgb = COLOR_CODE if is_code else color
    return p


def add_kv_table(doc, rows, col_widths=(2.1, 4.6)):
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
            format_cell(cell, val, bold=(j == 0 and len(headers) <= 5), size_pt=8.5, color=COLOR_TEXT)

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


def add_subtitle_hint(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(4)
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(9.5)
    r.italic = True
    r.font.color.rgb = COLOR_MUTED


def add_bullet(doc, bold_prefix, text):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(3)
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


def add_code_block(doc, title, code_text):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    cell.width = Inches(6.7)
    set_cell_shading(cell, "F1F5F9")
    set_cell_margins(cell, top=80, bottom=80, left=120, right=120)
    set_cell_borders(cell, left="single", sz="12", color=COLOR_NAVY_HEX)
    p = cell.paragraphs[0]
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(2)
    rt = p.add_run(title)
    rt.font.name = "Calibri"
    rt.font.size = Pt(8.5)
    rt.bold = True
    rt.font.color.rgb = COLOR_NAVY
    for line in code_text.strip().split("\n"):
        lp = cell.add_paragraph()
        lp.paragraph_format.space_before = Pt(0)
        lp.paragraph_format.space_after = Pt(0)
        lp.paragraph_format.line_spacing = 1.1
        rc = lp.add_run(line)
        rc.font.name = "Consolas"
        rc.font.size = Pt(8.2)
        rc.font.color.rgb = COLOR_CODE
    make_table_robust(tbl, repeat_header=False)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_footer(doc):
    for section in doc.sections:
        section.top_margin = Inches(0.8)
        section.bottom_margin = Inches(0.8)
        section.left_margin = Inches(0.85)
        section.right_margin = Inches(0.85)
        p = section.footer.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r1 = p.add_run("Migración y respaldo de datos · WAHL-MIRAI · Página ")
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


# ==============================================================================
# CONSTRUCCIÓN DEL DOCUMENTO WORD
# ==============================================================================
def build_document():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    diag_dir = os.path.join(root, "docs", "diagramas")
    os.makedirs(diag_dir, exist_ok=True)

    mig_png = os.path.join(diag_dir, "diagrama_migracion_wahl_mirai.png")
    bak_png = os.path.join(diag_dir, "diagrama_respaldo_wahl_mirai.png")
    generate_migration_diagram(mig_png)
    generate_backup_diagram(bak_png)

    doc = docx.Document()
    add_footer(doc)

    # Título principal
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_title.paragraph_format.space_after = Pt(2)
    rt = p_title.add_run("Documento del Proceso de Migración y Respaldo de Datos")
    rt.font.name = "Calibri"
    rt.font.size = Pt(20)
    rt.bold = True
    rt.font.color.rgb = COLOR_NAVY

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_after = Pt(4)
    rs = p_sub.add_run("WAHL-MIRAI (v3.2) · Plan de migración, plan de respaldo y recuperación (Ley 1581 de 2012)")
    rs.font.name = "Calibri"
    rs.font.size = Pt(11)
    rs.italic = True
    rs.font.color.rgb = COLOR_MUTED

    add_horizontal_rule(doc)

    # Control del documento
    add_heading_1(doc, "Control del documento")
    add_kv_table(doc, [
        ("Proyecto / Software", "WAHL-MIRAI — Sistema de Votación Escolar Digital (v3.2): Migración de Servidor y Plan de Respaldo"),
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
            ["0.1", "20/11/2026", "Borrador inicial: inventario de tablas (wahl_mirai_db), activos cifrados (keys/, App_Data/) y estrategia de respaldo separado.", "Equipo WAHL-MIRAI"],
            ["1.0", "01/12/2026", "Manual completo con diagramas de migración y respaldo, limpieza previa, mapeo, cronograma, validación, reversa, restauración, riesgos y soporte posterior.", "Equipo WAHL-MIRAI"],
        ],
        [0.8, 1.0, 3.6, 1.3],
    )

    # 1. Introducción
    add_heading_1(doc, "1. Introducción")
    add_kv_table(doc, [
        ("Objetivo", "Trasladar sin pérdida de información ni ruptura criptográfica la base de datos wahl_mirai_db, la aplicación web WahlMirai.Web, las llaves Data Protection (keys/) y los archivos cifrados (*.enc) hacia el servidor destino, asegurando un plan de respaldo y recuperación verificable (regla 3-2-1) compatible con la app móvil .NET MAUI (WahlMirai.Maui)."),
        ("Sistema origen (actual)", "WAHL-MIRAI v3.2 sobre Windows + ASP.NET Core 9.0 (net9.0) + MySQL 8.0+ / MariaDB (XAMPP, puerto 3306) + Cloudflare Tunnel (https://wahl-mirai.lat/)."),
        ("Sistema destino (nuevo)", "WAHL-MIRAI v3.2 sobre servidor Windows destino con .NET 9.0 Hosting Bundle / SDK + MySQL 8.0+ (utf8mb4_unicode_ci, puerto 3306) + Kestrel / Cloudflare Tunnel y clientes móviles .NET 10 MAUI."),
        ("Fecha prevista de migración", "Ventana programada fuera de jornada electoral activa (fin de semana previo al inicio de elecciones o cierre de vigencia académica)."),
        ("Responsable de la migración", "Líder Técnico de WAHL-MIRAI (apoyo: Administrador de BD y Soporte de Infraestructura)."),
        ("Alcance de la migración", "Datos (wahl_mirai_db: 17 tablas y 5 vistas) · Aplicación (WahlMirai.Web y conectividad /api/mobile/*) · Llaves keys/ y archivos .enc (App_Data/) · Servidor, túnel Cloudflare y tareas de respaldo."),
    ])

    # Diagramas
    add_heading_1(doc, "Diagramas del Proceso de Migración y Respaldo")
    p_d1 = doc.add_paragraph()
    p_d1.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_d1.paragraph_format.space_after = Pt(6)
    p_d1.add_run().add_picture(mig_png, width=Inches(6.6))

    p_d2 = doc.add_paragraph()
    p_d2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_d2.paragraph_format.space_after = Pt(6)
    p_d2.add_run().add_picture(bak_png, width=Inches(6.6))

    # 2. Inventario de datos a migrar
    add_heading_1(doc, "2. Inventario de datos a migrar")
    add_subtitle_hint(doc, "Base de datos wahl_mirai_db (InnoDB, utf8mb4_unicode_ci): 17 tablas clasificadas por volumen y criticidad.")
    add_data_table(
        doc,
        ["Fuente / Tabla", "Descripción", "Volumen referencial", "Formato", "Criticidad"],
        [
            ["users", "Cuentas de electores auto-registrados y cuentas administrativas (document_hash y encrypted_document).", "≈ 1.500 – 3.000 reg.", "Tabla MySQL (InnoDB)", "Crítica"],
            ["census_whitelist", "Lista blanca del censo escolar que autoriza el auto-registro (claimed_at, grade_id).", "≈ 1.500 – 3.000 reg.", "Tabla MySQL (InnoDB)", "Alta"],
            ["votes", "Registro inmutable y anónimo de votos emitidos (vote_hash SHA-256, sin user_id, RN-3).", "≈ 1.000 – 5.000 reg.", "Tabla MySQL (InnoDB)", "Crítica"],
            ["event_participations", "Control anti-duplicado de participación por usuario y elección (uq_ep_user_event).", "≈ 1.000 – 5.000 reg.", "Tabla MySQL (InnoDB)", "Crítica"],
            ["voting_events", "Procesos electorales por etapas (INSCRIPCION, PROPUESTAS, ACTIVA, FINALIZADA, ELIMINADO).", "≈ 5 – 30 reg.", "Tabla MySQL (InnoDB)", "Alta"],
            ["candidates", "Candidaturas postuladas/aprobadas por elección, incluido voto en blanco (is_white_vote).", "≈ 20 – 150 reg.", "Tabla MySQL (InnoDB)", "Alta"],
            ["candidate_proposals", "Propuestas asociadas a cada candidatura.", "≈ 50 – 500 reg.", "Tabla MySQL (InnoDB)", "Media"],
            ["candidacy_documents", "Metadatos y rutas hacia archivos .enc de fotos, planes de gobierno y soportes.", "≈ 40 – 300 reg.", "Tabla MySQL (InnoDB)", "Alta"],
            ["audit_log", "Bitácora inmutable de auditoría de operaciones sensibles (RN-8).", "≈ 10.000 – 50.000 reg.", "Tabla MySQL (InnoDB)", "Alta"],
            ["email_queue", "Cola progresiva de notificaciones por correo electrónico (OTP, alertas, recuperación).", "≈ 500 – 5.000 reg.", "Tabla MySQL (InnoDB)", "Media"],
            ["pqr_tickets", "Solicitudes de ayuda, peticiones, quejas y reclamos (M08).", "≈ 50 – 300 reg.", "Tabla MySQL (InnoDB)", "Media"],
            ["roles", "Catálogo de roles (ELECTOR, ADMIN, SUPER_ADMIN).", "3 reg.", "Tabla MySQL (InnoDB)", "Crítica"],
            ["academic_years", "Vigencias o años académicos institucionales.", "≈ 1 – 10 reg.", "Tabla MySQL (InnoDB)", "Media"],
            ["grades", "Catálogo de grados escolares habilitados.", "≈ 6 – 15 reg.", "Tabla MySQL (InnoDB)", "Alta"],
            ["election_positions", "Catálogo de cargos electorales (Personero, Contralor, etc.).", "≈ 5 – 15 reg.", "Tabla MySQL (InnoDB)", "Media"],
            ["position_requirements", "Requisitos configurados por cargo electoral.", "≈ 10 – 40 reg.", "Tabla MySQL (InnoDB)", "Baja"],
            ["event_grades", "Relación de grados habilitados por cada elección.", "≈ 10 – 100 reg.", "Tabla MySQL (InnoDB)", "Alta"],
        ],
        [1.45, 2.55, 1.0, 0.95, 0.75],
    )

    add_heading_2(doc, "2.1 Otros elementos a migrar")
    add_data_table(
        doc,
        ["Elemento", "Descripción", "Cantidad", "Responsable"],
        [
            ["Vistas SQL", "vw_vote_counts, vw_active_census, vw_pending_whitelist, vw_pending_email_queue, vw_pending_candidacies.", "5 vistas", "Administrador de BD"],
            ["Procedimientos y triggers", "La lógica transaccional y de auditoría reside en los servicios C# de WahlMirai.Web (EF Core).", "0 proc. / 0 triggers", "Líder Técnico"],
            ["Usuarios y permisos de BD", "Cuenta aplicativa wahlmirai_app y cuenta de respaldo de solo lectura ('backup'@'localhost').", "2 usuarios", "Administrador de BD"],
            ["Llaves Data Protection (keys/)", "Archivos XML en WahlMirai.Web/keys/ para descifrar encrypted_document, .enc y tokens MAUI.", "Carpeta keys/*.xml", "Líder Técnico"],
            ["Archivos adjuntos (.enc)", "Fotos (photo_*.enc), planes PDF (plan_*.enc) y soportes (doc_*.enc) en App_Data/candidacy-uploads/.", "≈ 50 – 500 archivos", "Soporte / Infraestructura"],
            ["Configuración del sistema", "appsettings.json, variables de entorno (ConnectionStrings, EmailSettings, DataProtection) y túnel Cloudflare.", "1 archivo + env vars", "Líder Técnico"],
            ["Respaldos programados", "Script scripts/backup-wahlmirai.ps1, C:\\wahl-backup\\ (DPAPI + mysql.cnf) y tarea en Task Scheduler.", "1 script + 1 tarea", "Administrador de BD"],
        ],
        [1.55, 2.75, 1.15, 1.25],
    )

    add_heading_2(doc, "2.2 Limpieza previa de los datos")
    add_data_table(
        doc,
        ["Problema detectado", "Tabla / campo", "Acción de depuración", "Responsable", "Estado"],
        [
            ["Registros duplicados en censo/usuarios", "census_whitelist.document_hash, users.document_hash", "Verificar ausencia de documentos repetidos en importaciones CSV; conservar registro reclamado/activo.", "Administrador de BD", "Completado"],
            ["Correos vacíos o nulos obligatorios", "users.contact_email, census_whitelist.contact_email", "Completar correos faltantes con coordinación académica para envío de OTP y recuperación.", "Soporte Técnico", "En proceso"],
            ["Inconsistencia de etapas electorales", "voting_events (fechas/horas)", "Validar restricciones chk_ve_*_dates y chk_ve_stage_sequence en elecciones activas/programadas.", "Líder Técnico", "Completado"],
            ["Archivos .enc huérfanos o faltantes", "candidacy_documents vs App_Data/", "Contrastar rutas en BD contra archivos físicos .enc y validar descifrado con keys/ actual.", "Desarrollador", "Pendiente"],
            ["Formato inconsistente de nombres", "users.full_name, grades.name", "Normalizar espacios, codificación UTF-8 (utf8mb4) y caracteres especiales (ñ, tildes).", "Desarrollador", "Completado"],
        ],
        [1.35, 1.35, 2.25, 0.95, 0.8],
    )

    # 3. Estrategia de migración
    add_heading_1(doc, "3. Estrategia de migración")
    add_kv_table(doc, [
        ("Tipo de estrategia", "Total (Big Bang) — (Opciones evaluadas: Total / Por fases / En paralelo)"),
        ("Justificación", "El volumen de wahl_mirai_db y de archivos .enc es moderado (< 1 GB) y cabe en una ventana nocturna de 4–6 horas. Migrar de una sola vez evita operar dos instancias en paralelo, elimina el riesgo de votos divididos en votes y event_participations, y mantiene coherencia inmediata para la web y la app móvil .NET MAUI."),
        ("Ventana de mantenimiento", "Fuera de jornada electoral activa (por ejemplo: sábado 10:00 p. m. a domingo 4:00 a. m., máximo 6 horas)."),
        ("Herramientas", "scripts/backup-wahlmirai.ps1, mysqldump, mysql.exe, 7-Zip (7z.exe), robocopy/rsync, dotnet (.NET 9.0), curl y app .NET MAUI."),
        ("Fases (si aplica)", "No aplica: migración total en una sola ventana, precedida de ensayo completo en ambiente de pruebas (staging)."),
    ])

    add_heading_2(doc, "3.1 Mapeo de datos")
    add_data_table(
        doc,
        ["Campo origen", "Tipo origen", "Campo destino", "Tipo destino", "Regla de transformación / preservación"],
        [
            ["users.id / voting_events.id", "INT UNSIGNED AUTO_INCREMENT", "users.id / voting_events.id", "INT UNSIGNED AUTO_INCREMENT", "Conservar IDs exactos y validar secuencia AUTO_INCREMENT tras la carga."],
            ["users.document_hash", "CHAR(64)", "users.document_hash", "CHAR(64)", "Copiar sin alterar (SHA-256 determinístico para login web/móvil)."],
            ["users.encrypted_document", "VARCHAR(500)", "users.encrypted_document", "VARCHAR(500)", "Copiar sin alterar; requiere migrar keys/ original para descifrar."],
            ["users.excluir_de_promocion", "TINYINT(1)", "users.excluir_de_promocion", "TINYINT(1)", "Mantener 0/1 compatible con mapeo bool de EF Core 9."],
            ["users.status", "ENUM('ACTIVO',...)", "users.status", "ENUM('ACTIVO',...)", "Preservar valores exactos; rechazar cadenas vacías o nulas."],
            ["users.full_name", "VARCHAR(150) utf8mb4", "users.full_name", "VARCHAR(150) utf8mb4", "Exportar/importar con --default-character-set=utf8mb4 (tildes y ñ)."],
            ["voting_events.*_date / *_time", "DATE / TIME", "voting_events.*_date / *_time", "DATE / TIME", "Interpretar en zona America/Bogota y validar CHECK de etapas."],
            ["votes.vote_hash", "VARCHAR(64) UNIQUE", "votes.vote_hash", "VARCHAR(64) UNIQUE", "Copiar sin modificar; preserva integridad anónima del voto (RN-3)."],
            ["event_participations.user_id", "INT UNSIGNED (FK)", "event_participations.user_id", "INT UNSIGNED (FK)", "Preservar FKs a users/voting_events y llave única uq_ep_user_event."],
        ],
        [1.3, 1.15, 1.3, 1.15, 1.8],
    )

    add_heading_2(doc, "3.2 Cronograma de la migración")
    add_data_table(
        doc,
        ["Hito", "Fecha prevista", "Responsable", "Estado"],
        [
            ["Inventario y análisis de tablas, vistas, keys/ y App_Data/", "T - 15 días", "Líder Técnico", "Completado"],
            ["Limpieza y depuración previa de datos (censo, correos, .enc)", "T - 7 días", "Administrador de BD / Soporte", "En proceso"],
            ["Ensayo completo de migración y restauración en pruebas", "T - 5 días", "Líder Técnico", "Completado"],
            ["Aviso a usuarios y congelamiento de cambios en origen", "T - 1 día (6:00 p. m.)", "Soporte / Coordinación", "Pendiente"],
            ["Ejecución de la migración en ventana de mantenimiento", "Día T (10:00 p. m.)", "Líder Técnico / DBA", "Pendiente"],
            ["Validación integral (web, BD, descifrado y app .NET MAUI)", "Día T + 1 (2:00 a. m.)", "Líder Técnico / Coordinación", "Pendiente"],
            ["Cierre del servidor origen y lecciones aprendidas", "T + 30 días", "Líder Técnico", "Pendiente"],
        ],
        [2.9, 1.3, 1.5, 1.0],
    )

    # 4. Procedimiento de migración
    add_heading_1(doc, "4. Procedimiento de migración")
    for idx, step in enumerate([
        ("Notificar a los usuarios y congelar cambios ", "en el sistema origen (sin votaciones ni importaciones de censo)."),
        ("Realizar respaldo completo ", "del origen ejecutando scripts/backup-wahlmirai.ps1 y validar db_*.7z y files_*.7z con 7z t."),
        ("Preparar el ambiente destino: ", "instalar .NET 9.0 Hosting Bundle/SDK, MySQL 8.0+ (utf8mb4_unicode_ci), 7-Zip y crear usuarios de BD."),
        ("Ejecutar la extracción ", "con mysqldump --single-transaction --no-tablespaces --default-character-set=utf8mb4 y copiar keys/ + App_Data/."),
        ("Verificar limpieza e integridad ", "de codificación UTF-8, llaves keys/*.xml y conteo de archivos .enc."),
        ("Cargar los datos en el destino: ", "importar el SQL en wahl_mirai_db, desplegar WahlMirai.Web, restaurar keys/ + App_Data/ y configurar variables de entorno."),
        ("Validar la migración ", "según la sección 5 (web, BD, descifrado de documentos/PDF y app móvil .NET MAUI)."),
        ("Habilitar el sistema destino ", "redirigiendo el túnel Cloudflare (https://wahl-mirai.lat/) hacia el nuevo Kestrel y comunicar la finalización."),
    ], start=1):
        add_bullet(doc, f"{idx}. {step[0]}", step[1])

    add_heading_2(doc, "4.1 Migración de la aplicación")
    add_data_table(
        doc,
        ["Componente", "Origen", "Destino", "Acción requerida", "Responsable"],
        [
            ["Código fuente (Web y MAUI)", "Repositorio GitHub (main)", "Binarios publicados (dotnet publish)", "Publicar WahlMirai.Web en Release (net9.0); verificar BaseUri en WahlMirai.Maui.", "Líder Técnico"],
            ["Configuración y variables", "appsettings.json + env origen", "appsettings.json + env destino", "Configurar ConnectionStrings, EmailSettings, DataProtection__KeysPath e Institution.", "Líder Técnico"],
            ["Dependencias y CSS", "NuGet (.NET 9) + Tailwind v4.3.3", "NuGet (.NET 9) + site.css", "Restaurar paquetes (dotnet restore) y compilar wwwroot/css/site.css.", "Desarrollador"],
            ["Servidor web y túnel", "Kestrel + Cloudflare Tunnel (origen)", "Kestrel + Cloudflare Tunnel (destino)", "Configurar servicio, habilitar ForwardedHeaders y apuntar túnel al puerto destino.", "Soporte / Infra."],
            ["Conexión a la BD", "MySQL 8.0+ origen (3306)", "MySQL 8.0+ destino (3306)", "Configurar usuario wahlmirai_app de mínimos privilegios y probar conexión.", "Administrador de BD"],
            ["Pruebas de despliegue", "No aplica", "Ambiente de pruebas (staging)", "Ejecutar dotnet test (WahlMirai.Tests) y validar flujos críticos.", "Analista de Pruebas"],
            ["Llaves y archivos .enc", "keys/ y App_Data/ (origen)", "keys/ y App_Data/ (destino)", "Copiar con robocopy / 7z x preservando estructura y verificar conteo/tamaño.", "Soporte / Infra."],
        ],
        [1.2, 1.2, 1.2, 2.0, 1.1],
    )

    add_heading_2(doc, "4.2 Roles y responsabilidades")
    add_data_table(
        doc,
        ["Rol", "Responsable", "Responsabilidades"],
        [
            ["Responsable de la migración", "Líder Técnico (Equipo WAHL-MIRAI)", "Dirige la migración, autoriza la ejecución, verifica keys/ y decide la reversa."],
            ["Administrador de base de datos", "DBA / Infraestructura", "Prepara MySQL 8.0+, ejecuta mysqldump/carga, configura 'backup'@'localhost' y respaldos."],
            ["Desarrollador", "Desarrollador Backend / MAUI", "Ajusta configuraciones de WahlMirai.Web, valida /api/mobile/* y apoya depuración."],
            ["Analista de soporte / pruebas", "Soporte Técnico", "Ejecuta pruebas funcionales (web y app .NET MAUI), verifica .enc y envía avisos."],
            ["Usuario aprobador", "Coordinación Académica / Rectoría", "Valida resultados del censo/procesos electorales y autoriza habilitación."],
        ],
        [1.7, 1.8, 3.2],
    )

    add_heading_2(doc, "4.3 Plan de comunicación")
    add_data_table(
        doc,
        ["Momento", "Mensaje", "Destinatarios", "Canal", "Responsable"],
        [
            ["Una semana antes", "Aviso de ventana de mantenimiento y horario de indisponibilidad.", "Estudiantes, docentes y admins", "Correo institucional y portal", "Soporte Técnico"],
            ["Congelamiento de cambios", "Desde la hora de inicio no se modifican datos ni se emiten votos.", "Administradores y coordinación", "Correo y mensajería interna", "Soporte Técnico"],
            ["Durante la migración", "Estado del avance cada 1–2 horas (respaldo, carga, keys/, validación).", "Equipo técnico y coordinación", "Canal interno del equipo", "Líder Técnico"],
            ["Al finalizar", "Sistema habilitado en https://wahl-mirai.lat/ y app móvil .NET MAUI.", "Todos los usuarios", "Correo y portal web", "Soporte Técnico"],
            ["Si se activa la reversa", "Se mantiene servidor origen sin pérdida de datos y se reprograma.", "Coordinación y usuarios", "Correo y llamada directa", "Líder Técnico"],
        ],
        [1.25, 2.15, 1.15, 1.15, 1.0],
    )

    # 5. Validación de la migración
    add_heading_1(doc, "5. Validación de la migración")
    add_data_table(
        doc,
        ["Verificación", "Criterio de aceptación", "Resultado esperado / evidencia", "Cumple"],
        [
            ["Conteo de registros origen vs. destino", "100 % coincide en las 17 tablas", "COUNT(*) idéntico en users, census_whitelist, voting_events, candidates, votes, event_participations y audit_log.", "☐"],
            ["Integridad referencial (FKs)", "0 registros huérfanos", "Sin violaciones de llaves foráneas entre votes, event_participations, candidates y users.", "☐"],
            ["Totales de control (escrutinio)", "Coinciden exactamente", "vw_vote_counts devuelve los mismos totales y porcentajes por candidato que el origen.", "☐"],
            ["Muestra y descifrado Data Protection", "Sin diferencias ni errores", "encrypted_document se descifra correctamente en paneles administrativos usando keys/.", "☐"],
            ["Prueba funcional web y app .NET MAUI", "Casos críticos aprobados", "/api/mobile/health = 200 OK; login en WahlMirai.Maui, eventos y perfil operativos.", "☐"],
            ["Vistas SQL", "Se ejecutan sin errores", "Las 5 vistas vw_* retornan resultados válidos.", "☐"],
            ["Usuarios y permisos de BD", "Mínimos privilegios", "wahlmirai_app opera la app; 'backup'@'localhost' limitado a solo lectura.", "☐"],
            ["Archivos adjuntos cifrados (.enc)", "Conteo y descifrado 100 %", "App_Data/candidacy-uploads/ coincide y GET /api/mobile/media entrega fotos y PDFs.", "☐"],
            ["Prueba de respaldo en destino", "Respaldo cifrado exitoso", "scripts/backup-wahlmirai.ps1 registra OK <timestamp> (db + files verificados) en backup.log.", "☐"],
        ],
        [1.75, 1.5, 2.8, 0.65],
    )

    # 6. Plan de reversa
    add_heading_1(doc, "6. Plan de reversa (rollback)")
    add_kv_table(doc, [
        ("Condición de activación", "Fallas críticas en pruebas funcionales, imposibilidad de descifrar encrypted_document / archivos .enc con keys/, o incumplimiento de la sección 5 sin solución dentro de la ventana."),
        ("Tiempo máximo de decisión", "2 horas antes del cierre de la ventana de mantenimiento (ej. 2:00 a. m. para ventana hasta las 4:00 a. m.)."),
        ("Pasos de reversa", "1. Detener WahlMirai.Web en servidor destino. 2. Apuntar Cloudflare Tunnel nuevamente al servidor origen. 3. Restaurar respaldo pre-migración si hubo cambios en origen. 4. Verificar /api/mobile/health y notificar."),
    ])

    # 7. Plan de respaldo de datos
    add_heading_1(doc, "7. Plan de respaldo de datos")
    add_kv_table(doc, [
        ("Objetivo de punto de recuperación (RPO)", "24 horas en operación ordinaria (diario 2:00 a. m.) y 1–2 horas durante jornadas electorales activas."),
        ("Objetivo de tiempo de recuperación (RTO)", "4 horas (aprovisionamiento + restauración de files_*.7z y db_*.7z en servidor de contingencia)."),
        ("Regla aplicada", "3-2-1: 3 copias de los datos, en al menos 2 medios distintos, con 1 copia fuera del servidor principal."),
    ])

    add_data_table(
        doc,
        ["Tipo de respaldo", "Frecuencia", "Hora / Disparador", "Retención", "Ubicación y formato"],
        [
            ["Completo separado (BD + Archivos/Llaves)", "Diaria (ordinaria)", "02:00 a. m. (Task Scheduler)", "30 días", "D:\\Backups\\WahlMirai (db_*.7z y files_*.7z)"],
            ["Refuerzo en jornada electoral", "Cada 1–2 horas", "Durante etapa ACTIVA", "30 días", "D:\\Backups\\WahlMirai + E:\\WahlMirai-backups"],
            ["Copia externa (USB / disco secundario)", "Diaria / tras ejecución", "Al finalizar verificación 7z t", "30 días", "E:\\WahlMirai-backups (fuera de línea tras jornada)"],
            ["Copia en repo Git privado / fuera de sitio", "Diaria (configurable)", "Tras verificación 7z t", "7 días", "D:\\Backups\\WahlMirai-RemoteRepo / nube cifrada"],
        ],
        [1.55, 1.05, 1.35, 0.75, 2.0],
    )

    add_heading_2(doc, "7.1 Seguridad de los respaldos")
    add_bullet(doc, "Separación criptográfica obligatoria: ", "db_*.7z (solo SQL) y files_*.7z (keys/ + App_Data/) se generan por separado; una copia aislada no permite descifrar datos personales.")
    add_bullet(doc, "Cifrado AES-256 con encabezados ocultos (-mhe=on): ", "oculta nombres de archivo dentro del .7z; el .sql temporal se elimina siempre en bloque finally.")
    add_bullet(doc, "Credenciales protegidas en C:\\wahl-backup\\: ", "permisos NTFS restringidos con icacls, contraseña 7z cifrada con DPAPI (7zpass.txt) y usuario MySQL 'backup'@'localhost' de solo lectura.")
    add_bullet(doc, "Custodia externa de la clave maestra: ", "conservar la contraseña de los .7z en un gestor de contraseñas o custodia física fuera del servidor.")

    # 8. Procedimiento de restauración
    add_heading_1(doc, "8. Procedimiento de restauración")
    for idx, step in enumerate([
        ("Identificar el incidente y el respaldo válido ", "revisando D:\\Backups\\WahlMirai\\backup.log (OK <timestamp> (db + files verificados))."),
        ("Autorizar la restauración ", "por parte del Líder Técnico / responsable del sistema."),
        ("Preparar ambiente controlado: ", "instalar .NET 9.0 Hosting Bundle/SDK, MySQL 8.0+ / XAMPP, 7-Zip y desplegar WahlMirai.Web."),
        ("Restaurar llaves Data Protection (keys/) y archivos .enc ", "desde files_YYYYMMDD_HHmm.7z."),
        ("Restaurar la base de datos wahl_mirai_db ", "desde db_YYYYMMDD_HHmm.7z y eliminar de inmediato la carpeta temporal."),
        ("Configurar variables de entorno, arrancar y validar: ", "comprobar login de elector, visualización de foto/plan PDF (descifrado de keys/) y registrar en bitácora."),
    ], start=1):
        add_bullet(doc, f"{idx}. {step[0]}", step[1])

    add_code_block(
        doc,
        "Comandos de restauración (PowerShell):",
        '& "C:\\Program Files\\7-Zip\\7z.exe" x "E:\\WahlMirai-backups\\files_YYYYMMDD_HHmm.7z" -o"C:\\WahlMirai\\WahlMirai.Web"\n'
        '& "C:\\Program Files\\7-Zip\\7z.exe" x "E:\\WahlMirai-backups\\db_YYYYMMDD_HHmm.7z" -o"C:\\temp-restore"\n'
        'cmd.exe /c \'"C:\\xampp\\mysql\\bin\\mysql.exe" -u root -p < C:\\temp-restore\\db_YYYYMMDD_HHmm.sql\'\n'
        'Remove-Item "C:\\temp-restore" -Recurse -Force'
    )

    add_heading_2(doc, "8.1 Pruebas de restauración")
    add_data_table(
        doc,
        ["Fecha", "Respaldo probado", "Tiempo de restauración", "Resultado", "Responsable"],
        [
            ["Pre-jornada electoral (modelo)", "db_*.7z + files_*.7z más reciente", "≤ 30 minutos (dentro del RTO 4 h)", "Exitoso; 7z t sin errores y descifrado .enc validado", "Líder Técnico / DBA"],
            ["Prueba mensual (modelo)", "Respaldo completo semanal", "≤ 30 minutos", "Exitoso; conteos de votes y users íntegros", "Administrador de BD"],
        ],
        [1.35, 1.45, 1.35, 1.45, 1.1],
    )

    # 9. Bitácora
    add_heading_1(doc, "9. Bitácora de respaldos y migración")
    add_data_table(
        doc,
        ["Fecha", "Actividad", "Responsable", "Resultado", "Observaciones"],
        [
            ["20/11/2026", "Configuración de scripts/backup-wahlmirai.ps1 y usuario 'backup'@'localhost'", "Líder Técnico", "Exitoso", "Permisos NTFS aplicados en C:\\wahl-backup\\ con icacls."],
            ["25/11/2026", "Ensayo de verificación (7z t) y restauración en entorno aislado", "Administrador de BD", "Exitoso", "Restauración completa en ~20 min; descifrado de keys/ verificado."],
            ["01/12/2026", "Actualización de doc. móvil (.NET MAUI) y manual de migración/respaldo", "Equipo WAHL-MIRAI", "Exitoso", "Alineado con WahlMirai.Web (net9.0) y WahlMirai.Maui (net10.0)."],
        ],
        [0.9, 1.9, 1.15, 0.75, 2.0],
    )

    # 10. Riesgos
    add_heading_1(doc, "10. Riesgos")
    add_data_table(
        doc,
        ["Riesgo", "Probabilidad", "Impacto", "Mitigación"],
        [
            ["Pérdida o no migración de la carpeta keys/", "Baja", "Crítico", "Incluir keys/ en files_*.7z y validar descifrado antes de habilitar el sistema."],
            ["Pérdida o corrupción de wahl_mirai_db", "Baja", "Alto", "Respaldo previo obligatorio, verificación 7z t (>= 10 KB) y copia dual."],
            ["Extravío de clave .7z si falla DPAPI", "Baja", "Crítico", "Custodia de la clave maestra en gestor de contraseñas o físico fuera del servidor."],
            ["Tiempo de inactividad mayor al previsto", "Media", "Medio", "Ensayo previo en staging y hora límite de reversa definida (2 h antes del cierre)."],
            ["Incompatibilidad UTF-8 o versión MySQL", "Media", "Medio", "Forzar --default-character-set=utf8mb4 y verificar utf8mb4_unicode_ci en destino."],
            ["Datos sucios en censo o .enc faltantes", "Media", "Medio", "Ejecutar checklist de limpieza previa (sección 2.2) antes de congelar cambios."],
            ["Falta de comunicación a usuarios", "Baja", "Medio", "Aplicar plan de comunicación (sección 4.3) con aviso una semana antes y al cierre."],
        ],
        [1.8, 0.85, 0.75, 3.3],
    )

    # 11. Soporte posterior y cierre
    add_heading_1(doc, "11. Soporte posterior y cierre del sistema origen")
    add_data_table(
        doc,
        ["Actividad", "Periodo", "Responsable", "Criterio / resultado"],
        [
            ["Monitoreo intensivo del sistema destino", "2 semanas post-migración", "Líder Técnico / DBA", "Revisión diaria de logs, backup.log y disponibilidad >= 99 %."],
            ["Atención prioritaria de incidentes", "2 semanas post-migración", "Soporte Técnico", "Incidentes críticos (login, votación, .enc, app MAUI) atendidos en <= 30 min."],
            ["Conservación del sistema origen en solo lectura", "30 días post-migración", "Administrador de BD", "Disponible para consulta de auditoría sin aceptar nuevos votos."],
            ["Apagado y archivo del servidor origen", "Día 30 post-migración", "Líder Técnico", "Respaldo final cifrado del origen archivado por 1 año fuera del sitio."],
            ["Lecciones aprendidas y cierre documental", "Día 32 post-migración", "Equipo WAHL-MIRAI", "Bitácora cerrada y actualización de manuales operativos."],
        ],
        [1.85, 1.25, 1.25, 2.35],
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

    out_docx = os.path.join(root, "docs", "Manual_Migracion_y_Respaldo_WAHL_MIRAI.docx")
    doc.save(out_docx)
    print(f"OK: {out_docx}")


if __name__ == "__main__":
    build_document()
