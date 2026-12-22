namespace RepoDoktor;

/// <summary>Git'in takip ettiği dosyaları kurallardan geçirir.</summary>
public sealed class RepoScanner
{
    private const long LargeFileBytes = 5 * 1024 * 1024;
    private const long MaxScannedBytes = 1024 * 1024;

    private static readonly HashSet<string> BuildFolders = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules", ".vs" };
    private static readonly HashSet<string> DatabaseExtensions = new(StringComparer.OrdinalIgnoreCase) { ".db", ".sqlite", ".sqlite3", ".mdf", ".ldf" };
    private static readonly HashSet<string> SecretExtensions = new(StringComparer.OrdinalIgnoreCase) { ".json", ".config", ".cs", ".ts", ".js", ".yml", ".yaml", ".xml", ".env", ".pem", ".key", ".py", ".settings" };

    public IReadOnlyList<Finding> Scan(string root, IReadOnlyCollection<string> trackedFiles)
    {
        var findings = new List<Finding>();
        CheckDocuments(root, trackedFiles, findings);

        foreach (var group in trackedFiles.Select(f => (File: f, Folder: BuildFolderOf(f))).Where(x => x.Folder is not null).GroupBy(x => x.Folder!))
        {
            findings.Add(new(Severity.Uyari, "derleme-ciktisi", $"{group.Count()} dosya takip ediliyor, .gitignore'a eklenmeli", group.Key + "/"));
        }

        foreach (var file in trackedFiles.Where(f => BuildFolderOf(f) is null))
        {
            CheckFile(root, file, findings);
        }

        return findings.OrderByDescending(f => f.Severity).ThenBy(f => f.File, StringComparer.Ordinal).ThenBy(f => f.Line).ToList();
    }

    private static void CheckDocuments(string root, IReadOnlyCollection<string> files, List<Finding> findings)
    {
        bool HasRoot(string name) => files.Any(f => !f.Contains('/') && f.StartsWith(name, StringComparison.OrdinalIgnoreCase));

        var readme = files.FirstOrDefault(f => !f.Contains('/') && f.StartsWith("README", StringComparison.OrdinalIgnoreCase));
        if (readme is null)
        {
            findings.Add(new(Severity.Uyari, "readme", "README dosyası yok"));
        }
        else if (new FileInfo(Path.Combine(root, readme)) is { Exists: true, Length: < 200 })
        {
            findings.Add(new(Severity.Bilgi, "readme", "README çok kısa, kurulum ve kullanım bilgisi eklenebilir", readme));
        }

        if (!HasRoot(".gitignore")) findings.Add(new(Severity.Uyari, "gitignore", ".gitignore dosyası yok"));
        if (!HasRoot("LICENSE") && !HasRoot("LICENCE")) findings.Add(new(Severity.Bilgi, "lisans", "LICENSE dosyası yok"));
    }

    private static void CheckFile(string root, string file, List<Finding> findings)
    {
        var info = new FileInfo(Path.Combine(root, file));
        if (!info.Exists || info.LinkTarget is not null) return;

        var extension = Path.GetExtension(file);
        if (DatabaseExtensions.Contains(extension))
        {
            findings.Add(new(Severity.Hata, "veritabani", "Veritabanı dosyası takip ediliyor, kişisel veri içerebilir", file));
            return;
        }

        if (info.Length > LargeFileBytes)
        {
            findings.Add(new(Severity.Uyari, "buyuk-dosya", $"Dosya {info.Length / 1024 / 1024} MB", file));
        }

        if (info.Length > MaxScannedBytes || !SecretExtensions.Contains(extension)) return;

        foreach (var (line, kind) in SecretScanner.Scan(File.ReadAllText(info.FullName)))
        {
            findings.Add(new(Severity.Hata, "gizli-bilgi", $"Açıkta olabilir: {kind}", file, line));
        }
    }

    private static string? BuildFolderOf(string file)
    {
        var parts = file.Split('/');
        var index = Array.FindIndex(parts, 0, parts.Length - 1, BuildFolders.Contains);
        return index < 0 ? null : string.Join('/', parts.Take(index + 1));
    }
}
