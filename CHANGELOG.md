# Değişiklik günlüğü / Changelog

Biçim [Keep a Changelog](https://keepachangelog.com/) esas alınır; sürümler [SemVer](https://semver.org/) izler.

## [1.2.0] — 2026-12-09

### Değişenler / Changed
- QuickFlow artık tek bir dosya: `QuickFlow-1.2.0-win-x64.exe`. İndirip çalıştırınca kendini kurar (yönetici izni
  gerekmez), yeni sürümü çalıştırmak günceller, Ayarlar → Uygulamalar'dan kaldırma da uygulamanın kendisiyle yapılır.
  Ayrı kurulum ve kaldırma programı (NSIS) yoktur. / QuickFlow is now a single file, `QuickFlow-1.2.0-win-x64.exe`.
  Run it to install it (no admin rights); running a newer version updates it, and uninstalling from Settings → Apps is
  done by the app itself. There is no separate setup or uninstall program (NSIS) any more.

### Düzeltilenler / Fixed
- Akıllı Uygulama Denetimi açık bilgisayarlarda QuickFlow kurulduktan sonra açılmıyordu: Windows `QuickFlow.dll`
  dosyasını engelliyor ve uygulama sessizce kapanıyordu. Artık ayrı DLL dosyası yok; uygulama ya tamamen çalışır ya da
  Windows'un açık bir uyarısıyla engellenir. Kaldırıcının engellenmesi sorunu da ayrı kaldırıcı olmadığı için ortadan
  kalktı. / With Smart App Control on, QuickFlow did not open after installing: Windows blocked `QuickFlow.dll` and the
  app closed silently. There are no separate DLLs any more: the app either runs completely or Windows blocks it with a
  clear message. The blocked uninstaller is gone too, since there is no separate uninstaller.

### Bilinen sınırlama / Known limitation
- Dosyalar henüz kod imzalı değildir. Akıllı Uygulama Denetimi açıksa Windows tanımadığı imzasız programları itibarına
  göre engelleyebilir. Derleme, bir kod imzalama sertifikası eklendiğinde dosyayı otomatik imzalar. / The files are not
  code-signed yet. With Smart App Control on, Windows may block unsigned programs it does not know yet. The build signs
  the exe automatically once a code-signing certificate is added.

## [1.1.1] — 2026-12-08

### Düzeltilenler / Fixed
- Kaldırıcı artık geçici klasöre kopyalanmadan kurulum klasöründe çalışır ve klasörü tamamen siler.
  / The uninstaller now runs in place instead of from a temporary copy, and removes the whole folder.

### Bilinen sorun / Known issue
- Akıllı Uygulama Denetimi (Smart App Control) açıksa Windows imzasız kaldırıcıyı engelleyebilir. Bu durumda QuickFlow'u
  sistem tepsisinden kapatıp `%LOCALAPPDATA%\Programs\QuickFlow` klasörünü silin.
  / With Smart App Control on, Windows may block the unsigned uninstaller. Quit QuickFlow from the tray and delete
  `%LOCALAPPDATA%\Programs\QuickFlow`.
- Ayarlar → Yapay zeka'da API anahtarı satırının açıklaması dar bir sütuna sıkışıyordu. / The API key row in
  Settings → AI squeezed its description into a narrow column.

## [1.1.0] — 2026-12-08

### Eklenenler / Added
- Yapay zeka cevapları: başlatıcıya bir soru yazınca (ör. “Plütonyum elementinin atom numarası nedir”) önce “Yapay zeka
  cevabı hazırlanıyor...”, ardından kısa cevap gösterilir. ChatGPT (OpenAI API anahtarı, şifreli saklanır) veya yerel
  Ollama; Ayarlar → Yapay zeka. / AI answers: type a question in the launcher and get a short answer from ChatGPT (your
  OpenAI API key, stored encrypted) or a local Ollama model; Settings → AI.
- İlk açılışta `Alt+Space` kısayolunu değiştirmek isteyip istemediğiniz sorulur. / The first start asks whether you want
  to change the `Alt+Space` shortcut.

### Değişenler / Changed
- Windows ile başlarken hiçbir pencere açılmaz, QuickFlow yalnızca arka planda çalışır (ilk açılış soruları da
  bekletilir). / When started with Windows no window is shown at all, not even the first-run questions.

### Düzeltilenler / Fixed
- Başlatıcı ölçeklendirmeli (ör. %125) ekranlarda sağa kaymış açılıyordu; artık ekranın tam ortasında açılır ve
  sonuçlar büyüdükçe ekrandan taşmaz. / The launcher opened off-centre on scaled displays (e.g. 125%); it is now centred
  and never grows off the screen.

## [1.0.1] — 2026-12-08

### Düzeltilenler / Fixed
- Windows 11'de başlatıcının etrafında görünen ince, köşeli pencere çerçevesi kaldırıldı. / Removed the thin square window frame drawn around the launcher on Windows 11.

## [1.0.0] — 2026-12-08

İlk sürüm. / First release.

### Eklenenler / Added
- Evrensel başlatıcı (varsayılan `Alt+Space`): uygulamalar, Microsoft Store uygulamaları, açık pencereler, dosya ve
  klasörler; yazım hatasına dayanıklı bulanık arama; kullanım sıklığına göre sıralama; özel komutlar ve takma adlar;
  kısayol çakışmasında boştaki alternatifler.
- Akıllı hesap makinesi: güvenli ayrıştırıcı, yüzdeler, fonksiyonlar, hex/binary, tarih hesapları, kredi/KDV/bileşik
  faiz/indirim/değişim.
- 10 kategorili birim çevirici.
- Döviz çevirici: ECB referans kurları (Frankfurter, yedek open.er-api.com), yerel önbellek, çevrimdışı çalışma,
  tarih/kaynak gösterimi ve “güncel değil” uyarısı.
- Pano yöneticisi: metin/bağlantı/görüntü geçmişi, arama, sabitleme, filtreler, saklama süresi, hassas veri algılama,
  uygulama hariç tutma.
- Metin araçları, metin karşılaştırma, QR Stüdyo, hızlı notlar, zamanlayıcı ve kronometre, dosya bilgisi/hash ve
  önizlemeli toplu yeniden adlandırma (geri alınabilir).
- Koyu/açık tema, Türkçe/İngilizce arayüz, ayarlar, yedekleme ve geri yükleme, taşınabilir mod.
- Kullanıcı başına kurulum programı (NSIS), taşınabilir ZIP, SHA-256 sağlama toplamları.
