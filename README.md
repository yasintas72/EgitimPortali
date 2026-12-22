# Eğitim Portalı (ASP.NET Core MVC)

ASP.NET Core MVC ve Entity Framework Core (Code-First) kullanılarak geliştirilmiş; öğrenci vitrini, kurs kayıt/satın alma akışı, ders ilerleme takibi, başarı sertifikası, gerçek zamanlı SignalR bildirimleri ve kapsamlı yönetim paneline sahip çevrimiçi eğitim platformudur.

## Öne Çıkan Özellikler

### Genel Kullanıcı Arayüzü (Kurs Vitrini & Öğrenci Portalı)
- **Dinamik Kurs Kataloğu:** Yalnızca yayında olan kursların listelenmesi; kategori hapları, seviye, ücretli/ücretsiz filtresi, arama ve kurs puan ortalamaları.
- **Kurs Detay, Müfredat ve Oynatıcı:** Ders listesi, toplam süre bilgisi, giriş yapmadan izlenebilen **Ücretsiz Önizleme** dersleri (gömülü YouTube oynatıcı + ders notları) ve kayıtlı olmayan kullanıcılar için ders kilit kontrolü.
- **Kayıt & Demo Satın Alma:** Ücretsiz kurslara tek tıkla kayıt, ücretli kurslar için doğrulamalı demo kart ödeme ekranı.
- **Ders İlerleme Takibi & Başarı Sertifikası:** Gerçek zamanlı ders tamamlama işaretleme, anlık ilerleme yüzdesi hesaplama ve kursu %100 tamamlayan öğrenciler için benzersiz kodlu, yazdırılabilir A4 başarı sertifikası.
- **Değerlendirme ve Puanlama:** Kayıtlı öğrenciler için 1–5 yıldız puanlama, yorum ekleme, güncelleme ve silme.
- **Öğrenci Portalı & Hesap Ayarları:** Kayıtlı kursların ve ilerleme durumlarının takibi, profil bilgisi ve güvenli şifre güncelleme.

### Yönetici Paneli (Admin)
- **Gelişmiş Kontrol Paneli (Dashboard):** Toplam gelir, kayıt/satış, platform ortalama puanı ve kazanılan sertifika KPI kartları; Chart.js grafikleri, en popüler kurslar ve son satışlar tabloları.
- **SignalR Canlı Bildirimler:** Yeni kayıt, satın alma, değerlendirme ve panel hareketlerinin yönetici ekranına sayfa yenilemeden anlık bildirilmesi.
- **AJAX Destekli Yönetim:** Kategori, Kurs, Ders/Müfredat, Kayıt & Satış, Değerlendirme, Kullanıcı ve Rol modüllerinde sayfa yenilemeden ekleme, durum değiştirme (Yayında/Taslak), hızlı ders ekleme ve SweetAlert2 onaylı silme.
- **İşlem Geçmişi (Audit Log):** Sistemde yapılan tüm ekleme, güncelleme, silme, giriş/kayıt ve rapor indirme hareketlerinin tarih ve kullanıcı bazlı kaydı.
- **Excel Raporları (.csv):** Kayıtlar & Satışlar, Değerlendirmeler, Kurslar, Dersler ve Kullanıcılar olmak üzere 5 ayrı raporun Türkçe karakter (UTF-8 BOM) uyumlu olarak tek tıkla dışa aktarılması.
- **Görsel Yükleme:** Kurs kapak görsellerinin sunucuya (`wwwroot/uploads/courses`) yüklenmesi.

## Mimari ve Güvenlik
- **Katmanlı Yapı:** Generic & Specific Repository Pattern (`GenericRepository`, `CourseRepository`, `LessonRepository`), Servis Katmanı (`ActivityLogService`) ve Dependency Injection.
- **Nesne Eşleme (Mapping):** AutoMapper (`Mapping/MapProfile.cs` ve `ViewModels/PortalDtos.cs`) ile Entity ↔ ViewModel/DTO dönüşümleri.
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`AppUser`, `AppRole`), Cookie Authentication ve Rol Tabanlı Erişim Kontrolü (`Admin` / `Student`, `[Authorize(Roles = "Admin")]`).

## Kullanılan Teknolojiler
- .NET 10.0 / ASP.NET Core MVC
- Entity Framework Core (Code-First) & SQL Server LocalDB
- ASP.NET Core Identity, SignalR, AutoMapper
- Bootstrap 5.3 (Dark Theme), jQuery / AJAX, Chart.js, SweetAlert2

## Kurulum
1. Projeyi klonlayın ve Visual Studio ile açın.
2. `appsettings.json` içindeki SQL Server bağlantı cümlesini kendi ortamınıza göre kontrol edin.
3. Paket Yöneticisi Konsolu'ndan `Update-Database` komutunu çalıştırarak veritabanını oluşturun.
4. Projeyi başlatın (`F5`). İlk açılışta `Admin` ve `Student` rolleri ile başlangıç yönetici hesabı otomatik oluşturulur.

**Varsayılan Yönetici Girişi:** `admin@egitimportali.com` / `123456`