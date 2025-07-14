using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;

namespace CareConnectEgypt.Controllers
{
	public class InsuranceController : Controller
	{
		// Static list to store insurance requests (in production, use database)
		private static List<InsuranceRequest> _insuranceRequests = new List<InsuranceRequest>();
		private static int _nextRequestId = 1;
		private static bool _isDataInitialized = false;

		// Initialize sample data if not already done
		private static void EnsureDataInitialized()
		{
			if (!_isDataInitialized)
			{
				InitializeSampleData();
				_isDataInitialized = true;
			}
		}

		private static void InitializeSampleData()
		{
			_insuranceRequests.Clear();
			_nextRequestId = 1;

			_insuranceRequests.AddRange(new List<InsuranceRequest>
			{
				new InsuranceRequest
				{
					Id = _nextRequestId++,
					UserId = 1,
					UserName = "أحمد محمد علي",
					UserSSN = "29801011234567",
					UserGovernate = "القاهرة",
					UserCity = "مدينة نصر",
					UserEmail = "ahmed@example.com",
					UserPhone = "01012345678",
					MedicalHistory = "تاريخ مرضي للسكري من النوع الثاني منذ 5 سنوات",
					RequestedMedicines = "إنسولين، ميتفورمين، أسبرين",
					RequestedDiseases = "السكري، ضغط الدم",
					Status = InsuranceRequest.RequestStatuses.Pending,
					RequestDate = DateTime.Now.AddDays(-2),
					UserNotes = "أحتاج إلى تغطية شاملة للأدوية المذكورة",
					BirthCertificateUrl = "uploads/birth_1_certificate.pdf",
					PrescriptionUrl = "uploads/prescription_1_medical.pdf"
				},
				new InsuranceRequest
				{
					Id = _nextRequestId++,
					UserId = 1,
					UserName = "فاطمة أحمد سالم",
					UserSSN = "29505051234567",
					UserGovernate = "الإسكندرية",
					UserCity = "سموحة",
					UserEmail = "fatima@example.com",
					UserPhone = "01098765432",
					MedicalHistory = "ربو مزمن وحساسية موسمية",
					RequestedMedicines = "فنتولين، سيتريزين، بريدنيزولون",
					RequestedDiseases = "الربو، الحساسية",
					Status = InsuranceRequest.RequestStatuses.Accepted,
					RequestDate = DateTime.Now.AddDays(-5),
					ResponseDate = DateTime.Now.AddDays(-1),
					RespondingDoctorId = 1,
					DoctorName = "د. سارة محمود",
					ResponseMessage = "تم قبول طلبك. يمكنك الحصول على الأدوية من عيادتنا في الموعد المحدد.",
					AppointmentDate = DateTime.Now.AddDays(3),
					Fees = 150.00m,
					ClinicLocation = "عيادة د. سارة محمود - شارع الجامعة - سموحة",
					UserNotes = "الحالة تحتاج متابعة دورية",
					BirthCertificateUrl = "uploads/birth_2_certificate.pdf",
					PrescriptionUrl = "uploads/prescription_2_medical.pdf"
				},
				new InsuranceRequest
				{
					Id = _nextRequestId++,
					UserId = 1,
					UserName = "محمد عبد الرحمن",
					UserSSN = "28012121234567",
					UserGovernate = "الجيزة",
					UserCity = "6 أكتوبر",
					UserEmail = "mohamed@example.com",
					UserPhone = "01156789012",
					MedicalHistory = "ضغط دم مرتفع ومشاكل في القلب",
					RequestedMedicines = "أملوديبين، أتورفاستاتين، أسبرين",
					RequestedDiseases = "ضغط الدم المرتفع، أمراض القلب",
					Status = InsuranceRequest.RequestStatuses.NeedsModification,
					RequestDate = DateTime.Now.AddDays(-3),
					ResponseDate = DateTime.Now.AddHours(-6),
					RespondingDoctorId = 2,
					DoctorName = "د. أحمد فاروق",
					ResponseMessage = "نحتاج إلى تقارير طبية إضافية وتحاليل حديثة للقلب قبل الموافقة على الطلب.",
					ModificationRequests = "يرجى إرفاق تقرير إيكو للقلب وتحليل دهون ثلاثية حديث (خلال الشهر الماضي)",
					UserNotes = "أعاني من ألم في الصدر أحياناً",
					BirthCertificateUrl = "uploads/birth_3_certificate.pdf",
					PrescriptionUrl = "uploads/prescription_3_medical.pdf"
				}
			});
		}

		// GET: Show insurance request form
		public IActionResult RequestInsurance()
		{
			EnsureDataInitialized();

			// Ensure user data is initialized
			UserController.EnsureUserDataInitialized();

			// Check if user is logged in
			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً لطلب التأمين";
				return RedirectToAction("Index", "Home");
			}

			// Get current user info to pre-fill form
			var currentUser = GetCurrentUser();
			if (currentUser != null)
			{
				ViewBag.UserName = $"{currentUser.FirstName} {currentUser.LastName}";
				ViewBag.UserSSN = currentUser.SSN;
				ViewBag.UserGovernate = currentUser.Governate;
				ViewBag.UserCity = currentUser.City;
				ViewBag.UserEmail = currentUser.Email;
				ViewBag.UserPhone = currentUser.PhoneNumber;
				ViewBag.MedicalHistory = currentUser.MedicalHistory;
				ViewBag.Medicines = string.Join(", ", currentUser.Medicines ?? new List<string>());
				ViewBag.Diseases = string.Join(", ", currentUser.Diseases ?? new List<string>());
			}
			else
			{
				// Fallback values if user not found
				ViewBag.UserName = "";
				ViewBag.UserSSN = "";
				ViewBag.UserGovernate = "";
				ViewBag.UserCity = "";
				ViewBag.UserEmail = "";
				ViewBag.UserPhone = "";
				ViewBag.MedicalHistory = "";
				ViewBag.Medicines = "";
				ViewBag.Diseases = "";
			}

			// Get available specialties and governorates for insurance doctors
			var insuranceDoctors = AdminController.GetInsuranceDoctors();

			// Ensure we have data, if not use fallback data
			if (insuranceDoctors != null && insuranceDoctors.Any())
			{
				ViewBag.AvailableSpecialties = insuranceDoctors.Select(d => d.Specialty).Distinct().OrderBy(s => s).ToList();
				ViewBag.AvailableGovernorates = insuranceDoctors.Select(d => d.Governate).Distinct().OrderBy(g => g).ToList();
			}
			else
			{
				// Fallback data if no insurance doctors found
				ViewBag.AvailableSpecialties = new List<string> { "الطب الباطني", "طب القلب", "طب الأطفال", "طب النساء والولادة" };
				ViewBag.AvailableGovernorates = new List<string> { "القاهرة", "الإسكندرية", "الجيزة", "المنوفية" };
			}

			// Get all governorates for fallback
			ViewBag.AllGovernorates = DoctorConstants.Governorates;

			return View();
		}

		// POST: Handle insurance request submission
		[HttpPost]
		public IActionResult RequestInsurance(string UserName, string RequestedMedicines, string RequestedSpecialty,
											string PreferredGovernate, string PreferredCity, string AdditionalNotes,
											IFormFile? BirthCertificate, IFormFile? Prescription)
		{
			EnsureDataInitialized();

			// Ensure user data is initialized
			UserController.EnsureUserDataInitialized();

			try
			{
				if (!IsUserLoggedIn())
				{
					TempData["ErrorMessage"] = "جلسة العمل انتهت. يرجى تسجيل الدخول مرة أخرى";
					return RedirectToAction("Index", "Home");
				}

				var currentUser = GetCurrentUser();
				if (currentUser == null)
				{
					TempData["ErrorMessage"] = "لم يتم العثور على بيانات المستخدم";
					return View();
				}

				// Validate required fields
				if (string.IsNullOrEmpty(UserName))
				{
					TempData["ErrorMessage"] = "يجب إدخال الاسم الكامل";
					return View();
				}

				if (string.IsNullOrEmpty(RequestedMedicines))
				{
					TempData["ErrorMessage"] = "يجب تحديد الأدوية المطلوب تغطيتها";
					return View();
				}

				if (string.IsNullOrEmpty(RequestedSpecialty))
				{
					TempData["ErrorMessage"] = "يجب تحديد التخصص المطلوب";
					return View();
				}

				if (string.IsNullOrEmpty(PreferredGovernate))
				{
					TempData["ErrorMessage"] = "يجب تحديد المحافظة المفضلة";
					return View();
				}

				// Handle file uploads (simplified - in production use proper file handling)
				string? birthCertPath = null;
				string? prescriptionPath = null;

				if (BirthCertificate != null)
				{
					birthCertPath = $"uploads/birth_{_nextRequestId}_{BirthCertificate.FileName}";
				}

				if (Prescription != null)
				{
					prescriptionPath = $"uploads/prescription_{_nextRequestId}_{Prescription.FileName}";
				}

				// Create new insurance request
				var newRequest = new InsuranceRequest
				{
					Id = _nextRequestId++,
					UserId = currentUser.Id,
					UserName = UserName.Trim(), // Use the provided UserName
					UserSSN = currentUser.SSN,
					UserGovernate = currentUser.Governate,
					UserCity = currentUser.City,
					UserEmail = currentUser.Email,
					UserPhone = currentUser.PhoneNumber,
					MedicalHistory = currentUser.MedicalHistory,
					RequestedMedicines = RequestedMedicines.Trim(),
					RequestedSpecialty = RequestedSpecialty.Trim(),
					PreferredGovernate = PreferredGovernate.Trim(),
					PreferredCity = PreferredCity?.Trim() ?? "",
					RequestedDiseases = string.Join(", ", currentUser.Diseases),
					BirthCertificateUrl = birthCertPath,
					PrescriptionUrl = prescriptionPath,
					UserNotes = AdditionalNotes?.Trim() ?? "",
					Status = InsuranceRequest.RequestStatuses.Pending,
					RequestDate = DateTime.Now
				};

				// Add to requests list
				_insuranceRequests.Add(newRequest);

				TempData["SuccessMessage"] = $"تم إرسال طلب التأمين رقم #{newRequest.Id} بنجاح. سيتم مراجعته من قبل أطباء {RequestedSpecialty} في {PreferredGovernate}";

				return RedirectToAction("MyRequests");
			}
			catch (Exception ex)
			{
				TempData["ErrorMessage"] = "حدث خطأ أثناء إرسال الطلب. يرجى المحاولة مرة أخرى";
				return View();
			}
		}

		// GET: Edit existing insurance request
		public IActionResult EditRequest(int id)
		{
			EnsureDataInitialized();

			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول أولاً";
				return RedirectToAction("Index", "Home");
			}

			var currentUser = GetCurrentUser();
			if (currentUser == null)
			{
				TempData["ErrorMessage"] = "انتهت الجلسة أو لم يتم العثور على بيانات المستخدم. يرجى تسجيل الدخول مجددًا.";
				return RedirectToAction("Login", "User");
			}

			// Find the existing request
			var existingRequest = _insuranceRequests.FirstOrDefault(r => r.Id == id && r.UserId == currentUser.Id);
			if (existingRequest == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطلب أو ليس لديك صلاحية لتعديله";
				return RedirectToAction("MyRequests");
			}

			// Pre-fill form data
			ViewBag.UserName = existingRequest.UserName;
			ViewBag.UserSSN = existingRequest.UserSSN;
			ViewBag.UserGovernate = existingRequest.UserGovernate;
			ViewBag.UserCity = existingRequest.UserCity;
			ViewBag.UserEmail = existingRequest.UserEmail;
			ViewBag.UserPhone = existingRequest.UserPhone;
			ViewBag.MedicalHistory = existingRequest.MedicalHistory;
			ViewBag.RequestedMedicines = existingRequest.RequestedMedicines;
			ViewBag.RequestedSpecialty = existingRequest.RequestedSpecialty;
			ViewBag.PreferredGovernate = existingRequest.PreferredGovernate;
			ViewBag.PreferredCity = existingRequest.PreferredCity;
			ViewBag.AdditionalNotes = existingRequest.UserNotes;
			ViewBag.RequestId = existingRequest.Id;
			ViewBag.IsEdit = true;

			// Get available specialties and governorates for insurance doctors
			var insuranceDoctors = AdminController.GetInsuranceDoctors();

			// Ensure we have data, if not use fallback data
			if (insuranceDoctors != null && insuranceDoctors.Any())
			{
				ViewBag.AvailableSpecialties = insuranceDoctors.Select(d => d.Specialty).Distinct().OrderBy(s => s).ToList();
				ViewBag.AvailableGovernorates = insuranceDoctors.Select(d => d.Governate).Distinct().OrderBy(g => g).ToList();
			}
			else
			{
				// Fallback data if no insurance doctors found
				ViewBag.AvailableSpecialties = new List<string> { "الطب الباطني", "طب القلب", "طب الأطفال", "طب النساء والولادة" };
				ViewBag.AvailableGovernorates = new List<string> { "القاهرة", "الإسكندرية", "الجيزة", "المنوفية" };
			}

			// Get all governorates for fallback
			ViewBag.AllGovernorates = DoctorConstants.Governorates;

			return View("RequestInsurance");
		}

		// POST: Update existing insurance request
		[HttpPost]
		public IActionResult UpdateRequest(int RequestId, string UserName, string RequestedMedicines, string RequestedSpecialty,
										 string PreferredGovernate, string PreferredCity, string AdditionalNotes,
										 IFormFile? BirthCertificate, IFormFile? Prescription)
		{
			EnsureDataInitialized();

			try
			{
				if (!IsUserLoggedIn())
				{
					TempData["ErrorMessage"] = "جلسة العمل انتهت. يرجى تسجيل الدخول مرة أخرى";
					return RedirectToAction("Index", "Home");
				}

				var currentUser = GetCurrentUser();
				if (currentUser == null)
				{
					TempData["ErrorMessage"] = "انتهت الجلسة أو لم يتم العثور على بيانات المستخدم. يرجى تسجيل الدخول مجددًا.";
					return RedirectToAction("Login", "User");
				}

				// Find the existing request
				var existingRequest = _insuranceRequests.FirstOrDefault(r => r.Id == RequestId && r.UserId == currentUser.Id);
				if (existingRequest == null)
				{
					TempData["ErrorMessage"] = "لم يتم العثور على الطلب أو ليس لديك صلاحية لتعديله";
					return RedirectToAction("MyRequests");
				}

				// Validate required fields
				if (string.IsNullOrEmpty(UserName))
				{
					TempData["ErrorMessage"] = "يجب إدخال الاسم الكامل";
					return RedirectToAction("EditRequest", new { id = RequestId });
				}

				if (string.IsNullOrEmpty(RequestedMedicines))
				{
					TempData["ErrorMessage"] = "يجب تحديد الأدوية المطلوب تغطيتها";
					return RedirectToAction("EditRequest", new { id = RequestId });
				}

				if (string.IsNullOrEmpty(RequestedSpecialty))
				{
					TempData["ErrorMessage"] = "يجب تحديد التخصص المطلوب";
					return RedirectToAction("EditRequest", new { id = RequestId });
				}

				if (string.IsNullOrEmpty(PreferredGovernate))
				{
					TempData["ErrorMessage"] = "يجب تحديد المحافظة المفضلة";
					return RedirectToAction("EditRequest", new { id = RequestId });
				}

				// Handle file uploads if provided (keep existing files if no new ones uploaded)
				string? birthCertPath = existingRequest.BirthCertificateUrl;
				string? prescriptionPath = existingRequest.PrescriptionUrl;

				if (BirthCertificate != null)
				{
					birthCertPath = $"uploads/birth_{RequestId}_{BirthCertificate.FileName}";
				}

				if (Prescription != null)
				{
					prescriptionPath = $"uploads/prescription_{RequestId}_{Prescription.FileName}";
				}

				// Update the existing request
				existingRequest.UserName = UserName.Trim();
				existingRequest.RequestedMedicines = RequestedMedicines.Trim();
				existingRequest.RequestedSpecialty = RequestedSpecialty.Trim();
				existingRequest.PreferredGovernate = PreferredGovernate.Trim();
				existingRequest.PreferredCity = PreferredCity?.Trim() ?? "";
				existingRequest.UserNotes = AdditionalNotes?.Trim() ?? "";
				existingRequest.BirthCertificateUrl = birthCertPath;
				existingRequest.PrescriptionUrl = prescriptionPath;
				existingRequest.Status = InsuranceRequest.RequestStatuses.Pending; // Reset to pending
				existingRequest.DoctorResponse = null; // Clear previous response
				existingRequest.RequestDate = DateTime.Now; // Update modification date

				TempData["SuccessMessage"] = $"تم تعديل طلب التأمين رقم #{existingRequest.Id} بنجاح. سيتم مراجعته من قبل أطباء {RequestedSpecialty} في {PreferredGovernate}";

				return RedirectToAction("MyRequests");
			}
			catch (Exception ex)
			{
				TempData["ErrorMessage"] = "حدث خطأ أثناء تعديل الطلب. يرجى المحاولة مرة أخرى";
				return RedirectToAction("EditRequest", new { id = RequestId });
			}
		}

		// GET: Show user's requests (inbox)
		public IActionResult MyRequests()
		{
			EnsureDataInitialized();

			if (!IsUserLoggedIn())
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول لعرض طلباتك";
				return RedirectToAction("Index", "Home");
			}

			var currentUser = GetCurrentUser();
			if (currentUser == null)
			{
				return RedirectToAction("Index", "Home");
			}

			// Get all requests for current user
			var userRequests = _insuranceRequests
				.Where(r => r.UserId == currentUser.Id)
				.OrderByDescending(r => r.RequestDate)
				.ToList();

			// Pass the display number through ViewBag
			ViewBag.RequestNumbers = new Dictionary<int, int>();
			for (int i = 0; i < userRequests.Count; i++)
			{
				ViewBag.RequestNumbers[userRequests[i].Id] = i + 1;
			}

			return View(userRequests);
		}

		// GET: View specific request details
		public IActionResult RequestDetails(int id)
		{
			EnsureDataInitialized();

			if (!IsUserLoggedIn())
			{
				return RedirectToAction("Index", "Home");
			}

			var currentUser = GetCurrentUser();
			var request = _insuranceRequests.FirstOrDefault(r => r.Id == id && r.UserId == currentUser.Id);

			if (request == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطلب";
				return RedirectToAction("MyRequests");
			}

			return View(request);
		}

		// GET: Doctor dashboard to view all pending requests
		public IActionResult DoctorDashboard(int? doctorId = null)
		{
			EnsureDataInitialized();

			// Check if doctor is authenticated
			var loggedInDoctor = DoctorController.GetLoggedInDoctor(HttpContext);
			if (loggedInDoctor == null)
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول كطبيب للوصول لهذه الصفحة";
				return RedirectToAction("Login", "Doctor");
			}

			// If doctorId is provided, verify it matches the logged-in doctor (for security)
			if (doctorId.HasValue && doctorId.Value != loggedInDoctor.Id)
			{
				TempData["ErrorMessage"] = "غير مسموح لك بالوصول لبيانات طبيب آخر";
				return RedirectToAction("Dashboard", "Doctor");
			}

			// Use the logged-in doctor's data
			var currentDoctor = loggedInDoctor;

			// Check if doctor works with insurance
			if (currentDoctor.WorkType != WorkType.ClinicAndInsurance)
			{
				TempData["ErrorMessage"] = "حسابك مخصص للعيادة الخاصة فقط. لا يمكنك الوصول لطلبات التأمين";
				return RedirectToAction("Profile", "Doctor");
			}

			// Filter requests by doctor's specialty and location
			var pendingRequests = _insuranceRequests
				.Where(r => (r.Status == InsuranceRequest.RequestStatuses.Pending ||
						   r.Status == InsuranceRequest.RequestStatuses.UnderReview) &&
						   r.RequestedSpecialty == currentDoctor.Specialty &&
						   r.PreferredGovernate == currentDoctor.Governate)
				.OrderBy(r => r.RequestDate)
				.ToList();

			// Pass doctor info to view
			ViewBag.CurrentDoctor = currentDoctor;
			ViewBag.DoctorId = currentDoctor.Id;

			return View(pendingRequests);
		}

		// POST: Doctor responds to request
		[HttpPost]
		public IActionResult RespondToRequest(int requestId, int? doctorId = null, string action = "", string responseMessage = "",
											DateTime? appointmentDate = null, decimal? fees = null, string? clinicLocation = null)
		{
			EnsureDataInitialized();

			// Check if doctor is authenticated
			var loggedInDoctor = DoctorController.GetLoggedInDoctor(HttpContext);
			if (loggedInDoctor == null)
			{
				TempData["ErrorMessage"] = "يجب تسجيل الدخول كطبيب أولاً";
				return RedirectToAction("Login", "Doctor");
			}

			// Verify the doctor is authorized to respond to requests
			if (loggedInDoctor.WorkType != WorkType.ClinicAndInsurance)
			{
				TempData["ErrorMessage"] = "حسابك مخصص للعيادة الخاصة فقط. لا يمكنك الرد على طلبات التأمين";
				return RedirectToAction("Profile", "Doctor");
			}

			// Get the request
			var request = _insuranceRequests.FirstOrDefault(r => r.Id == requestId);
			if (request == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطلب";
				return RedirectToAction("DoctorDashboard");
			}

			// Verify the request is for this doctor's specialty and location
			if (request.RequestedSpecialty != loggedInDoctor.Specialty ||
				request.PreferredGovernate != loggedInDoctor.Governate)
			{
				TempData["ErrorMessage"] = "هذا الطلب ليس مخصص لتخصصك أو موقعك";
				return RedirectToAction("DoctorDashboard");
			}

			// Validate required fields
			if (string.IsNullOrEmpty(responseMessage))
			{
				TempData["ErrorMessage"] = "يجب كتابة رسالة رد";
				return RedirectToAction("DoctorDashboard");
			}

			if (string.IsNullOrEmpty(action))
			{
				TempData["ErrorMessage"] = "يجب اختيار نوع الرد";
				return RedirectToAction("DoctorDashboard");
			}

			// Update request based on doctor's action
			request.RespondingDoctorId = loggedInDoctor.Id;
			request.DoctorName = loggedInDoctor.FullName;
			request.ResponseDate = DateTime.Now;
			request.ResponseMessage = responseMessage.Trim();

			switch (action?.ToLower())
			{
				case "accept":
					request.Status = InsuranceRequest.RequestStatuses.Accepted;
					request.AppointmentDate = appointmentDate;
					request.Fees = fees ?? loggedInDoctor.ConsultationFees;
					request.ClinicLocation = clinicLocation?.Trim() ?? loggedInDoctor.ClinicAddress;
					break;
				case "reject":
					request.Status = InsuranceRequest.RequestStatuses.Rejected;
					break;
				case "modify":
					request.Status = InsuranceRequest.RequestStatuses.NeedsModification;
					request.ModificationRequests = responseMessage.Trim();
					break;
				default:
					TempData["ErrorMessage"] = "نوع الرد غير صحيح";
					return RedirectToAction("DoctorDashboard");
			}

			TempData["SuccessMessage"] = "تم إرسال الرد بنجاح";
			return RedirectToAction("DoctorDashboard");
		}

		// Helper methods
		private bool IsUserLoggedIn()
		{
			return HttpContext.Session.GetInt32("UserId").HasValue;
		}

		private User? GetCurrentUser()
		{
			var userId = HttpContext.Session.GetInt32("UserId");
			if (userId.HasValue)
			{
				var user = UserController.GetUserById(userId.Value);
				if (user != null)
				{
					// Ensure lists are initialized
					user.Medicines ??= new List<string>();
					user.Diseases ??= new List<string>();
				}
				return user;
			}
			return null;
		}

		// API method to get unread requests count for navigation
		[HttpGet]
		public IActionResult GetUnreadRequestsCount()
		{
			EnsureDataInitialized();

			if (!IsUserLoggedIn())
			{
				return Json(new { count = 0 });
			}

			var currentUser = GetCurrentUser();
			if (currentUser == null)
			{
				return Json(new { count = 0 });
			}

			var unreadCount = _insuranceRequests.Count(r =>
				r.UserId == currentUser.Id &&
				r.Status != InsuranceRequest.RequestStatuses.Pending &&
				r.ResponseDate.HasValue &&
				r.ResponseDate > DateTime.Now.AddDays(-7)); // Show as "new" for 7 days

			return Json(new { count = unreadCount });
		}

		// Method to get all requests (for testing purposes)
		public IActionResult GetAllRequests()
		{
			EnsureDataInitialized();
			return Json(_insuranceRequests);
		}

		// API method to get pending requests count for doctor sidebar
		[HttpGet]
		public IActionResult GetPendingRequestsCount()
		{
			EnsureDataInitialized();

			// Check if doctor is authenticated
			var loggedInDoctor = DoctorController.GetLoggedInDoctor(HttpContext);
			if (loggedInDoctor == null)
			{
				return Json(new { count = 0 });
			}

			// Only count requests for insurance-accepting doctors
			if (loggedInDoctor.WorkType != WorkType.ClinicAndInsurance)
			{
				return Json(new { count = 0 });
			}

			// Count pending requests matching doctor's specialty and location
			var pendingCount = _insuranceRequests.Count(r =>
				(r.Status == InsuranceRequest.RequestStatuses.Pending ||
				 r.Status == InsuranceRequest.RequestStatuses.UnderReview) &&
				r.RequestedSpecialty == loggedInDoctor.Specialty &&
				r.PreferredGovernate == loggedInDoctor.Governate);

			return Json(new { count = pendingCount });
		}
	}
}