# YMH219-Chatbot — LLM ile Sohbet Botu

Bilgisayarda yerel olarak çalışan bir büyük dil modeline (LLM) bağlanıp kullanıcıyla sohbet eden
bir **C# Windows Forms** uygulaması. Model, ücretsiz ve açık kaynaklı **Ollama** aracı üzerinden
çalışır; internet bağlantısı, hesap veya API anahtarı gerekmez.

Uygulama her istekte konuşma geçmişini de modele gönderir; böylece bot önceki mesajları hatırlar
(bağlamı korur). Sohbet mantığının tamamı `ChatServisi` sınıfındadır; form yalnızca kullanıcıyla ilgilenir.

> YMH 219 Nesne Tabanlı Programlama — Ek Uygulama Ödevi (Chatbot with LLMs)

**Öğrenci:** Beray Akar — **Öğrenci No:** 250541019

## Ekran Görüntüleri

**Bağlamın korunması:** "Ders asistanı" rolündeki bot, ilk mesajda söylenen adı ve dersi son soruda hatırlıyor.

![Sohbet](screenshots/sohbet.png)

**Servise erişilemediğinde:** Ollama kapalıyken anlaşılır bir uyarı çıkıyor; uygulama çökmüyor ve
gönderilemeyen mesaj tekrar denenebilsin diye kutuya geri konuyor.

![Hata mesajı](screenshots/hata.png)

**Sistem talimatı (rol):** Botun nasıl davranacağını belirleyen talimat görüntülenip düzenlenebiliyor.

![Sistem talimatı](screenshots/talimat.png)

> Hata ekran görüntüsünde Ollama'yı kapatmak yerine uygulama `--api http://127.0.0.1:9`
> (kapalı bir adres) ile başlatıldı; Ollama gerçekten kapalıyken de aynı uyarı çıkar.

## Model Tercihi: Yerel (Ollama)

| | |
|---|---|
| Araç | [Ollama](https://ollama.com) (ücretsiz, açık kaynak) |
| Varsayılan model | `qwen2.5:3b` (Alibaba Qwen 2.5, 3 milyar parametre, ~1,9 GB, Türkçe destekli) |
| Adres | `http://localhost:11434` |
| Kullanılan uç noktalar | `POST /api/chat` (sohbet), `GET /api/tags` (indirilmiş modellerin listesi) |

**Neden yerel model?**
- Ücretsiz ve sınırsız; günlük istek kotası yok.
- **API anahtarı yok**, bu yüzden depoya yanlışlıkla gizli bilgi girme riski de yok.
- Projeyi klonlayan herkes aynı modeli indirerek uygulamayı hemen çalıştırabilir.
- Veriler bilgisayardan dışarı çıkmaz.

## Kullanılan Teknolojiler

- C# / .NET 10 (LTS), Windows Forms
- `HttpClient` ile JSON gövdeli **POST** istekleri (`PostAsJsonAsync`)
- `async` / `await` ve `CancellationToken` (iptal ve zaman aşımı)
- `System.Text.Json` ile serileştirme/çözümleme (istek, yanıt ve sohbet dosyası)
- `List<Mesaj>` ile konuşma geçmişi (bağlam yönetimi)

**NuGet paketi kullanılmadı;** `HttpClient` ve `System.Text.Json` .NET'in içinde geliyor.

## Kurulum ve Çalıştırma

1. **Ollama'yı kurun** (bir kez):
   ```powershell
   winget install --id Ollama.Ollama -e
   ```
   veya <https://ollama.com/download> adresinden indirin. Kurulumdan sonra Ollama arka planda çalışır.
2. **Modeli indirin** (bir kez, ~1,9 GB):
   ```powershell
   ollama pull qwen2.5:3b
   ```
3. **Projeyi açın:** `Chatbot.sln` dosyasını Visual Studio 2026 ile açıp **F5** ile çalıştırın.
   Komut satırından:
   ```powershell
   dotnet run --project Chatbot
   ```

**Gereksinimler:** Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download), Ollama,
(isteğe bağlı) Visual Studio 2026. İnternet yalnızca Ollama ve modeli indirirken gerekir.

İsteğe bağlı komut satırı argümanları:

| Argüman | Açıklama |
|---|---|
| `--model <ad>` | Başlangıç modeli (ör. `--model qwen2.5:7b`) |
| `--api <adres>` | Ollama adresi (varsayılan `http://localhost:11434`) |
| `--ac <dosya.json>` | Kaydedilmiş bir sohbeti açılışta yükler |

## Temel Özellikler

### Sohbet
- Mesaj yazıp **Enter** (veya Gönder) ile gönderme; **Shift+Enter** yeni satır açar.
- Mesajlar balonlar hâlinde gösterilir: kullanıcı sağda (mavi), bot solda (beyaz); her balonda saat yazar.
  Balona sağ tıklayıp metin kopyalanabilir.
- Yanıt beklenirken "Yazıyor…" balonu, durum çubuğunda geçen süre ve **İptal** butonu görünür;
  form donmaz (async/await).
- Durum çubuğunda yanıt süresi, geçmişteki mesaj sayısı ve Ollama adresi gösterilir.

### Bağlamın korunması
- Bütün mesajlar `KonusmaGecmisi` sınıfındaki bir `List<Mesaj>` içinde tutulur.
- Her istekte **sistem talimatı + son 20 mesaj** modele gönderilir (küçük modellerin bağlam penceresi
  sınırlı olduğu için en eski mesajlar istekten çıkarılır; ekrandaki geçmiş silinmez).

### İsteğe bağlı geliştirmeler (dördü de yapıldı)
| Föydeki madde | Uygulamada |
|---|---|
| Bota sistem talimatı/rolü verme | Üstteki **Rol** listesi: *Genel asistan*, *Ders asistanı (NTP dersi)*, *C# kod yardımcısı* veya **✎ Talimat** ile kendi talimatınız |
| Sohbet geçmişini dosyaya kaydetme/okuma | **💾 Kaydet**: `.json` (tekrar açılabilir) veya `.txt` (okunabilir metin). **📂 Aç**: `.json` sohbeti model ve rolüyle birlikte geri yükler |
| Kullanılacak modeli seçme | **Model** listesi Ollama'daki indirilmiş modellerle (`/api/tags`) doldurulur; ⟳ listeyi yeniler |
| Geçmişi temizleme komutu | **🗑 Geçmişi Temizle** butonu (onay sorar) veya mesaj kutusuna `/temizle` yazmak |

### Hata yönetimi
Bütün hatalar `ChatHatasi` sınıfında toplanır; arayüz hatanın türüne göre mesaj gösterir ve **uygulama çökmez.**

| Durum | Kullanıcının gördüğü |
|---|---|
| Ollama kapalı / adrese ulaşılamıyor | "Servise ulaşılamadı" uyarısı ve ne yapılacağı |
| Model indirilmemiş | "'x' modeli bulunamadı. İndirmek için: ollama pull x" |
| Model 120 saniyede yanıt vermedi | "Zaman aşımı" uyarısı |
| Kullanıcı İptal'e bastı | Durum çubuğunda "İstek iptal edildi" |
| Servis hata döndürdü / anlaşılamayan yanıt | "Servis hatası" ve ayrıntı |
| Bozuk veya başka bir uygulamaya ait sohbet dosyası | "Sohbet açılamadı" ve neden |

Hata olduğunda yanıtsız kalan mesaj geçmişten geri alınır ve metni mesaj kutusuna geri konur;
böylece bir sonraki istekte model aynı soruyu iki kez görmez.

## Proje Yapısı ve Sınıf Tasarımı

```
Chatbot/
├── Modeller/
│   ├── Mesaj.cs              # Tek mesaj: Rol (Sistem/Kullanici/Asistan), İçerik, Zaman
│   ├── KonusmaGecmisi.cs     # List<Mesaj>, sistem talimatı, modele gidecek bağlamı hazırlama
│   └── BotRolu.cs            # Hazır roller (record): ad + sistem talimatı
├── Servisler/
│   ├── ChatServisi.cs        # Sohbet mantığı: POST /api/chat, JSON, async, model listesi
│   ├── ChatHatasi.cs         # Hata türleri (enum) + tek özel exception sınıfı
│   └── SohbetDosyasi.cs      # Sohbeti .json/.txt olarak kaydetme ve .json'dan okuma
├── Arayuz/
│   ├── MesajBalonu.cs        # Kendi çizdiği konuşma balonu (Control'den türetilmiş)
│   └── TalimatForm.cs        # Sistem talimatını düzenleme penceresi
├── AnaForm.cs                # Pencere: yalnızca kullanıcı etkileşimi
└── Program.cs
```

- **Kapsülleme:** HTTP ve JSON ayrıntıları yalnızca `ChatServisi`'nin içinde (`private` kayıtlar/sınıflar).
  Form sadece `GonderAsync(metin)` çağırır ve dönen `Mesaj`'ı gösterir. Geçmiş listesi dışarıya
  `IReadOnlyList<Mesaj>` olarak açılır; değiştirmek için sınıfın metotları kullanılır.
- **Sorumlulukların ayrılması:** Model sınıfları (veri) → servisler (iş mantığı, ağ, dosya) → arayüz.
- **Kalıtım:** `MesajBalonu : Control` (`OnPaint`'i ezerek kendi balonunu çizer), `TalimatForm : Form`,
  `ChatHatasi : Exception`.
- **Hata yönetimi:** Alt düzey hatalar (`HttpRequestException`, `JsonException`, zaman aşımı) servis
  içinde yakalanıp türü belli tek bir `ChatHatasi`'na çevrilir.

## Bilinen Sınırlamalar / Geliştirme Notları

- **Küçük model kalitesi:** `qwen2.5:3b` küçük bir model olduğundan bazen yanlış veya tuhaf Türkçe cümleler
  kurabilir, nadiren İngilizce/Çince kelimeler karıştırabilir ya da önceki mesajı yanlış hatırlayabilir.
  Varsayılan sistem talimatı "her zaman Türkçe yanıt ver" diyerek bunu azaltır. Daha iyi sonuç için daha
  büyük bir model indirilip **Model** listesinden seçilebilir: `ollama pull qwen2.5:7b` (~4,7 GB).
- **İlk yanıt yavaş olabilir:** Model ilk istekte belleğe yüklenir; sonraki yanıtlar birkaç saniye sürer.
  Ekran kartı olmayan bilgisayarlarda yanıtlar daha yavaştır.
- **Yanıt bir kerede gelir:** Yanıt kelime kelime akış (streaming) yerine tamamlanınca gösterilir.
  Geliştirme fikri: `"stream": true` ile yanıtı parça parça göstermek.
- **Bağlam sınırı:** Modele en fazla son 20 mesaj gönderilir; çok uzun sohbetlerde en eski mesajlar unutulur.
- **Markdown gösterimi yok:** Modelin yanıtlarındaki `**kalın**` veya kod blokları düz metin olarak görünür.
- **Ollama gerekir:** Uygulama Ollama kurulu ve çalışıyor değilse sohbet edemez (bunu açık bir mesajla bildirir).
- Uygulama eğitsel amaçlıdır; zararlı/istismar amaçlı içerik üretimi için kullanılmamalıdır.
