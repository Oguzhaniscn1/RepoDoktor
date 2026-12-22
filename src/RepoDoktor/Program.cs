using System.ComponentModel;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using RepoDoktor;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args.Contains("--yardim") || args.Contains("--help") || args.Contains("-h"))
{
    Console.WriteLine("""
        Kullanım: repodoktor [klasör] [--json]

          klasör    Taranacak git reposu (varsayılan: bulunduğun klasör)
          --json    Sonucu JSON olarak yazar

        Çıkış kodu: 0 temiz, 1 hata bulundu, 2 repo okunamadı
        """);
    return 0;
}

var unknown = args.FirstOrDefault(a => a.StartsWith('-') && a != "--json");
var folders = args.Where(a => !a.StartsWith('-')).ToArray();
if (unknown is not null || folders.Length > 1)
{
    Console.Error.WriteLine($"Geçersiz kullanım{(unknown is null ? "" : $": {unknown}")}. Yardım için: repodoktor --yardim");
    return 2;
}

var folder = Path.GetFullPath(folders.FirstOrDefault() ?? ".");
if (!Directory.Exists(folder))
{
    Console.Error.WriteLine($"Klasör bulunamadı: {folder}");
    return 2;
}

IReadOnlyList<Finding> findings;
try
{
    var (root, files) = GitFiles.Read(folder);
    findings = new RepoScanner().Scan(root, files);
}
catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Repo okunamadı. {ex.Message}");
    return 2;
}

if (args.Contains("--json"))
{
    Console.WriteLine(JsonSerializer.Serialize(findings, new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    }));
}
else
{
    foreach (var f in findings)
    {
        var (label, color) = f.Severity switch
        {
            Severity.Hata => ("HATA ", ConsoleColor.Red),
            Severity.Uyari => ("UYARI", ConsoleColor.Yellow),
            _ => ("BİLGİ", ConsoleColor.Cyan)
        };
        Console.ForegroundColor = color;
        Console.Write(label);
        Console.ResetColor();
        Console.WriteLine($"  {(f.File is null ? "" : f.File + (f.Line is null ? "" : $":{f.Line}") + "  ")}{f.Message}");
    }

    int Count(Severity s) => findings.Count(f => f.Severity == s);
    Console.WriteLine(findings.Count == 0
        ? "Repo sağlıklı görünüyor."
        : $"\n{Count(Severity.Hata)} hata, {Count(Severity.Uyari)} uyarı, {Count(Severity.Bilgi)} bilgi");
}

return findings.Any(f => f.Severity == Severity.Hata) ? 1 : 0;
