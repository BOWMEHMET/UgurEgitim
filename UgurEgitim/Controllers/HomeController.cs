using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Diagnostics;
using UgurEgitim.Hubs;
using UgurEgitim.Mapping;
using UgurEgitim.Models;
using UgurEgitim.Repositories;
using UgurEgitim.ViewModels;

namespace UgurEgitim.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<CartItem> _cartRepository;
        private readonly IRepository<Favorite> _favoriteRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly IRepository<Review> _reviewRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHubContext<NotificationHub> _hubContext;

        public HomeController(
            IRepository<Course> courseRepository,
            IRepository<Category> categoryRepository,
            IRepository<CartItem> cartRepository,
            IRepository<Favorite> favoriteRepository,
            IRepository<Enrollment> enrollmentRepository,
            IRepository<Review> reviewRepository,
            UserManager<AppUser> userManager,
            IHubContext<NotificationHub> hubContext)
        {
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _cartRepository = cartRepository;
            _favoriteRepository = favoriteRepository;
            _enrollmentRepository = enrollmentRepository;
            _reviewRepository = reviewRepository;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        // ==================== ANA SAYFA / KATALOG ====================
        public IActionResult Index(string? search, int? categoryId, string? level, string? sort)
        {
            var userId = _userManager.GetUserId(User);

            // Hem eğitim hem kategori aktif olmalı
            var courses = _courseRepository.GetAll(
                filter: c => c.IsActive && c.Category != null && c.Category.IsActive,
                includeProperties: "Category,CreatorUser,Lessons,Reviews,Enrollments");

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                courses = courses.Where(c => c.CategoryId == categoryId.Value).ToList();
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                courses = courses.Where(c => c.Level == level).ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                courses = courses.Where(c =>
                    c.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                    c.ShortDescription.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                    (c.Category != null && c.Category.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)) ||
                    (c.CreatorUser != null && c.CreatorUser.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase))).ToList();
            }

            var favIds = string.IsNullOrEmpty(userId)
                ? new HashSet<int>()
                : _favoriteRepository.GetAll(f => f.UserId == userId).Select(f => f.CourseId).ToHashSet();

            var cartIds = string.IsNullOrEmpty(userId)
                ? new HashSet<int>()
                : _cartRepository.GetAll(c => c.UserId == userId).Select(c => c.CourseId).ToHashSet();

            var enrolledIds = string.IsNullOrEmpty(userId)
                ? new HashSet<int>()
                : _enrollmentRepository.GetAll(e => e.UserId == userId).Select(e => e.CourseId).ToHashSet();

            var cards = courses.Select(c => AppMapper.ToCardViewModel(c, favIds, cartIds, enrolledIds));

            cards = sort switch
            {
                "popular" => cards.OrderByDescending(c => c.EnrollmentCount).ThenByDescending(c => c.AverageRating),
                "rating" => cards.OrderByDescending(c => c.AverageRating).ThenByDescending(c => c.ReviewCount),
                "price_asc" => cards.OrderBy(c => c.Price),
                "price_desc" => cards.OrderByDescending(c => c.Price),
                _ => cards.OrderByDescending(c => c.CreatedDate)
            };

            ViewBag.Categories = _categoryRepository.GetAll(c => c.IsActive).OrderBy(c => c.Name).ToList();
            ViewBag.SearchQuery = search;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedLevel = level;
            ViewBag.SelectedSort = sort;
            ViewBag.TotalPublishedCount = _courseRepository.Count(c => c.IsActive && c.Category != null && c.Category.IsActive);

            return View(cards.ToList());
        }

        // ==================== EĞİTİM DETAY / MÜFREDAT / YORUMLAR ====================
        public IActionResult Details(int id)
        {
            var course = _courseRepository.Get(
                c => c.Id == id,
                includeProperties: "Category,CreatorUser,Lessons,Reviews,Reviews.User,Favorites,Enrollments");

            if (course == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");
            var canManage = isAdmin || (!string.IsNullOrEmpty(userId) && course.CreatorUserId == userId);
            var isEnrolled = !string.IsNullOrEmpty(userId) && _enrollmentRepository.Any(e => e.UserId == userId && e.CourseId == id);
            var isPubliclyVisible = course.IsActive && course.Category != null && course.Category.IsActive;

            if (!isPubliclyVisible && !canManage && !isEnrolled)
            {
                return NotFound();
            }

            var isFav = !string.IsNullOrEmpty(userId) && _favoriteRepository.Any(f => f.UserId == userId && f.CourseId == id);
            var isInCart = !string.IsNullOrEmpty(userId) && _cartRepository.Any(c => c.UserId == userId && c.CourseId == id);

            var model = AppMapper.ToDetailViewModel(course, isFav, isInCart, isEnrolled, canManage, userId);
            return View(model);
        }

        // ==================== DERS İZLEME EKRANI ====================
        public IActionResult Watch(int id, int? lessonId)
        {
            var course = _courseRepository.Get(
                c => c.Id == id,
                includeProperties: "Category,CreatorUser,Lessons");

            if (course == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            var canManage = User.IsInRole("Admin") || (!string.IsNullOrEmpty(userId) && course.CreatorUserId == userId);
            var isEnrolled = !string.IsNullOrEmpty(userId) && _enrollmentRepository.Any(e => e.UserId == userId && e.CourseId == id);
            var isPubliclyVisible = course.IsActive && course.Category != null && course.Category.IsActive;

            if (!isPubliclyVisible && !canManage && !isEnrolled)
            {
                return NotFound();
            }

            var lessons = (course.Lessons ?? Enumerable.Empty<Lesson>())
                .OrderBy(l => l.OrderIndex)
                .ThenBy(l => l.Id)
                .Select(AppMapper.ToViewModel)
                .ToList();

            var hasFullAccess = isEnrolled || canManage;
            LessonViewModel? activeLesson = null;

            if (lessonId.HasValue)
            {
                activeLesson = lessons.FirstOrDefault(l => l.Id == lessonId.Value);
            }

            activeLesson ??= hasFullAccess
                ? lessons.FirstOrDefault()
                : lessons.FirstOrDefault(l => l.IsFreePreview) ?? lessons.FirstOrDefault();

            var model = new WatchCourseViewModel
            {
                CourseId = course.Id,
                CourseTitle = course.Title,
                CategoryName = course.Category?.Name ?? "Genel",
                CreatorName = course.CreatorUser?.FullName ?? "Bilinmiyor",
                IsEnrolledOrOwner = hasFullAccess,
                ActiveLesson = activeLesson,
                Lessons = lessons,
                TotalDurationMinutes = lessons.Sum(l => l.DurationMinutes)
            };

            return View(model);
        }

        // ==================== EĞİTİMLERİM (SATIN ALINAN / KAYITLI) ====================
        [Authorize]
        public IActionResult MyCourses()
        {
            var userId = _userManager.GetUserId(User);
            var enrollments = _enrollmentRepository.GetAll(
                filter: e => e.UserId == userId && e.Course != null,
                includeProperties: "Course,Course.Category,Course.CreatorUser,Course.Lessons,Course.Reviews")
                .OrderByDescending(e => e.EnrolledDate)
                .ToList();

            var enrolledDates = enrollments.ToDictionary(e => e.CourseId, e => e.EnrolledDate);
            var paidAmounts = enrollments.ToDictionary(e => e.CourseId, e => e.PricePaid);
            var enrolledIds = enrolledDates.Keys.ToHashSet();

            var cards = enrollments
                .Select(e => AppMapper.ToCardViewModel(e.Course!, enrolledIds: enrolledIds))
                .ToList();

            ViewBag.EnrolledDates = enrolledDates;
            ViewBag.PaidAmounts = paidAmounts;

            return View(cards);
        }

        // ==================== SEPET ====================
        [Authorize]
        public IActionResult Cart()
        {
            var userId = _userManager.GetUserId(User);
            var allCartItems = _cartRepository.GetAll(
                filter: c => c.UserId == userId,
                includeProperties: "Course,Course.Category,Course.CreatorUser,Course.Lessons,Course.Reviews")
                .OrderByDescending(c => c.AddedDate)
                .ToList();

            // Pasif hale gelen eğitim/kategori kayıtlarını otomatik temizle (404 ve sayaç uyuşmazlığı önlenir)
            var inactiveItems = allCartItems
                .Where(c => c.Course == null || !c.Course.IsActive || c.Course.Category == null || !c.Course.Category.IsActive)
                .ToList();

            if (inactiveItems.Count > 0)
            {
                foreach (var old in inactiveItems) _cartRepository.Delete(old);
                TempData["ErrorMessage"] = $"{inactiveItems.Count} eğitim yayından kaldırıldığı için sepetinizden otomatik çıkarıldı.";
            }

            var activeItems = allCartItems.Except(inactiveItems).ToList();
            var enrolledIds = _enrollmentRepository.GetAll(e => e.UserId == userId).Select(e => e.CourseId).ToHashSet();

            var cards = activeItems
                .Select(c => AppMapper.ToCardViewModel(c.Course!, cartIds: new HashSet<int> { c.CourseId }, enrolledIds: enrolledIds))
                .ToList();

            ViewBag.TotalPrice = cards.Where(c => !c.IsEnrolled).Sum(c => c.Price);
            return View(cards);
        }

        // ==================== ÖDEME / SATIN ALMA (SİMÜLASYON) ====================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var cartItems = _cartRepository.GetAll(
                filter: c => c.UserId == user.Id,
                includeProperties: "Course,Course.Category");

            if (cartItems.Count == 0)
            {
                TempData["ErrorMessage"] = "Sepetinizde satın alınacak eğitim bulunmuyor.";
                return RedirectToAction(nameof(Cart));
            }

            int enrolledCount = 0;
            decimal totalPaid = 0m;

            foreach (var item in cartItems)
            {
                if (item.Course != null && item.Course.IsActive && item.Course.Category != null && item.Course.Category.IsActive)
                {
                    if (!_enrollmentRepository.Any(e => e.UserId == user.Id && e.CourseId == item.CourseId))
                    {
                        _enrollmentRepository.Add(new Enrollment
                        {
                            UserId = user.Id,
                            CourseId = item.CourseId,
                            PricePaid = item.Course.Price,
                            EnrolledDate = DateTime.Now
                        });
                        enrolledCount++;
                        totalPaid += item.Course.Price;

                        await NotifyAdminsAsync("enrollment", $"{user.FullName} '{item.Course.Title}' eğitimine kaydoldu ({item.Course.Price:C2}).");
                    }
                }

                _cartRepository.Delete(item);
            }

            if (enrolledCount > 0)
            {
                TempData["SuccessMessage"] = $"Tebrikler! {enrolledCount} eğitime ({totalPaid:C2} simülasyon ödemesiyle) başarıyla kaydoldunuz.";
            }
            else
            {
                TempData["ErrorMessage"] = "Sepetinizdeki eğitimler zaten hesabınızda kayıtlı veya yayından kaldırılmış.";
            }

            return RedirectToAction(nameof(MyCourses));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BuyNow(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var course = _courseRepository.Get(c => c.Id == courseId, includeProperties: "Category");
            if (course == null || !course.IsActive || course.Category == null || !course.Category.IsActive)
            {
                TempData["ErrorMessage"] = "Bu eğitim şu anda satışa açık değil.";
                return RedirectToAction(nameof(Index));
            }

            if (!_enrollmentRepository.Any(e => e.UserId == user.Id && e.CourseId == courseId))
            {
                _enrollmentRepository.Add(new Enrollment
                {
                    UserId = user.Id,
                    CourseId = courseId,
                    PricePaid = course.Price,
                    EnrolledDate = DateTime.Now
                });

                var cartItem = _cartRepository.Get(c => c.UserId == user.Id && c.CourseId == courseId);
                if (cartItem != null)
                {
                    _cartRepository.Delete(cartItem);
                }

                await NotifyAdminsAsync("enrollment", $"{user.FullName} '{course.Title}' eğitimine kaydoldu ({course.Price:C2}).");
                TempData["SuccessMessage"] = $"'{course.Title}' eğitimine başarıyla kaydoldunuz. İyi dersler!";
            }

            return RedirectToAction(nameof(Watch), new { id = courseId });
        }

        // ==================== FAVORİLER ====================
        [Authorize]
        public IActionResult Favorites()
        {
            var userId = _userManager.GetUserId(User);
            var allFavorites = _favoriteRepository.GetAll(
                filter: f => f.UserId == userId,
                includeProperties: "Course,Course.Category,Course.CreatorUser,Course.Lessons,Course.Reviews")
                .OrderByDescending(f => f.AddedDate)
                .ToList();

            var inactiveFavs = allFavorites
                .Where(f => f.Course == null || !f.Course.IsActive || f.Course.Category == null || !f.Course.Category.IsActive)
                .ToList();

            if (inactiveFavs.Count > 0)
            {
                foreach (var old in inactiveFavs) _favoriteRepository.Delete(old);
                TempData["ErrorMessage"] = $"{inactiveFavs.Count} eğitim yayından kaldırıldığı için favorilerinizden temizlendi.";
            }

            var activeFavs = allFavorites.Except(inactiveFavs).ToList();
            var cartIds = _cartRepository.GetAll(c => c.UserId == userId).Select(c => c.CourseId).ToHashSet();
            var enrolledIds = _enrollmentRepository.GetAll(e => e.UserId == userId).Select(e => e.CourseId).ToHashSet();

            var cards = activeFavs
                .Select(f => AppMapper.ToCardViewModel(f.Course!, favoriteIds: new HashSet<int> { f.CourseId }, cartIds: cartIds, enrolledIds: enrolledIds))
                .ToList();

            return View(cards);
        }

        // ==================== AJAX FAVORİ / SEPET İŞLEMLERİ ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ToggleFavoriteAjax(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, requireLogin = true, message = "Favorilere eklemek için lütfen giriş yapınız." });
            }

            var course = _courseRepository.Get(c => c.Id == courseId, includeProperties: "Category");
            if (course == null || !course.IsActive || course.Category == null || !course.Category.IsActive)
            {
                return Json(new { success = false, message = "Eğitim bulunamadı veya yayında değil." });
            }

            var existing = _favoriteRepository.Get(f => f.UserId == user.Id && f.CourseId == courseId);
            bool isFavorite;
            string message;

            if (existing != null)
            {
                _favoriteRepository.Delete(existing);
                isFavorite = false;
                message = "Eğitim favorilerden çıkarıldı.";
                await NotifyAdminsAsync("favorite", $"{user.FullName}, '{course.Title}' eğitimini favorilerden çıkardı.");
            }
            else
            {
                _favoriteRepository.Add(new Favorite { UserId = user.Id, CourseId = courseId, AddedDate = DateTime.Now });
                isFavorite = true;
                message = "Eğitim favorilere eklendi.";
                await NotifyAdminsAsync("favorite", $"{user.FullName}, '{course.Title}' eğitimini favorilere ekledi.");
            }

            return Json(new { success = true, isFavorite, favCount = GetActiveFavCount(user.Id), message });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> AddToCartAjax(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, requireLogin = true, message = "Sepete eklemek için lütfen giriş yapınız." });
            }

            var course = _courseRepository.Get(c => c.Id == courseId, includeProperties: "Category");
            if (course == null || !course.IsActive || course.Category == null || !course.Category.IsActive)
            {
                return Json(new { success = false, message = "Eğitim bulunamadı veya yayında değil." });
            }

            if (_enrollmentRepository.Any(e => e.UserId == user.Id && e.CourseId == courseId))
            {
                return Json(new { success = false, message = "Bu eğitime zaten kayıtlısınız." });
            }

            if (_cartRepository.Any(c => c.UserId == user.Id && c.CourseId == courseId))
            {
                return Json(new { success = false, alreadyInCart = true, cartCount = GetActiveCartCount(user.Id), message = "Bu eğitim zaten sepetinizde." });
            }

            _cartRepository.Add(new CartItem { UserId = user.Id, CourseId = courseId, AddedDate = DateTime.Now });
            await NotifyAdminsAsync("cart", $"{user.FullName}, '{course.Title}' eğitimini sepete ekledi.");

            return Json(new { success = true, cartCount = GetActiveCartCount(user.Id), message = "Eğitim sepetinize eklendi." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> RemoveFromCartAjax(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, requireLogin = true, message = "Lütfen giriş yapınız." });
            }

            var item = _cartRepository.Get(c => c.UserId == user.Id && c.CourseId == courseId, includeProperties: "Course");
            if (item == null)
            {
                return Json(new { success = false, message = "Sepet kaydı bulunamadı." });
            }

            var title = item.Course?.Title ?? "Eğitim";
            _cartRepository.Delete(item);
            await NotifyAdminsAsync("cart", $"{user.FullName}, '{title}' eğitimini sepetten çıkardı.");

            var remainingActive = _cartRepository.GetAll(
                filter: c => c.UserId == user.Id && c.Course != null && c.Course.IsActive && c.Course.Category != null && c.Course.Category.IsActive,
                includeProperties: "Course");

            var enrolledIds = _enrollmentRepository.GetAll(e => e.UserId == user.Id).Select(e => e.CourseId).ToHashSet();
            var totalPrice = remainingActive.Where(c => !enrolledIds.Contains(c.CourseId)).Sum(c => c.Course!.Price);

            return Json(new
            {
                success = true,
                cartCount = remainingActive.Count,
                totalPrice = totalPrice.ToString("C2"),
                message = "Eğitim sepetten çıkarıldı."
            });
        }

        // ==================== PUAN VE YORUM ====================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveReview(int courseId, int rating, string comment)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var course = _courseRepository.GetById(courseId);
            if (course == null)
            {
                return NotFound();
            }

            var isEnrolled = _enrollmentRepository.Any(e => e.UserId == user.Id && e.CourseId == courseId);
            var existing = _reviewRepository.Get(r => r.UserId == user.Id && r.CourseId == courseId);

            if (!isEnrolled && existing == null && !User.IsInRole("Admin"))
            {
                TempData["ErrorMessage"] = "Yorum ve puan bırakmak için önce bu eğitime kayıt olmanız gerekir.";
                return RedirectToAction(nameof(Details), new { id = courseId });
            }

            var trimmedComment = comment?.Trim() ?? string.Empty;
            if (rating < 1 || rating > 5 || trimmedComment.Length < 3 || trimmedComment.Length > 1000)
            {
                TempData["ErrorMessage"] = "Lütfen 1-5 arası puan seçin ve en az 3 karakterlik bir yorum yazın.";
                return RedirectToAction(nameof(Details), new { id = courseId });
            }

            if (existing != null)
            {
                existing.Rating = rating;
                existing.Comment = trimmedComment;
                existing.UpdatedDate = DateTime.Now;
                _reviewRepository.Update(existing);
                await NotifyAdminsAsync("review", $"'{course.Title}' eğitimindeki yorum güncellendi ({user.FullName} - {rating}★).");
                TempData["SuccessMessage"] = "Değerlendirmeniz güncellendi.";
            }
            else
            {
                _reviewRepository.Add(new Review
                {
                    CourseId = courseId,
                    UserId = user.Id,
                    Rating = rating,
                    Comment = trimmedComment,
                    CreatedDate = DateTime.Now
                });
                await NotifyAdminsAsync("review", $"'{course.Title}' eğitimine yeni yorum eklendi ({user.FullName} - {rating}★).");
                TempData["SuccessMessage"] = "Yorumunuz ve puanınız kaydedildi. Teşekkürler!";
            }

            return RedirectToAction(nameof(Details), new { id = courseId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int courseId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var existing = _reviewRepository.Get(r => r.UserId == user.Id && r.CourseId == courseId, includeProperties: "Course");
            if (existing != null)
            {
                var title = existing.Course?.Title ?? "Eğitim";
                _reviewRepository.Delete(existing);
                await NotifyAdminsAsync("review", $"'{title}' eğitiminden bir yorum silindi ({user.FullName}).");
                TempData["SuccessMessage"] = "Yorumunuz silindi.";
            }

            return RedirectToAction(nameof(Details), new { id = courseId });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // ==================== YARDIMCI METOTLAR ====================
        private int GetActiveCartCount(string userId) => _cartRepository.Count(c =>
            c.UserId == userId && c.Course != null && c.Course.IsActive && c.Course.Category != null && c.Course.Category.IsActive);

        private int GetActiveFavCount(string userId) => _favoriteRepository.Count(f =>
            f.UserId == userId && f.Course != null && f.Course.IsActive && f.Course.Category != null && f.Course.Category.IsActive);

        private Task NotifyAdminsAsync(string type, string message)
        {
            return _hubContext.Clients.Group(NotificationHub.AdminsGroup).SendAsync("ReceiveNotification", new
            {
                type,
                message,
                time = DateTime.Now.ToString("HH:mm:ss")
            });
        }
    }
}
