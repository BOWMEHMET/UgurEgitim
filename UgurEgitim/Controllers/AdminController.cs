using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using UgurEgitim.Hubs;
using UgurEgitim.Mapping;
using UgurEgitim.Models;
using UgurEgitim.Repositories;
using UgurEgitim.ViewModels;

namespace UgurEgitim.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<CartItem> _cartRepository;
        private readonly IRepository<Favorite> _favoriteRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly IRepository<Lesson> _lessonRepository;
        private readonly IRepository<Review> _reviewRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private static readonly string[] SystemRoles = { "Admin", "Instructor", "User" };
        private const long MaxImageBytes = 3 * 1024 * 1024; // 3 MB

        public AdminController(
            IRepository<Course> courseRepository,
            IRepository<Category> categoryRepository,
            IRepository<CartItem> cartRepository,
            IRepository<Favorite> favoriteRepository,
            IRepository<Enrollment> enrollmentRepository,
            IRepository<Lesson> lessonRepository,
            IRepository<Review> reviewRepository,
            UserManager<AppUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IHubContext<NotificationHub> hubContext,
            IWebHostEnvironment env)
        {
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _cartRepository = cartRepository;
            _favoriteRepository = favoriteRepository;
            _enrollmentRepository = enrollmentRepository;
            _lessonRepository = lessonRepository;
            _reviewRepository = reviewRepository;
            _userManager = userManager;
            _roleManager = roleManager;
            _hubContext = hubContext;
            _env = env;
        }

        public IActionResult Index() => RedirectToAction(nameof(Dashboard));

        // ==================== DASHBOARD ====================
        public async Task<IActionResult> Dashboard()
        {
            var users = _userManager.Users.OrderByDescending(u => u.CreatedDate).ToList();
            var courses = _courseRepository.GetAll(includeProperties: "Category,CreatorUser,CartItems,Favorites,Enrollments,Lessons,Reviews")
                .OrderByDescending(c => c.CreatedDate)
                .ToList();
            var categories = _categoryRepository.GetAll();
            var cartItems = _cartRepository.GetAll();
            var favorites = _favoriteRepository.GetAll();
            var enrollments = _enrollmentRepository.GetAll();
            var lessonsCount = _lessonRepository.Count();
            var reviewsCount = _reviewRepository.Count();
            var rolesCount = _roleManager.Roles.Count();

            int adminCount = 0;
            int instructorCount = 0;
            int studentCount = 0;
            var recentUsers = new List<AdminUserViewModel>();

            var courseCounts = courses.Where(c => !string.IsNullOrEmpty(c.CreatorUserId)).GroupBy(c => c.CreatorUserId!).ToDictionary(g => g.Key, g => g.Count());
            var enrollCounts = enrollments.GroupBy(e => e.UserId).ToDictionary(g => g.Key, g => g.Count());
            var cartCounts = cartItems.GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => g.Count());
            var favCounts = favorites.GroupBy(f => f.UserId).ToDictionary(g => g.Key, g => g.Count());
            var reviewCounts = _reviewRepository.GetAll().GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.Count());

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "User";

                if (role == "Admin") adminCount++;
                else if (role == "Instructor") instructorCount++;
                else studentCount++;

                if (recentUsers.Count < 5)
                {
                    recentUsers.Add(AppMapper.ToAdminUserViewModel(
                        user,
                        role,
                        courseCounts.GetValueOrDefault(user.Id),
                        enrollCounts.GetValueOrDefault(user.Id),
                        cartCounts.GetValueOrDefault(user.Id),
                        favCounts.GetValueOrDefault(user.Id),
                        reviewCounts.GetValueOrDefault(user.Id)));
                }
            }

            var model = new AdminDashboardViewModel
            {
                TotalUsers = users.Count,
                TotalAdmins = adminCount,
                TotalInstructors = instructorCount,
                TotalStudents = studentCount,
                TotalRoles = rolesCount,
                TotalCourses = courses.Count,
                ActiveCourses = courses.Count(c => c.IsActive),
                TotalCategories = categories.Count,
                TotalLessons = lessonsCount,
                TotalEnrollments = enrollments.Count,
                TotalRevenue = enrollments.Sum(e => e.PricePaid),
                TotalReviews = reviewsCount,
                TotalCartItems = cartItems.Count,
                TotalFavorites = favorites.Count,
                RecentUsers = recentUsers,
                RecentCourses = courses.Take(5).Select(c => AppMapper.ToCardViewModel(c)).ToList()
            };

            return View(model);
        }

        // ==================== KULLANICILAR ====================
        public async Task<IActionResult> Users(string? search, string? role, string? status)
        {
            var users = _userManager.Users.OrderByDescending(u => u.CreatedDate).ToList();
            var courses = _courseRepository.GetAll();
            var enrollments = _enrollmentRepository.GetAll();
            var cartItems = _cartRepository.GetAll();
            var favorites = _favoriteRepository.GetAll();
            var reviews = _reviewRepository.GetAll();

            var courseCounts = courses.Where(c => !string.IsNullOrEmpty(c.CreatorUserId)).GroupBy(c => c.CreatorUserId!).ToDictionary(g => g.Key, g => g.Count());
            var enrollCounts = enrollments.GroupBy(e => e.UserId).ToDictionary(g => g.Key, g => g.Count());
            var cartCounts = cartItems.GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => g.Count());
            var favCounts = favorites.GroupBy(f => f.UserId).ToDictionary(g => g.Key, g => g.Count());
            var reviewCounts = reviews.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.Count());

            var userList = new List<AdminUserViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var userRole = roles.FirstOrDefault() ?? "User";

                userList.Add(AppMapper.ToAdminUserViewModel(
                    user,
                    userRole,
                    courseCounts.GetValueOrDefault(user.Id),
                    enrollCounts.GetValueOrDefault(user.Id),
                    cartCounts.GetValueOrDefault(user.Id),
                    favCounts.GetValueOrDefault(user.Id),
                    reviewCounts.GetValueOrDefault(user.Id)));
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                userList = userList.Where(u => u.Role == role).ToList();
            }

            if (status == "locked")
            {
                userList = userList.Where(u => u.IsLockedOut).ToList();
            }
            else if (status == "active")
            {
                userList = userList.Where(u => !u.IsLockedOut).ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                userList = userList.Where(u =>
                    u.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    u.UserName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.AllRoles = _roleManager.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToList();
            ViewBag.SearchQuery = search;
            ViewBag.SelectedRole = role;
            ViewBag.SelectedStatus = status;
            ViewBag.CurrentUserId = _userManager.GetUserId(User);

            return View(userList);
        }

        public async Task<IActionResult> UserDetail(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "User";

            var createdCourses = _courseRepository.GetAll(c => c.CreatorUserId == id, "Category,CreatorUser,CartItems,Favorites,Enrollments,Lessons,Reviews")
                .OrderByDescending(c => c.CreatedDate)
                .Select(c => AppMapper.ToCardViewModel(c))
                .ToList();

            var enrollments = _enrollmentRepository.GetAll(e => e.UserId == id, "Course,Course.Category,User")
                .OrderByDescending(e => e.EnrolledDate)
                .Select(AppMapper.ToActivityViewModel)
                .ToList();

            var cartItems = _cartRepository.GetAll(c => c.UserId == id, "Course,Course.Category,User")
                .OrderByDescending(c => c.AddedDate)
                .Select(AppMapper.ToActivityViewModel)
                .ToList();

            var favorites = _favoriteRepository.GetAll(f => f.UserId == id, "Course,Course.Category,User")
                .OrderByDescending(f => f.AddedDate)
                .Select(AppMapper.ToActivityViewModel)
                .ToList();

            var reviews = _reviewRepository.GetAll(r => r.UserId == id, "Course,User")
                .OrderByDescending(r => r.CreatedDate)
                .Select(AppMapper.ToViewModel)
                .ToList();

            var model = AppMapper.ToAdminUserViewModel(
                user, role, createdCourses.Count, enrollments.Count, cartItems.Count, favorites.Count, reviews.Count);

            ViewBag.CreatedCourses = createdCourses;
            ViewBag.Enrollments = enrollments;
            ViewBag.CartItems = cartItems;
            ViewBag.Favorites = favorites;
            ViewBag.Reviews = reviews;
            ViewBag.CurrentUserId = _userManager.GetUserId(User);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ChangeUserRoleAjax(string userId, string newRole)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(newRole))
            {
                return Json(new { success = false, message = "Geçersiz kullanıcı veya rol bilgisi." });
            }

            if (!await _roleManager.RoleExistsAsync(newRole))
            {
                return Json(new { success = false, message = "Seçilen rol sistemde bulunamadı." });
            }

            var currentUserId = _userManager.GetUserId(User);
            if (userId == currentUserId && newRole != "Admin")
            {
                return Json(new { success = false, message = "Kendi Admin yetkinizi kaldıramazsınız." });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            var addResult = await _userManager.AddToRoleAsync(user, newRole);
            if (!addResult.Succeeded)
            {
                return Json(new { success = false, message = "Rol güncellenirken bir hata oluştu." });
            }

            await _userManager.UpdateSecurityStampAsync(user);

            await NotifyAdminsAsync("role", $"{user.FullName} kullanıcısının rolü '{TranslateRole(newRole)}' olarak güncellendi.");
            return Json(new { success = true, message = $"Rol '{TranslateRole(newRole)}' olarak güncellendi.", role = newRole });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ToggleLockoutAjax(string userId)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (userId == currentUserId)
            {
                return Json(new { success = false, message = "Kendi hesabınızı kilitleyemezsiniz." });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            var isCurrentlyLocked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
            if (isCurrentlyLocked)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                await _userManager.UpdateSecurityStampAsync(user);
                await NotifyAdminsAsync("role", $"{user.FullName} kullanıcısının hesap kilidi kaldırıldı.");
                return Json(new { success = true, isLockedOut = false, message = "Hesap kilidi kaldırıldı." });
            }
            else
            {
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
                await _userManager.UpdateSecurityStampAsync(user);
                await NotifyAdminsAsync("role", $"{user.FullName} kullanıcısının hesabı kilitlendi.");
                return Json(new { success = true, isLockedOut = true, message = "Kullanıcı hesabı kilitlendi." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DeleteUserAjax(string userId)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (userId == currentUserId)
            {
                return Json(new { success = false, message = "Kendi hesabınızı silemezsiniz." });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            if (_courseRepository.Any(c => c.CreatorUserId == userId))
            {
                return Json(new
                {
                    success = false,
                    message = "Bu kullanıcının oluşturduğu eğitimler olduğu için silinemez. Önce eğitimleri silin veya hesabı kilitleyin."
                });
            }

            // Restrict ilişkiler nedeniyle bağlı alt kayıtları temizle
            foreach (var item in _cartRepository.GetAll(c => c.UserId == userId)) _cartRepository.Delete(item);
            foreach (var item in _favoriteRepository.GetAll(f => f.UserId == userId)) _favoriteRepository.Delete(item);
            foreach (var item in _enrollmentRepository.GetAll(e => e.UserId == userId)) _enrollmentRepository.Delete(item);
            foreach (var item in _reviewRepository.GetAll(r => r.UserId == userId)) _reviewRepository.Delete(item);

            var fullName = user.FullName;
            var profileImage = user.ProfileImageUrl;

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                return Json(new { success = false, message = "Kullanıcı silinirken hata oluştu." });
            }

            DeletePhysicalImage(profileImage, profilesFolder: true);
            await NotifyAdminsAsync("user", $"Kullanıcı silindi: {fullName}");

            return Json(new { success = true, message = "Kullanıcı başarıyla silindi." });
        }

        // ==================== ROLLER VE YETKİLER ====================
        public async Task<IActionResult> Roles()
        {
            var roles = _roleManager.Roles.OrderBy(r => r.Name).ToList();
            var list = new List<RoleViewModel>();

            foreach (var role in roles)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                list.Add(new RoleViewModel
                {
                    Id = role.Id,
                    Name = role.Name ?? "",
                    UserCount = usersInRole.Count,
                    IsSystemRole = SystemRoles.Contains(role.Name)
                });
            }

            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> CreateRoleAjax(string roleName)
        {
            var trimmed = roleName?.Trim() ?? string.Empty;
            if (trimmed.Length < 2 || trimmed.Length > 50)
            {
                return Json(new { success = false, message = "Rol adı 2 ile 50 karakter arasında olmalıdır." });
            }

            if (await _roleManager.RoleExistsAsync(trimmed))
            {
                return Json(new { success = false, message = "Bu isimde bir rol zaten mevcut." });
            }

            var role = new IdentityRole(trimmed);
            var result = await _roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                return Json(new { success = false, message = "Rol oluşturulamadı." });
            }

            await NotifyAdminsAsync("role", $"Yeni rol oluşturuldu: {trimmed}");
            return Json(new
            {
                success = true,
                message = "Yeni rol başarıyla eklendi.",
                role = new { id = role.Id, name = role.Name }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DeleteRoleAjax(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
            {
                return Json(new { success = false, message = "Rol bulunamadı." });
            }

            if (SystemRoles.Contains(role.Name))
            {
                return Json(new { success = false, message = "Temel sistem rolleri (Admin, Instructor, User) silinemez." });
            }

            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            if (usersInRole.Count > 0)
            {
                return Json(new
                {
                    success = false,
                    message = $"Bu role atanmış {usersInRole.Count} kullanıcı bulunduğu için silinemez."
                });
            }

            var name = role.Name;
            await _roleManager.DeleteAsync(role);
            await NotifyAdminsAsync("role", $"Özel rol silindi: {name}");
            return Json(new { success = true, message = "Rol başarıyla silindi." });
        }

        // ==================== EĞİTİMLER ====================
        public IActionResult Courses(string? search, int? categoryId, string? creatorId)
        {
            var allCourses = _courseRepository.GetAll(includeProperties: "Category,CreatorUser,CartItems,Favorites,Enrollments,Lessons,Reviews")
                .OrderByDescending(c => c.CreatedDate)
                .ToList();

            var filtered = allCourses.AsEnumerable();

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                filtered = filtered.Where(c => c.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(creatorId))
            {
                filtered = filtered.Where(c => c.CreatorUserId == creatorId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                filtered = filtered.Where(c =>
                    c.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    c.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (c.CreatorUser != null && c.CreatorUser.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            ViewBag.Categories = _categoryRepository.GetAll()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                .ToList();

            ViewBag.Creators = allCourses
                .Where(c => c.CreatorUser != null)
                .Select(c => c.CreatorUser!)
                .DistinctBy(u => u.Id)
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem { Value = u.Id, Text = $"{u.FullName} ({u.UserName})" })
                .ToList();

            ViewBag.SearchQuery = search;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedCreatorId = creatorId;

            return View(filtered.Select(c => AppMapper.ToCardViewModel(c)).ToList());
        }

        [HttpGet]
        public IActionResult CreateCourse()
        {
            return View(new CourseFormViewModel { Categories = GetCategorySelectList() });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(CourseFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = GetCategorySelectList();
                return View(model);
            }

            var (imageUrl, error) = await SaveImageAsync(model.ImageFile);
            if (error != null)
            {
                ModelState.AddModelError("ImageFile", error);
                model.Categories = GetCategorySelectList();
                return View(model);
            }

            var currentUserId = _userManager.GetUserId(User);
            var course = AppMapper.ToEntity(model, currentUserId, imageUrl);
            _courseRepository.Add(course);

            await NotifyAdminsAsync("course", $"Yeni eğitim eklendi: {course.Title} (Admin)");
            TempData["SuccessMessage"] = "Eğitim başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Courses));
        }

        [HttpGet]
        public IActionResult EditCourse(int id)
        {
            var course = _courseRepository.Get(c => c.Id == id, includeProperties: "CreatorUser,Lessons");
            if (course == null)
            {
                return NotFound();
            }

            var model = AppMapper.ToFormViewModel(course);
            model.Categories = GetCategorySelectList();
            ViewBag.CreatorName = course.CreatorUser?.FullName ?? "Bilinmiyor";
            ViewBag.CreatorUserName = course.CreatorUser?.UserName ?? "-";
            ViewBag.LessonCount = course.Lessons?.Count ?? 0;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(CourseFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = GetCategorySelectList();
                var meta = _courseRepository.Get(c => c.Id == model.Id, includeProperties: "CreatorUser,Lessons");
                ViewBag.CreatorName = meta?.CreatorUser?.FullName ?? "Bilinmiyor";
                ViewBag.CreatorUserName = meta?.CreatorUser?.UserName ?? "-";
                ViewBag.LessonCount = meta?.Lessons?.Count ?? 0;
                return View(model);
            }

            var existingCourse = _courseRepository.GetById(model.Id);
            if (existingCourse == null)
            {
                return NotFound();
            }

            var (newImageUrl, error) = await SaveImageAsync(model.ImageFile);
            if (error != null)
            {
                ModelState.AddModelError("ImageFile", error);
                model.Categories = GetCategorySelectList();
                return View(model);
            }

            if (!string.IsNullOrEmpty(newImageUrl))
            {
                DeletePhysicalImage(existingCourse.ImageUrl);
            }

            AppMapper.UpdateEntity(existingCourse, model, newImageUrl);
            _courseRepository.Update(existingCourse);

            TempData["SuccessMessage"] = "Eğitim başarıyla güncellendi.";
            return RedirectToAction(nameof(Courses));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DeleteCourseAjax(int id)
        {
            var course = _courseRepository.GetById(id);
            if (course == null)
            {
                return Json(new { success = false, message = "Eğitim bulunamadı." });
            }

            var title = course.Title;
            var imageUrl = course.ImageUrl;
            _courseRepository.Delete(course);
            DeletePhysicalImage(imageUrl);

            await NotifyAdminsAsync("course", $"Eğitim silindi: {title}");
            return Json(new { success = true, message = "Eğitim başarıyla silindi." });
        }

        // ==================== EĞİTİM DERSLERİ (MÜFREDAT) ====================
        public IActionResult CourseLessons(int courseId)
        {
            var course = _courseRepository.Get(c => c.Id == courseId, includeProperties: "Category,CreatorUser,Lessons");
            if (course == null)
            {
                return NotFound();
            }

            ViewBag.CourseId = course.Id;
            ViewBag.CourseTitle = course.Title;
            ViewBag.CategoryName = course.Category?.Name ?? "Genel";
            ViewBag.CreatorName = course.CreatorUser?.FullName ?? "Bilinmiyor";

            var lessons = course.Lessons
                .OrderBy(l => l.OrderIndex)
                .ThenBy(l => l.Id)
                .Select(AppMapper.ToViewModel)
                .ToList();

            return View(lessons);
        }

        [HttpGet]
        public IActionResult CreateLesson(int courseId)
        {
            var course = _courseRepository.GetById(courseId);
            if (course == null)
            {
                return NotFound();
            }

            var existingCount = _lessonRepository.Count(l => l.CourseId == courseId);
            ViewBag.CourseTitle = course.Title;

            return View(new LessonViewModel
            {
                CourseId = courseId,
                OrderIndex = existingCount + 1
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateLesson(LessonViewModel model)
        {
            var course = _courseRepository.GetById(model.CourseId);
            if (course == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseTitle = course.Title;
                return View(model);
            }

            var lesson = AppMapper.ToEntity(model);
            _lessonRepository.Add(lesson);

            TempData["SuccessMessage"] = "Ders müfredata eklendi.";
            return RedirectToAction(nameof(CourseLessons), new { courseId = model.CourseId });
        }

        [HttpGet]
        public IActionResult EditLesson(int id)
        {
            var lesson = _lessonRepository.Get(l => l.Id == id, includeProperties: "Course");
            if (lesson == null)
            {
                return NotFound();
            }

            ViewBag.CourseTitle = lesson.Course?.Title ?? "";
            return View(AppMapper.ToViewModel(lesson));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditLesson(LessonViewModel model)
        {
            var existing = _lessonRepository.Get(l => l.Id == model.Id, includeProperties: "Course");
            if (existing == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseTitle = existing.Course?.Title ?? "";
                return View(model);
            }

            AppMapper.UpdateEntity(existing, model);
            _lessonRepository.Update(existing);

            TempData["SuccessMessage"] = "Ders bilgileri güncellendi.";
            return RedirectToAction(nameof(CourseLessons), new { courseId = existing.CourseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteLessonAjax(int id)
        {
            var lesson = _lessonRepository.GetById(id);
            if (lesson == null)
            {
                return Json(new { success = false, message = "Ders bulunamadı." });
            }

            _lessonRepository.Delete(lesson);
            return Json(new { success = true, message = "Ders silindi." });
        }

        // ==================== KATEGORİLER ====================
        public IActionResult Categories()
        {
            var categories = _categoryRepository.GetAll(includeProperties: "Courses")
                .OrderBy(c => c.Name)
                .Select(AppMapper.ToViewModel)
                .ToList();

            return View(categories);
        }

        [HttpGet]
        public IActionResult CreateCategory() => View(new CategoryViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(CategoryViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalized = model.Name.Trim().ToLower();
            if (_categoryRepository.Any(c => c.Name.ToLower() == normalized))
            {
                ModelState.AddModelError("Name", "Bu isimde bir kategori zaten mevcut.");
                return View(model);
            }

            var category = AppMapper.ToEntity(model);
            _categoryRepository.Add(category);

            await NotifyAdminsAsync("category", $"Yeni kategori eklendi: {category.Name}");
            TempData["SuccessMessage"] = "Kategori başarıyla eklendi.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public IActionResult EditCategory(int id)
        {
            var category = _categoryRepository.Get(c => c.Id == id, includeProperties: "Courses");
            if (category == null)
            {
                return NotFound();
            }

            return View(AppMapper.ToViewModel(category));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCategory(CategoryViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existing = _categoryRepository.GetById(model.Id);
            if (existing == null)
            {
                return NotFound();
            }

            var normalized = model.Name.Trim().ToLower();
            if (_categoryRepository.Any(c => c.Id != model.Id && c.Name.ToLower() == normalized))
            {
                ModelState.AddModelError("Name", "Bu isimde başka bir kategori zaten mevcut.");
                return View(model);
            }

            AppMapper.UpdateEntity(existing, model);
            _categoryRepository.Update(existing);

            TempData["SuccessMessage"] = "Kategori başarıyla güncellendi.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteCategoryAjax(int id)
        {
            var category = _categoryRepository.GetById(id);
            if (category == null)
            {
                return Json(new { success = false, message = "Kategori bulunamadı." });
            }

            if (_courseRepository.Any(c => c.CategoryId == id))
            {
                return Json(new
                {
                    success = false,
                    message = "Bu kategoriye bağlı eğitimler olduğu için silinemez. Önce eğitimlerin kategorisini değiştirin."
                });
            }

            _categoryRepository.Delete(category);
            return Json(new { success = true, message = "Kategori başarıyla silindi." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> QuickAddCategoryAjax(string name, string? description)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "Kategori adı boş bırakılamaz." });
            }

            var trimmedName = name.Trim();
            var normalized = trimmedName.ToLower();
            if (_categoryRepository.Any(c => c.Name.ToLower() == normalized))
            {
                return Json(new { success = false, message = "Bu kategori zaten mevcut." });
            }

            var category = new Category
            {
                Name = trimmedName,
                Description = description?.Trim(),
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            _categoryRepository.Add(category);
            await NotifyAdminsAsync("category", $"Yeni kategori eklendi: {category.Name}");

            return Json(new
            {
                success = true,
                message = "Kategori eklendi ve seçildi.",
                category = new { id = category.Id, name = category.Name }
            });
        }

        // ==================== YORUM MODERASYONU ====================
        public IActionResult Reviews(string? search, int? rating)
        {
            var reviews = _reviewRepository.GetAll(includeProperties: "Course,User")
                .OrderByDescending(r => r.UpdatedDate ?? r.CreatedDate)
                .Select(AppMapper.ToViewModel)
                .ToList();

            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
            {
                reviews = reviews.Where(r => r.Rating == rating.Value).ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                reviews = reviews.Where(r =>
                    r.Comment.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    r.CourseTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    r.UserFullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    r.UserName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.SearchQuery = search;
            ViewBag.SelectedRating = rating;

            return View(reviews);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DeleteReviewAjax(int id)
        {
            var review = _reviewRepository.Get(r => r.Id == id, includeProperties: "Course");
            if (review == null)
            {
                return Json(new { success = false, message = "Yorum bulunamadı." });
            }

            var title = review.Course?.Title ?? "Eğitim";
            _reviewRepository.Delete(review);
            await NotifyAdminsAsync("review", $"Yorum moderasyonla silindi ({title}).");
            return Json(new { success = true, message = "Yorum başarıyla silindi." });
        }

        // ==================== SATIŞ/KAYIT, SEPET VE FAVORİ TAKİBİ ====================
        public IActionResult Activities(string? type, string? search)
        {
            var list = new List<ActivityItemViewModel>();

            if (string.IsNullOrEmpty(type) || type == "Kayıt")
            {
                var enrollments = _enrollmentRepository.GetAll(includeProperties: "Course,Course.Category,User");
                list.AddRange(enrollments.Select(AppMapper.ToActivityViewModel));
            }

            if (string.IsNullOrEmpty(type) || type == "Sepet")
            {
                var cartItems = _cartRepository.GetAll(includeProperties: "Course,Course.Category,User");
                list.AddRange(cartItems.Select(AppMapper.ToActivityViewModel));
            }

            if (string.IsNullOrEmpty(type) || type == "Favori")
            {
                var favorites = _favoriteRepository.GetAll(includeProperties: "Course,Course.Category,User");
                list.AddRange(favorites.Select(AppMapper.ToActivityViewModel));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                list = list.Where(a =>
                    a.UserFullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.UserName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.UserEmail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.CourseTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.CategoryName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            list = list.OrderByDescending(a => a.AddedDate).ToList();

            var allEnrollments = _enrollmentRepository.GetAll();
            ViewBag.SelectedType = type;
            ViewBag.SearchQuery = search;
            ViewBag.TotalEnrollCount = allEnrollments.Count;
            ViewBag.TotalRevenue = allEnrollments.Sum(e => e.PricePaid);
            ViewBag.TotalCartCount = _cartRepository.Count();
            ViewBag.TotalFavCount = _favoriteRepository.Count();

            return View(list);
        }

        // ==================== YARDIMCI METOTLAR ====================
        private Task NotifyAdminsAsync(string type, string message)
        {
            return _hubContext.Clients.Group(NotificationHub.AdminsGroup).SendAsync("ReceiveNotification", new
            {
                type,
                message,
                time = DateTime.Now.ToString("HH:mm:ss")
            });
        }

        private List<SelectListItem> GetCategorySelectList()
        {
            return _categoryRepository.GetAll(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                .ToList();
        }

        private async Task<(string? ImageUrl, string? Error)> SaveImageAsync(IFormFile? imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return (null, null);
            }

            if (imageFile.Length > MaxImageBytes)
            {
                return (null, "Eğitim görseli en fazla 3 MB olabilir.");
            }

            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return (null, "Yalnızca .jpg, .jpeg, .png, .webp veya .gif uzantılı görseller yüklenebilir.");
            }

            var uploadsFolder = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return ("/images/" + fileName, null);
        }

        private void DeletePhysicalImage(string? imageUrl, bool profilesFolder = false)
        {
            if (string.IsNullOrEmpty(imageUrl))
            {
                return;
            }

            var expectedPrefix = profilesFolder ? "/images/profiles/" : "/images/";
            if (!imageUrl.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = Path.GetFileName(imageUrl);
            if (!profilesFolder && fileName.StartsWith("seed-", StringComparison.OrdinalIgnoreCase))
            {
                return; // Örnek seed kapak görsellerini koru
            }

            var fullPath = profilesFolder
                ? Path.Combine(_env.WebRootPath, "images", "profiles", fileName)
                : Path.Combine(_env.WebRootPath, "images", fileName);

            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        private static string TranslateRole(string role) => role switch
        {
            "Admin" => "Admin",
            "Instructor" => "Eğitmen",
            "User" => "Öğrenci",
            _ => role
        };
    }
}
