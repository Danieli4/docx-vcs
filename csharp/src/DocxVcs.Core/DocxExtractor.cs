using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DocxVcs.Core;

internal static class DocxExtractor
{
    public static IReadOnlyList<string> ExtractParagraphs(string path)
    {
        using var stream = File.OpenRead(path);
        return ExtractParagraphs(stream);
    }

    public static IReadOnlyList<string> ExtractParagraphs(Stream stream)
    {
        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart?.Document.Body;
        if (body is null)
        {
            return Array.Empty<string>();
        }

        var result = new List<string>();
        foreach (var paragraph in body.Elements<Paragraph>())
        {
            var text = paragraph.InnerText.Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                result.Add(text.Replace("\r\n", "\n"));
            }
        }

        return result;
    }
}
