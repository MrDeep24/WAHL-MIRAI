using System.Globalization;
using System.Text;

namespace WahlMirai.Maui.Services;

// Generador en código de documentos PDF para los planes de gobierno de los candidatos
public static class CandidatePlanPdf
{
    // Genera el arreglo de bytes de un archivo PDF válido en especificación PDF-1.4
    public static byte[] Create(Candidate candidate)
    {
        var lines = new List<string>
        {
            candidate.Name,
            AppStrings.PdfCandidateLine(candidate.Number, candidate.Grade)
        };

        if (!string.IsNullOrWhiteSpace(candidate.Slogan))
            lines.Add($"\"{candidate.Slogan}\"");
        lines.Add("");

        if (!string.IsNullOrWhiteSpace(candidate.Summary))
        {
            lines.Add(AppStrings.PdfSummarySection);
            lines.AddRange(Wrap(candidate.Summary, 86));
            lines.Add("");
        }

        lines.Add(AppStrings.PdfProposalsSection);
        foreach (var (proposal, index) in candidate.Proposals.Select((proposal, index) => (proposal, index)))
        {
            lines.AddRange(Wrap($"{index + 1}. {proposal.Text}", 86));
            lines.Add("");
        }

        // Paginación del documento (máximo 38 líneas por página)
        var pages = lines.Chunk(38).Select(page => page.ToArray()).ToArray();
        if (pages.Length == 0) pages = [[]];

        var objects = new List<byte[]>();
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        objects.Add([]);
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));

        var pageReferences = new List<int>();
        for (var index = 0; index < pages.Length; index++)
        {
            var pageObject = 4 + index * 2;
            var contentObject = pageObject + 1;
            pageReferences.Add(pageObject);

            var stream = BuildPage(pages[index], index == 0);
            objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentObject} 0 R >>"));
            objects.Add(StreamObject(stream));
        }

        objects[1] = Ascii($"<< /Type /Pages /Kids [{string.Join(" ", pageReferences.Select(number => $"{number} 0 R"))}] /Count {pages.Length} >>");

        // Construcción de la tabla XREF y estructura binaria del PDF
        using var output = new MemoryStream();
        Write(output, Ascii("%PDF-1.4\n"));
        var offsets = new List<long> { 0 };

        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(output.Position);
            Write(output, Ascii($"{index + 1} 0 obj\n"));
            Write(output, objects[index]);
            Write(output, Ascii("\nendobj\n"));
        }

        var xrefOffset = output.Position;
        Write(output, Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));

        foreach (var offset in offsets.Skip(1))
            Write(output, Ascii($"{offset:0000000000} 00000 n \n"));

        Write(output, Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"));
        return output.ToArray();
    }

    // Construye el flujo de comandos de dibujo PDF de una página individual
    private static byte[] BuildPage(IReadOnlyList<string> lines, bool isFirstPage)
    {
        var content = new StringBuilder();
        var y = 786;
        if (isFirstPage)
        {
            content.AppendLine("0.118 0.227 0.541 rg 0 752 595 90 re f");
            content.AppendLine("1 1 1 rg");
            content.AppendLine($"BT /F1 18 Tf 40 788 Td ({Escape(AppStrings.PdfBannerTitle)}) Tj ET");
            y = 720;
        }

        content.AppendLine("0.06 0.09 0.16 rg");
        content.AppendLine("BT /F1 12 Tf");
        foreach (var line in lines)
        {
            content.AppendLine($"1 0 0 1 40 {y} Tm ({Escape(line)}) Tj");
            y -= 18;
        }
        content.AppendLine("ET");
        return Ascii(content.ToString());
    }

    private static byte[] StreamObject(byte[] stream)
    {
        using var result = new MemoryStream();
        Write(result, Ascii($"<< /Length {stream.Length} >>\nstream\n"));
        Write(result, stream);
        Write(result, Ascii("\nendstream"));
        return result.ToArray();
    }

    // Ajusta el texto largo para dar salto de línea automáticamente
    private static IEnumerable<string> Wrap(string text, int limit)
    {
        var current = new StringBuilder();
        foreach (var word in text.Replace('\r', ' ').Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length > 0 && current.Length + word.Length + 1 > limit)
            {
                yield return current.ToString();
                current.Clear();
            }
            if (current.Length > 0) current.Append(' ');
            current.Append(word);
        }
        if (current.Length > 0) yield return current.ToString();
    }

    // Escapa caracteres especiales para el formato PDF
    private static string Escape(string value)
    {
        var preformatted = value.Replace("N°", "No.", StringComparison.Ordinal);
        var normalized = preformatted.Normalize(NormalizationForm.FormD);
        var ascii = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            ascii.Append(character switch
            {
                '•' => '-',
                '°' => 'o',
                '“' or '”' or '’' or '‘' => '\'',
                _ => character <= 0x7f ? character : '?'
            });
        }
        return ascii.ToString().Normalize(NormalizationForm.FormC)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    private static void Write(Stream stream, byte[] bytes) => stream.Write(bytes, 0, bytes.Length);
}
