# -*- coding: utf-8 -*-
"""
Script generador del documento técnico formal bajo Normas APA 7ma Edición
para el proyecto Wahl Mirai v3.0 (Sistema de Votaciones Digitales Estudiantiles).
"""

import os
import sys
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import parse_xml, OxmlElement
from docx.oxml.ns import nsdecls, qn

def set_cell_borders(cell, top="none", bottom="none", left="none", right="none", sz="4", color="000000"):
    """Configura bordes específicos en una celda."""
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

def set_cell_shading(cell, color_hex="F2F2F2"):
    """Aplica sombreado de fondo a una celda."""
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:val="clear" w:color="auto" w:fill="{color_hex}"/>')
    tcPr.append(shd)

def add_header_page_number(doc):
    """Agrega número de página en la esquina superior derecha del encabezado (Norma APA 7)."""
    for section in doc.sections:
        section.top_margin = Inches(1.0)
        section.bottom_margin = Inches(1.0)
        section.left_margin = Inches(1.0)
        section.right_margin = Inches(1.0)
        header = section.header
        hp = header.paragraphs[0]
        hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        hrun = hp.add_run()
        hrun.font.name = "Times New Roman"
        hrun.font.size = Pt(10)
        fldSimple = OxmlElement('w:fldSimple')
        fldSimple.set(qn('w:instr'), 'PAGE')
        hrun._r.append(fldSimple)

def style_paragraph(p, space_before=0, space_after=6, line_spacing=1.5, indent=0.5, align=WD_ALIGN_PARAGRAPH.LEFT):
    """Aplica formato APA a un párrafo ordinario."""
    p.paragraph_format.space_before = Pt(space_before)
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = line_spacing
    if indent > 0:
        p.paragraph_format.first_line_indent = Inches(indent)
    p.alignment = align

def add_body_p(doc, text, bold_prefix="", indent=0.5):
    """Añade un párrafo de cuerpo de texto con estilo APA 7."""
    p = doc.add_paragraph()
    style_paragraph(p, space_before=0, space_after=6, line_spacing=1.5, indent=indent)
    if bold_prefix:
        r_bold = p.add_run(bold_prefix)
        r_bold.font.name = "Times New Roman"
        r_bold.font.size = Pt(12)
        r_bold.bold = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12)
    return p

def add_bullet_p(doc, text, bold_prefix=""):
    """Añade un elemento de lista con viñeta."""
    p = doc.add_paragraph(style='List Bullet')
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.line_spacing = 1.15
    p.paragraph_format.left_indent = Inches(0.5)
    if bold_prefix:
        r_bold = p.add_run(bold_prefix)
        r_bold.font.name = "Times New Roman"
        r_bold.font.size = Pt(11)
        r_bold.bold = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(11)
    return p

def add_heading_level_1(doc, text):
    """Encabezado Nivel 1 APA: Centrado, Negrita, Mayúsculas y Minúsculas."""
    p = doc.add_paragraph()
    style_paragraph(p, space_before=14, space_after=8, line_spacing=1.5, indent=0, align=WD_ALIGN_PARAGRAPH.CENTER)
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(13)
    r.bold = True
    return p

def add_heading_level_2(doc, text):
    """Encabezado Nivel 2 APA: Alineado a la izquierda, Negrita."""
    p = doc.add_paragraph()
    style_paragraph(p, space_before=12, space_after=6, line_spacing=1.5, indent=0, align=WD_ALIGN_PARAGRAPH.LEFT)
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12)
    r.bold = True
    return p

def add_heading_level_3(doc, text):
    """Encabezado Nivel 3 APA: Alineado a la izquierda, Negrita Cursiva."""
    p = doc.add_paragraph()
    style_paragraph(p, space_before=10, space_after=4, line_spacing=1.5, indent=0, align=WD_ALIGN_PARAGRAPH.LEFT)
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12)
    r.bold = True
    r.italic = True
    return p

def add_heading_level_4(doc, text):
    """Encabezado Nivel 4 APA: Con sangría de 0.5 in, Negrita, finaliza en punto."""
    p = doc.add_paragraph()
    style_paragraph(p, space_before=8, space_after=4, line_spacing=1.5, indent=0.5, align=WD_ALIGN_PARAGRAPH.LEFT)
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12)
    r.bold = True
    return p

def add_apa_table(doc, number_str, title_str, headers, data, col_widths=None, note_str="Elaboración propia a partir del sistema Wahl Mirai (2026)."):
    """Inserta una tabla con formato estricto APA 7: bordes superior e inferior, sin bordes verticales."""
    # Etiqueta de la tabla (Negrita)
    p_num = doc.add_paragraph()
    style_paragraph(p_num, space_before=10, space_after=2, line_spacing=1.15, indent=0)
    r_num = p_num.add_run(number_str)
    r_num.font.name = "Times New Roman"
    r_num.font.size = Pt(11)
    r_num.bold = True

    # Título de la tabla (Cursiva)
    p_tit = doc.add_paragraph()
    style_paragraph(p_tit, space_before=0, space_after=6, line_spacing=1.15, indent=0)
    r_tit = p_tit.add_run(title_str)
    r_tit.font.name = "Times New Roman"
    r_tit.font.size = Pt(11)
    r_tit.italic = True

    # Creación de tabla
    table = doc.add_table(rows=len(data) + 1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER

    # Encabezados
    hdr_cells = table.rows[0].cells
    for i, h_text in enumerate(headers):
        hdr_cells[i].text = h_text
        p = hdr_cells[i].paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.space_before = Pt(3)
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.line_spacing = 1.0
        for run in p.runs:
            run.font.name = "Times New Roman"
            run.font.size = Pt(10)
            run.bold = True
        set_cell_borders(hdr_cells[i], top="single", bottom="single", left="none", right="none", sz="8")
        set_cell_shading(hdr_cells[i], "F5F5F5")

    # Filas de datos
    for r_idx, row_data in enumerate(data):
        row_cells = table.rows[r_idx + 1].cells
        is_last_row = (r_idx == len(data) - 1)
        b_bottom = "single" if is_last_row else "none"
        b_sz = "8" if is_last_row else "4"
        for c_idx, val in enumerate(row_data):
            row_cells[c_idx].text = str(val)
            p = row_cells[c_idx].paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(2)
            p.paragraph_format.space_after = Pt(2)
            p.paragraph_format.line_spacing = 1.05
            for run in p.runs:
                run.font.name = "Times New Roman"
                run.font.size = Pt(9.5)
            set_cell_borders(row_cells[c_idx], top="none", bottom=b_bottom, left="none", right="none", sz=b_sz)

    # Ajuste de anchos de columna si se proporcionan
    if col_widths and len(col_widths) == len(headers):
        for row in table.rows:
            for idx, width in enumerate(col_widths):
                row.cells[idx].width = Inches(width)

    # Nota al pie de tabla
    p_note = doc.add_paragraph()
    style_paragraph(p_note, space_before=4, space_after=10, line_spacing=1.15, indent=0)
    r_nlabel = p_note.add_run("Nota. ")
    r_nlabel.font.name = "Times New Roman"
    r_nlabel.font.size = Pt(9.5)
    r_nlabel.italic = True
    r_ntext = p_note.add_run(note_str)
    r_ntext.font.name = "Times New Roman"
    r_ntext.font.size = Pt(9.5)

def add_apa_figure(doc, number_str, title_str, image_path=None, width_inches=5.8, note_str="Elaboración propia a partir del diseño de interfaz de Wahl Mirai (2026)."):
    """Inserta una figura con formato estricto APA 7: número en negrita, título en cursiva, imagen centrada y nota al pie."""
    p_num = doc.add_paragraph()
    style_paragraph(p_num, space_before=10, space_after=2, line_spacing=1.15, indent=0)
    r_num = p_num.add_run(number_str)
    r_num.font.name = "Times New Roman"
    r_num.font.size = Pt(11)
    r_num.bold = True

    p_tit = doc.add_paragraph()
    style_paragraph(p_tit, space_before=0, space_after=6, line_spacing=1.15, indent=0)
    r_tit = p_tit.add_run(title_str)
    r_tit.font.name = "Times New Roman"
    r_tit.font.size = Pt(11)
    r_tit.italic = True

    if image_path and os.path.exists(image_path):
        p_img = doc.add_paragraph()
        p_img.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_img.paragraph_format.space_before = Pt(4)
        p_img.paragraph_format.space_after = Pt(4)
        p_img.add_run().add_picture(image_path, width=Inches(width_inches))

    p_note = doc.add_paragraph()
    style_paragraph(p_note, space_before=4, space_after=10, line_spacing=1.15, indent=0)
    r_nlabel = p_note.add_run("Nota. ")
    r_nlabel.font.name = "Times New Roman"
    r_nlabel.font.size = Pt(9.5)
    r_nlabel.italic = True
    r_ntext = p_note.add_run(note_str)
    r_ntext.font.name = "Times New Roman"
    r_ntext.font.size = Pt(9.5)

def add_code_block(doc, code_str):
    """Inserta un bloque de código técnico monoespaciado con fondo gris."""
    table = doc.add_table(rows=1, cols=1)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = table.rows[0].cells[0]
    cell.width = Inches(6.5)
    set_cell_borders(cell, top="single", bottom="single", left="single", right="single", sz="4", color="CCCCCC")
    set_cell_shading(cell, "F8F9FA")
    p = cell.paragraphs[0]
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.line_spacing = 1.05
    r = p.add_run(code_str)
    r.font.name = "Consolas"
    r.font.size = Pt(8.5)
    doc.add_paragraph() # Espacio separador

print("Helper definitions loaded successfully.")
