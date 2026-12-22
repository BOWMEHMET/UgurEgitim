using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UgurEgitim.Models;
using UgurEgitim.Repositories;
using UgurEgitim.ViewModels;

namespace UgurEgitim.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Favorite> _favoriteRepository;
        private readonly IRepository<CartItem> _cartRepository;
        private readonly IRepository<Review> _reviewRepository;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxImageBytes = 3 * 1024 * 1024; // 3 MB

        public ProfileController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IRepository<Enrollment> enrollmentRepository,
            IRepository<Course> courseRepository,
            IRepository<Favorite> favoriteRepository,
            IRepository<CartItem> cartRepository,
            IRepository<Review> reviewRepository,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _enrollmentRepository = enrollmentRepository;
            _courseRepository = courseRepository;
            _favoriteRepository = favoriteRepository;
            _cartRepository = cartRepository;
            _reviewRepository = reviewRepository;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(await BuildProfileViewModelAsync(user));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                var vm = await BuildProfileViewModelAsync(user);
                vm.FullName = model.FullName;
                return View(vm);
            }

            if (model.ProfileImageFile != null && model.ProfileImageFile.Length > 0)
            {
                var (newUrl, error) = await SaveProfileImageAsync(model.ProfileImageFile);
                if (error != null)
                {
                    ModelState.AddModelError("ProfileImageFile", error);
                    var vm = await BuildProfileViewModelAsync(user);
                    vm.FullName = model.FullName;
                    return View(vm);
                }

                DeleteProfileImage(user.ProfileImageUrl);
                user.ProfileImageUrl = newUrl;
            }

            user.FullName = model.FullName.Trim();
            user.LastActiveDate = DateTime.Now;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(await BuildProfileViewModelAsync(user));
            }

            TempData["SuccessMessage"] = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePhoto()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null && !string.IsNullOrEmpty(user.ProfileImageUrl))
            {
                DeleteProfileImage(user.ProfileImageUrl);
                user.ProfileImageUrl = null;
                await _userManager.UpdateAsync(user);
                TempData["SuccessMessage"] = "Profil fotoğrafınız kaldırıldı.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirildi.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, TranslatePasswordError(error));
            }

            return View(model);
        }

        private async Task<ProfileViewModel> BuildProfileViewModelAsync(AppUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            return new ProfileViewModel
            {
                FullName = user.FullName,
                UserName = user.UserName ?? "-",
                Email = user.Email ?? "-",
                Role = roles.FirstOrDefault() ?? "User",
                ProfileImageUrl = user.ProfileImageUrl,
                CreatedDate = user.CreatedDate,
                LastActiveDate = user.LastActiveDate,
                EnrolledCount = _enrollmentRepository.Count(e => e.UserId == user.Id),
                CreatedCourseCount = _courseRepository.Count(c => c.CreatorUserId == user.Id),
                FavoriteCount = _favoriteRepository.Count(f => f.UserId == user.Id),
                CartCount = _cartRepository.Count(c => c.UserId == user.Id),
                ReviewCount = _reviewRepository.Count(r => r.UserId == user.Id)
            };
        }

        private async Task<(string? ImageUrl, string? Error)> SaveProfileImageAsync(IFormFile file)
        {
            if (file.Length > MaxImageBytes)
            {
                return (null, "Profil fotoğrafı en fazla 3 MB olabilir.");
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                return (null, "Yalnızca .jpg, .jpeg, .png, .webp veya .gif dosyaları yüklenebilir.");
            }

            var folder = Path.Combine(_env.WebRootPath, "images", "profiles");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return ("/images/profiles/" + fileName, null);
        }

        private void DeleteProfileImage(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith("/images/profiles/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = Path.GetFileName(imageUrl);
            var fullPath = Path.Combine(_env.WebRootPath, "images", "profiles", fileName);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        private static string TranslatePasswordError(IdentityError error)
        {
            return error.Code switch
            {
                "PasswordMismatch" => "Mevcut şifrenizi hatalı girdiniz.",
                "PasswordTooShort" => "Yeni şifre en az 6 karakter olmalıdır.",
                "PasswordRequiresDigit" => "Yeni şifre en az bir rakam (0-9) içermelidir.",
                "PasswordRequiresLower" => "Yeni şifre en az bir küçük harf (a-z) içermelidir.",
                "PasswordRequiresUpper" => "Yeni şifre en az bir büyük harf (A-Z) içermelidir.",
                _ => error.Description
            };
        }
    }
}
