# Mino Island · Samur Koyu

Unity 6 için düzenlenebilir, tek oyunculu 3D oyun projesi. Oyun iki kısa görev içeriyor. Kullanıcı hesabı, çevrimiçi servis, reklam veya mağaza bağlantısı yok. Modeller, kıyı, oyuncaklar ve kısa sesler çalışma anında C# ile üretiliyor.

## Oyunu aç

1. Unity Hub içinde **Add → Add project from disk** ile bu klasörü seç. Doğru klasörde `Assets`, `Packages` ve `ProjectSettings` birlikte bulunur.
2. Proje `6000.3.10f1` sürümünü hedefliyor. Unity 6.3 LTS kullan. Daha yeni bir yama sürümüyle açacaksan önce projenin kopyasını al.
3. Project panelinde `Assets/Mino/Scenes/SamurKoyu.unity` sahnesini aç. **Game** sekmesinde 16:9 veya 4:3 yatay görünümü seç. **Play** düğmesine bas.
4. Sahne başlangıçta yalnızca **Mino Island** nesnesini içerir. Kamera, sahil, ışık ve karakterler Play ile oluşturulur. Unity çalışma zamanı bunları oluştururken kısa süre bekle.

Yerleşik render hattını ve Input Manager girişini koru. Yeni bir URP projesine yalnızca Assets klasörünü taşımak malzemeleri değiştirebilir. Dokunma çalışmıyorsa Player Settings içindeki **Active Input Handling** ayarını **Input Manager (Old)** veya **Both** yapıp editörü yeniden başlat.

## Oynanış

- İki dala sırayla dokun veya birini diğerine sürükle. Başka iki dalla da aynı işlemi yap. İki tahtayı birleştirerek sal üret. Uyumsuz parçalar kaybolmaz.
- Salı Mino'ya sürükle veya kayadaki Mino'ya dokun. Mino kıyıya ulaşınca bir çatı ve üç konumdan birini seç. Albümde ilk damga açılır.
- **Köprüyü onar** düğmesiyle ikinci göreve geç. Sudaki dala dokun. Mino dalı getirdikten sonra boşluğa dokun veya dalı boşluğa sürükle. Çiçekler açılır ve ikinci damgayı kazanırsın.
- Bahçe ve yuva arasında gidip gelebilir, çatıyı değiştirebilir, albümü açabilir ve Mino'ya dokunarak onu zıplatabilirsin. Ayarlar menüsünde sesi kapatabilir veya onay vererek baştan başlayabilirsin.

## Kodun yerleşimi

| Dosya | Sorumluluk |
| --- | --- |
| `Assets/Mino/Scripts/IslandState.cs` | Birleştirme, görev sırası ve geçerli kayıt kuralları. Unity bağımlılığı yok. |
| `Assets/Mino/Scripts/MinoGame.cs` | Kamera, konumlar, dokunma, fare ve görev animasyonları. |
| `Assets/Mino/Scripts/CoveHud.cs` | Aynı sınıfın diğer bölümü. Türkçe düğmeler, albüm, dokunma alanları ve görsel ipuçları. |
| `Assets/Mino/Scripts/CoveArt.cs` | Parametrik 3D modeller, ortak malzeme, Mino'nun tepkileri ve çevre hareketleri. |
| `Assets/Mino/Scripts/IslandSave.cs` | Sürümlü yerel kayıt, geçici dosya ve önceki geçerli kayıt. |
| `Assets/Mino/Scripts/IslandSound.cs` | Cihazda üretilen beş kısa ses. |
| `Assets/Mino/Editor/IslandRuleChecks.cs` | Menüden çalıştırılan oyun kuralı testleri. |

İlerleme, tamamlanan hamleden sonra animasyon başlamadan önce `Application.persistentDataPath/mino-v1.json` dosyasına kaydedilir. `.tmp` yazma işleminin ara dosyası, `.bak` önceki geçerli kayıttır. Ana dosya okunamadığında uygulama bunları sırayla dener. Cihazda yazma izni yoksa ekranda uyarı çıkar. Oyun bellekte devam eder. Yeniden açılışta Mino son görev aşamasına döner. Bahçeye yapılan geçici ziyaretler kaydedilmez.

## Testler ve kalan işler

Editör menüsünde **Mino Island → Kuralları test et** komutunu çalıştır. Console'da 288 oyun akışının geçtiğini doğrula. Test, dört dalın tüm sıralamalarını, iki tahta sırasını, iki çatıyı ve üç yer seçimini dener. Geçersiz hamleler ve bozuk kayıt örnekleri de kontrol edilir.

Hazırlık sırasında bağımsız C# kural testleri geçti. Çalışma zamanı kaynakları Roslyn ile UnityEngine 2021.3.33 API referanslarına karşı derlendi. Yedi ekran boyutunda 84 etkileşim akışı simüle edildi. Yerel dosya sistemi üzerinde 18 kayıt kontrolü uygulandı. Simülasyonda kamera, giriş ve Unity çağrıları taklit edildi. Kayıt testinde Unity JsonUtility yerine System.Text.Json kullanıldı. Bu iki harici deneme düzeneği projeye dahil edilmedi.

**Unity 6 editöründe ve fiziksel cihazlarda henüz çalıştırılmadı.** İlk gerçek denemede şunları doğrula.

- iPhone, Android telefon ve 4:3 tablette düğmelerin kesilmediğini ve hem sürüklemenin hem çift seçimin çalıştığını kontrol et.
- İlk birleştirmeden ve salı gönderdikten sonra uygulamayı kapatıp aç. Parça sayısı ve albüm durumunu kontrol et. Köprüyü tamamladıktan sonra aynı testi tekrarla.
- Ekran sesleri kapalıyken ve yetişkin yönlendirmesi olmadan çocukların ikinci çifti kendilerinin birleştirip birleştirmediğini gözlemle.
- Android veya iOS derlemesi için ilgili Unity Hub derleme modülünü yükle. **File → Build Profiles** üzerinden platformu seç ve sahne listesindeki **SamurKoyu** kaydını doğrula. Cihaza dağıtmadan önce örnek paket kimliğini değiştir. iOS imzası ve Xcode projesi, Android imza anahtarı ve kurulum paketleri bu kaynak teslimine dahil değildir.

Bu erken sürümde ortak bahçe, arkadaş bağlantısı, bulut senkronizasyonu ve ödeme yok. İlk hedef, çocukların salı kendiliğinden yapıp kullanabildiğini ve Mino ile ikinci göreve devam etmek istediklerini görmek.
