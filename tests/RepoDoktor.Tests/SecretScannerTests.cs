namespace RepoDoktor.Tests;

public class SecretScannerTests
{
    // Örnekler parçalı yazılır, böylece araç kendi testlerini gizli bilgi sanmaz.
    [Theory]
    [InlineData("\"SecurityKey\"" + ": \"cokgizlibiranahtar\"")]
    [InlineData("\"Password\"" + " : \"abc12345\"")]
    [InlineData("Server=.;User ID=sa;Pass" + "word=1234;")]
    [InlineData("-----BEGIN RSA " + "PRIVATE KEY-----")]
    [InlineData("AKIA" + "ABCDEFGHIJKLMNOP")]
    public void GizliBilgiyiBulur(string line) => Assert.Single(SecretScanner.Scan(line));

    [Theory]
    [InlineData("\"SecurityKey\": \"\"")]
    [InlineData("\"Password\": \"***\"")]
    [InlineData("\"Password\": \"${DB_PASSWORD}\"")]
    [InlineData("\"ApiKey\": \"YOUR_API_KEY\"")]
    [InlineData("Server=.;Database=Test;Trusted_Connection=true")]
    [InlineData("public string Password { get; set; }")]
    public void ZararsizSatiriGecer(string line) => Assert.Empty(SecretScanner.Scan(line));

    [Fact]
    public void SatirNumarasiniVerirAmaDegeriGostermez()
    {
        var result = Assert.Single(SecretScanner.Scan("{\n  \"Password\"" + ": \"abc12345\"\n}"));
        Assert.Equal(2, result.Line);
        Assert.DoesNotContain("abc12345", result.Kind);
    }
}
