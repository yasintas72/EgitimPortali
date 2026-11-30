# Eğitim Portalı (ASP.NET Core MVC)

ASP.NET Core MVC ve Entity Framework Core (Code-First) kullanılarak geliştirilmiş, genel kullanıcı vitrini ve kapsamlı yönetim paneli olmak üzere iki ayrı arayüze sahip çevrimiçi eğitim yönetim platformudur.

## Öne Çıkan Özellikler

### Genel Kullanıcı Arayüzü (Kurs Vitrini)
- **Dinamik Kurs Kataloğu:** Yalnızca yayında olan kursların listelenmesi, kategori hapları, seviye filtresi ve arama desteği.
- **Kurs Detay ve Müfredat:** Ders listesi, toplam süre bilgisi ve giriş yapmadan izlenebilen **Ücretsiz Önizleme** dersleri (gömülü YouTube oynatıcı + ders notları).
- **Kayıt & Giriş Sistemi:** Öğrenci ve yönetici rolleri için güvenli oturum yönetimi ve 14 gün kalıcı **Beni Hatırla** desteği.

### Yönetici Paneli (Admin)
- **Kontrol Paneli (Dashboard):** Canlı istatistik kartları ve Chart.js ile kategori/ders dağılım grafikleri.
- **AJAX Destekli Yönetim:** Kategori, Kurs, Ders ve Kullanıcı modüllerinde sayfa yenilemeden ekleme, durum değiştirme (Yayında/Taslak), hızlı ders ekleme, ders önizleme ve SweetAlert2 onaylı silme.
- **İşlem Geçmişi (Audit Log):** Panelde yapılan tüm ekleme, güncelleme, silme ve rapor indirme işlemlerinin tarih ve kullanıcı bazlı kaydı.
- **Excel Raporları (.csv):** Kurslar, Dersler ve Kullanıcılar listelerinin Türkçe karakter (UTF-8 BOM) uyumlu olarak tek tıkla Excel formatında dışa aktarılması.
- **Görsel Yükleme:** Kurs kapak görsellerinin sunucuya (`wwwroot/uploads/courses`) yüklenmesi.

### Mimari ve Güvenlik
- **Katmanlı Yapı:** Generic & Specific Repository Pattern ve Dependency Injection.
- **Şifre Güvenliği:** Salt + PBKDF2-HMAC-SHA256 tabanlı şifre özetleme (`PasswordHelper`).
- **Yetkilendirme:** Cookie Authentication ve Rol Tabanlı Erişim Kontrolü (`[Authorize(Roles = "Admin")]`).

## Kullanılan Teknolojiler
- .NET 10.0 / ASP.NET Core MVC
- Entity Framework Core (Code-First) & SQL Server LocalDB
- Bootstrap 5.3 (Dark Theme), jQuery / AJAX, Chart.js, SweetAlert2

## Kurulum
1. Projeyi klonlayın ve Visual Studio ile açın.
2. `appsettings.json` içindeki SQL Server bağlantı cümlesini kendi ortamınıza göre kontrol edin.
3. Paket Yöneticisi Konsolu'ndan `Update-Database` komutunu çalıştırarak veritabanını oluşturun.
4. Projeyi başlatın.