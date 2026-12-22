using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text;
using UgurEgitim.Models;

namespace UgurEgitim.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<AppDbContext>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
            var env = serviceProvider.GetRequiredService<IWebHostEnvironment>();

            // Bekleyen migration varsa otomatik uygular (GitHub klonlarında tek F5 ile çalışır).
            await context.Database.MigrateAsync();

            // 1. Örnek kapak görsellerini oluştur (yoksa)
            EnsureSeedCoverImages(env);

            // 2. Temel rolleri oluştur
            string[] roles = { "Admin", "Instructor", "User" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 3. Başlangıç kullanıcılarını oluştur
            var admin = await EnsureUserAsync(
                userManager, "admin", "admin@uguregitim.com", "Admin123!",
                "Mehmet Uğur", "Admin", DateTime.Now.AddDays(-60));

            var instructor1 = await EnsureUserAsync(
                userManager, "egitmen", "egitmen@uguregitim.com", "Egitmen123!",
                "Ahmet Yılmaz", "Instructor", DateTime.Now.AddDays(-45));

            var instructor2 = await EnsureUserAsync(
                userManager, "egitmen2", "egitmen2@uguregitim.com", "Egitmen123!",
                "Elif Demir", "Instructor", DateTime.Now.AddDays(-40));

            var student = await EnsureUserAsync(
                userManager, "ogrenci", "ogrenci@uguregitim.com", "Ogrenci123!",
                "Zeynep Kaya", "User", DateTime.Now.AddDays(-20));

            // 4. Başlangıç kategorilerini oluştur (yoksa)
            var seedCategories = new List<(string Name, string Description)>
            {
                ("Web Geliştirme", "ASP.NET Core, HTML, CSS, JavaScript ve modern web teknolojileri"),
                ("Mobil Programlama", "Flutter, Android ve iOS uygulama geliştirme eğitimleri"),
                ("Veri Bilimi", "Python, veri analizi, istatistik ve görselleştirme"),
                ("Yapay Zeka", "Makine öğrenmesi, derin öğrenme ve üretken yapay zeka"),
                ("Siber Güvenlik", "Web güvenliği, sızma testleri ve savunma teknikleri"),
                ("Veritabanı Yönetimi", "SQL Server, Entity Framework Core ve sorgu optimizasyonu"),
                ("Tasarım ve UI/UX", "Figma, kullanıcı deneyimi ve modern arayüz tasarımı"),
                ("Kişisel Gelişim", "Kariyer planlama, üretkenlik ve iletişim becerileri")
            };

            foreach (var (name, desc) in seedCategories)
            {
                var exists = await context.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower());
                if (!exists)
                {
                    context.Categories.Add(new Category
                    {
                        Name = name,
                        Description = desc,
                        IsActive = true,
                        CreatedDate = DateTime.Now.AddDays(-35)
                    });
                }
            }
            await context.SaveChangesAsync();

            // 5. Sistemde hiç eğitim yoksa örnek eğitim, ders, kayıt, yorum, sepet ve favorileri yükle
            if (!await context.Courses.AnyAsync())
            {
                var categories = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);

                var c1 = new Course
                {
                    Title = "Sıfırdan ASP.NET Core 8 MVC ve Identity",
                    ShortDescription = "Gerçek dünya projesiyle katmanlı mimari, Repository deseni, Identity ve SignalR öğrenin.",
                    Description = "Bu kapsamlı kursta sıfırdan başlayarak profesyonel bir ASP.NET Core MVC web uygulamasını adım adım inşa edeceksiniz.\n\nNeler öğreneceksiniz?\n- Entity Framework Core Code-First ve SQL Server yönetimi\n- Generic Repository ve ViewModel/Mapper mimarisi\n- ASP.NET Core Identity ile üyelik ve dinamik rol yönetimi\n- AJAX işlemleri ve SignalR ile canlı yönetici bildirimleri",
                    Price = 649.90m,
                    Level = "Orta Seviye",
                    ImageUrl = "/images/seed-aspnet.svg",
                    CategoryId = categories["Web Geliştirme"],
                    CreatorUserId = instructor1.Id,
                    IsActive = true,
                    CreatedDate = DateTime.Now.AddDays(-28),
                    UpdatedDate = DateTime.Now.AddDays(-3)
                };

                var c2 = new Course
                {
                    Title = "SQL Server ve Entity Framework Core Ustalığı",
                    ShortDescription = "İlişkisel veritabanı tasarımı, performanslı LINQ sorguları ve ileri seviye T-SQL teknikleri.",
                    Description = "Kurumsal projelerde güvenilir veritabanı tasarlamayı ve Entity Framework Core ile hızlı, bakımı kolay veri katmanları geliştirmeyi öğrenin.\n\nKapsam:\n- Normalizasyon ve ilişkisel şema tasarımı\n- DeleteBehavior, indeksleme ve migration stratejileri\n- İleri seviye JOIN, alt sorgu ve performans ipuçları",
                    Price = 499.90m,
                    Level = "Başlangıç",
                    ImageUrl = "/images/seed-sql.svg",
                    CategoryId = categories["Veritabanı Yönetimi"],
                    CreatorUserId = instructor1.Id,
                    IsActive = true,
                    CreatedDate = DateTime.Now.AddDays(-24),
                    UpdatedDate = DateTime.Now.AddDays(-5)
                };

                var c3 = new Course
                {
                    Title = "Python ile Veri Analizi ve Görselleştirme",
                    ShortDescription = "Pandas, NumPy ve grafik kütüphaneleri ile gerçek veri setleri üzerinde uçtan uca analiz.",
                    Description = "Ham veriden anlamlı iş içgörüleri üretmeye hazır mısınız? Gerçek hayat veri setleri üzerinde temizleme, keşifsel analiz ve etkileyici grafikler oluşturmayı uygulamalı olarak işliyoruz.\n\nKimler için uygun?\n- Veri bilimi kariyerine adım atmak isteyen öğrenciler\n- Excel'den Python'a geçiş yapmak isteyen analistler",
                    Price = 549.90m,
                    Level = "Başlangıç",
                    ImageUrl = "/images/seed-python.svg",
                    CategoryId = categories["Veri Bilimi"],
                    CreatorUserId = instructor2.Id,
                    IsActive = true,
                    CreatedDate = DateTime.Now.AddDays(-19),
                    UpdatedDate = DateTime.Now.AddDays(-2)
                };

                var c4 = new Course
                {
                    Title = "Uygulamalı Modern UI/UX ve Figma Rehberi",
                    ShortDescription = "Kullanıcı odaklı wireframe, tasarım sistemi, renk/tipografi hiyerarşisi ve prototipleme.",
                    Description = "Piyasaya sürülecek web ve mobil ürünler için anlaşılır, estetik ve erişilebilir arayüzler tasarlamayı Figma üzerinde baştan sona öğrenin.\n\nÖne çıkan başlıklar:\n- Auto Layout ve Component mimarisi\n- Tipografi ölçekleri ve kontrast standartları\n- Geliştiriciye tasarım teslim süreci (Handoff)",
                    Price = 429.90m,
                    Level = "Tüm Seviyeler",
                    ImageUrl = "/images/seed-uiux.svg",
                    CategoryId = categories["Tasarım ve UI/UX"],
                    CreatorUserId = instructor2.Id,
                    IsActive = true,
                    CreatedDate = DateTime.Now.AddDays(-15)
                };

                var c5 = new Course
                {
                    Title = "Temel Siber Güvenlik ve Web Uygulama Koruması",
                    ShortDescription = "OWASP Top 10 riskleri, XSS, CSRF, SQL Injection önleme ve güvenli kimlik doğrulama.",
                    Description = "Geliştirdiğiniz web uygulamalarını gerçek dünya saldırılarına karşı savunmayı savunmacı mühendislik yaklaşımıyla öğrenin.\n\nİçerik:\n- SQL Injection ve parametreli sorgular\n- Cross-Site Scripting (XSS) ve güvenli çıktı kodlama\n- CSRF token mekanizması, cookie güvenliği ve yetkilendirme kontrolleri",
                    Price = 799.90m,
                    Level = "İleri Seviye",
                    ImageUrl = "/images/seed-security.svg",
                    CategoryId = categories["Siber Güvenlik"],
                    CreatorUserId = instructor1.Id,
                    IsActive = true,
                    CreatedDate = DateTime.Now.AddDays(-10)
                };

                var c6 = new Course
                {
                    Title = "Flutter ile iOS ve Android Mobil Uygulama",
                    ShortDescription = "Tek kod tabanıyla modern, hızlı ve REST API bağlantılı çapraz platform mobil uygulamalar.",
                    Description = "Dart dilinin temellerinden başlayarak state management, responsive arayüzler ve API entegrasyonuna kadar mobil uygulama geliştirme sürecini tamamlayın.\n\nProje kazanımları:\n- Widget ağacı ve navigasyon yapısı\n- API tüketimi ve JSON modelleme\n- Mağaza yayını öncesi optimizasyon",
                    Price = 699.90m,
                    Level = "Orta Seviye",
                    ImageUrl = "/images/seed-flutter.svg",
                    CategoryId = categories["Mobil Programlama"],
                    CreatorUserId = instructor2.Id,
                    IsActive = true,
                    CreatedDate = DateTime.Now.AddDays(-6)
                };

                context.Courses.AddRange(c1, c2, c3, c4, c5, c6);
                await context.SaveChangesAsync();

                // Ders / Müfredat kayıtları (Eğitmen panelinden YouTube linki eklenebilir)
                var lessons = new List<Lesson>
                {
                    // Course 1: ASP.NET Core MVC
                    new Lesson { CourseId = c1.Id, OrderIndex = 1, Title = "Proje Mimarisi ve Katmanların Tanıtımı", DurationMinutes = 14, IsFreePreview = true, TextContent = "Bu derste Models, ViewModels, Mapping, Repositories ve Controllers katmanlarının neden ayrıldığını ve bağımlılıkların nasıl yönetildiğini inceliyoruz. (Eğitmen panelinden YouTube ders bağlantısı eklenebilir.)" },
                    new Lesson { CourseId = c1.Id, OrderIndex = 2, Title = "EF Core Code-First ve Migration Stratejisi", DurationMinutes = 22, IsFreePreview = false, TextContent = "DbContext yapılandırması, Fluent API ilişki tanımları, DeleteBehavior ayarları ve migration komutlarıyla veritabanını güncel tutma adımlarını uyguluyoruz." },
                    new Lesson { CourseId = c1.Id, OrderIndex = 3, Title = "ASP.NET Core Identity ve Rol Yönetimi", DurationMinutes = 28, IsFreePreview = false, TextContent = "AppUser genişletmesi, Cookie yapılandırması, RoleManager ile dinamik rol ekleme ve Authorize öznitelikleriyle sayfa güvenliğini sağlıyoruz." },
                    new Lesson { CourseId = c1.Id, OrderIndex = 4, Title = "SignalR ile Canlı Yönetici Bildirimleri", DurationMinutes = 19, IsFreePreview = false, TextContent = "NotificationHub oluşturma, Admins grubuna özel yayın yapma ve Bootstrap toast bildirimleriyle arayüzü canlı güncelleme." },

                    // Course 2: SQL Server & EF Core
                    new Lesson { CourseId = c2.Id, OrderIndex = 1, Title = "İlişkisel Tablo Tasarımı ve 3NF Kuralları", DurationMinutes = 16, IsFreePreview = true, TextContent = "Birincil anahtar, yabancı anahtar ve bire-çok/çoka-çok ilişkilerin doğru kurulumunu örnek e-eğitim şeması üzerinde inceliyoruz." },
                    new Lesson { CourseId = c2.Id, OrderIndex = 2, Title = "Unique Index ve Veri Bütünlüğü", DurationMinutes = 18, IsFreePreview = false, TextContent = "Aynı kullanıcının aynı eğitimi iki kez sepete veya favoriye eklemesini veritabanı seviyesinde Unique Index ile engelleme." },
                    new Lesson { CourseId = c2.Id, OrderIndex = 3, Title = "Include() ile Eager Loading ve Performans", DurationMinutes = 21, IsFreePreview = false, TextContent = "N+1 sorgu problemini tanıma ve Repository katmanında includeProperties parametresiyle tek sorguda ilişkili verileri getirme." },

                    // Course 3: Python Veri Analizi
                    new Lesson { CourseId = c3.Id, OrderIndex = 1, Title = "Çalışma Ortamı ve Pandas Temelleri", DurationMinutes = 15, IsFreePreview = true, TextContent = "DataFrame yapısı, CSV/Excel okuma, sütun filtreleme ve temel özet istatistik komutlarını uygulamalı görüyoruz." },
                    new Lesson { CourseId = c3.Id, OrderIndex = 2, Title = "Eksik Veri Temizleme ve Dönüşümler", DurationMinutes = 24, IsFreePreview = false, TextContent = "Null değer yönetimi, tip düzeltmeleri, aykırı değer analizi ve gruplama (groupby) işlemleri." },
                    new Lesson { CourseId = c3.Id, OrderIndex = 3, Title = "Etkileyici Grafikler ile Raporlama", DurationMinutes = 20, IsFreePreview = false, TextContent = "Doğru grafik türünü seçme, eksen okunabilirliği ve yönetici özet panelleri için sade görselleştirme prensipleri." },

                    // Course 4: UI/UX & Figma
                    new Lesson { CourseId = c4.Id, OrderIndex = 1, Title = "Tipografi, Izgara ve Renk Hiyerarşisi", DurationMinutes = 17, IsFreePreview = true, TextContent = "8px grid sistemi, Plus Jakarta Sans gibi okunaklı sans-serif yazı tipleri ve WCAG kontrast kurallarıyla dengeli ekranlar." },
                    new Lesson { CourseId = c4.Id, OrderIndex = 2, Title = "Figma Auto Layout ve Component Mimarisi", DurationMinutes = 25, IsFreePreview = false, TextContent = "Yeniden kullanılabilir buton, kart, rozet ve form bileşenlerini tek kaynaktan yöneterek tasarım hızını katlama." },
                    new Lesson { CourseId = c4.Id, OrderIndex = 3, Title = "Responsive Prototipleme ve Handoff", DurationMinutes = 19, IsFreePreview = false, TextContent = "Masaüstü ve mobil kırılım noktalarını belirleme ve yazılım ekibine eksiksiz tasarım spesifikasyonu aktarma." },

                    // Course 5: Siber Güvenlik
                    new Lesson { CourseId = c5.Id, OrderIndex = 1, Title = "OWASP Top 10 Tehdit Modeline Giriş", DurationMinutes = 18, IsFreePreview = true, TextContent = "Modern web uygulamalarında en sık karşılaşılan erişim kontrolü, enjeksiyon ve kimlik doğrulama hatalarına genel bakış." },
                    new Lesson { CourseId = c5.Id, OrderIndex = 2, Title = "XSS, CSRF ve Dosya Yükleme Güvenliği", DurationMinutes = 26, IsFreePreview = false, TextContent = "AntiForgeryToken, HTML kodlama, izin verilen uzantı kontrolü ve dosya boyutu sınırlarıyla uygulama yüzeyini koruma." },
                    new Lesson { CourseId = c5.Id, OrderIndex = 3, Title = "Rol Bazlı Erişim ve SignalR Güvenliği", DurationMinutes = 20, IsFreePreview = false, TextContent = "Hub endpoint'lerinde [Authorize(Roles)] kullanımı ve kullanıcıların yalnızca kendi kayıtlarını düzenleyebilmesi." },

                    // Course 6: Flutter Mobil
                    new Lesson { CourseId = c6.Id, OrderIndex = 1, Title = "Dart Temelleri ve Widget Mantığı", DurationMinutes = 19, IsFreePreview = true, TextContent = "StatelessWidget ve StatefulWidget farkları, Layout oluşturma ve temiz klasör yapısı." },
                    new Lesson { CourseId = c6.Id, OrderIndex = 2, Title = "Navigasyon ve State Management", DurationMinutes = 27, IsFreePreview = false, TextContent = "Çok sayfalı uygulamalarda veri aktarımı ve ekran yenileme performansını koruyan durum yönetimi kalıpları." },
                    new Lesson { CourseId = c6.Id, OrderIndex = 3, Title = "REST API Bağlantısı ve JSON Modelleme", DurationMinutes = 23, IsFreePreview = false, TextContent = "Sunucudan veri çekme, hata/yükleniyor durumlarını yönetme ve kullanıcı dostu liste ekranları oluşturma." }
                };
                context.Lessons.AddRange(lessons);

                // Örnek kayıt/satışlar
                context.Enrollments.AddRange(
                    new Enrollment
                    {
                        UserId = student.Id,
                        CourseId = c1.Id,
                        PricePaid = c1.Price,
                        EnrolledDate = DateTime.Now.AddDays(-7)
                    },
                    new Enrollment
                    {
                        UserId = student.Id,
                        CourseId = c3.Id,
                        PricePaid = c3.Price,
                        EnrolledDate = DateTime.Now.AddDays(-4)
                    }
                );

                // Örnek yıldızlı yorumlar
                context.Reviews.AddRange(
                    new Review
                    {
                        UserId = student.Id,
                        CourseId = c1.Id,
                        Rating = 5,
                        Comment = "Katmanlı mimari ve Identity kısımları çok anlaşılır anlatılmış. Final projem için harika bir kaynak oldu.",
                        CreatedDate = DateTime.Now.AddDays(-3)
                    },
                    new Review
                    {
                        UserId = student.Id,
                        CourseId = c3.Id,
                        Rating = 4,
                        Comment = "Veri temizleme örnekleri oldukça gerçekçi, grafik bölümüne birkaç ekstra örnek daha eklenirse kusursuz olur.",
                        CreatedDate = DateTime.Now.AddDays(-2)
                    },
                    new Review
                    {
                        UserId = instructor2.Id,
                        CourseId = c2.Id,
                        Rating = 5,
                        Comment = "Eager loading ve indexleme anlatımı sade ve doğrudan pratiğe yönelik.",
                        CreatedDate = DateTime.Now.AddDays(-5)
                    }
                );

                // Örnek sepet ve favori kayıtları
                context.CartItems.Add(new CartItem
                {
                    UserId = student.Id,
                    CourseId = c4.Id,
                    AddedDate = DateTime.Now.AddDays(-1)
                });

                context.Favorites.AddRange(
                    new Favorite { UserId = student.Id, CourseId = c2.Id, AddedDate = DateTime.Now.AddDays(-2) },
                    new Favorite { UserId = student.Id, CourseId = c5.Id, AddedDate = DateTime.Now.AddDays(-1) }
                );

                await context.SaveChangesAsync();
            }
        }

        private static async Task<AppUser> EnsureUserAsync(
            UserManager<AppUser> userManager,
            string userName,
            string email,
            string password,
            string fullName,
            string role,
            DateTime createdDate)
        {
            var user = await userManager.FindByNameAsync(userName);
            if (user == null)
            {
                user = new AppUser
                {
                    UserName = userName,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    CreatedDate = createdDate,
                    LastActiveDate = DateTime.Now.AddHours(-2)
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"{userName} kullanıcısı oluşturulamadı: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }

        private static void EnsureSeedCoverImages(IWebHostEnvironment env)
        {
            var imagesDir = Path.Combine(env.WebRootPath, "images");
            Directory.CreateDirectory(imagesDir);

            var covers = new[]
            {
                ("seed-aspnet.svg", "#4f46e5", "#7c3aed", "WEB GELİŞTİRME", "ASP.NET Core 8", "MVC · Identity · SignalR"),
                ("seed-sql.svg", "#0f766e", "#0284c7", "VERİTABANI", "SQL Server", "EF Core · T-SQL · İndeks"),
                ("seed-python.svg", "#1d4ed8", "#0891b2", "VERİ BİLİMİ", "Python Analiz", "Pandas · NumPy · Grafik"),
                ("seed-uiux.svg", "#be185d", "#7c3aed", "TASARIM", "UI/UX & Figma", "Grid · Tipografi · Prototip"),
                ("seed-security.svg", "#1f2937", "#b91c1c", "SİBER GÜVENLİK", "Web Güvenliği", "OWASP · XSS · CSRF"),
                ("seed-flutter.svg", "#0369a1", "#2563eb", "MOBİL", "Flutter & Dart", "iOS · Android · REST API")
            };

            foreach (var (fileName, c1, c2, badge, title, sub) in covers)
            {
                var path = Path.Combine(imagesDir, fileName);
                if (File.Exists(path))
                {
                    continue;
                }

                var svg = $@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""800"" height=""450"" viewBox=""0 0 800 450"">
  <defs>
    <linearGradient id=""g"" x1=""0"" y1=""0"" x2=""1"" y2=""1"">
      <stop offset=""0%"" stop-color=""{c1}""/>
      <stop offset=""100%"" stop-color=""{c2}""/>
    </linearGradient>
  </defs>
  <rect width=""800"" height=""450"" fill=""url(#g)""/>
  <circle cx=""700"" cy=""80"" r=""140"" fill=""rgba(255,255,255,0.08)""/>
  <circle cx=""110"" cy=""390"" r=""170"" fill=""rgba(255,255,255,0.06)""/>
  <rect x=""56"" y=""64"" width=""210"" height=""36"" rx=""18"" fill=""rgba(255,255,255,0.18)""/>
  <text x=""161"" y=""88"" font-family=""Segoe UI, Arial, sans-serif"" font-size=""15"" font-weight=""700"" fill=""#ffffff"" text-anchor=""middle"" letter-spacing=""1.2"">{System.Security.SecurityElement.Escape(badge)}</text>
  <text x=""56"" y=""230"" font-family=""Segoe UI, Arial, sans-serif"" font-size=""62"" font-weight=""800"" fill=""#ffffff"">{System.Security.SecurityElement.Escape(title)}</text>
  <text x=""56"" y=""282"" font-family=""Segoe UI, Arial, sans-serif"" font-size=""26"" font-weight=""500"" fill=""rgba(255,255,255,0.88)"">{System.Security.SecurityElement.Escape(sub)}</text>
  <rect x=""56"" y=""336"" width=""120"" height=""6"" rx=""3"" fill=""rgba(255,255,255,0.55)""/>
  <text x=""744"" y=""406"" font-family=""Segoe UI, Arial, sans-serif"" font-size=""18"" font-weight=""700"" fill=""rgba(255,255,255,0.75)"" text-anchor=""end"">UĞUR EĞİTİM</text>
</svg>";

                File.WriteAllText(path, svg, Encoding.UTF8);
            }
        }
    }
}
