using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;

namespace CareConnectEgypt.Controllers
{
	public class ReviewController : Controller
	{
		// Static data storage (in production, use a database)
		private static List<Review> _reviews = new List<Review>();
		private static int _nextReviewId = 1;

		// GET: Review/SubmitReview/5 (appointment ID)
		public IActionResult SubmitReview(int id)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			var appointment = ClinicController.GetAppointmentById(id);
			if (appointment == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الموعد";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if user owns this appointment
			if (appointment.PatientId != GetCurrentUserId())
			{
				TempData["ErrorMessage"] = "غير مسموح لك بتقييم هذا الموعد";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// CRITICAL: Check if appointment is completed (only allow reviews after completion)
			if (appointment.Status != AppointmentStatus.Completed)
			{
				TempData["ErrorMessage"] = "لا يمكن تقييم هذا الموعد. يجب إكمال الموعد أولاً";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if appointment can be reviewed (not already reviewed)
			if (!appointment.CanBeReviewed())
			{
				TempData["ErrorMessage"] = "لا يمكن تقييم هذا الموعد. تم تقييمه بالفعل";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if review already exists
			var existingReview = GetReviewByAppointmentId(id);
			if (existingReview != null)
			{
				TempData["ErrorMessage"] = "تم تقييم هذا الموعد بالفعل";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Load clinic information
			var clinics = ClinicController.GetAllClinics();
			var clinic = clinics.FirstOrDefault(c => c.Id == appointment.ClinicId);
			if (clinic != null)
			{
				appointment.Clinic = clinic;
			}

			ViewBag.Appointment = appointment;
			return View(new ReviewSubmissionRequest { AppointmentId = id });
		}

		// POST: Review/SubmitReview
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult SubmitReview(ReviewSubmissionRequest request)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			if (!ModelState.IsValid)
			{
				var appointment = ClinicController.GetAppointmentById(request.AppointmentId);
				if (appointment != null)
				{
					var clinics = ClinicController.GetAllClinics();
					var clinic = clinics.FirstOrDefault(c => c.Id == appointment.ClinicId);
					if (clinic != null)
					{
						appointment.Clinic = clinic;
					}
				}
				ViewBag.Appointment = appointment;
				return View(request);
			}

			var appointmentToReview = ClinicController.GetAppointmentById(request.AppointmentId);
			if (appointmentToReview == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الموعد";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if user owns this appointment
			if (appointmentToReview.PatientId != GetCurrentUserId())
			{
				TempData["ErrorMessage"] = "غير مسموح لك بتقييم هذا الموعد";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// CRITICAL: Final validation - Only completed appointments can be reviewed
			if (appointmentToReview.Status != AppointmentStatus.Completed)
			{
				TempData["ErrorMessage"] = "لا يمكن تقييم هذا الموعد. يجب إكمال الموعد أولاً";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if appointment can be reviewed
			if (!appointmentToReview.CanBeReviewed())
			{
				TempData["ErrorMessage"] = "لا يمكن تقييم هذا الموعد";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Create review
			var review = new Review
			{
				Id = _nextReviewId++,
				UserId = GetCurrentUserId(),
				ClinicId = appointmentToReview.ClinicId,
				AppointmentId = request.AppointmentId,
				Rating = request.Rating,
				Comment = request.Comment,
				ReviewDate = DateTime.Now,
				UpdatedDate = DateTime.Now
			};

			_reviews.Add(review);

			// Update clinic rating
			UpdateClinicRating(appointmentToReview.ClinicId);

			TempData["SuccessMessage"] = "تم إرسال التقييم بنجاح";
			return RedirectToAction("MyAppointments", "Clinic");
		}

		// GET: Review/ClinicReviews/5 (clinic ID)
		public IActionResult ClinicReviews(int id, int? rating = null, string? sortBy = "newest", int page = 1)
		{
			var clinics = ClinicController.GetAllClinics();
			var clinic = clinics.FirstOrDefault(c => c.Id == id);
			if (clinic == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على العيادة";
				return RedirectToAction("PrivateClinics", "Clinic");
			}

			var clinicReviews = _reviews.Where(r => r.ClinicId == id).ToList();

			// Apply filters
			if (rating.HasValue)
			{
				clinicReviews = clinicReviews.Where(r => r.Rating == rating.Value).ToList();
			}

			// Apply sorting
			clinicReviews = sortBy switch
			{
				"oldest" => clinicReviews.OrderBy(r => r.ReviewDate).ToList(),
				"highest" => clinicReviews.OrderByDescending(r => r.Rating).ToList(),
				"lowest" => clinicReviews.OrderBy(r => r.Rating).ToList(),
				_ => clinicReviews.OrderByDescending(r => r.ReviewDate).ToList()
			};

			// Load user information for reviews
			var users = AdminController.GetAllUsers();
			foreach (var review in clinicReviews)
			{
				var user = users.FirstOrDefault(u => u.Id == review.UserId);
				if (user != null)
				{
					review.User = user;
				}
			}

			// Pagination
			const int pageSize = 10;
			var totalReviews = clinicReviews.Count;
			var totalPages = (int)Math.Ceiling((double)totalReviews / pageSize);
			var reviewsToShow = clinicReviews.Skip((page - 1) * pageSize).Take(pageSize).ToList();

			ViewBag.Clinic = clinic;
			ViewBag.TotalReviews = totalReviews;
			ViewBag.CurrentPage = page;
			ViewBag.TotalPages = totalPages;
			ViewBag.SelectedRating = rating;
			ViewBag.SortBy = sortBy;
			ViewBag.RatingCounts = GetRatingCounts(id);

			return View(reviewsToShow);
		}

		// GET: Review/EditReview/5 (review ID)
		public IActionResult EditReview(int id)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			var review = _reviews.FirstOrDefault(r => r.Id == id);
			if (review == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على التقييم";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if user owns this review and can edit it
			if (!review.CanEdit(GetCurrentUserId()))
			{
				TempData["ErrorMessage"] = "لا يمكن تعديل هذا التقييم";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Load clinic information
			var clinics = ClinicController.GetAllClinics();
			var clinic = clinics.FirstOrDefault(c => c.Id == review.ClinicId);
			ViewBag.Clinic = clinic;

			var editRequest = new ReviewSubmissionRequest
			{
				AppointmentId = review.AppointmentId,
				Rating = review.Rating,
				Comment = review.Comment
			};

			return View(editRequest);
		}

		// POST: Review/EditReview/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult EditReview(int id, ReviewSubmissionRequest request)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			var review = _reviews.FirstOrDefault(r => r.Id == id);
			if (review == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على التقييم";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if user owns this review and can edit it
			if (!review.CanEdit(GetCurrentUserId()))
			{
				TempData["ErrorMessage"] = "لا يمكن تعديل هذا التقييم";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			if (!ModelState.IsValid)
			{
				var clinics = ClinicController.GetAllClinics();
				var clinic = clinics.FirstOrDefault(c => c.Id == review.ClinicId);
				ViewBag.Clinic = clinic;
				return View(request);
			}

			// Update review
			review.Rating = request.Rating;
			review.Comment = request.Comment;
			review.UpdatedDate = DateTime.Now;

			// Update clinic rating
			UpdateClinicRating(review.ClinicId);

			TempData["SuccessMessage"] = "تم تحديث التقييم بنجاح";
			return RedirectToAction("MyAppointments", "Clinic");
		}

		// POST: Review/DeleteReview/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult DeleteReview(int id)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			var review = _reviews.FirstOrDefault(r => r.Id == id);
			if (review == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على التقييم";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			// Check if user owns this review
			if (review.UserId != GetCurrentUserId())
			{
				TempData["ErrorMessage"] = "غير مسموح لك بحذف هذا التقييم";
				return RedirectToAction("MyAppointments", "Clinic");
			}

			var clinicId = review.ClinicId;
			_reviews.Remove(review);

			// Update clinic rating
			UpdateClinicRating(clinicId);

			TempData["SuccessMessage"] = "تم حذف التقييم بنجاح";
			return RedirectToAction("MyAppointments", "Clinic");
		}

		// Helper methods
		private bool IsUserLoggedIn()
		{
			return HttpContext.Session.GetInt32("UserId").HasValue;
		}

		private int GetCurrentUserId()
		{
			return HttpContext.Session.GetInt32("UserId") ?? 0;
		}

		private void UpdateClinicRating(int clinicId)
		{
			var clinics = ClinicController.GetAllClinics();
			var clinic = clinics.FirstOrDefault(c => c.Id == clinicId);
			if (clinic != null)
			{
				var clinicReviews = _reviews.Where(r => r.ClinicId == clinicId).ToList();
				if (clinicReviews.Any())
				{
					clinic.AverageRating = clinicReviews.Average(r => r.Rating);
					clinic.ReviewCount = clinicReviews.Count;
				}
				else
				{
					clinic.AverageRating = 0.0;
					clinic.ReviewCount = 0;
				}
			}
		}

		private Dictionary<int, int> GetRatingCounts(int clinicId)
		{
			var counts = new Dictionary<int, int>();
			for (int i = 1; i <= 5; i++)
			{
				counts[i] = _reviews.Count(r => r.ClinicId == clinicId && r.Rating == i);
			}
			return counts;
		}

		// Static methods for other controllers
		public static List<Review> GetAllReviews()
		{
			return _reviews;
		}

		public static List<Review> GetClinicReviews(int clinicId)
		{
			return _reviews.Where(r => r.ClinicId == clinicId).ToList();
		}

		public static Review? GetReviewByAppointmentId(int appointmentId)
		{
			return _reviews.FirstOrDefault(r => r.AppointmentId == appointmentId);
		}
	}
}