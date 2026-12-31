using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class ReviewController : Controller
    {
        private readonly CareConnectContext _context;
        public ReviewController(CareConnectContext context) { _context = context; }

        [RequireRole(Roles.Patient)]
        public IActionResult SubmitReview(int id)
        {
            if (!IsUserLoggedIn())
            {
                TempData["ErrorMessage"] = "Please login first.";
                return RedirectToAction("Login", "User");
            }

            var appointment = _context.Appointments.Include(a => a.Clinic).ThenInclude(c => c.Doctor)
                .Include(a => a.Review).FirstOrDefault(a => a.Id == id);
            if (appointment == null) { TempData["ErrorMessage"] = "Appointment not found."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (appointment.PatientId != GetCurrentUserId()) { TempData["ErrorMessage"] = "Unauthorized."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (appointment.Status != AppointmentStatus.Completed) { TempData["ErrorMessage"] = "You can review only completed appointments."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (!appointment.CanBeReviewed()) { TempData["ErrorMessage"] = "This appointment was already reviewed."; return RedirectToAction("MyAppointments", "Clinic"); }

            ViewBag.Appointment = appointment;
            return View(new ReviewSubmissionRequest { AppointmentId = id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult SubmitReview(ReviewSubmissionRequest request)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Login", "User"); }

            var appointment = _context.Appointments.Include(a => a.Clinic).FirstOrDefault(a => a.Id == request.AppointmentId);
            if (appointment == null) { TempData["ErrorMessage"] = "Appointment not found."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (appointment.PatientId != GetCurrentUserId()) { TempData["ErrorMessage"] = "Unauthorized."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (appointment.Status != AppointmentStatus.Completed || !appointment.CanBeReviewed())
            {
                TempData["ErrorMessage"] = "This appointment cannot be reviewed.";
                return RedirectToAction("MyAppointments", "Clinic");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Appointment = _context.Appointments.Include(a => a.Clinic).ThenInclude(c => c.Doctor).FirstOrDefault(a => a.Id == request.AppointmentId);
                return View(request);
            }

            var review = new Review
            {
                UserId = GetCurrentUserId(),
                ClinicId = appointment.ClinicId,
                AppointmentId = request.AppointmentId,
                Rating = request.Rating,
                Comment = request.Comment,
                ReviewDate = DateTime.Now,
                UpdatedDate = DateTime.Now
            };
            _context.Reviews.Add(review);
            _context.SaveChanges();
            UpdateClinicRating(appointment.ClinicId);

            TempData["SuccessMessage"] = "Review submitted successfully.";
            return RedirectToAction("MyAppointments", "Clinic");
        }

        public IActionResult ClinicReviews(int id, int? rating = null, string? sortBy = "newest", int page = 1)
        {
            var clinic = _context.Clinics.Include(c => c.Doctor).FirstOrDefault(c => c.Id == id);
            if (clinic == null) { TempData["ErrorMessage"] = "Clinic not found."; return RedirectToAction("AllClinics", "Clinic"); }

            var q = _context.Reviews.Include(r => r.User).Where(r => r.ClinicId == id).AsQueryable();
            if (rating.HasValue) q = q.Where(r => r.Rating == rating.Value);
            q = sortBy switch
            {
                "oldest" => q.OrderBy(r => r.ReviewDate),
                "highest" => q.OrderByDescending(r => r.Rating),
                "lowest" => q.OrderBy(r => r.Rating),
                _ => q.OrderByDescending(r => r.ReviewDate)
            };

            var totalReviews = q.Count();
            const int pageSize = 10;
            var totalPages = (int)Math.Ceiling((double)totalReviews / pageSize);
            var reviewsToShow = q.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Clinic = clinic;
            ViewBag.TotalReviews = totalReviews;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.SelectedRating = rating;
            ViewBag.SortBy = sortBy;
            ViewBag.RatingCounts = Enumerable.Range(1, 5).ToDictionary(i => i, i => _context.Reviews.Count(r => r.ClinicId == id && r.Rating == i));

            return View(reviewsToShow);
        }

        [RequireRole(Roles.Patient)]
        public IActionResult EditReview(int id)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Login", "User"); }
            var review = _context.Reviews.FirstOrDefault(r => r.Id == id);
            if (review == null) { TempData["ErrorMessage"] = "Review not found."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (!review.CanEdit(GetCurrentUserId())) { TempData["ErrorMessage"] = "You cannot edit this review."; return RedirectToAction("MyAppointments", "Clinic"); }

            ViewBag.Clinic = _context.Clinics.FirstOrDefault(c => c.Id == review.ClinicId);
            return View(new ReviewSubmissionRequest { AppointmentId = review.AppointmentId, Rating = review.Rating, Comment = review.Comment });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult EditReview(int id, ReviewSubmissionRequest request)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Login", "User"); }
            var review = _context.Reviews.FirstOrDefault(r => r.Id == id);
            if (review == null) { TempData["ErrorMessage"] = "Review not found."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (!review.CanEdit(GetCurrentUserId())) { TempData["ErrorMessage"] = "You cannot edit this review."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (!ModelState.IsValid)
            {
                ViewBag.Clinic = _context.Clinics.FirstOrDefault(c => c.Id == review.ClinicId);
                return View(request);
            }

            review.Rating = request.Rating;
            review.Comment = request.Comment;
            review.UpdatedDate = DateTime.Now;
            _context.SaveChanges();
            UpdateClinicRating(review.ClinicId);

            TempData["SuccessMessage"] = "Review updated.";
            return RedirectToAction("MyAppointments", "Clinic");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult DeleteReview(int id)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Login", "User"); }
            var review = _context.Reviews.FirstOrDefault(r => r.Id == id);
            if (review == null) { TempData["ErrorMessage"] = "Review not found."; return RedirectToAction("MyAppointments", "Clinic"); }
            if (review.UserId != GetCurrentUserId()) { TempData["ErrorMessage"] = "Unauthorized."; return RedirectToAction("MyAppointments", "Clinic"); }

            var clinicId = review.ClinicId;
            _context.Reviews.Remove(review);
            _context.SaveChanges();
            UpdateClinicRating(clinicId);
            TempData["SuccessMessage"] = "Review deleted.";
            return RedirectToAction("MyAppointments", "Clinic");
        }

        private void UpdateClinicRating(int clinicId)
        {
            var clinic = _context.Clinics.FirstOrDefault(c => c.Id == clinicId);
            if (clinic == null) return;
            var reviews = _context.Reviews.Where(r => r.ClinicId == clinicId).ToList();
            clinic.ReviewCount = reviews.Count;
            clinic.AverageRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
            _context.SaveChanges();
        }

        private bool IsUserLoggedIn() => HttpContext.Session.GetInt32("UserId").HasValue;
        private int GetCurrentUserId() => HttpContext.Session.GetInt32("UserId") ?? 0;
    }
}
