using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace CareConnectEgypt.Controllers
{
	public class ClinicController : Controller
	{
		// Static data storage (in production, use a database)
		private static List<Clinic> _clinics = new List<Clinic>();
		private static List<Appointment> _appointments = new List<Appointment>();
		private static int _nextClinicId = 1;
		private static int _nextAppointmentId = 1;

		// Initialize clinics from doctors
		static ClinicController()
		{
			InitializeClinicsFromDoctors();
		}

		// GET: Clinic/AllClinics - Unified view for private clinics only
		public IActionResult AllClinics(string? specialty = null, string? governorate = null, string? city = null, 
			string? search = null)
		{
			if (!_clinics.Any())
			{
				InitializeClinicsFromDoctors();
			}

			// Only show private clinics
			var clinics = _clinics.Where(c => c.IsActive && c.ClinicType == ClinicType.Private).AsQueryable();

			// Filter by specialty
			if (!string.IsNullOrEmpty(specialty))
			{
				clinics = clinics.Where(c => c.Doctor.Specialty.Contains(specialty, StringComparison.OrdinalIgnoreCase));
			}

			// Filter by governorate
			if (!string.IsNullOrEmpty(governorate))
			{
				clinics = clinics.Where(c => c.Governorate.Contains(governorate, StringComparison.OrdinalIgnoreCase));
			}

			// Filter by city
			if (!string.IsNullOrEmpty(city))
			{
				clinics = clinics.Where(c => c.City.Contains(city, StringComparison.OrdinalIgnoreCase));
			}

			// Search functionality
			if (!string.IsNullOrEmpty(search))
			{
				clinics = clinics.Where(c =>
					c.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					c.Doctor.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					c.Doctor.Specialty.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					c.Address.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					c.City.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					c.Governorate.Contains(search, StringComparison.OrdinalIgnoreCase));
			}

			var filteredClinics = clinics.OrderBy(c => c.Doctor.FullName).ToList();

			// Prepare filter data for dropdowns
			ViewBag.Specialties = _clinics.Where(c => c.IsActive && c.ClinicType == ClinicType.Private)
				.Select(c => c.Doctor.Specialty)
				.Distinct()
				.OrderBy(s => s)
				.ToList();

			ViewBag.Governorates = _clinics.Where(c => c.IsActive && c.ClinicType == ClinicType.Private)
				.Select(c => c.Governorate)
				.Distinct()
				.OrderBy(g => g)
				.ToList();

			// Preserve search parameters for ViewBag
			ViewBag.SelectedSpecialty = specialty;
			ViewBag.SelectedGovernorate = governorate;
			ViewBag.SelectedCity = city;
			ViewBag.SearchTerm = search;

			return View(filteredClinics);
		}

		// Redirect PrivateClinics to AllClinics for simplicity
		public IActionResult PrivateClinics(string? specialty = null, string? governorate = null, string? city = null, string? search = null)
		{
			return RedirectToAction("AllClinics", new { specialty, governorate, city, search });
		}

		// GET: Clinic/BookAppointment/5
		public IActionResult BookAppointment(int id)
		{
			if (!IsUserLoggedIn())
			{
				TempData["LoginRequired"] = "يجب تسجيل الدخول أولاً لحجز موعد";
				TempData["ReturnUrl"] = Request.Path + Request.QueryString;
				return Redirect(Request.Headers["Referer"].ToString() + "?loginPrompt=true");
			}

			var clinic = _clinics.FirstOrDefault(c => c.Id == id);
			if (clinic == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على العيادة";
				return RedirectToAction("AllClinics");
			}

			ViewBag.Clinic = clinic;
			ViewBag.MinDate = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd"); // Tomorrow
			ViewBag.MaxDate = DateTime.Now.AddDays(30).ToString("yyyy-MM-dd"); // Next month

			return View();
		}

		// POST: Clinic/BookAppointment
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult BookAppointment(AppointmentBookingRequest request)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			var clinic = _clinics.FirstOrDefault(c => c.Id == request.ClinicId);
			if (clinic == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على العيادة";
				return RedirectToAction("PrivateClinics");
			}

			// Validate appointment date
			if (request.AppointmentDate <= DateTime.Now)
			{
				TempData["ErrorMessage"] = "يجب اختيار موعد في المستقبل";
				return RedirectToAction("BookAppointment", new { id = request.ClinicId });
			}

			// Check if time slot is available
			if (IsTimeSlotBooked(request.ClinicId, request.AppointmentDate))
			{
				TempData["ErrorMessage"] = "هذا الموعد محجوز بالفعل";
				return RedirectToAction("BookAppointment", new { id = request.ClinicId });
			}

			// Validate insurance requirements for governmental clinics
			if (clinic.ClinicType == ClinicType.Governmental)
			{
				if (string.IsNullOrEmpty(request.InsuranceCardNumber) || string.IsNullOrEmpty(request.InsuranceType))
				{
					TempData["ErrorMessage"] = "بيانات التأمين مطلوبة للعيادات الحكومية";
					return RedirectToAction("BookAppointment", new { id = request.ClinicId });
				}
			}

			// Create appointment
			var appointment = new Appointment
			{
				Id = _nextAppointmentId++,
				AppointmentDate = request.AppointmentDate,
				PatientId = GetCurrentUserId(),
				ClinicId = request.ClinicId,
				PatientNotes = request.PatientNotes,
				IsEmergency = request.IsEmergency,
				InsuranceCardNumber = request.InsuranceCardNumber,
				InsuranceType = request.InsuranceType,
				Status = AppointmentStatus.Pending,
				CreatedDate = DateTime.Now,
				LastUpdated = DateTime.Now
			};

			// Handle insurance file upload
			if (request.InsuranceFile != null && request.InsuranceFile.Length > 0)
			{
				var fileName = $"insurance_{appointment.Id}_{request.InsuranceFile.FileName}";
				var filePath = Path.Combine("wwwroot/uploads/insurance", fileName);

				// Create directory if it doesn't exist
				Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? "");

				using (var stream = new FileStream(filePath, FileMode.Create))
				{
					request.InsuranceFile.CopyTo(stream);
				}

				appointment.InsuranceFilePath = fileName;
			}

			_appointments.Add(appointment);

			TempData["SuccessMessage"] = "تم حجز الموعد بنجاح";
			return RedirectToAction("MyAppointments");
		}

		// GET: Clinic/MyAppointments
		public IActionResult MyAppointments()
		{
			if (!IsUserLoggedIn())
			{
				TempData["LoginRequired"] = "يجب تسجيل الدخول أولاً لعرض مواعيدك";
				TempData["ReturnUrl"] = Request.Path + Request.QueryString;
				return Redirect(Request.Headers["Referer"].ToString() + "?loginPrompt=true");
			}

			var userId = GetCurrentUserId();
			var userAppointments = _appointments.Where(a => a.PatientId == userId).ToList();

			// Load clinic information for each appointment
			foreach (var appointment in userAppointments)
			{
				var clinic = _clinics.FirstOrDefault(c => c.Id == appointment.ClinicId);
				if (clinic != null)
				{
					appointment.Clinic = clinic;
				}
			}

			// Group appointments by status
			ViewBag.UpcomingAppointments = userAppointments.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate).ToList();
			ViewBag.PastAppointments = userAppointments.Where(a => !a.IsUpcoming()).OrderByDescending(a => a.AppointmentDate).ToList();

			return View(userAppointments);
		}

		// POST: Clinic/CancelAppointment/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult CancelAppointment(int id)
		{
			if (!IsUserLoggedIn())
			{
				return RedirectToAction("Login", "User");
			}

			var appointment = _appointments.FirstOrDefault(a => a.Id == id && a.PatientId == GetCurrentUserId());
			if (appointment == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الموعد";
				return RedirectToAction("MyAppointments");
			}

			if (!appointment.CanBeCancelled())
			{
				TempData["ErrorMessage"] = "لا يمكن إلغاء هذا الموعد";
				return RedirectToAction("MyAppointments");
			}

			appointment.Status = AppointmentStatus.Cancelled;
			appointment.LastUpdated = DateTime.Now;

			TempData["SuccessMessage"] = "تم إلغاء الموعد بنجاح";
			return RedirectToAction("MyAppointments");
		}

		// GET: Clinic/GetAvailableTimeSlots
		[HttpGet]
		public IActionResult GetAvailableTimeSlots(int clinicId, DateTime date)
		{
			var clinic = _clinics.FirstOrDefault(c => c.Id == clinicId);
			if (clinic == null)
			{
				return Json(new { success = false, message = "العيادة غير موجودة" });
			}

			var timeSlots = clinic.GetAvailableTimeSlots(date);

			// Filter available slots
			var availableSlots = timeSlots.Where(ts => ts.IsAvailable).Select(ts => new
			{
				time = ts.TimeString,
				display = ts.DisplayTime
			}).ToList();

			return Json(new { success = true, timeSlots = availableSlots });
		}

		// GET: Clinic/GetCitiesForGovernorate
		[HttpGet]
		public IActionResult GetCitiesForGovernorate(string? governorate)
		{
			var cities = new List<string>();

			if (!string.IsNullOrEmpty(governorate))
			{
				cities = _clinics
					.Where(c => c.Governorate == governorate && c.IsActive)
					.Select(c => c.City)
					.Distinct()
					.OrderBy(c => c)
					.ToList();
			}

			return Json(new { success = true, cities = cities });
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

		private List<string> GetCitiesForGovernorateHelper(string? governorate)
		{
			if (string.IsNullOrEmpty(governorate))
				return new List<string>();

			return _clinics
				.Where(c => c.Governorate == governorate && c.IsActive)
				.Select(c => c.City)
				.Distinct()
				.OrderBy(c => c)
				.ToList();
		}

		private bool IsTimeSlotBooked(int clinicId, DateTime appointmentDate)
		{
			return _appointments.Any(a =>
				a.ClinicId == clinicId &&
				a.AppointmentDate.Date == appointmentDate.Date &&
				a.AppointmentDate.Hour == appointmentDate.Hour &&
				a.Status != AppointmentStatus.Cancelled);
		}

		private static void InitializeClinicsFromDoctors()
		{
			var doctors = AdminController.GetAllDoctors();

			foreach (var doctor in doctors)
			{
				// Create only private clinics for all doctors
				var privateClinic = new Clinic
				{
					Id = _nextClinicId++,
					ClinicType = ClinicType.Private,
					Name = $"عيادة {doctor.FullName}",
					Address = doctor.ClinicAddress,
					Governorate = doctor.Governate,
					City = doctor.City,
					PhoneNumber = doctor.PhoneNumber,
					ConsultationFees = doctor.ConsultationFees,
					WorkingHours = doctor.WorkingHours,
					PhotoUrl = "/img/clinic_default.png", // Use the existing default image
					IsActive = doctor.IsActive,
					DoctorId = doctor.Id,
					Doctor = doctor,
					CreatedDate = DateTime.Now
				};

				_clinics.Add(privateClinic);
			}
		}

		private static string GetClinicPhotoBySpecialty(string specialty, ClinicType clinicType)
		{
			// Always return the default image for now
			return "/img/clinic_default.png";
		}

		// Static methods for other controllers
		public static List<Clinic> GetAllClinics()
		{
			return _clinics;
		}

		public static List<Appointment> GetAllAppointments()
		{
			return _appointments;
		}

		public static List<Appointment> GetDoctorAppointments(int doctorId)
		{
			var doctorClinics = _clinics.Where(c => c.DoctorId == doctorId).Select(c => c.Id).ToList();
			return _appointments.Where(a => doctorClinics.Contains(a.ClinicId)).ToList();
		}

		public static List<Appointment> GetTodaysAppointments(int doctorId)
		{
			var today = DateTime.Now.Date;
			var doctorClinics = _clinics.Where(c => c.DoctorId == doctorId).Select(c => c.Id).ToList();
			return _appointments.Where(a =>
				doctorClinics.Contains(a.ClinicId) &&
				a.AppointmentDate.Date == today &&
				a.Status != AppointmentStatus.Cancelled).ToList();
		}

		public static List<Appointment> GetUpcomingAppointments(int doctorId)
		{
			var now = DateTime.Now;
			var doctorClinics = _clinics.Where(c => c.DoctorId == doctorId).Select(c => c.Id).ToList();
			return _appointments.Where(a =>
				doctorClinics.Contains(a.ClinicId) &&
				a.AppointmentDate > now &&
				(a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)).ToList();
		}

		public static Appointment? GetAppointmentById(int id)
		{
			return _appointments.FirstOrDefault(a => a.Id == id);
		}

		public static bool UpdateAppointmentStatus(int appointmentId, AppointmentStatus status)
		{
			var appointment = _appointments.FirstOrDefault(a => a.Id == appointmentId);
			if (appointment == null) return false;

			appointment.Status = status;
			appointment.LastUpdated = DateTime.Now;
			return true;
		}
	}
}