# RepoDoktor

Git repolarını sık yapılan hatalara karşı tarayan küçük bir komut satırı aracı. Kendi eski repolarımda açıkta kalmış anahtarlar ve gereksiz dosyalar çıkınca ortaya çıktı.

## Ne bulur?

| Seviye | Kontrol |
|---|---|
| Hata | Açıkta kalmış parola, API anahtarı, token ve özel anahtarlar |
| Hata | Repoya eklenmiş veritabanı dosyaları |
| Uyarı | Takip edilen `bin`, `obj`, `node_modules` ve `.vs` klasörleri |
| Uyarı | Eksik README veya `.gitignore`, 5 MB'tan büyük dosyalar |
| Bilgi | Çok kısa README, eksik LICENSE |

Bulduğu gizli değeri ekrana yazmaz, yalnızca yerini gösterir. Hiçbir dosyayı değiştirmez.

## Örnek

```text
HATA   appsettings.json:6  Açıkta olabilir: "SecurityKey" değeri
HATA   auth.db  Veritabanı dosyası takip ediliyor, kişisel veri içerebilir
UYARI  bin/  50 dosya takip ediliyor, .gitignore'a eklenmeli

2 hata, 1 uyarı, 0 bilgi
```

## Kurulum

.NET 8 SDK veya daha yenisi ve git gerekir.

```bash
git clone https://github.com/Oguzhaniscn1/RepoDoktor.git
cd RepoDoktor
dotnet pack src/RepoDoktor -o nupkg
dotnet tool install --global RepoDoktor --add-source ./nupkg
```

## Kullanım

```bash
repodoktor                 # bulunduğun repo
repodoktor ~/projeler/api  # başka bir repo
repodoktor --json          # JSON çıktısı
```

Çıkış kodu temiz repoda `0`, hata bulunduğunda `1`, repo okunamadığında `2` olur. Bu sayede CI adımı olarak da kullanılabilir.

## Sınırları

Yalnızca dosyaların şu anki hâlini tarar, git geçmişine bakmaz. Gizli bilgi kontrolü desenlere dayanır, her sızıntıyı yakalayacağı garanti değildir.

## Test

```bash
dotnet test
```
