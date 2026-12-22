using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UgurEgitim.Models;
using UgurEgitim.Repositories;

namespace UgurEgitim.ViewComponents
{
    public class NavbarCountsViewModel
    {
        public bool IsAuthenticated { get; set; }
        public int CartCount { get; set; }
        public int FavCount { get; set; }
        public int EnrolledCount { get; set; }
    }

    public class NavbarCountsViewComponent : ViewComponent
    {
        private readonly IRepository<CartItem> _cartRepository;
        private readonly IRepository<Favorite> _favoriteRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly UserManager<AppUser> _userManager;

        public NavbarCountsViewComponent(
            IRepository<CartItem> cartRepository,
            IRepository<Favorite> favoriteRepository,
            IRepository<Enrollment> enrollmentRepository,
            UserManager<AppUser> userManager)
        {
            _cartRepository = cartRepository;
            _favoriteRepository = favoriteRepository;
            _enrollmentRepository = enrollmentRepository;
            _userManager = userManager;
        }

        public IViewComponentResult Invoke()
        {
            var userId = _userManager.GetUserId(HttpContext.User);
            if (string.IsNullOrEmpty(userId))
            {
                return View(new NavbarCountsViewModel());
            }

            var model = new NavbarCountsViewModel
            {
                IsAuthenticated = true,
                CartCount = _cartRepository.Count(c =>
                    c.UserId == userId &&
                    c.Course != null &&
                    c.Course.IsActive &&
                    c.Course.Category != null &&
                    c.Course.Category.IsActive),
                FavCount = _favoriteRepository.Count(f =>
                    f.UserId == userId &&
                    f.Course != null &&
                    f.Course.IsActive &&
                    f.Course.Category != null &&
                    f.Course.Category.IsActive),
                EnrolledCount = _enrollmentRepository.Count(e => e.UserId == userId)
            };

            return View(model);
        }
    }
}
