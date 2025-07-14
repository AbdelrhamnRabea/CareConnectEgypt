using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;

namespace CareConnectEgypt.Controllers
{
	public class HospitalController : Controller
	{
		private static List<Hospital> _hospitals = new List<Hospital>();
		private static List<HospitalAppointment> _hospitalAppointments = new List<HospitalAppointment>();
		private static int _nextHospitalId = 1;
		private static int _nextAppointmentId = 1;

		static HospitalController()
		{
			InitializeHospitals();
		}

		// GET: Hospital/Index
		public IActionResult Index(string? governorate = null, string? center = null, string? hospitalType = null, string? search = null)
		{
			if (!_hospitals.Any())
			{
				InitializeHospitals();
			}

			var hospitals = _hospitals.Where(h => h.IsActive).AsQueryable();

			// Filter by governorate
			if (!string.IsNullOrEmpty(governorate))
			{
				hospitals = hospitals.Where(h => h.Governorate.Contains(governorate, StringComparison.OrdinalIgnoreCase));
			}

			// Filter by center
			if (!string.IsNullOrEmpty(center))
			{
				hospitals = hospitals.Where(h => h.Center.Contains(center, StringComparison.OrdinalIgnoreCase));
			}

			// Filter by hospital type
			if (!string.IsNullOrEmpty(hospitalType))
			{
				if (hospitalType.ToLower() == "public")
				{
					hospitals = hospitals.Where(h => h.HospitalType == HospitalType.Public);
				}
				else if (hospitalType.ToLower() == "private")
				{
					hospitals = hospitals.Where(h => h.HospitalType == HospitalType.Private);
				}
			}

			// Search functionality
			if (!string.IsNullOrEmpty(search))
			{
				hospitals = hospitals.Where(h =>
					h.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					h.Address.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					h.Specialties.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					h.Center.Contains(search, StringComparison.OrdinalIgnoreCase) ||
					h.Governorate.Contains(search, StringComparison.OrdinalIgnoreCase));
			}

			var filteredHospitals = hospitals.OrderBy(h => h.HospitalType).ThenBy(h => h.Name).ToList();

			// Prepare filter data for dropdowns
			ViewBag.Governorates = _hospitals.Where(h => h.IsActive)
				.Select(h => h.Governorate)
				.Distinct()
				.OrderBy(g => g)
				.ToList();

			// Preserve search parameters for ViewBag
			ViewBag.SelectedGovernorate = governorate;
			ViewBag.SelectedCenter = center;
			ViewBag.SelectedHospitalType = hospitalType;
			ViewBag.SearchTerm = search;

			return View(filteredHospitals);
		}

		// GET: Hospital/BookAppointment/5
		public IActionResult BookAppointment(int id)
		{
			if (!IsUserLoggedIn())
			{
				TempData["LoginRequired"] = "يجب تسجيل الدخول أولاً لحجز موعد في المستشفى";
				TempData["ReturnUrl"] = Request.Path + Request.QueryString;
				return Redirect(Request.Headers["Referer"].ToString() + "?loginPrompt=true");
			}

			var hospital = _hospitals.FirstOrDefault(h => h.Id == id);
			if (hospital == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على المستشفى";
				return RedirectToAction("Index");
			}

			ViewBag.Hospital = hospital;
			ViewBag.Specialties = GetHospitalSpecialties(hospital);

			return View();
		}

		// POST: Hospital/BookAppointment
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult BookAppointment(HospitalAppointmentRequest request)
		{
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Login", "User");
			}

			var hospital = _hospitals.FirstOrDefault(h => h.Id == request.HospitalId);
			if (hospital == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على المستشفى";
				return RedirectToAction("Index");
			}

			// Validate appointment date
			if (request.AppointmentDate <= DateTime.Now)
			{
				TempData["ErrorMessage"] = "يجب اختيار موعد في المستقبل";
				return RedirectToAction("BookAppointment", new { id = request.HospitalId });
			}

			// Check if the specialty time slot is available (only check same specialty)
			if (IsSpecialtyTimeSlotBooked(request.HospitalId, request.Specialty, request.AppointmentDate))
			{
				TempData["ErrorMessage"] = $"هذا الموعد محجوز بالفعل لتخصص {request.Specialty}";
				return RedirectToAction("BookAppointment", new { id = request.HospitalId });
			}

			// Create hospital appointment
			var appointment = new HospitalAppointment
			{
				Id = _nextAppointmentId++,
				HospitalId = request.HospitalId,
				PatientId = GetCurrentUserId(),
				Specialty = request.Specialty,
				AppointmentDate = request.AppointmentDate,
				PatientNotes = request.PatientNotes,
				IsEmergency = request.IsEmergency,
				Status = AppointmentStatus.Pending,
				CreatedDate = DateTime.Now,
				LastUpdated = DateTime.Now
			};

			_hospitalAppointments.Add(appointment);

			TempData["SuccessMessage"] = "تم حجز الموعد بنجاح";
			return RedirectToAction("MyAppointments");
		}

		// GET: Hospital/MyAppointments
		public IActionResult MyAppointments()
		{
			if (!IsUserLoggedIn())
			{
				TempData["LoginRequired"] = "يجب تسجيل الدخول أولاً لعرض مواعيدك في المستشفيات";
				TempData["ReturnUrl"] = Request.Path + Request.QueryString;
				return Redirect(Request.Headers["Referer"].ToString() + "?loginPrompt=true");
			}

			var userId = GetCurrentUserId();
			var userAppointments = _hospitalAppointments.Where(a => a.PatientId == userId).ToList();

			// Load hospital information
			foreach (var appointment in userAppointments)
			{
				var hospital = _hospitals.FirstOrDefault(h => h.Id == appointment.HospitalId);
				if (hospital != null)
				{
					appointment.Hospital = hospital;
				}
			}

			// Group appointments by status
			ViewBag.UpcomingAppointments = userAppointments.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate).ToList();
			ViewBag.PastAppointments = userAppointments.Where(a => !a.IsUpcoming()).OrderByDescending(a => a.AppointmentDate).ToList();

			return View(userAppointments);
		}

		// POST: Hospital/CancelAppointment/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult CancelAppointment(int id)
		{
			if (!IsUserLoggedIn())
			{
				return RedirectToAction("Login", "User");
			}

			var appointment = _hospitalAppointments.FirstOrDefault(a => a.Id == id && a.PatientId == GetCurrentUserId());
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

		// POST: Hospital/CheckAvailability
		[HttpPost]
		public IActionResult CheckAvailability([FromBody] AvailabilityCheckRequest request)
		{
			bool isAvailable = !IsSpecialtyTimeSlotBooked(request.HospitalId, request.Specialty, request.AppointmentDate);
			
			return Json(new { isAvailable = isAvailable });
		}

		// Helper class for availability check request
		public class AvailabilityCheckRequest
		{
			public int HospitalId { get; set; }
			public string Specialty { get; set; } = string.Empty;
			public DateTime AppointmentDate { get; set; }
		}

		// GET: Hospital/GetCentersForGovernorate
		[HttpGet]
		public IActionResult GetCentersForGovernorate(string? governorate)
		{
			var centers = new List<string>();

			if (!string.IsNullOrEmpty(governorate))
			{
				centers = _hospitals
					.Where(h => h.Governorate == governorate && h.IsActive)
					.Select(h => h.Center)
					.Distinct()
					.OrderBy(c => c)
					.ToList();
			}

			return Json(new { success = true, centers = centers });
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

		private bool IsSpecialtyTimeSlotBooked(int hospitalId, string specialty, DateTime appointmentDate)
		{
			return _hospitalAppointments.Any(a =>
				a.HospitalId == hospitalId &&
				a.Specialty == specialty &&
				a.AppointmentDate.Date == appointmentDate.Date &&
				a.AppointmentDate.Hour == appointmentDate.Hour &&
				a.Status != AppointmentStatus.Cancelled);
		}

		private List<string> GetHospitalSpecialties(Hospital hospital)
		{
			// Parse specialties from the hospital's specialties string
			return hospital.Specialties.Split(',', StringSplitOptions.RemoveEmptyEntries)
				.Select(s => s.Trim())
				.ToList();
		}

		private static void InitializeHospitals()
		{
			_hospitals.AddRange(new List<Hospital>
			{
				new Hospital
				{
					Id = _nextHospitalId++,
					Name = "مستشفى قويسنا المركزي",
					HospitalType = HospitalType.Public,
					Address = "طريق القاهرة – الإسكندرية الزراعي",
					Governorate = "المنوفية",
					Center = "قويسنا",
					Specialties = "أطفال, نساء وولادة, باطنة, جراحة, أشعة",
					PhoneNumber = "048-1234567",
					WorkingHours = "طوال اليوم",
					ImageUrl = "/img/Quesna.jpg",
					GoogleMapsUrl = "https://maps.app.goo.gl/3RVnfLLFMSvgE5TD7",
					Description = "مستشفى حكومي يقدم خدمات طبية متنوعة",
					IsActive = true
				},
				new Hospital
				{
					Id = _nextHospitalId++,
					Name = "مستشفى العربي",
					HospitalType = HospitalType.Private,
					Address = "شارع عبد المحسن الصباحي",
					Governorate = "المنوفية",
					Center = "قويسنا",
					Specialties = "أطفال, نساء وولادة, باطنة, عظام",
					PhoneNumber = "048-7654321",
					WorkingHours = "طوال اليوم",
					ImageUrl = "/img/elaraby.webp",
					GoogleMapsUrl = "https://maps.app.goo.gl/qwKuxsGotaRTUXS89",
					Description = "مستشفى خاص يقدم خدمات طبية متقدمة",
					IsActive = true
				},
				new Hospital
				{
					Id = _nextHospitalId++,
					Name = "مستشفى شبين الكوم التعليمي",
					HospitalType = HospitalType.Public,
					Address = "شارع الجامعة",
					Governorate = "المنوفية",
					Center = "شبين الكوم",
					Specialties = "جراحة, باطنة, أطفال, نساء وولادة, عيون, أنف وأذن",
					PhoneNumber = "048-9876543",
					WorkingHours = "طوال اليوم",
					ImageUrl = "/img/شبين الكوم التعليمي.jpg",
					Description = "مستشفى تعليمي حكومي",
					IsActive = true
				}
			});
		}

		// Static methods for other controllers
		public static List<Hospital> GetAllHospitals()
		{
			return _hospitals;
		}

		public static List<HospitalAppointment> GetAllHospitalAppointments()
		{
			return _hospitalAppointments;
		}
	}
} 