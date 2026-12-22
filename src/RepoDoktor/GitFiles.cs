using System.Diagnostics;
using System.Text;

namespace RepoDoktor;

public static class GitFiles
{
    /// <summary>Klasörün bulunduğu reponun kökünü ve takip edilen dosyalarını döndürür.</summary>
    public static (string Root, IReadOnlyList<string> Files) Read(string folder)
    {
        var root = Run(folder, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var files = Run(root, "ls-files", "-z").Split('\0', StringSplitOptions.RemoveEmptyEntries);
        return (root, files);
    }

    private static string Run(string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("git başlatılamadı.");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : throw new InvalidOperationException($"git hatası: {error.Result.Trim()}");
    }
}
