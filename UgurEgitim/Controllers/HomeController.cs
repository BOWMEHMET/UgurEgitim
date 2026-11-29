using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using UgurEgitim.Models;
using UgurEgitim.Repositories;

namespace UgurEgitim.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<CartItem> _cartRepository;
        private readonly IRepository<Favorite> _favoriteRepository;

        public HomeController(
            IRepository<Course> courseRepository,
            IRepository<CartItem> cartRepository,
            IRepository<Favorite> favoriteRepository)
        {
            _courseRepository = courseRepository;
            _cartRepository = cartRepository;
            _favoriteRepository = favoriteRepository;
        }

        private void SetHeaderCounts()
        {
            ViewBag.CartCount = _cartRepository.GetAll().Count;
            ViewBag.FavCount = _favoriteRepository.GetAll().Count;
            ViewBag.FavoriteIds = _favoriteRepository.GetAll().Select(f => f.CourseId).ToList();
        }

        public IActionResult Index(string? search, string? category)
        {
            SetHeaderCounts();

            var courses = _courseRepository.GetAll(c => c.IsActive);

            if (!string.IsNullOrEmpty(category))
            {
                courses = courses.Where(c => c.Category == category).ToList();
            }

            if (!string.IsNullOrEmpty(search))
            {
                courses = courses.Where(c =>
                    c.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    c.ShortDescription.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.SelectedCategory = category;
            ViewBag.SearchQuery = search;

            return View(courses);
        }

        // Eğitim Detay Sayfası
        public IActionResult Details(int id)
        {
            SetHeaderCounts();

            var course = _courseRepository.GetById(id);
            if (course == null || !course.IsActive)
            {
                return NotFound();
            }

            ViewBag.IsFavorite = _favoriteRepository.Get(f => f.CourseId == id) != null;
            return View(course);
        }

        // AJAX İle Sepete Ekleme
        [HttpPost]
        public JsonResult AddToCartAjax(int courseId)
        {
            var existing = _cartRepository.Get(c => c.CourseId == courseId);
            if (existing != null)
            {
                return Json(new
                {
                    success = false,
                    message = "Bu eğitim zaten sepetinizde bulunuyor.",
                    cartCount = _cartRepository.GetAll().Count
                });
            }

            _cartRepository.Add(new CartItem { CourseId = courseId });
            return Json(new
            {
                success = true,
                message = "Eğitim sepetinize eklendi!",
                cartCount = _cartRepository.GetAll().Count
            });
        }

        // AJAX İle Favorilere Ekleme / Çıkarma (Kalp Butonu)
        [HttpPost]
        public JsonResult ToggleFavoriteAjax(int courseId)
        {
            var existing = _favoriteRepository.Get(f => f.CourseId == courseId);
            bool isFavorited;

            if (existing != null)
            {
                _favoriteRepository.Delete(existing);
                isFavorited = false;
            }
            else
            {
                _favoriteRepository.Add(new Favorite { CourseId = courseId });
                isFavorited = true;
            }

            return Json(new
            {
                success = true,
                isFavorited = isFavorited,
                favCount = _favoriteRepository.GetAll().Count
            });
        }

        // Sepet Sayfası
        public IActionResult Cart()
        {
            SetHeaderCounts();

            var cartItems = _cartRepository.GetAll();
            var coursesInCart = new List<Course>();

            foreach (var item in cartItems)
            {
                var course = _courseRepository.GetById(item.CourseId);
                if (course != null)
                {
                    coursesInCart.Add(course);
                }
            }

            return View(coursesInCart);
        }

        // Sepetten Eğitim Çıkarma
        [HttpPost]
        public IActionResult RemoveFromCart(int courseId)
        {
            var item = _cartRepository.Get(c => c.CourseId == courseId);
            if (item != null)
            {
                _cartRepository.Delete(item);
            }
            return RedirectToAction("Cart");
        }

        // Favori Eğitimler Sayfası
        public IActionResult Favorites()
        {
            SetHeaderCounts();

            var favItems = _favoriteRepository.GetAll();
            var favoriteCourses = new List<Course>();

            foreach (var item in favItems)
            {
                var course = _courseRepository.GetById(item.CourseId);
                if (course != null)
                {
                    favoriteCourses.Add(course);
                }
            }

            return View(favoriteCourses);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}