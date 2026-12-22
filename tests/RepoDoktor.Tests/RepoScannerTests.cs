namespace RepoDoktor.Tests;

public sealed class RepoScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("repodoktor-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private IReadOnlyList<Finding> Scan(params (string Path, string Content)[] files)
    {
        foreach (var (path, content) in files)
        {
            var full = Path.Combine(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content);
        }
        return new RepoScanner().Scan(_root, files.Select(f => f.Path).ToArray());
    }

    private static readonly (string, string)[] Healthy =
        [("README.md", new string('a', 300)), (".gitignore", "bin/"), ("LICENSE", "MIT")];

    [Fact]
    public void SaglikliRepodaBulguYok() => Assert.Empty(Scan(Healthy));

    [Fact]
    public void EksikBelgeleriBildirir() =>
        Assert.Equal(["gitignore", "lisans", "readme"], Scan(("a.txt", "")).Select(f => f.Rule).Order());

    [Fact]
    public void DerlemeCiktisiniKlasorBasinaTekBulguYapar()
    {
        var finding = Assert.Single(Scan([.. Healthy, ("src/bin/a.dll", ""), ("src/bin/Debug/b.dll", "")]));
        Assert.Equal(("derleme-ciktisi", "src/bin/"), (finding.Rule, finding.File));
    }

    [Fact]
    public void BinAdliDosyayiKlasorSanmaz() => Assert.Empty(Scan([.. Healthy, ("tools/bin", "")]));

    [Fact]
    public void VeritabaniVeGizliBilgiHatadir()
    {
        var findings = Scan([.. Healthy, ("app.db", "x"), ("appsettings.json", "\"Password\"" + ": \"abc12345\"")]);
        Assert.Equal(["gizli-bilgi", "veritabani"], findings.Select(f => f.Rule).Order());
        Assert.All(findings, f => Assert.Equal(Severity.Hata, f.Severity));
    }

    [Fact]
    public void SilinmisDosyadaCokmez() =>
        Assert.DoesNotContain(new RepoScanner().Scan(_root, ["yok.json"]), f => f.File == "yok.json");
}
