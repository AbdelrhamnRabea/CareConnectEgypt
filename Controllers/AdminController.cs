using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;

namespace CareConnectEgypt.Controllers
{
	public class AdminController : Controller
	{
		// Static list to store doctors (in production, use database)
		private static List<Doctor> _doctors = new List<Doctor>();
		private static int _nextDoctorId = 1;
		private static bool _isDoctorDataInitialized = false;

		// Initialize sample data if not already done
		private static void EnsureDoctorDataInitialized()
		{
			if (!_isDoctorDataInitialized)
			{
				InitializeSampleDoctors();
				_isDoctorDataInitialized = true;
			}
		}

		private static void InitializeSampleDoctors()
		{
			_doctors.Clear();
			_nextDoctorId = 1;

			_doctors.AddRange(new List<Doctor>
			{
				new Doctor
				{
					Id = _nextDoctorId++,
					FullName = "د. أحمد محمد عبد الله",
					Specialty = "الطب الباطني",
					Governate = "القاهرة",
					City = "مدينة نصر",
					ClinicAddress = "شارع عباس العقاد - برج المعادي الطبي - الدور الثالث",
					PhoneNumber = "01012345678",
					Email = "dr.ahmed@example.com",
					YearsOfExperience = 15,
					ConsultationFees = 200.00m,
					WorkType = WorkType.ClinicAndInsurance,
					WorkingHours = "السبت-الخميس: 6:00 مساءً - 10:00 مساءً",
					Notes = "متخصص في أمراض السكري وضغط الدم",
					IsActive = true
				},
				new Doctor
				{
					Id = _nextDoctorId++,
					FullName = "د. فاطمة سالم محمود",
					Specialty = "طب الأطفال",
					Governate = "الإسكندرية",
					City = "سموحة",
					ClinicAddress = "شارع الجامعة - مجمع العيادات الطبية - الدور الثاني",
					PhoneNumber = "01098765432",
					Email = "dr.fatima@example.com",
					YearsOfExperience = 12,
					ConsultationFees = 180.00m,
					WorkType = WorkType.ClinicOnly,
					WorkingHours = "السبت-الأربعاء: 4:00 مساءً - 8:00 مساءً",
					Notes = "متخصصة في طب الأطفال حديثي الولادة",
					IsActive = true
				},
				new Doctor
				{
					Id = _nextDoctorId++,
					FullName = "د. محمد عبد الرحمن فاروق",
					Specialty = "طب القلب",
					Governate = "الجيزة",
					City = "6 أكتوبر",
					ClinicAddress = "الحي الثاني - مركز القلب الطبي - الدور الأول",
					PhoneNumber = "01156789012",
					Email = "dr.mohamed@example.com",
					YearsOfExperience = 20,
					ConsultationFees = 300.00m,
					WorkType = WorkType.ClinicAndInsurance,
					WorkingHours = "الأحد-الخميس: 5:00 مساءً - 9:00 مساءً",
					Notes = "استشاري أمراض القلب والقسطرة",
					IsActive = true
				},
				new Doctor
				{
					Id = _nextDoctorId++,
					FullName = "د. سارة أحمد حسن",
					Specialty = "طب النساء والولادة",
					Governate = "القاهرة",
					City = "التجمع الخامس",
					ClinicAddress = "التجمع الخامس - عيادات النساء والولادة - الدور الثاني",
					PhoneNumber = "01234567890",
					Email = "dr.sara@example.com",
					YearsOfExperience = 8,
					ConsultationFees = 250.00m,
					WorkType = WorkType.ClinicAndInsurance,
					WorkingHours = "السبت-الثلاثاء: 6:00 مساءً - 10:00 مساءً",
					Notes = "متخصصة في المتابعة الدورية للحوامل",
					IsActive = true
				}
			});
		}

		// GET: Admin Dashboard
		public IActionResult Index()
		{
			// TODO: Add admin authentication check
			EnsureDoctorDataInitialized();

			var stats = new
			{
				TotalDoctors = _doctors.Count,
				ActiveDoctors = _doctors.Count(d => d.IsActive),
				ClinicOnlyDoctors = _doctors.Count(d => d.WorkType == WorkType.ClinicOnly),
				InsuranceDoctors = _doctors.Count(d => d.WorkType == WorkType.ClinicAndInsurance)
			};

			ViewBag.Stats = stats;
			return View();
		}

		// GET: List all doctors
		public IActionResult DoctorsList()
		{
			EnsureDoctorDataInitialized();
			return View(_doctors.OrderBy(d => d.FullName).ToList());
		}

		// GET: Create new doctor
		public IActionResult CreateDoctor()
		{
			var doctor = new Doctor
			{
				AvailableSpecialties = DoctorConstants.Specialties,
				AvailableGovernorates = DoctorConstants.Governorates
			};
			return View(doctor);
		}

		// POST: Create new doctor
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult CreateDoctor(Doctor doctor)
		{
			if (ModelState.IsValid)
			{
				EnsureDoctorDataInitialized();

				// Check if email already exists
				if (_doctors.Any(d => d.Email.ToLower() == doctor.Email.ToLower()))
				{
					ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم من قبل");
					doctor.AvailableSpecialties = DoctorConstants.Specialties;
					doctor.AvailableGovernorates = DoctorConstants.Governorates;
					return View(doctor);
				}

				doctor.Id = _nextDoctorId++;
				doctor.CreatedDate = DateTime.Now;
				_doctors.Add(doctor);

				TempData["SuccessMessage"] = $"تم إنشاء ملف {doctor.FullName} بنجاح";
				return RedirectToAction(nameof(DoctorsList));
			}

			doctor.AvailableSpecialties = DoctorConstants.Specialties;
			doctor.AvailableGovernorates = DoctorConstants.Governorates;
			return View(doctor);
		}

		// GET: Edit doctor
		public IActionResult EditDoctor(int id)
		{
			EnsureDoctorDataInitialized();
			var doctor = _doctors.FirstOrDefault(d => d.Id == id);
			if (doctor == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطبيب";
				return RedirectToAction(nameof(DoctorsList));
			}

			doctor.AvailableSpecialties = DoctorConstants.Specialties;
			doctor.AvailableGovernorates = DoctorConstants.Governorates;
			return View(doctor);
		}

		// POST: Edit doctor
		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult EditDoctor(Doctor doctor)
		{
			if (ModelState.IsValid)
			{
				EnsureDoctorDataInitialized();
				var existingDoctor = _doctors.FirstOrDefault(d => d.Id == doctor.Id);
				if (existingDoctor == null)
				{
					TempData["ErrorMessage"] = "لم يتم العثور على الطبيب";
					return RedirectToAction(nameof(DoctorsList));
				}

				// Check if email already exists for other doctors
				if (_doctors.Any(d => d.Email.ToLower() == doctor.Email.ToLower() && d.Id != doctor.Id))
				{
					ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم من قبل");
					doctor.AvailableSpecialties = DoctorConstants.Specialties;
					doctor.AvailableGovernorates = DoctorConstants.Governorates;
					return View(doctor);
				}

				// Update doctor properties
				existingDoctor.FullName = doctor.FullName;
				existingDoctor.Specialty = doctor.Specialty;
				existingDoctor.Governate = doctor.Governate;
				existingDoctor.City = doctor.City;
				existingDoctor.ClinicAddress = doctor.ClinicAddress;
				existingDoctor.PhoneNumber = doctor.PhoneNumber;
				existingDoctor.Email = doctor.Email;
				existingDoctor.YearsOfExperience = doctor.YearsOfExperience;
				existingDoctor.ConsultationFees = doctor.ConsultationFees;
				existingDoctor.WorkType = doctor.WorkType;
				existingDoctor.WorkingHours = doctor.WorkingHours;
				existingDoctor.Notes = doctor.Notes;
				existingDoctor.IsActive = doctor.IsActive;

				TempData["SuccessMessage"] = $"تم تحديث بيانات {doctor.FullName} بنجاح";
				return RedirectToAction(nameof(DoctorsList));
			}

			doctor.AvailableSpecialties = DoctorConstants.Specialties;
			doctor.AvailableGovernorates = DoctorConstants.Governorates;
			return View(doctor);
		}

		// POST: Delete doctor
		[HttpPost]
		public IActionResult DeleteDoctor(int id)
		{
			EnsureDoctorDataInitialized();
			var doctor = _doctors.FirstOrDefault(d => d.Id == id);
			if (doctor != null)
			{
				_doctors.Remove(doctor);
				TempData["SuccessMessage"] = $"تم حذف {doctor.FullName} بنجاح";
			}
			else
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطبيب";
			}

			return RedirectToAction(nameof(DoctorsList));
		}

		// POST: Toggle doctor active status
		[HttpPost]
		public IActionResult ToggleActiveStatus(int id)
		{
			EnsureDoctorDataInitialized();
			var doctor = _doctors.FirstOrDefault(d => d.Id == id);
			if (doctor != null)
			{
				doctor.IsActive = !doctor.IsActive;
				var status = doctor.IsActive ? "مفعل" : "معطل";
				TempData["SuccessMessage"] = $"تم تغيير حالة {doctor.FullName} إلى {status}";
			}
			else
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطبيب";
			}

			return RedirectToAction(nameof(DoctorsList));
		}

		// GET: Doctor details
		public IActionResult DoctorDetails(int id)
		{
			EnsureDoctorDataInitialized();
			var doctor = _doctors.FirstOrDefault(d => d.Id == id);
			if (doctor == null)
			{
				TempData["ErrorMessage"] = "لم يتم العثور على الطبيب";
				return RedirectToAction(nameof(DoctorsList));
			}

			return View(doctor);
		}

		// API: Get doctors for insurance (only those who work with insurance)
		[HttpGet]
		public IActionResult GetInsuranceDoctors(string? specialty = null, string? governate = null)
		{
			EnsureDoctorDataInitialized();

			var insuranceDoctors = _doctors
				.Where(d => d.IsActive && d.WorkType == WorkType.ClinicAndInsurance)
				.AsQueryable();

			if (!string.IsNullOrEmpty(specialty))
			{
				insuranceDoctors = insuranceDoctors.Where(d => d.Specialty == specialty);
			}

			if (!string.IsNullOrEmpty(governate))
			{
				insuranceDoctors = insuranceDoctors.Where(d => d.Governate == governate);
			}

			var result = insuranceDoctors.Select(d => new
			{
				Id = d.Id,
				FullName = d.FullName ?? "غير محدد",
				Specialty = d.Specialty ?? "غير محدد",
				Governate = d.Governate ?? "غير محدد",
				City = d.City ?? "غير محدد",
				ConsultationFees = d.ConsultationFees,
				WorkingHours = d.WorkingHours ?? "غير محدد",
				YearsOfExperience = d.YearsOfExperience
			}).ToList();

			return Json(result);
		}

		// Static method to get doctor by ID (for other controllers)
		public static Doctor? GetDoctorById(int id)
		{
			EnsureDoctorDataInitialized();
			return _doctors.FirstOrDefault(d => d.Id == id);
		}

		// Static method to get doctor by email (for authentication)
		public static Doctor? GetDoctorByEmail(string email)
		{
			if (string.IsNullOrEmpty(email))
				return null;

			EnsureDoctorDataInitialized();
			return _doctors.FirstOrDefault(d => d.Email.ToLower() == email.ToLower());
		}

		// Static method to get all insurance doctors
		public static List<Doctor> GetInsuranceDoctors()
		{
			EnsureDoctorDataInitialized();
			return _doctors.Where(d => d.IsActive && d.WorkType == WorkType.ClinicAndInsurance).ToList();
		}

		// Static method to get all doctors
		public static List<Doctor> GetAllDoctors()
		{
			EnsureDoctorDataInitialized();
			return _doctors;
		}

		public static List<User> GetAllUsers()
		{
			// For now, return empty list. In a real app, this would fetch from database
			return new List<User>();
		}
	}
}