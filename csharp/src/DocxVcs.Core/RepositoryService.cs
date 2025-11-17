using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace DocxVcs.Core;

public class RepositoryService
{
    private const string RepoDirName = ".docxvcs";
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    public string GetRepoPath(string? root = null) => Path.GetFullPath(root ?? Directory.GetCurrentDirectory());

    public void Init(string? root = null)
    {
        var rootPath = GetRepoPath(root);
        var repoPath = Path.Combine(rootPath, RepoDirName);
        Directory.CreateDirectory(repoPath);
        Directory.CreateDirectory(Path.Combine(repoPath, "objects"));
        Directory.CreateDirectory(Path.Combine(repoPath, "refs", "heads"));
        Directory.CreateDirectory(Path.Combine(repoPath, "staging"));
        File.WriteAllText(Path.Combine(repoPath, "HEAD"), "refs/heads/main");
        SaveJson(Path.Combine(repoPath, "index.json"), new { files = new Dictionary<string, object>() });
        if (!File.Exists(Path.Combine(repoPath, "commits.json")))
        {
            SaveJson(Path.Combine(repoPath, "commits.json"), Array.Empty<CommitRecord>());
        }
    }

    public string Add(string filePath, string? root = null)
    {
        var (repoPath, rootPath) = EnsureRepo(root);
        var absoluteFile = Path.GetFullPath(Path.Combine(rootPath, filePath));
        if (!File.Exists(absoluteFile))
        {
            throw new FileNotFoundException($"Файл {filePath} не найден");
        }

        if (!absoluteFile.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Поддерживаются только .docx файлы");
        }

        var relative = Path.GetRelativePath(rootPath, absoluteFile);
        var stagedTarget = Path.Combine(repoPath, "staging", relative);
        Directory.CreateDirectory(Path.GetDirectoryName(stagedTarget)!);
        File.Copy(absoluteFile, stagedTarget, true);

        var indexPath = Path.Combine(repoPath, "index.json");
        var index = LoadIndex(indexPath);
        index.Files[relative] = new() { Source = relative, StagedAt = DateTime.UtcNow };
        SaveJson(indexPath, index);
        return stagedTarget;
    }

    public CommitRecord Commit(string message, string? author = null, string? root = null)
    {
        var (repoPath, _) = EnsureRepo(root);
        var indexPath = Path.Combine(repoPath, "index.json");
        var index = LoadIndex(indexPath);
        if (index.Files.Count == 0)
        {
            throw new InvalidOperationException("Нет файлов в staging area");
        }

        var commits = LoadCommits(repoPath);
        var parentId = ReadHead(repoPath);
        var parent = commits.FirstOrDefault(c => c.Id == parentId);
        var snapshot = parent?.Files.ToDictionary(k => k.Key, v => v.Value) ?? new Dictionary<string, CommitFile>();

        foreach (var entry in index.Files)
        {
            var stagedFile = Path.Combine(repoPath, "staging", entry.Key);
            var bytes = File.ReadAllBytes(stagedFile);
            var blobId = Hash(bytes);
            var blobPath = Path.Combine(repoPath, "objects", $"{blobId}.blob");
            Directory.CreateDirectory(Path.GetDirectoryName(blobPath)!);
            File.WriteAllBytes(blobPath, bytes);
            snapshot[entry.Key] = new CommitFile(blobId, bytes.LongLength);
            File.Delete(stagedFile);
        }

        index.Files.Clear();
        SaveJson(indexPath, index);

        var record = new CommitRecord(
            Id: GenerateCommitId(),
            Message: message,
            Author: author ?? Environment.GetEnvironmentVariable("DOCXVCS_AUTHOR") ?? "Anon",
            Timestamp: DateTime.UtcNow,
            Parent: parentId,
            Files: snapshot
        );
        commits.Add(record);
        SaveJson(Path.Combine(repoPath, "commits.json"), commits);
        WriteHead(repoPath, record.Id);
        return record;
    }

    public IReadOnlyList<CommitRecord> Log(string? root = null)
    {
        var (repoPath, _) = EnsureRepo(root);
        var commits = LoadCommits(repoPath);
        return commits.OrderByDescending(c => c.Timestamp).ToList();
    }

    public RepositoryStatus Status(string? root = null)
    {
        var (repoPath, rootPath) = EnsureRepo(root);
        var index = LoadIndex(Path.Combine(repoPath, "index.json"));
        var staged = index.Files.Keys.OrderBy(x => x).ToList();
        var changed = new List<string>();
        var headId = ReadHead(repoPath);
        if (headId is not null)
        {
            var commits = LoadCommits(repoPath);
            var headCommit = commits.FirstOrDefault(c => c.Id == headId);
            if (headCommit is not null)
            {
                foreach (var (relPath, fileMeta) in headCommit.Files)
                {
                    var workingPath = Path.Combine(rootPath, relPath);
                    var blobPath = Path.Combine(repoPath, "objects", $"{fileMeta.Blob}.blob");
                    if (!File.Exists(workingPath) || !File.Exists(blobPath))
                    {
                        changed.Add(relPath);
                        continue;
                    }

                    var workingBytes = File.ReadAllBytes(workingPath);
                    var blobBytes = File.ReadAllBytes(blobPath);
                    if (!workingBytes.SequenceEqual(blobBytes))
                    {
                        changed.Add(relPath);
                    }
                }
            }
        }

        return new RepositoryStatus(staged, changed);
    }

    public string Diff(string filePath, string? root = null)
    {
        var (repoPath, rootPath) = EnsureRepo(root);
        var commits = LoadCommits(repoPath);
        var headId = ReadHead(repoPath) ?? throw new InvalidOperationException("Нет коммитов");
        var headCommit = commits.FirstOrDefault(c => c.Id == headId) ?? throw new InvalidOperationException("Коммит не найден");
        var absolute = Path.GetFullPath(Path.Combine(rootPath, filePath));
        var relative = Path.GetRelativePath(rootPath, absolute);
        if (!headCommit.Files.TryGetValue(relative, out var meta))
        {
            throw new InvalidOperationException("Файл не найден в последнем коммите");
        }

        var blobPath = Path.Combine(repoPath, "objects", $"{meta.Blob}.blob");
        if (!File.Exists(absolute))
        {
            throw new FileNotFoundException("Рабочий файл отсутствует", absolute);
        }

        var baseParagraphs = DocxExtractor.ExtractParagraphs(blobPath);
        var currentParagraphs = DocxExtractor.ExtractParagraphs(absolute);
        var baseText = string.Join('\n', baseParagraphs);
        var currentText = string.Join('\n', currentParagraphs);
        var builder = new InlineDiffBuilder(new DiffPlex.Differ());
        var diff = builder.BuildDiffModel(baseText, currentText);
        var sb = new StringBuilder();
        sb.AppendLine($"--- commit:{meta.Blob}");
        sb.AppendLine("+++ working-copy");
        foreach (var line in diff.Lines)
        {
            var prefix = line.Type switch
            {
                ChangeType.Inserted => "+",
                ChangeType.Deleted => "-",
                ChangeType.Unchanged => " ",
                ChangeType.Imaginary => " ",
                ChangeType.Modified => "~",
                _ => " ",
            };
            sb.AppendLine($"{prefix}{line.Text}");
        }

        return sb.ToString().TrimEnd();
    }

    private (string repoPath, string rootPath) EnsureRepo(string? root)
    {
        var rootPath = GetRepoPath(root);
        var repoPath = Path.Combine(rootPath, RepoDirName);
        if (!Directory.Exists(repoPath))
        {
            throw new InvalidOperationException("Не найден каталог .docxvcs. Выполните init");
        }

        return (repoPath, rootPath);
    }

    private static string Hash(byte[] content)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(content)).ToLowerInvariant()[..16];
    }

    private static string GenerateCommitId() => $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..21];

    private void SaveJson<T>(string path, T data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(data, _jsonOptions));
    }

    private IndexModel LoadIndex(string path)
    {
        if (!File.Exists(path))
        {
            return new IndexModel();
        }

        return JsonSerializer.Deserialize<IndexModel>(File.ReadAllText(path), _jsonOptions) ?? new IndexModel();
    }

    private List<CommitRecord> LoadCommits(string repoPath)
    {
        var path = Path.Combine(repoPath, "commits.json");
        if (!File.Exists(path))
        {
            return new List<CommitRecord>();
        }

        return JsonSerializer.Deserialize<List<CommitRecord>>(File.ReadAllText(path), _jsonOptions)
               ?? new List<CommitRecord>();
    }

    private static string? ReadHead(string repoPath)
    {
        var headPath = Path.Combine(repoPath, "refs", "heads", "main");
        return File.Exists(headPath) ? File.ReadAllText(headPath).Trim() : null;
    }

    private static void WriteHead(string repoPath, string commitId)
    {
        var headPath = Path.Combine(repoPath, "refs", "heads", "main");
        Directory.CreateDirectory(Path.GetDirectoryName(headPath)!);
        File.WriteAllText(headPath, commitId);
    }

    private sealed class IndexModel
    {
        public Dictionary<string, IndexEntry> Files { get; set; } = new();
    }

    private sealed class IndexEntry
    {
        public string Source { get; set; } = string.Empty;
        public DateTime StagedAt { get; set; }
    }
}
