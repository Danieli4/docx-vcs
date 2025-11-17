using DocxVcs.Core;

var service = new RepositoryService();
var (command, arguments, repoPath, author) = ParseArgs(args);
try
{
    switch (command)
    {
        case "init":
            service.Init(repoPath);
            Console.WriteLine($"Репозиторий создан в {service.GetRepoPath(repoPath)}");
            break;
        case "add":
            EnsureArgs(arguments, 1);
            var staged = service.Add(arguments[0], repoPath);
            Console.WriteLine($"Файл подготовлен: {staged}");
            break;
        case "commit":
            EnsureArgs(arguments, 1);
            var message = arguments[0];
            var record = service.Commit(message, author, repoPath);
            Console.WriteLine($"Создан коммит {record.Id}");
            break;
        case "log":
            foreach (var commit in service.Log(repoPath))
            {
                Console.WriteLine($"commit {commit.Id}\nAuthor: {commit.Author}\nDate:   {commit.Timestamp:u}\n    {commit.Message}\n");
            }
            break;
        case "status":
            var status = service.Status(repoPath);
            Console.WriteLine("Staged files:");
            foreach (var file in status.Staged)
            {
                Console.WriteLine($"  ✔ {file}");
            }
            if (!status.Staged.Any())
            {
                Console.WriteLine("  (пусто)");
            }

            Console.WriteLine("Changed since last commit:");
            foreach (var file in status.Changed)
            {
                Console.WriteLine($"  ✏️  {file}");
            }
            if (!status.Changed.Any())
            {
                Console.WriteLine("  (нет изменений)");
            }
            break;
        case "diff":
            EnsureArgs(arguments, 1);
            var diff = service.Diff(arguments[0], repoPath);
            Console.WriteLine(diff);
            break;
        default:
            ShowHelp();
            return;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка: {ex.Message}");
    Environment.Exit(1);
}

static void EnsureArgs(IReadOnlyList<string> args, int expected)
{
    if (args.Count < expected)
    {
        throw new ArgumentException("Недостаточно аргументов");
    }
}

static (string Command, List<string> Args, string? Repo, string? Author) ParseArgs(string[] input)
{
    if (input.Length == 0)
    {
        ShowHelp();
        Environment.Exit(0);
    }

    var repo = default(string);
    var author = default(string);
    var clean = new List<string>();
    for (var i = 0; i < input.Length; i++)
    {
        if (input[i] == "--repo" && i + 1 < input.Length)
        {
            repo = input[++i];
            continue;
        }

        if (input[i] == "--author" && i + 1 < input.Length)
        {
            author = input[++i];
            continue;
        }

        clean.Add(input[i]);
    }

    if (clean.Count == 0)
    {
        ShowHelp();
        Environment.Exit(0);
    }

    var command = clean[0].ToLowerInvariant();
    var args = clean.Skip(1).ToList();
    return (command, args, repo, author);
}

static void ShowHelp()
{
    Console.WriteLine("docx-vcs CLI (C#)");
    Console.WriteLine("Usage: dotnet run --project src/DocxVcs.Cli -- <command> [options]");
    Console.WriteLine("Commands: init | add <file> | commit <message> | status | log | diff <file>");
    Console.WriteLine("Options: --repo <path> --author <name>");
}
