# Uğur Eğitim — Online Eğitim Portalı

Akdeniz Üniversitesi Teknik Bilimler Meslek Yüksekokulu Bilgisayar Programcılığı bölümü **İnternet Programcılığı I** dersi final projesi kapsamında geliştirilmiş, **ASP.NET Core 8 MVC** tabanlı online eğitim portalıdır.

* **Geliştirici:** Mehmet Uğur
* **Öğrenci Numarası:** 20251129059
* **Proje Konusu (Son Rakam 9):** Eğitim Portalı

---

## Temel Özellikler

### Genel / Öğrenci Arayüzü
* **Udemy tarzı katalog:** Arama, kategori, seviye ve sıralama (En Yeni, En Popüler, En Yüksek Puan, Fiyat Artan/Azalan)
* **Eğitim detay ve müfredat:** Ders listesi, ücretsiz önizleme desteği, toplam süre, eğitmen bilgisi ve öğrenci yorumları
* **AJAX sepet ve favori yönetimi:** Sayfa yenilenmeden anlık güncelleme, `NavbarCountsViewComponent` ile tüm sayfalarda senkronize sayaçlar ve toast bildirimleri
* **Satın alma (simülasyon) ve Eğitimlerim:** Sepet üzerinden veya tek tıkla kayıt, **Eğitimlerim** sayfası ve YouTube gömülü video destekli ders izleme ekranı
* **Yıldızlı değerlendirme:** Kayıtlı öğrencilerin 1–5 yıldız ve yorum ekleme / güncelleme / silme işlemleri
* **Profil yönetimi:** Ad Soyad güncelleme, profil fotoğrafı yükleme (maks. 3 MB) ve şifre değiştirme

### Eğitmen Paneli (`Instructor` / `Admin`)
* Kişisel istatistik kartları (eğitim sayısı, ders sayısı, kayıtlı öğrenci, gelir ve ortalama puan)
* Eğitim ve müfredat (ders) CRUD işlemleri, YouTube linki ve ücretsiz önizleme ayarı
* **Öğrencilerim:** Eğitim bazlı kayıt ve gelir raporu

### Yönetici Paneli (`Admin`)
* Mobil ve masaüstü uyumlu sol menülü modern yönetim paneli (`_AdminLayout`)
* **SignalR Canlı Bildirim Akışı:** Yalnızca `Admins` grubuna özel gerçek zamanlı toast bildirimleri ve canlı Dashboard sayaçları
* **Kullanıcı ve Yetki Yönetimi:** `ASP.NET Core Identity` tabanlı kullanıcı listeleme, detay inceleme, hesap kilitleme/açma, güvenli silme ve **`RoleManager`** tabanlı dinamik rol oluşturma/silme ekranı
* **İçerik Yönetimi:** Eğitim, ders, kategori (hızlı AJAX kategori ekleme dahil), pasif eğitim önizleme ve yorum moderasyonu
* **Raporlama:** Satış/kayıt, toplam ciro, sepet ve favori etkileşim takibi

---

## Kullanılan Teknolojiler ve Mimari

* **Platform:** .NET 8.0 / ASP.NET Core MVC (Visual Studio 2022)
* **Veritabanı:** Microsoft SQL Server & Entity Framework Core (Code-First)
* **Veri Erişim Deseni:** Generic Repository (`IRepository<T>`, `Repository<T>`)
* **Kimlik Doğrulama ve Yetkilendirme:** ASP.NET Core Identity + Cookie Authentication + Rol Bazlı Yetkilendirme
* **Gerçek Zamanlı İletişim:** SignalR (`NotificationHub` — `Admins` grubu)
* **Arayüz:** Bootstrap 5, Bootstrap Icons, *Plus Jakarta Sans* (Google Fonts), jQuery AJAX
* **Ek Katmanlar:** `ViewModels/`, `Mapping/AppMapper.cs`, `ViewComponents/NavbarCountsViewComponent.cs`, `Infrastructure/` (`FlexibleDecimalModelBinder`, `VideoUrlHelper`)

---

## Proje Klasör Yapısı

```text
UgurEgitim/
├── Controllers/       # Home, Account, Profile, Instructor, Admin
├── Data/              # AppDbContext (IdentityDbContext) ve DbInitializer (Seed Data)
├── Hubs/              # NotificationHub (SignalR)
├── Infrastructure/    # Türkçe decimal binder ve güvenli YouTube embed dönüştürücü
├── Mapping/           # AppMapper (Entity <-> ViewModel dönüşümleri)
├── Migrations/        # EF Core Code-First migration dosyaları (FinalComplete)
├── Models/            # AppUser, Category, Course, Lesson, Enrollment, Review, CartItem, Favorite
├── Repositories/      # Generic IRepository<T> ve Repository<T>
├── ViewComponents/    # NavbarCountsViewComponent
├── ViewModels/        # Form, liste, detay, dashboard, rol ve profil ViewModel'leri
├── Views/             # Razor görünümleri (_Layout, _AdminLayout ve modül sayfaları)
└── wwwroot/           # CSS (site.css), JS, lib ve örnek seed SVG kapak görselleri
```

---

## Kurulum ve Çalıştırma

1. Depoyu bilgisayarınıza klonlayın ve Visual Studio 2022 ile `.sln` dosyasını açın.
2. `appsettings.json` dosyasındaki `ConnectionStrings:DefaultConnection` satırını kendi SQL Server örneğinize göre kontrol edin.
3. Paket Yöneticisi Konsolu'nda (isteğe bağlı — `Program.cs` başlangıçta `MigrateAsync()` ile veritabanını otomatik oluşturur):
   ```powershell
   Update-Database
   ```
4. **`F5`** ile projeyi başlatın. `DbInitializer` ilk açılışta rolleri, örnek kullanıcıları, 8 kategoriyi, 6 eğitimi, 19 dersi ve kapak görsellerini otomatik oluşturur.

---

## Demo Test Hesapları

> Bu hesaplar yalnızca yerel geliştirme ve proje değerlendirme amaçlı otomatik tohumlanmıştır (seed data).

| Rol | Kullanıcı Adı | E-Posta | Şifre |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin` | `admin@uguregitim.com` | `Admin123!` |
| **Eğitmen 1** | `egitmen` | `egitmen@uguregitim.com` | `Egitmen123!` |
| **Eğitmen 2** | `egitmen2` | `egitmen2@uguregitim.com` | `Egitmen123!` |
| **Öğrenci** | `ogrenci` | `ogrenci@uguregitim.com` | `Ogrenci123!` |
