# Mino Island · Samur Koyu

6–8 yaş için çevrimdışı, reklamsız ve hesapsız bir birleştirme oyunu. Şu an iki görevlik, tarayıcıda çalışan bir demo var.

## Projeyi çek ve oyna

```bash
gh repo clone metinemredonmez/mino-game
```

`OYNA.html` dosyasına çift tıkla. İnternet, hesap ya da kurulum gerekmez. Oynanış anlatımı [BASLA.txt](BASLA.txt) içinde.

## Klasörler

| Yer | İçerik |
| --- | --- |
| `OYNA.html` | Tek dosyalık oynanabilir demo. `build.cjs` üretir, elle düzenleme. |
| `Mino-Island-MVP-Plani.pdf` | MVP planı |
| `01-Arastirma/` | Oyun analizi ve demo kararları |
| `02-Gorseller/` | Tam çözünürlüklü PNG görseller |
| `03-Demo/web/` | Tarayıcı demosunun kaynağı |
| `03-Demo/test/` | Uçtan uca test |

## Geliştir

Node.js gerekir. Komutları depo klasöründe çalıştır.

1. `03-Demo/web` altındaki dosyaları değiştir ve `index.html` dosyasını tarayıcıda açıp dene.
2. Tek dosyalık sürümü yeniden üret:

```bash
node 03-Demo/build.cjs
```

## Test et

İlk seferde Playwright'ı ve Chromium'u kur:

```bash
npm install --prefix 03-Demo --no-save playwright
```

```bash
npx --prefix 03-Demo playwright install chromium
```

Testi çalıştır. Dört ekran için de `PASS` yazmalı:

```bash
node 03-Demo/test/flow.cjs
```

`OYNA.html` yerine kaynağı sınamak için:

```bash
SOURCE=1 node 03-Demo/test/flow.cjs
```

## Ortam değişkenleri

Oyun için `.env`, sertifika ya da anahtar gerekmez. Teste özel isteğe bağlı değişkenler `.env.example` içinde.

## Unity projesi

Unity 6 sürümü henüz editörde açılıp derlenmediği için `main` içinde değil, `unity-projesi` branch'inde duruyor:

```bash
git switch unity-projesi
```

Kurulumu o branch'teki `03-Demo/UnityProject/README.md` anlatır.
