using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UgurEgitim.Models;
using UgurEgitim.Repositories;

namespace UgurEgitim.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IRepository<Course> _courseRepository;

        public AdminController(IRepository<Course> courseRepository)
        {
            _courseRepository = courseRepository;
        }

        public IActionResult Index()
        {
            var courses = _courseRepository.GetAll();
            return View(courses);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Course course, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(course);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                var extension = Path.GetExtension(imageFile.FileName);
                var fileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                course.ImageUrl = "/images/" + fileName;
            }

            course.CreatedDate = DateTime.Now;
            _courseRepository.Add(course);
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var course = _courseRepository.GetById(id);
            if (course == null)
            {
                return NotFound();
            }
            return View(course);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Course course, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(course);
            }

            var existingCourse = _courseRepository.GetById(course.Id);
            if (existingCourse == null)
            {
                return NotFound();
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                var extension = Path.GetExtension(imageFile.FileName);
                var fileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                existingCourse.ImageUrl = "/images/" + fileName;
            }

            // Eski kayıtlarda 01.01.0001 kalan kayıt tarihini düzeltildi
            if (existingCourse.CreatedDate.Year < 2000)
            {
                existingCourse.CreatedDate = DateTime.Now;
            }

            existingCourse.Title = course.Title;
            existingCourse.Category = course.Category;
            existingCourse.ShortDescription = course.ShortDescription;
            existingCourse.Description = course.Description;
            existingCourse.Price = course.Price;
            existingCourse.Instructor = course.Instructor;
            existingCourse.IsActive = course.IsActive;
            existingCourse.UpdatedDate = DateTime.Now;

            _courseRepository.Update(existingCourse);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public JsonResult DeleteAjax(int id)
        {
            var course = _courseRepository.GetById(id);
            if (course == null)
            {
                return Json(new { success = false, message = "Eğitim bulunamadı." });
            }

            _courseRepository.Delete(course);
            return Json(new { success = true, message = "Eğitim başarıyla silindi." });
        }
    }
}