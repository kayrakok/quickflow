# QuickFlow

**Tek kutu, sınırsız akış.** QuickFlow, Windows 10/11 için hızlı, yerel ve gizlilik odaklı bir evrensel yardımcıdır.
`Alt+Space` tuşlarına basın, yazın: hesaplayın, birim ve döviz çevirin, uygulama/dosya/pencere açın, not alın,
zamanlayıcı kurun, QR üretin, metni dönüştürün, pano geçmişinize ulaşın.

**[⬇ İndir: QuickFlow (kurulum veya taşınabilir ZIP)](https://github.com/kayrakok/quickflow/releases/latest)**

[English README](README.en.md) · [Kullanım kılavuzu](docs/KULLANIM.md) · [Değişiklik günlüğü](CHANGELOG.md)

## Öne çıkanlar

| Modül | Neler yapar |
|---|---|
| Evrensel başlatıcı | Uygulamalar (Başlat menüsü + Microsoft Store), açık pencereler, dosya ve klasörler; yazım hatasına dayanıklı bulanık arama; sık kullanılanı öne alan sıralama; özel komutlar ve takma adlar |
| Yapay zeka cevapları | Soru yazınca (`Plütonyumun atom numarası nedir`) kısa bir cevap gösterir: ChatGPT (kendi OpenAI API anahtarınızla) ya da bilgisayarınızdaki Ollama; isteğe bağlı, kapatılabilir |
| Akıllı hesap makinesi | Güvenli ayrıştırıcı (kod çalıştırmaz), yüzdeler (`250 + 18%`), fonksiyonlar, hex/binary, tarih farkı (`bugün + 45 gün`), kredi/KDV/bileşik faiz/indirim |
| Birim çevirici | 10 kategori: uzunluk, kütle, sıcaklık, alan, hacim, hız, veri, zaman, enerji, basınç |
| Döviz çevirici | Ücretsiz ECB referans kurları (Frankfurter, yedek open.er-api.com), yerel önbellek, çevrimdışı çalışma, her zaman tarih ve kaynak gösterimi; eski kur asla “canlı” gösterilmez |
| Pano yöneticisi | Metin/bağlantı/görüntü geçmişi, arama, sabitleme, filtreler, saklama süresi, hassas veri algılama, uygulama hariç tutma, tamamen kapatılabilir |
| Metin araçları | Harf düzeni, satır işlemleri, URL/Base64/HTML kodlama, MD5/SHA, JSON doğrulama, slug, UUID, metin karşılaştırma |
| QR Stüdyo | Metin, URL, Wi-Fi, e-posta, telefon/SMS; PNG dışa aktarma; boyut ve hata düzeltme seçenekleri |
| Hızlı notlar | Otomatik kaydetme, kategoriler, sabitleme, başlatıcıdan `not …` |
| Zamanlayıcı ve kronometre | Çoklu zamanlayıcı, hazır süreler, tur kaydı, bildirim ve ses |
| Dosya işlemleri | Bilgi, hash (MD5/SHA-1/SHA-256/SHA-512) ve doğrulama, klasörde göster, yol kopyala, önizlemeli toplu yeniden adlandırma (asla üzerine yazmaz, geri alınabilir) |

Koyu ve açık tema, Türkçe (varsayılan) ve İngilizce arayüz, klavyeyle tam kullanım, tek örnek çalışma ve sistem tepsisi.

## Örnek sorgular

```
250 / 5                 → = 50
100 usd try             → döviz karşılığı (kur tarihi ve kaynağıyla)
10 km mile              → 6,213712 mil
qr https://example.com  → QR önizlemesi, Enter ile görüntüyü kopyala
timer 15m               → 15 dakikalık zamanlayıcı
uuid                    → yeni UUID
hash hello              → SHA-256 (md5/sha1/sha512 de var)
json {"a":1}            → doğrula ve biçimlendir
not yeni fikir          → hızlı not
app chrome              → uygulamayı aç
file rapor.pdf          → dosyayı bul
```

## Kurulum

Gereksinim: 64 bit Windows 10 (1809) veya Windows 11. .NET kurulumu **gerekmez** (paket kendi çalışma zamanını içerir).

- **Uygulama:** `QuickFlow-<sürüm>-win-x64.exe` dosyasını indirip çalıştırın ve **Kur**'a basın. QuickFlow tek bir
  dosyadır ve kendini kurar: yönetici izni istemez, `%LOCALAPPDATA%\Programs\QuickFlow` klasörüne kopyalanır, Başlat
  menüsüne eklenir ve Windows açılınca arka planda başlar (Ayarlar'dan kapatılabilir). Yeni sürümü aynı şekilde
  çalıştırmak güncellemedir. Kaldırma Ayarlar → Uygulamalar'dan yapılır; verileriniz siz seçmedikçe silinmez.
  Sessiz: `QuickFlow-<sürüm>-win-x64.exe --install --silent`, `QuickFlow.exe --uninstall --silent [--remove-data]`.
- **Taşınabilir ZIP:** `QuickFlow-<sürüm>-win-x64-portable.zip` dosyasını açın ve `QuickFlow.exe`yi çalıştırın. Klasördeki
  `portable.txt` sayesinde tüm veriler yanındaki `Data` klasöründe tutulur.

İndirilen dosyaları `SHA256SUMS.txt` ile doğrulayabilirsiniz.

**Kod imzası ve Akıllı Uygulama Denetimi:** QuickFlow şimdilik kod imzalı değildir. Windows SmartScreen ilk çalıştırmada
uyarabilir (“Ek bilgi → Yine de çalıştır”). Windows 11'de **Akıllı Uygulama Denetimi** açıksa Windows imzasız ve henüz
tanımadığı programları itibarına göre engelleyebilir; bu durumda “Akıllı Uygulama Denetimi bu uygulamayı engelledi”
uyarısı çıkar. QuickFlow tek dosya olduğu için ya tamamen çalışır ya da bu uyarıyla hiç açılmaz; yarım açılıp çökmez.
Kalıcı çözüm kod imzasıdır; derleme betiği bir sertifika eklendiğinde dosyayı otomatik imzalar (`build/build.ps1`).

## Gizlilik ve güvenlik

- Tüm veriler yalnızca bu bilgisayarda (`%LOCALAPPDATA%\QuickFlow` ya da taşınabilir modda `Data`) saklanır.
- Telemetri, analiz, hesap veya bulut senkronizasyonu yoktur. İnternete yalnızca döviz kurlarını indirmek için çıkılır
  (Ayarlar'dan kapatılabilir); hiçbir kullanıcı verisi gönderilmez. Tek istisna yapay zeka cevaplarıdır: ChatGPT API
  anahtarı kaydederseniz başlatıcıya yazdığınız **sorular** cevaplanmak üzere OpenAI'ye gönderilir (anahtar Windows
  hesabınıza özel şifrelenir). Ollama kullanıldığında sorular bilgisayarınızdan çıkmaz. Ayarlar → Yapay zeka'dan kapatılabilir.
- Pano geçmişi parola benzeri metinleri, kart numaralarını (Luhn), IBAN, TC kimlik no, JWT/API anahtarlarını, özel
  anahtarları ve tek kullanımlık kodları kaydetmez; parola yöneticilerinden kopyalananları ve “izlenmesin” işaretli
  içerikleri atlar.
- Yazdıklarınız hiçbir zaman kod olarak çalıştırılmaz. Başlatıcı yalnızca bilinen eylem türlerini (izin listesi)
  yürütür; web adreslerinde yalnızca `http`, `https` ve `mailto` açılır; sistem komutları sabit argümanlarla çalışır
  ve yıkıcı olanlar onay ister.
- Veritabanı sorguları parametrelidir; dosya işlemleri yol geçişine karşı korunur ve onaysız silme/üzerine yazma yapılmaz.
- Günlük dosyalarına kopyaladığınız ya da yazdığınız içerik yazılmaz.

## Kaynaktan derleme

Gereksinim: .NET 10 SDK. Windows'ta veya Linux/macOS'ta (Windows hedefli çapraz derleme) çalışır.

```bash
dotnet test --project tests/QuickFlow.Tests          # platformdan bağımsız testler
dotnet test --project tests/QuickFlow.WindowsTests   # yalnızca Windows
build/build.sh            # Linux/macOS: dist/ altında tek dosyalık uygulama, taşınabilir ZIP, SHA256SUMS
pwsh build/build.ps1      # Windows
```

Ayrı bir kurulum programı yoktur: `QuickFlow.exe` kurulum klasörü dışından açılınca kendini kurmayı önerir. Geliştirme
sırasında bunu atlamak ve yalıtılmış bir veri klasörü kullanmak için: `QuickFlow.exe --data-dir C:\temp\qf`.

## Proje yapısı

```
src/QuickFlow.Core   Platformdan bağımsız mantık: komut motoru, sağlayıcılar, hesap, birim, döviz, metin, QR, zamanlayıcı, dosya, ayarlar, yerelleştirme
src/QuickFlow.Data   SQLite (pano, notlar, kullanım, kur önbelleği), yedekleme/geri yükleme
src/QuickFlow.App    WPF uygulaması (MVVM): başlatıcı, Stüdyo sayfaları, kısayol, pano izleyici, tepsi
tests/               xUnit testleri (Core/Data platformdan bağımsız; WindowsTests yalnızca Windows)
build/               Derleme betikleri ve simge üreticisi
```

## Lisans

MIT — bkz. [LICENSE](LICENSE). Katkı için [CONTRIBUTING.md](CONTRIBUTING.md).

## Diğer uygulamalarım

**[FileTrace](https://github.com/kayrakok/FileTrace)**: Windows için dosya hareket geçmişi. Kaybolan dosyayı eski adıyla veya klasörüyle bulun. [⬇ İndir](https://github.com/kayrakok/FileTrace/releases/latest)

**[ANSWER](https://github.com/kayrakok/ANSWER)**: Belgelerinize Türkçe veya İngilizce soru sorun, kaynaklı cevap alın. Tamamen yerel. [⬇ İndir](https://github.com/kayrakok/ANSWER/releases/latest)
