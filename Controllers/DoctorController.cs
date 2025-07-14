using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;

namespace CareConnectEgypt.Controllers
{
	public class DoctorController : Controller
	{
		// GET: Doctor login page
		public IActionResult Login()
		{
			// If doctor is already logged in, redirect to dashboard
			if (IsDoctorLoggedIn())
			{
				return RedirectToAction("Dashboard");
			}

			return View();
		}

		// POST: Handle doctor login
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult Login(string email, string password)
		{
			if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
			{
				TempData["ErrorMessage"] = "يرجى إدخال البريد الإلكتروني وكلمة المرور";
				return View();
			}

			// Get doctor by email
			var doctor = AdminController.GetDoctorByEmail(email.Trim().ToLower());

			if (doctor == null)
			{
				TempData["ErrorMessage"] = "البريد الإلكتروني غير مسجل";
				return View();
			}

			if (!doctor.IsActive)
			{
				TempData["ErrorMessage"] = "حسابك معطل. يرجى التواصل مع الإدارة";
				return View();
			}

			// For simplicity, we'll use email as password validation
			// In production, use proper password hashing
			if (password != "doctor123") // Default password for all doctors
			{
				TempData["ErrorMessage"] = "كلمة المرور غير صحيحة";
				return View();
			}

			// Store doctor info in session
			HttpContext.Session.SetInt32("DoctorId", doctor.Id);
			HttpContext.Session.SetString("DoctorName", doctor.FullName);
			HttpContext.Session.SetString("DoctorEmail", doctor.Email);
			HttpContext.Session.SetString("DoctorSpecialty", doctor.Specialty);

			TempData["SuccessMessage"] = $"مرحباً د. {doctor.FullName}";
			return RedirectToAction("Dashboard");
		}

		// GET: Doctor dashboard
		public IActionResult Dashboard()
		{
			if (!IsDoctorLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login");
			}

			var currentDoctor = GetCurrentDoctor();
			if (currentDoctor == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على بيانات الطبيب";
				return RedirectToAction("Login");
			}

			// Get clinic statistics
			var todaysAppointments = ClinicController.GetTodaysAppointments(currentDoctor.Id);
			var upcomingAppointments = ClinicController.GetUpcomingAppointments(currentDoctor.Id);
			var allAppointments = ClinicController.GetDoctorAppointments(currentDoctor.Id);
			var clinics = ClinicController.GetAllClinics().Where(c => c.DoctorId == currentDoctor.Id).ToList();

			// Load patient information for appointments
			var users = AdminController.GetAllUsers();
			foreach (var appointment in todaysAppointments)
			{
				var patient = users.FirstOrDefault(u => u.Id == appointment.PatientId);
				if (patient != null)
				{
					appointment.Patient = patient;
				}
				var clinic = clinics.FirstOrDefault(c => c.Id == appointment.ClinicId);
				if (clinic != null)
				{
					appointment.Clinic = clinic;
				}
			}

			// Get recent reviews for doctor's clinics
			var allReviews = ReviewController.GetAllReviews();
			var recentReviews = allReviews.Where(r => clinics.Any(c => c.Id == r.ClinicId))
										 .OrderByDescending(r => r.ReviewDate)
										 .Take(5)
										 .ToList();

			// Load user information for reviews
			foreach (var review in recentReviews)
			{
				var user = users.FirstOrDefault(u => u.Id == review.UserId);
				if (user != null)
				{
					review.User = user;
				}
			}

			ViewBag.Clinics = clinics;
			ViewBag.TodaysAppointments = todaysAppointments;
			ViewBag.UpcomingAppointments = upcomingAppointments;
			ViewBag.RecentReviews = recentReviews;
			ViewBag.TotalAppointments = allAppointments.Count;

			return View(currentDoctor);
		}

		// GET: Doctor profile
		public IActionResult Profile()
		{
			if (!IsDoctorLoggedIn())
			{
				return RedirectToAction("Login");
			}

			var currentDoctor = GetCurrentDoctor();
			if (currentDoctor == null)
			{
				return RedirectToAction("Login");
			}

			return View(currentDoctor);
		}

		// POST: Logout
		[HttpPost]
		public IActionResult Logout()
		{
			// Clear doctor session
			HttpContext.Session.Remove("DoctorId");
			HttpContext.Session.Remove("DoctorName");
			HttpContext.Session.Remove("DoctorEmail");
			HttpContext.Session.Remove("DoctorSpecialty");

			TempData["SuccessMessage"] = "تم تسجيل الخروج بنجاح";
			return RedirectToAction("Login");
		}

		// Helper method to check if doctor is logged in
		private bool IsDoctorLoggedIn()
		{
			return HttpContext.Session.GetInt32("DoctorId").HasValue;
		}

		// Helper method to get current logged-in doctor
		private Doctor? GetCurrentDoctor()
		{
			var doctorId = HttpContext.Session.GetInt32("DoctorId");
			if (!doctorId.HasValue)
				return null;

			return AdminController.GetDoctorById(doctorId.Value);
		}

		// GET: Doctor appointments
		public IActionResult Appointments()
		{
			if (!IsDoctorLoggedIn())
			{
				return RedirectToAction("Login");
			}

			var currentDoctor = GetCurrentDoctor();
			if (currentDoctor == null)
			{
				return RedirectToAction("Login");
			}

			var appointments = ClinicController.GetDoctorAppointments(currentDoctor.Id);

			// Group appointments
			ViewBag.TodaysAppointments = appointments.Where(a => a.IsToday() && a.Status != AppointmentStatus.Cancelled).OrderBy(a => a.AppointmentDate).ToList();
			ViewBag.UpcomingAppointments = appointments.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate).ToList();
			ViewBag.PastAppointments = appointments.Where(a => !a.IsUpcoming() && !a.IsToday()).OrderByDescending(a => a.AppointmentDate).ToList();

			return View(appointments);
		}

		// POST: Update appointment status
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult UpdateAppointmentStatus(int appointmentId, AppointmentStatus status)
		{
			if (!IsDoctorLoggedIn())
			{
				return RedirectToAction("Login");
			}

			var appointment = ClinicController.GetAppointmentById(appointmentId);
			if (appointment == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الموعد";
				return RedirectToAction("Appointments");
			}

			var currentDoctor = GetCurrentDoctor();
			var clinics = ClinicController.GetAllClinics().Where(c => c.DoctorId == currentDoctor.Id).Select(c => c.Id).ToList();

			if (!clinics.Contains(appointment.ClinicId))
			{
				TempData["ErrorMessage"] = "ليس لديك صلاحية لتعديل هذا الموعد";
				return RedirectToAction("Appointments");
			}

			ClinicController.UpdateAppointmentStatus(appointmentId, status);
			TempData["SuccessMessage"] = "تم تحديث حالة الموعد بنجاح";

			return RedirectToAction("Appointments");
		}

		// POST: Confirm appointment
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult ConfirmAppointment(int id)
		{
			return UpdateAppointmentStatus(id, AppointmentStatus.Confirmed);
		}

		// POST: Complete appointment (CRITICAL: This allows reviews to be submitted)
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult CompleteAppointment(int id)
		{
			var result = UpdateAppointmentStatus(id, AppointmentStatus.Completed);
			if (result is RedirectToActionResult)
			{
				TempData["SuccessMessage"] = "تم إكمال الموعد بنجاح. يمكن للمريض الآن تقييم العيادة";
			}
			return result;
		}

		// POST: Cancel appointment
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult CancelAppointment(int id)
		{
			return UpdateAppointmentStatus(id, AppointmentStatus.Cancelled);
		}

		// GET: Clinic settings
		public IActionResult ClinicSettings()
		{
			if (!IsDoctorLoggedIn())
			{
				return RedirectToAction("Login");
			}

			var currentDoctor = GetCurrentDoctor();
			if (currentDoctor == null)
			{
				return RedirectToAction("Login");
			}

			var clinics = ClinicController.GetAllClinics().Where(c => c.DoctorId == currentDoctor.Id).ToList();
			ViewBag.Clinics = clinics;

			return View(currentDoctor);
		}

		// POST: Update clinic working hours
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult UpdateClinicHours(string workingHours)
		{
			if (!IsDoctorLoggedIn())
			{
				return RedirectToAction("Login");
			}

			var currentDoctor = GetCurrentDoctor();
			if (currentDoctor == null)
			{
				return RedirectToAction("Login");
			}

			// Update doctor's working hours
			currentDoctor.WorkingHours = workingHours;

			// Update private clinic working hours
			var privateClinics = ClinicController.GetAllClinics().Where(c => c.DoctorId == currentDoctor.Id && c.ClinicType == ClinicType.Private).ToList();
			foreach (var clinic in privateClinics)
			{
				clinic.WorkingHours = workingHours;
			}

			TempData["SuccessMessage"] = "تم تحديث مواعيد العمل بنجاح";
			return RedirectToAction("ClinicSettings");
		}

		// Static method for other controllers to use
		public static Doctor? GetLoggedInDoctor(HttpContext httpContext)
		{
			var doctorId = httpContext.Session.GetInt32("DoctorId");
			if (!doctorId.HasValue)
				return null;

			return AdminController.GetDoctorById(doctorId.Value);
		}
	}
}