using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using UgurEgitim.Hubs;
using UgurEgitim.Models;
using UgurEgitim.ViewModels;

namespace UgurEgitim.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AccountController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IHubContext<NotificationHub> hubContext)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser != null)
                {
                    return await RedirectByRoleAsync(currentUser);
                }
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var input = model.UserNameOrEmail.Trim();

            var user = input.Contains('@')
                ? await _userManager.FindByEmailAsync(input)
                : await _userManager.FindByNameAsync(input);

            if (user == null)
            {
                user = input.Contains('@')
                    ? await _userManager.FindByNameAsync(input)
                    : await _userManager.FindByEmailAsync(input);
            }

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Kullanıcı adı / e-posta veya şifre hatalı.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                user.LastActiveDate = DateTime.Now;
                await _userManager.UpdateAsync(user);

                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                return await RedirectByRoleAsync(user);
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Hesabınız kilitlidir veya çok fazla hatalı deneme yapıldı. Lütfen yönetici ile iletişime geçin veya daha sonra tekrar deneyin.");
                return View(model);
            }

            ModelState.AddModelError(string.Empty, "Kullanıcı adı / e-posta veya şifre hatalı.");
            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Güvenlik: Kayıt formundan yalnızca User veya Instructor rolü verilebilir.
            var selectedRole = model.AccountType == "Instructor" ? "Instructor" : "User";

            var user = new AppUser
            {
                FullName = model.FullName.Trim(),
                UserName = model.UserName.Trim(),
                Email = model.Email.Trim(),
                EmailConfirmed = true,
                CreatedDate = DateTime.Now,
                LastActiveDate = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, selectedRole);

                var roleText = selectedRole == "Instructor" ? "Eğitmen" : "Öğrenci";
                await _hubContext.Clients.Group(NotificationHub.AdminsGroup).SendAsync("ReceiveNotification", new
                {
                    type = "user",
                    message = $"Yeni üye kaydoldu: {user.FullName} ({roleText})",
                    time = DateTime.Now.ToString("HH:mm:ss")
                });

                await _signInManager.SignInAsync(user, isPersistent: false);
                TempData["SuccessMessage"] = "Hesabınız başarıyla oluşturuldu. Hoş geldiniz!";

                return selectedRole == "Instructor"
                    ? RedirectToAction("Index", "Instructor")
                    : RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
            }

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                user.LastActiveDate = DateTime.Now;
                await _userManager.UpdateAsync(user);
            }

            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private async Task<IActionResult> RedirectByRoleAsync(AppUser user)
        {
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            if (await _userManager.IsInRoleAsync(user, "Instructor"))
            {
                return RedirectToAction("Index", "Instructor");
            }

            return RedirectToAction("Index", "Home");
        }

        private static string TranslateIdentityError(IdentityError error)
        {
            return error.Code switch
            {
                "DuplicateUserName" => "Bu kullanıcı adı zaten kullanılıyor.",
                "DuplicateEmail" => "Bu e-posta adresi zaten kayıtlı.",
                "PasswordTooShort" => "Şifre en az 6 karakter olmalıdır.",
                "PasswordRequiresDigit" => "Şifre en az bir rakam (0-9) içermelidir.",
                "PasswordRequiresLower" => "Şifre en az bir küçük harf (a-z) içermelidir.",
                "PasswordRequiresUpper" => "Şifre en az bir büyük harf (A-Z) içermelidir.",
                "InvalidUserName" => "Kullanıcı adı yalnızca harf, rakam ve izin verilen karakterleri içermelidir.",
                "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
                _ => error.Description
            };
        }
    }
}
