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
    [Authorize(Roles = "Instructor,Admin")]
    public class InstructorController : Controller
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<Lesson> _lessonRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxImageBytes = 3 * 1024 * 1024; // 3 MB

        public InstructorController(
            IRepository<Course> courseRepository,
            IRepository<Category> categoryRepository,
            IRepository<Lesson> lessonRepository,
            IRepository<Enrollment> enrollmentRepository,
            UserManager<AppUser> userManager,
            IHubContext<NotificationHub> hubContext,
            IWebHostEnvironment env)
        {
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
            _lessonRepository = lessonRepository;
            _enrollmentRepository = enrollmentRepository;
            _userManager = userManager;
            _hubContext = hubContext;
            _env = env;
        }

        // ==================== EĞİTİMLERİM & İSTATİSTİKLER ====================
        public IActionResult Index()
        {
            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var courses = _courseRepository.GetAll(
                filter: isAdmin ? null : c => c.CreatorUserId == userId,
                includeProperties: "Category,CreatorUser,CartItems,Favorites,Enrollments,Lessons,Reviews")
                .OrderByDescending(c => c.CreatedDate)
                .ToList();

            var enrollments = _enrollmentRepository.GetAll(
                filter: isAdmin ? null : e => e.Course != null && e.Course.CreatorUserId == userId);

            var allReviews = courses.SelectMany(c => c.Reviews ?? Enumerable.Empty<Review>()).ToList();

            ViewBag.IsAdminView = isAdmin;
            ViewBag.TotalCourses = courses.Count;
            ViewBag.ActiveCourses = courses.Count(c => c.IsActive);
            ViewBag.TotalLessons = courses.Sum(c => c.Lessons?.Count ?? 0);
            ViewBag.TotalEnrollments = enrollments.Count;
            ViewBag.TotalRevenue = enrollments.Sum(e => e.PricePaid);
            ViewBag.AverageRating = allReviews.Count > 0 ? Math.Round(allReviews.Average(r => r.Rating), 1) : 0.0;
            ViewBag.TotalReviews = allReviews.Count;

            return View(courses.Select(c => AppMapper.ToCardViewModel(c)).ToList());
        }

        // ==================== EĞİTİM EKLEME ====================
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

            var user = await _userManager.GetUserAsync(User);
            var course = AppMapper.ToEntity(model, user?.Id, imageUrl);
            _courseRepository.Add(course);

            await NotifyAdminsAsync("course", $"Yeni eğitim eklendi: {course.Title} ({user?.FullName ?? "Eğitmen"})");
            TempData["SuccessMessage"] = "Eğitiminiz başarıyla oluşturuldu. Şimdi müfredat derslerini ekleyebilirsiniz.";
            return RedirectToAction(nameof(CourseLessons), new { courseId = course.Id });
        }

        // ==================== EĞİTİM DÜZENLEME ====================
        [HttpGet]
        public IActionResult EditCourse(int id)
        {
            var course = _courseRepository.Get(c => c.Id == id, includeProperties: "Lessons");
            if (course == null)
            {
                return NotFound();
            }

            if (!CanAccessCourse(course))
            {
                return Forbid();
            }

            var model = AppMapper.ToFormViewModel(course);
            model.Categories = GetCategorySelectList();
            ViewBag.LessonCount = course.Lessons?.Count ?? 0;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(CourseFormViewModel model)
        {
            var existingCourse = _courseRepository.Get(c => c.Id == model.Id, includeProperties: "Lessons");
            if (existingCourse == null)
            {
                return NotFound();
            }

            if (!CanAccessCourse(existingCourse))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                model.Categories = GetCategorySelectList();
                ViewBag.LessonCount = existingCourse.Lessons?.Count ?? 0;
                return View(model);
            }

            var (newImageUrl, error) = await SaveImageAsync(model.ImageFile);
            if (error != null)
            {
                ModelState.AddModelError("ImageFile", error);
                model.Categories = GetCategorySelectList();
                ViewBag.LessonCount = existingCourse.Lessons?.Count ?? 0;
                return View(model);
            }

            if (!string.IsNullOrEmpty(newImageUrl))
            {
                DeletePhysicalImage(existingCourse.ImageUrl);
            }

            AppMapper.UpdateEntity(existingCourse, model, newImageUrl);
            _courseRepository.Update(existingCourse);

            TempData["SuccessMessage"] = "Eğitim bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // ==================== EĞİTİM SİLME (AJAX) ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DeleteCourseAjax(int id)
        {
            var course = _courseRepository.GetById(id);
            if (course == null)
            {
                return Json(new { success = false, message = "Eğitim bulunamadı." });
            }

            if (!CanAccessCourse(course))
            {
                return Json(new { success = false, message = "Bu eğitimi silme yetkiniz yok." });
            }

            var title = course.Title;
            var imageUrl = course.ImageUrl;
            _courseRepository.Delete(course);
            DeletePhysicalImage(imageUrl);

            await NotifyAdminsAsync("course", $"Eğitim silindi: {title}");
            return Json(new { success = true, message = "Eğitim başarıyla silindi." });
        }

        // ==================== MÜFREDAT / DERS YÖNETİMİ ====================
        public IActionResult CourseLessons(int courseId)
        {
            var course = _courseRepository.Get(c => c.Id == courseId, includeProperties: "Category,Lessons");
            if (course == null)
            {
                return NotFound();
            }

            if (!CanAccessCourse(course))
            {
                return Forbid();
            }

            ViewBag.CourseId = course.Id;
            ViewBag.CourseTitle = course.Title;
            ViewBag.CategoryName = course.Category?.Name ?? "Genel";

            var lessons = (course.Lessons ?? Enumerable.Empty<Lesson>())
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

            if (!CanAccessCourse(course))
            {
                return Forbid();
            }

            var count = _lessonRepository.Count(l => l.CourseId == courseId);
            ViewBag.CourseTitle = course.Title;

            return View(new LessonViewModel
            {
                CourseId = courseId,
                OrderIndex = count + 1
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

            if (!CanAccessCourse(course))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseTitle = course.Title;
                return View(model);
            }

            _lessonRepository.Add(AppMapper.ToEntity(model));
            TempData["SuccessMessage"] = "Ders müfredata eklendi.";
            return RedirectToAction(nameof(CourseLessons), new { courseId = model.CourseId });
        }

        [HttpGet]
        public IActionResult EditLesson(int id)
        {
            var lesson = _lessonRepository.Get(l => l.Id == id, includeProperties: "Course");
            if (lesson == null || lesson.Course == null)
            {
                return NotFound();
            }

            if (!CanAccessCourse(lesson.Course))
            {
                return Forbid();
            }

            ViewBag.CourseTitle = lesson.Course.Title;
            return View(AppMapper.ToViewModel(lesson));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditLesson(LessonViewModel model)
        {
            var existing = _lessonRepository.Get(l => l.Id == model.Id, includeProperties: "Course");
            if (existing == null || existing.Course == null)
            {
                return NotFound();
            }

            if (!CanAccessCourse(existing.Course))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CourseTitle = existing.Course.Title;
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
            var lesson = _lessonRepository.Get(l => l.Id == id, includeProperties: "Course");
            if (lesson == null || lesson.Course == null)
            {
                return Json(new { success = false, message = "Ders bulunamadı." });
            }

            if (!CanAccessCourse(lesson.Course))
            {
                return Json(new { success = false, message = "Bu dersi silme yetkiniz yok." });
            }

            _lessonRepository.Delete(lesson);
            return Json(new { success = true, message = "Ders silindi." });
        }

        // ==================== ÖĞRENCİ / SATIŞ TAKİBİ ====================
        public IActionResult Students(int? courseId)
        {
            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var myCourses = _courseRepository.GetAll(
                filter: isAdmin ? null : c => c.CreatorUserId == userId)
                .OrderBy(c => c.Title)
                .ToList();

            var enrollments = _enrollmentRepository.GetAll(
                filter: isAdmin
                    ? e => !courseId.HasValue || e.CourseId == courseId.Value
                    : e => e.Course != null && e.Course.CreatorUserId == userId && (!courseId.HasValue || e.CourseId == courseId.Value),
                includeProperties: "User,Course,Course.Category")
                .OrderByDescending(e => e.EnrolledDate)
                .Select(AppMapper.ToActivityViewModel)
                .ToList();

            ViewBag.MyCourses = myCourses
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Title })
                .ToList();
            ViewBag.SelectedCourseId = courseId;
            ViewBag.TotalRevenue = enrollments.Sum(e => e.CoursePrice);

            return View(enrollments);
        }

        // ==================== YARDIMCI METOTLAR ====================
        private bool CanAccessCourse(Course course)
        {
            return User.IsInRole("Admin") || course.CreatorUserId == _userManager.GetUserId(User);
        }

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

        private void DeletePhysicalImage(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith("/images/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = Path.GetFileName(imageUrl);
            if (fileName.StartsWith("seed-", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fullPath = Path.Combine(_env.WebRootPath, "images", fileName);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
    }
}
