using System.Text.Json.Serialization;

namespace DocxVcs.Core;

public record CommitFile(
    [property: JsonPropertyName("blob")] string Blob,
    [property: JsonPropertyName("size")] long Size
);

public record CommitRecord(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("author")] string Author,
    [property: JsonPropertyName("timestamp")] DateTime Timestamp,
    [property: JsonPropertyName("parent")] string? Parent,
    [property: JsonPropertyName("files")] Dictionary<string, CommitFile> Files
);

public record RepositoryStatus(IReadOnlyList<string> Staged, IReadOnlyList<string> Changed);
