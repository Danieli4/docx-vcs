using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using DocxVcs.Core;

namespace DocxVcs.Tests;

public class RepositoryServiceTests
{
    [Fact]
    public void Commit_CreatesHistory()
    {
        using var temp = new TempFolder();
        var service = new RepositoryService();
        service.Init(temp.Path);
        var docPath = Path.Combine(temp.Path, "example.docx");
        CreateDocx(docPath, "hello", "world");

        service.Add("example.docx", temp.Path);
        var record = service.Commit("initial", root: temp.Path);

        Assert.NotNull(record.Id);
        Assert.True(record.Files.ContainsKey("example.docx"));
    }

    [Fact]
    public void Diff_ReturnsReadableOutput()
    {
        using var temp = new TempFolder();
        var service = new RepositoryService();
        service.Init(temp.Path);
        var docPath = Path.Combine(temp.Path, "doc.docx");
        CreateDocx(docPath, "v1");
        service.Add("doc.docx", temp.Path);
        service.Commit("initial", root: temp.Path);

        CreateDocx(docPath, "v1", "v2");
        var diff = service.Diff("doc.docx", temp.Path);

        Assert.Contains("+v2", diff);
    }

    private static void CreateDocx(string path, params string[] paragraphs)
    {
        using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = doc.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());
        foreach (var text in paragraphs)
        {
            var para = new Paragraph(new Run(new Text(text)));
            body.AppendChild(para);
        }
        mainPart.Document.Save();
    }

    private sealed class TempFolder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString());

        public TempFolder()
        {
            Directory.CreateDirectory(Path);
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
    }
}
