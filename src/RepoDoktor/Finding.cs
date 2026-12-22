namespace RepoDoktor;

public enum Severity { Bilgi, Uyari, Hata }

public sealed record Finding(Severity Severity, string Rule, string Message, string? File = null, int? Line = null);
