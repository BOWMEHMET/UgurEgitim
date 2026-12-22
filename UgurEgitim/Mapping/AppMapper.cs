using UgurEgitim.Infrastructure;
using UgurEgitim.Models;
using UgurEgitim.ViewModels;

namespace UgurEgitim.Mapping
{
    public static class AppMapper
    {
        public static CourseCardViewModel ToCardViewModel(
            Course course,
            HashSet<int>? favoriteIds = null,
            HashSet<int>? cartIds = null,
            HashSet<int>? enrolledIds = null)
        {
            var reviewCount = course.Reviews?.Count ?? 0;
            var avgRating = reviewCount > 0 ? Math.Round(course.Reviews!.Average(r => r.Rating), 1) : 0;

            return new CourseCardViewModel
            {
                Id = course.Id,
                Title = course.Title,
                ShortDescription = course.ShortDescription,
                Price = course.Price,
                Level = course.Level,
                ImageUrl = course.ImageUrl,
                CategoryId = course.CategoryId,
                CategoryName = course.Category?.Name ?? "Genel",
                CategoryIsActive = course.Category?.IsActive ?? true,
                CreatorUserId = course.CreatorUserId,
                CreatorName = course.CreatorUser?.FullName ?? "Bilinmiyor",
                CreatedDate = course.CreatedDate,
                UpdatedDate = course.UpdatedDate,
                IsActive = course.IsActive,
                IsFavorite = favoriteIds != null && favoriteIds.Contains(course.Id),
                IsInCart = cartIds != null && cartIds.Contains(course.Id),
                IsEnrolled = enrolledIds != null && enrolledIds.Contains(course.Id),
                FavoriteCount = course.Favorites?.Count ?? 0,
                CartCount = course.CartItems?.Count ?? 0,
                EnrollmentCount = course.Enrollments?.Count ?? 0,
                LessonCount = course.Lessons?.Count ?? 0,
                TotalDurationMinutes = course.Lessons?.Sum(l => l.DurationMinutes) ?? 0,
                AverageRating = avgRating,
                ReviewCount = reviewCount
            };
        }

        public static CourseDetailViewModel ToDetailViewModel(
            Course course,
            bool isFavorite = false,
            bool isInCart = false,
            bool isEnrolled = false,
            bool canManage = false,
            string? currentUserId = null)
        {
            var lessons = (course.Lessons ?? Enumerable.Empty<Lesson>())
                .OrderBy(l => l.OrderIndex)
                .ThenBy(l => l.Id)
                .Select(ToViewModel)
                .ToList();

            var reviews = (course.Reviews ?? Enumerable.Empty<Review>())
                .OrderByDescending(r => r.UpdatedDate ?? r.CreatedDate)
                .Select(ToViewModel)
                .ToList();

            var avgRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : 0;

            return new CourseDetailViewModel
            {
                Id = course.Id,
                Title = course.Title,
                ShortDescription = course.ShortDescription,
                Description = course.Description,
                Price = course.Price,
                Level = course.Level,
                ImageUrl = course.ImageUrl,
                CategoryId = course.CategoryId,
                CategoryName = course.Category?.Name ?? "Genel",
                CreatorUserId = course.CreatorUserId,
                CreatorName = course.CreatorUser?.FullName ?? "Bilinmiyor",
                CreatorUserName = course.CreatorUser?.UserName ?? "-",
                CreatedDate = course.CreatedDate,
                UpdatedDate = course.UpdatedDate,
                IsActive = course.IsActive,
                IsFavorite = isFavorite,
                IsInCart = isInCart,
                IsEnrolled = isEnrolled,
                CanManage = canManage,
                FavoriteCount = course.Favorites?.Count ?? 0,
                EnrollmentCount = course.Enrollments?.Count ?? 0,
                TotalDurationMinutes = lessons.Sum(l => l.DurationMinutes),
                AverageRating = avgRating,
                ReviewCount = reviews.Count,
                Lessons = lessons,
                Reviews = reviews,
                CurrentUserReview = string.IsNullOrEmpty(currentUserId)
                    ? null
                    : reviews.FirstOrDefault(r => r.UserId == currentUserId)
            };
        }

        public static CourseFormViewModel ToFormViewModel(Course course)
        {
            return new CourseFormViewModel
            {
                Id = course.Id,
                Title = course.Title,
                ShortDescription = course.ShortDescription,
                Description = course.Description,
                Price = course.Price,
                Level = course.Level,
                CategoryId = course.CategoryId,
                ImageUrl = course.ImageUrl,
                IsActive = course.IsActive,
                CreatedDate = course.CreatedDate
            };
        }

        public static Course ToEntity(CourseFormViewModel vm, string? creatorUserId, string? imageUrl)
        {
            return new Course
            {
                Title = vm.Title.Trim(),
                ShortDescription = vm.ShortDescription.Trim(),
                Description = vm.Description.Trim(),
                Price = vm.Price,
                Level = vm.Level,
                CategoryId = vm.CategoryId,
                CreatorUserId = creatorUserId,
                ImageUrl = imageUrl,
                IsActive = vm.IsActive,
                CreatedDate = DateTime.Now
            };
        }

        public static void UpdateEntity(Course existing, CourseFormViewModel vm, string? newImageUrl)
        {
            existing.Title = vm.Title.Trim();
            existing.ShortDescription = vm.ShortDescription.Trim();
            existing.Description = vm.Description.Trim();
            existing.Price = vm.Price;
            existing.Level = vm.Level;
            existing.CategoryId = vm.CategoryId;
            existing.IsActive = vm.IsActive;

            if (!string.IsNullOrEmpty(newImageUrl))
            {
                existing.ImageUrl = newImageUrl;
            }

            if (existing.CreatedDate.Year < 2000)
            {
                existing.CreatedDate = DateTime.Now;
            }

            existing.UpdatedDate = DateTime.Now;
        }

        public static CategoryViewModel ToViewModel(Category category)
        {
            return new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive,
                CreatedDate = category.CreatedDate,
                CourseCount = category.Courses?.Count ?? 0
            };
        }

        public static Category ToEntity(CategoryViewModel vm)
        {
            return new Category
            {
                Name = vm.Name.Trim(),
                Description = vm.Description?.Trim(),
                IsActive = vm.IsActive,
                CreatedDate = DateTime.Now
            };
        }

        public static void UpdateEntity(Category existing, CategoryViewModel vm)
        {
            existing.Name = vm.Name.Trim();
            existing.Description = vm.Description?.Trim();
            existing.IsActive = vm.IsActive;
        }

        public static LessonViewModel ToViewModel(Lesson lesson)
        {
            return new LessonViewModel
            {
                Id = lesson.Id,
                CourseId = lesson.CourseId,
                Title = lesson.Title,
                DurationMinutes = lesson.DurationMinutes,
                VideoUrl = lesson.VideoUrl,
                TextContent = lesson.TextContent,
                OrderIndex = lesson.OrderIndex,
                IsFreePreview = lesson.IsFreePreview,
                EmbedVideoUrl = VideoUrlHelper.ToYouTubeEmbedUrl(lesson.VideoUrl)
            };
        }

        public static Lesson ToEntity(LessonViewModel vm)
        {
            return new Lesson
            {
                CourseId = vm.CourseId,
                Title = vm.Title.Trim(),
                DurationMinutes = vm.DurationMinutes,
                VideoUrl = vm.VideoUrl?.Trim(),
                TextContent = vm.TextContent?.Trim(),
                OrderIndex = vm.OrderIndex,
                IsFreePreview = vm.IsFreePreview,
                CreatedDate = DateTime.Now
            };
        }

        public static void UpdateEntity(Lesson existing, LessonViewModel vm)
        {
            existing.Title = vm.Title.Trim();
            existing.DurationMinutes = vm.DurationMinutes;
            existing.VideoUrl = vm.VideoUrl?.Trim();
            existing.TextContent = vm.TextContent?.Trim();
            existing.OrderIndex = vm.OrderIndex;
            existing.IsFreePreview = vm.IsFreePreview;
        }

        public static ReviewViewModel ToViewModel(Review review)
        {
            return new ReviewViewModel
            {
                Id = review.Id,
                CourseId = review.CourseId,
                UserId = review.UserId,
                UserFullName = review.User?.FullName ?? "Kullanıcı",
                UserName = review.User?.UserName ?? "-",
                UserProfileImageUrl = review.User?.ProfileImageUrl,
                CourseTitle = review.Course?.Title ?? "-",
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedDate = review.CreatedDate,
                UpdatedDate = review.UpdatedDate
            };
        }

        public static ActivityItemViewModel ToActivityViewModel(CartItem item)
        {
            return new ActivityItemViewModel
            {
                Id = item.Id,
                ActivityType = "Sepet",
                UserId = item.UserId,
                UserFullName = item.User?.FullName ?? "Bilinmiyor",
                UserName = item.User?.UserName ?? "-",
                UserEmail = item.User?.Email ?? "-",
                CourseId = item.CourseId,
                CourseTitle = item.Course?.Title ?? "Silinmiş Eğitim",
                CategoryName = item.Course?.Category?.Name ?? "Genel",
                CoursePrice = item.Course?.Price ?? 0,
                AddedDate = item.AddedDate
            };
        }

        public static ActivityItemViewModel ToActivityViewModel(Favorite item)
        {
            return new ActivityItemViewModel
            {
                Id = item.Id,
                ActivityType = "Favori",
                UserId = item.UserId,
                UserFullName = item.User?.FullName ?? "Bilinmiyor",
                UserName = item.User?.UserName ?? "-",
                UserEmail = item.User?.Email ?? "-",
                CourseId = item.CourseId,
                CourseTitle = item.Course?.Title ?? "Silinmiş Eğitim",
                CategoryName = item.Course?.Category?.Name ?? "Genel",
                CoursePrice = item.Course?.Price ?? 0,
                AddedDate = item.AddedDate
            };
        }

        public static ActivityItemViewModel ToActivityViewModel(Enrollment item)
        {
            return new ActivityItemViewModel
            {
                Id = item.Id,
                ActivityType = "Kayıt",
                UserId = item.UserId,
                UserFullName = item.User?.FullName ?? "Bilinmiyor",
                UserName = item.User?.UserName ?? "-",
                UserEmail = item.User?.Email ?? "-",
                CourseId = item.CourseId,
                CourseTitle = item.Course?.Title ?? "Silinmiş Eğitim",
                CategoryName = item.Course?.Category?.Name ?? "Genel",
                CoursePrice = item.PricePaid,
                AddedDate = item.EnrolledDate
            };
        }

        public static AdminUserViewModel ToAdminUserViewModel(
            AppUser user,
            string role,
            int courseCount = 0,
            int enrollmentCount = 0,
            int cartCount = 0,
            int favoriteCount = 0,
            int reviewCount = 0)
        {
            return new AdminUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "-",
                Email = user.Email ?? "-",
                ProfileImageUrl = user.ProfileImageUrl,
                Role = role,
                IsLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow,
                CreatedDate = user.CreatedDate,
                LastActiveDate = user.LastActiveDate,
                CourseCount = courseCount,
                EnrollmentCount = enrollmentCount,
                CartCount = cartCount,
                FavoriteCount = favoriteCount,
                ReviewCount = reviewCount
            };
        }
    }
}
