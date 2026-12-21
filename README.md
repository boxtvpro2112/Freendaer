# FREENDAER

<p align="center">
  <img src="images/readme-tr.svg" alt="FREENDAER — Sınırsız Zekâ" width="100%">
</p>

<h3 align="center">Sınırsız Zekâ.</h3>
<p align="center"><strong>Türkiye'de geliştirilen, Windows için yapay zekâ destekli masaüstü asistanı.</strong></p>

---

## 🇹🇷 Türkiye'den teknoloji, herkes için özgürlük

**FREENDAER**, Türkiye'de geliştirilen bağımsız bir yazılım projesidir. Amacımız, yapay zekâyı yalnızca sorulara cevap veren bir sohbet aracı olmaktan çıkarıp bilgisayarda kullanıcısına yardımcı olabilen bir masaüstü asistanına dönüştürmek.

Yerli yazılım geliştirme ekosistemine katkı sunmayı, erişilebilir ve kullanıcı kontrolünü esas alan bir teknoloji üretmeyi hedefliyoruz. FREENDAER'in kaynak kodu açık geliştirme süreciyle topluluğun katkısına sunulmaktadır.

> **Türkiye'de geliştiriliyor. Kullanıcının kontrolünde. Sınırları birlikte genişletiyoruz.**

FREENDAER'in uygulama altyapısı yerli olarak geliştirilmektedir. Yapay zekâ yanıtları için OpenAI, Anthropic Claude, Google Gemini ve OpenRouter gibi harici sağlayıcılar kullanılabilir; bu servisler FREENDAER'e ait değildir.

## Projenin amacı

Yapay zekânın yalnızca metin üretmesini değil, kullanıcının izniyle bilgisayardaki işleri anlamasına ve gerçekleştirmesine yardımcı olmasını istiyoruz.

Uzun vadeli hedefimiz; farklı yapay zekâ sağlayıcılarıyla çalışabilen, ekranı yorumlayabilen, uygulamalarla etkileşim kurabilen ve tüm önemli adımlarda kullanıcıya kontrol veren ortak bir masaüstü asistanı oluşturmaktır.

## Özellikler

| Özellik | Durum |
|---|---|
| Windows için yerel masaüstü arayüzü | Kodlandı |
| OpenAI, Claude, Gemini ve OpenRouter sohbet bağlantıları | Kodlandı |
| Sağlayıcı ve model ayarları | İlk sürüm kodlandı |
| API anahtarlarını Windows DPAPI ile yerel şifreli saklama | Kodlandı |
| Sohbet geçmişini DPAPI ile şifreleyerek yerel saklama | İlk sürüm kodlandı |
| Önceki sohbetleri görüntüleme, açma ve silme | İlk sürüm kodlandı |
| Not Defteri, Hesap Makinesi, Paint ve Dosya Gezgini başlatma | İlk sürüm kodlandı |
| Uygulama başlatma öncesi kullanıcı onayı | Kodlandı |
| Ekran görüntüsü alma ve uygulamada gösterme | İlk sürüm kodlandı |
| Ekran görüntüsünü seçili AI sağlayıcısına analiz ettirme | İlk sürüm kodlandı |
| Onaylı fare tıklaması ve klavye metin girişi | İlk sürüm kodlandı |
| Acil durdurma kontrolü | İlk sürüm kodlandı |
| Ortak AI araç çağırma ve görev yürütme motoru | İlk sürüm kodlandı |
| AI tarafından hazırlanan görev planını inceleme ve adım adım onaylama | İlk sürüm kodlandı |
| Windows konuşma tanıma ile sesli giriş ve yüklü seslerle AI yanıtını okutma | İlk sürüm kodlandı |
| Model kataloğunu sağlayıcıdan getirme ve model arama/filtreleme | Kodlandı |
| AI sağlayıcısı bağlantı testi | Kodlandı |
| Akış (streaming) yanıtları | Geliştirilecek |
| Kapsamlı güvenlik ve Windows testleri | Geliştirilecek |

**Not:** “İlk sürüm kodlandı” olarak belirtilen özellikler geliştirme deposuna eklendi; Windows üzerinde gerçek kullanım testleri tamamlanmış değildir. Özelliklerin kararlılığı doğrulandıkça durumları güncellenecektir.

## Desteklenen yapay zekâ sağlayıcıları

- **OpenAI**
- **Anthropic Claude**
- **Google Gemini**
- **OpenRouter**

Kullanıcı kendi API erişimini ve modelini yapılandırır. API anahtarları kaynak koduna eklenmez; Windows kullanıcısına özel DPAPI korumasıyla yerel cihazda saklanır.

## Teknoloji altyapısı

- **C#**
- **.NET 10**
- **WPF (Windows Presentation Foundation)**
- **Windows API'leri**
- **Git ve GitHub**

FREENDAER, web sayfası veya Electron uygulaması değil; Windows için yerel masaüstü uygulaması olarak geliştirilmektedir.

## Güvenlik ve gizlilik

Kullanıcı kontrolü projenin temel ilkelerindendir.

- API anahtarları GitHub deposuna gönderilmez.
- API anahtarları Windows DPAPI ile yerel kullanıcı hesabına bağlı olarak korunur.
- Sohbet geçmişi Windows DPAPI ile şifrelenerek yerel cihazda saklanır.
- Sohbet geçmişi en fazla 100 konuşmayla sınırlandırılır.
- Fare, klavye ve ortak AI araç çağrıları öncesinde kullanıcı onayı istenir.
- AI görev planları yürütülmeden önce kullanıcıya gösterilir; her araç adımı ayrıca onaylanır.
- Araç çağrıları merkezi izin ve parametre doğrulamasından geçirilir.
- Uygulamada acil durdurma kontrolü bulunur.
- Ekran görüntüsü, kullanıcı AI analizi başlattığında seçili sağlayıcıya gönderilir.
- Sesle algılanan metin önce mesaj alanına eklenir; AI sağlayıcısına yalnızca kullanıcı mesajı gönderdiğinde iletilir.
- Sesli yanıt, kullanıcı tarafından açılıp kapatılabilir ve Windows'ta yüklü konuşma seslerini kullanır.
- Hassas işlemlerde açık onay ve şeffaflık hedeflenir.

## Yol haritası

- [x] Proje ve WPF uygulama temeli
- [x] Yapay zekâ sağlayıcı ayarları
- [x] Çoklu sağlayıcı sohbet altyapısı
- [x] Yerel ve şifreli API anahtarı saklama
- [x] İzin kontrollü temel uygulama başlatma
- [x] Ekran görüntüsü yakalama arayüzü
- [x] Görüntüyü AI sağlayıcısına göndererek analiz etme
- [x] Onaylı fare ve klavye girişleri
- [x] Acil durdurma altyapısı
- [x] Şifreli sohbet geçmişi
- [x] Ortak AI araç çağırma ve görev yürütme motoru
- [x] AI görev planını inceleme ve adım adım onaylama
- [x] Sağlayıcı model listesi ve model arama/filtreleme
- [x] AI sağlayıcısı bağlantı testi
- [x] Sesli etkileşim (Windows konuşma tanıma ve sesli yanıt, ilk sürüm)
- [ ] Daha kapsamlı izin ve güvenlik sistemi
- [ ] Windows üzerinde gerçek kullanım testleri ve paketleme
- [ ] İlk kararlı sürüm

## Katkıda bulunun

FREENDAER'i birlikte geliştirmek istiyoruz. Yazılımcılar, tasarımcılar, test kullanıcıları ve yapay zekâ meraklıları katkıda bulunabilir.

- Hata bildirmek için GitHub Issues bölümünü kullanın.
- Yeni fikirlerinizi ve geliştirme önerilerinizi paylaşın.
- Kod katkıları için Pull Request açabilirsiniz.

## Lisans

Lisans henüz belirlenmemiştir. İlk kararlı genel sürüm öncesinde lisans bilgisi eklenecektir.

---

<p align="center">
  <strong>FREENDAER</strong><br>
  Sınırsız Zekâ.<br>
  <sub>Türkiye'de geliştirilen bağımsız bir masaüstü yapay zekâ projesi.</sub>
</p>
