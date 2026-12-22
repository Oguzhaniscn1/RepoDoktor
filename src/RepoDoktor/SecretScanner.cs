using System.Text.RegularExpressions;

namespace RepoDoktor;

/// <summary>Bir metinde açıkta kalmış olabilecek gizli bilgileri arar. Bulduğu değeri asla döndürmez.</summary>
public static partial class SecretScanner
{
    public static IEnumerable<(int Line, string Kind)> Scan(string text)
    {
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (Match(lines[i]) is { } kind)
            {
                yield return (i + 1, kind);
            }
        }
    }

    private static string? Match(string line)
    {
        if (PrivateKey().IsMatch(line)) return "özel anahtar";
        if (GitHubToken().IsMatch(line)) return "GitHub token'ı";
        if (AwsKey().IsMatch(line)) return "AWS erişim anahtarı";

        var setting = JsonSetting().Match(line);
        if (setting.Success && !IsPlaceholder(setting.Groups["value"].Value))
        {
            return $"\"{setting.Groups["name"].Value}\" değeri";
        }

        var connection = ConnectionString().Match(line);
        return connection.Success && !IsPlaceholder(connection.Groups["value"].Value)
            ? "bağlantı cümlesinde parola"
            : null;
    }

    private static bool IsPlaceholder(string value) => value.Trim().Length < 4 || Placeholder().IsMatch(value);

    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----")]
    private static partial Regex PrivateKey();

    [GeneratedRegex(@"\b(gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{50,})")]
    private static partial Regex GitHubToken();

    [GeneratedRegex(@"\bAKIA[0-9A-Z]{16}\b")]
    private static partial Regex AwsKey();

    [GeneratedRegex(@"""(?<name>[A-Za-z_]*(?:password|secret|secretkey|securitykey|apikey|api_key|accesstoken))""\s*:\s*""(?<value>[^""]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex JsonSetting();

    [GeneratedRegex(@"(?:server|data source|host)\s*=.*?(?:password|pwd)\s*=\s*(?<value>[^;""'&<]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ConnectionString();

    [GeneratedRegex(@"^\s*(\*+|x{3,}|<.*>|\$\{.*\}|\{\{.*\}\}|.*(your[_-]|kendi_|changeme|placeholder|example).*)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Placeholder();
}
