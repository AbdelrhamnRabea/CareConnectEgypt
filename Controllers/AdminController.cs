using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CareConnectEgypt.Controllers
{
    [RequireRole(Roles.Admin)]
    public class AdminController : Controller
    {
        private readonly CareConnectContext _context;
        private readonly AuditService _audit;

        public AdminController(CareConnectContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role == "Admin";
        }

        private IActionResult? RequireAdmin()
        {
            if (!IsAdmin())
            {
                TempData["ErrorMessage"] = "Admin access required. Please login as admin.";
                return RedirectToAction("Index", "Home");
            }
            return null;
        }

        // GET: Admin Dashboard
        public IActionResult Index()
        {
            var doctors = _context.Doctors.AsNoTracking().ToList();
            var stats = new
            {
                TotalDoctors = doctors.Count,
                ActiveDoctors = doctors.Count(d => d.IsActive),
                ClinicOnlyDoctors = doctors.Count(d => d.WorkType == WorkType.ClinicOnly),
                InsuranceDoctors = doctors.Count(d => d.WorkType == WorkType.ClinicAndInsurance)
            };

            ViewBag.Stats = stats;
            ViewBag.TotalUsers = _context.Users.Count(u => u.Role == "Patient");
            ViewBag.TotalClinics = _context.Clinics.Count();
            ViewBag.TotalHospitals = _context.Hospitals.Count();
            ViewBag.TotalStaff = _context.Users.Count(u => u.Role != "Patient");
            ViewBag.DeliveryExceptions = DeliveryExceptionQuery().Count();
            return View();
        }

        // GET: List all doctors
        public IActionResult DoctorsList()
        {
            var doctors = _context.Doctors.OrderBy(d => d.FullName).ToList();
            return View(doctors);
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
            // Remove nav/ignored validation noise
            ModelState.Remove("Clinics");

            if (ModelState.IsValid)
            {
                if (_context.Doctors.Any(d => d.Email.ToLower() == doctor.Email.ToLower()))
                {
                    ModelState.AddModelError("Email", "Email already exists");
                    doctor.AvailableSpecialties = DoctorConstants.Specialties;
                    doctor.AvailableGovernorates = DoctorConstants.Governorates;
                    return View(doctor);
                }

                doctor.CreatedDate = DateTime.Now;
                doctor.IsActive = true;
                // No known/default password: if admin did not set one, generate
                // a random temporary password shown once in the success message.
                string? temporaryPassword = null;
                if (string.IsNullOrWhiteSpace(doctor.Password))
                {
                    temporaryPassword = CredentialSecurity.NewTemporaryPassword();
                    doctor.Password = temporaryPassword;
                }
                var doctorPasswordError = CredentialSecurity.PasswordPolicyError(doctor.Password);
                if (doctorPasswordError != null)
                {
                    ModelState.AddModelError("Password", doctorPasswordError);
                    doctor.Password = string.Empty;
                    doctor.AvailableSpecialties = DoctorConstants.Specialties;
                    doctor.AvailableGovernorates = DoctorConstants.Governorates;
                    return View(doctor);
                }
                doctor.Password = CredentialSecurity.HashPassword(doctor.Password);

                _context.Doctors.Add(doctor);
                _context.SaveChanges();

                // auto-create clinic
                var clinic = new Clinic
                {
                    ClinicType = ClinicType.Private,
                    Name = $"Clinic - {doctor.FullName}",
                    Address = doctor.ClinicAddress,
                    Governorate = doctor.Governate,
                    City = doctor.City,
                    PhoneNumber = doctor.PhoneNumber,
                    ConsultationFees = doctor.ConsultationFees,
                    WorkingHours = doctor.WorkingHours,
                    PhotoUrl = "/img/clinic_default.png",
                    IsActive = doctor.IsActive,
                    DoctorId = doctor.Id,
                    CreatedDate = DateTime.Now,
                    Notes = doctor.Notes
                };
                _context.Clinics.Add(clinic);
                _context.SaveChanges();

                TempData["SuccessMessage"] = temporaryPassword == null
                    ? $"Doctor {doctor.FullName} added successfully."
                    : $"Doctor {doctor.FullName} added. Temporary password (shown once, give it to the doctor securely): {temporaryPassword}";
                return RedirectToAction(nameof(DoctorsList));
            }

            doctor.AvailableSpecialties = DoctorConstants.Specialties;
            doctor.AvailableGovernorates = DoctorConstants.Governorates;
            return View(doctor);
        }

        // GET: Edit doctor
        public IActionResult EditDoctor(int id)
        {
            var doctor = _context.Doctors.FirstOrDefault(d => d.Id == id);
            if (doctor == null)
            {
                TempData["ErrorMessage"] = "Doctor not found";
                return RedirectToAction(nameof(DoctorsList));
            }

            doctor.Password = string.Empty; // never render the stored hash
            doctor.AvailableSpecialties = DoctorConstants.Specialties;
            doctor.AvailableGovernorates = DoctorConstants.Governorates;
            return View(doctor);
        }

        // POST: Edit doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditDoctor(Doctor doctor)
        {
            ModelState.Remove("Clinics");

            if (ModelState.IsValid)
            {
                var existingDoctor = _context.Doctors.FirstOrDefault(d => d.Id == doctor.Id);
                if (existingDoctor == null)
                {
                    TempData["ErrorMessage"] = "Doctor not found";
                    return RedirectToAction(nameof(DoctorsList));
                }

                if (_context.Doctors.Any(d => d.Email.ToLower() == doctor.Email.ToLower() && d.Id != doctor.Id))
                {
                    ModelState.AddModelError("Email", "Email already exists");
                    doctor.AvailableSpecialties = DoctorConstants.Specialties;
                    doctor.AvailableGovernorates = DoctorConstants.Governorates;
                    return View(doctor);
                }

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
                if (!string.IsNullOrWhiteSpace(doctor.Password))
                {
                    var editPasswordError = CredentialSecurity.PasswordPolicyError(doctor.Password);
                    if (editPasswordError != null)
                    {
                        ModelState.AddModelError("Password", editPasswordError);
                        doctor.Password = string.Empty;
                        doctor.AvailableSpecialties = DoctorConstants.Specialties;
                        doctor.AvailableGovernorates = DoctorConstants.Governorates;
                        return View(doctor);
                    }
                    existingDoctor.Password = CredentialSecurity.HashPassword(doctor.Password);
                }

                // sync clinic basic info
                var clinic = _context.Clinics.FirstOrDefault(c => c.DoctorId == existingDoctor.Id);
                if (clinic != null)
                {
                    clinic.Name = $"Clinic - {existingDoctor.FullName}";
                    clinic.Address = existingDoctor.ClinicAddress;
                    clinic.Governorate = existingDoctor.Governate;
                    clinic.City = existingDoctor.City;
                    clinic.PhoneNumber = existingDoctor.PhoneNumber;
                    clinic.ConsultationFees = existingDoctor.ConsultationFees;
                    clinic.WorkingHours = existingDoctor.WorkingHours;
                    clinic.IsActive = existingDoctor.IsActive;
                }

                _context.SaveChanges();
                TempData["SuccessMessage"] = $"Doctor {doctor.FullName} updated successfully.";
                return RedirectToAction(nameof(DoctorsList));
            }

            doctor.AvailableSpecialties = DoctorConstants.Specialties;
            doctor.AvailableGovernorates = DoctorConstants.Governorates;
            return View(doctor);
        }

        // POST: Delete doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteDoctor(int id)
        {
            var doctor = _context.Doctors.Include(d => d.Clinics).FirstOrDefault(d => d.Id == id);
            if (doctor != null)
            {
                // remove related clinics/appointments safely
                var clinicIds = _context.Clinics.Where(c => c.DoctorId == doctor.Id).Select(c => c.Id).ToList();
                var appts = _context.Appointments.Where(a => clinicIds.Contains(a.ClinicId));
                _context.Appointments.RemoveRange(appts);
                var clinics = _context.Clinics.Where(c => c.DoctorId == doctor.Id);
                _context.Clinics.RemoveRange(clinics);
                _context.Doctors.Remove(doctor);
                _context.SaveChanges();
                TempData["SuccessMessage"] = $"Doctor {doctor.FullName} deleted.";
            }
            else
            {
                TempData["ErrorMessage"] = "Doctor not found";
            }

            return RedirectToAction(nameof(DoctorsList));
        }

        // POST: Toggle doctor active status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleActiveStatus(int id)
        {
            var doctor = _context.Doctors.FirstOrDefault(d => d.Id == id);
            if (doctor != null)
            {
                doctor.IsActive = !doctor.IsActive;
                var clinic = _context.Clinics.FirstOrDefault(c => c.DoctorId == doctor.Id);
                if (clinic != null) clinic.IsActive = doctor.IsActive;
                _context.SaveChanges();
                TempData["SuccessMessage"] = $"Doctor {doctor.FullName} is now {(doctor.IsActive ? "Active" : "Inactive")}.";
            }
            else
            {
                TempData["ErrorMessage"] = "Doctor not found";
            }

            return RedirectToAction(nameof(DoctorsList));
        }

        // GET: Doctor details
        public IActionResult DoctorDetails(int id)
        {
            var doctor = _context.Doctors.FirstOrDefault(d => d.Id == id);
            if (doctor == null)
            {
                TempData["ErrorMessage"] = "Doctor not found";
                return RedirectToAction(nameof(DoctorsList));
            }

            return View(doctor);
        }


        // ---------- Staff accounts (pharmacy / courier / oversight / admin) ----------
        public IActionResult Staff()
        {
            ViewBag.Staff = _context.Users.Where(u => u.Role != "Patient")
                .OrderBy(u => u.Role).ThenBy(u => u.FirstName).ToList();
            ViewBag.PatientsCount = _context.Users.Count(u => u.Role == "Patient");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateStaff(string firstName, string lastName, string email, string phoneNumber,
            string password, string ssn, string role, string governate, string city)
        {
            role = Roles.Normalize(role);
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(ssn))
            {
                TempData["ErrorMessage"] = "الاسم والبريد وكلمة المرور والرقم القومي مطلوبين.";
                return RedirectToAction(nameof(Staff));
            }
            var staffPasswordError = CredentialSecurity.PasswordPolicyError(password);
            if (staffPasswordError != null)
            {
                TempData["ErrorMessage"] = staffPasswordError;
                return RedirectToAction(nameof(Staff));
            }
            if (_context.Users.Any(u => u.Email.ToLower() == email.Trim().ToLower()))
            {
                TempData["ErrorMessage"] = "البريد مستخدم بالفعل.";
                return RedirectToAction(nameof(Staff));
            }
            if (_context.Users.Any(u => u.SSN == ssn.Trim()))
            {
                TempData["ErrorMessage"] = "الرقم القومي مستخدم بالفعل.";
                return RedirectToAction(nameof(Staff));
            }
            var member = new Models.User
            {
                FirstName = firstName.Trim(), LastName = (lastName ?? string.Empty).Trim(),
                Age = 30, Gender = Models.User.Genders.Male, BloodType = Models.User.BloodTypes.Oplus,
                Height = 170, Weight = 70, Email = email.Trim(), Password = CredentialSecurity.HashPassword(password),
                PhoneNumber = (phoneNumber ?? string.Empty).Trim(), SSN = ssn.Trim(),
                Governate = string.IsNullOrWhiteSpace(governate) ? "Cairo" : governate.Trim(),
                City = string.IsNullOrWhiteSpace(city) ? "Nasr City" : city.Trim(),
                Role = role, IsActive = true, CreatedDate = DateTime.Now,
                MedicalHistory = "Staff account"
            };
            _context.Users.Add(member);
            _context.SaveChanges();
            _audit.Log("Admin", CurrentActor.DisplayName(HttpContext), "STAFF_CREATED", "User", member.Id.ToString(),
                $"تم إنشاء حساب {role} للموظف {member.FullName}.", HttpContext);
            TempData["SuccessMessage"] = $"تم إنشاء حساب {role} لـ {member.FullName}.";
            return RedirectToAction(nameof(Staff));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleStaffActive(int id)
        {
            var member = _context.Users.FirstOrDefault(u => u.Id == id);
            if (member == null) { TempData["ErrorMessage"] = "الحساب غير موجود."; return RedirectToAction(nameof(Staff)); }
            if (member.Id == CurrentActor.UserId(HttpContext))
            {
                TempData["ErrorMessage"] = "ما تقدرش توقف حسابك بنفسك.";
                return RedirectToAction(nameof(Staff));
            }
            member.IsActive = !member.IsActive;
            _context.SaveChanges();
            _audit.Log("Admin", CurrentActor.DisplayName(HttpContext),
                member.IsActive ? "STAFF_ENABLED" : "STAFF_DISABLED", "User", member.Id.ToString(),
                $"حساب {member.Role} {member.FullName} أصبح {(member.IsActive ? "مفعّل" : "موقوف")}.", HttpContext);
            TempData["SuccessMessage"] = $"حساب {member.FullName} أصبح {(member.IsActive ? "مفعّل" : "موقوف")}.";
            return RedirectToAction(nameof(Staff));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangeStaffRole(int id, string role)
        {
            var member = _context.Users.FirstOrDefault(u => u.Id == id);
            if (member == null) { TempData["ErrorMessage"] = "الحساب غير موجود."; return RedirectToAction(nameof(Staff)); }
            if (member.Id == CurrentActor.UserId(HttpContext))
            {
                TempData["ErrorMessage"] = "ما تقدرش تغيّر دور حسابك بنفسك.";
                return RedirectToAction(nameof(Staff));
            }
            var oldRole = member.Role;
            member.Role = Roles.Normalize(role);
            _context.SaveChanges();
            _audit.Log("Admin", CurrentActor.DisplayName(HttpContext), "STAFF_ROLE_CHANGED", "User", member.Id.ToString(),
                $"تغيّر دور {member.FullName} من {oldRole} إلى {member.Role}.", HttpContext);
            TempData["SuccessMessage"] = $"أصبح دور {member.FullName}: {member.Role}.";
            return RedirectToAction(nameof(Staff));
        }

        // ---------- Delivery exceptions (admin oversight, not medical approval) ----------
        private IQueryable<RefillRequest> DeliveryExceptionQuery()
        {
            var stuckBefore = DateTime.Now.AddHours(-24);
            return _context.RefillRequests.Where(r =>
                r.Status == nameof(RefillRequest.RequestStages.DeliveryFailed) ||
                r.Status == nameof(RefillRequest.RequestStages.ReturnedToPharmacy) ||
                r.DeliveryOtpAttempts >= 3 ||
                r.SealMismatchCount > 0 ||
                ((r.Status == nameof(RefillRequest.RequestStages.DoctorApproved) ||
                  r.Status == nameof(RefillRequest.RequestStages.PharmacyPreparing) ||
                  r.Status == nameof(RefillRequest.RequestStages.PreparedSealed) ||
                  r.Status == nameof(RefillRequest.RequestStages.AssignedCourier) ||
                  r.Status == nameof(RefillRequest.RequestStages.OutForDelivery)) &&
                 r.UpdatedDate < stuckBefore));
        }

        public IActionResult DeliveryExceptions()
        {
            ViewBag.Exceptions = DeliveryExceptionQuery().Include(r => r.Beneficiary)
                .OrderByDescending(r => r.UpdatedDate).ToList();
            ViewBag.Couriers = _context.Users.Where(u => u.Role == "Courier" && u.IsActive).ToList();
            ViewBag.Pharmacies = _context.Users.Where(u => u.Role == "Pharmacy" && u.IsActive).ToList();
            ViewBag.AllActive = _context.RefillRequests.Include(r => r.Beneficiary)
                .Where(r => r.Status != nameof(RefillRequest.RequestStages.Delivered) &&
                            r.Status != nameof(RefillRequest.RequestStages.DoctorRejected) &&
                            r.Status != nameof(RefillRequest.RequestStages.Blocked))
                .OrderByDescending(r => r.UpdatedDate).Take(50).ToList();
            return View();
        }

        /// <summary>
        /// Exceptional admin intervention: reassign a stuck shipment to another
        /// courier. Requires a written reason and is audit-logged. Admin still
        /// cannot approve (doctor) or prepare/seal (pharmacy) a request.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReassignCourier(int id, int courierUserId, string reason)
        {
            var request = _context.RefillRequests.FirstOrDefault(r => r.Id == id);
            var courier = _context.Users.FirstOrDefault(u => u.Id == courierUserId && u.Role == "Courier" && u.IsActive);
            if (request == null || courier == null)
            {
                TempData["ErrorMessage"] = "الطلب أو المندوب غير موجود.";
                return RedirectToAction(nameof(DeliveryExceptions));
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["ErrorMessage"] = "لازم تكتب سبب التدخل الاستثنائي.";
                return RedirectToAction(nameof(DeliveryExceptions));
            }
            var reassignable = new[]
            {
                nameof(RefillRequest.RequestStages.PreparedSealed),
                nameof(RefillRequest.RequestStages.AssignedCourier),
                nameof(RefillRequest.RequestStages.OutForDelivery),
                nameof(RefillRequest.RequestStages.DeliveryFailed),
                nameof(RefillRequest.RequestStages.ReturnedToPharmacy)
            };
            if (!reassignable.Contains(request.Status))
            {
                TempData["ErrorMessage"] = "الطلب في حالة لا تسمح بإعادة إسناد مندوب.";
                return RedirectToAction(nameof(DeliveryExceptions));
            }
            var previousCourier = request.AssignedCourierUserId;
            request.AssignedCourierUserId = courier.Id;
            request.Status = nameof(RefillRequest.RequestStages.AssignedCourier);
            request.CourierAcceptedAt = null;
            request.OutForDeliveryAt = null;
            var reissuedOtp = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            request.DeliveryOtp = CredentialSecurity.HashOtp(reissuedOtp);
            DemoOtpPreviewStore.Set("delivery", request.Id, reissuedOtp);
            request.DeliveryOtpExpiresAt = DateTime.Now.AddHours(4);
            request.DeliveryOtpAttempts = 0;
            request.LastExceptionReason = reason.Trim();
            request.ExceptionAt = DateTime.Now;
            request.UpdatedDate = DateTime.Now;
            _context.SaveChanges();
            _audit.Log("Admin", CurrentActor.DisplayName(HttpContext), "ADMIN_REASSIGNED_COURIER",
                "RefillRequest", request.ReferenceCode,
                $"إعادة إسناد الشحنة من مندوب #{previousCourier?.ToString() ?? "—"} إلى {courier.FullName}. السبب: {reason.Trim()}",
                HttpContext);
            TempData["SuccessMessage"] = $"تمت إعادة إسناد {request.ReferenceCode} إلى {courier.FullName} وتسجيل السبب.";
            return RedirectToAction(nameof(DeliveryExceptions));
        }

        // API: Get doctors for insurance
        [HttpGet]
        [AllowGuest]
        public IActionResult GetInsuranceDoctors(string? specialty = null, string? governate = null)
        {
            var q = _context.Doctors.Where(d => d.IsActive && d.WorkType == WorkType.ClinicAndInsurance);
            if (!string.IsNullOrEmpty(specialty)) q = q.Where(d => d.Specialty == specialty);
            if (!string.IsNullOrEmpty(governate)) q = q.Where(d => d.Governate == governate);

            var result = q.Select(d => new
            {
                d.Id,
                d.FullName,
                d.Specialty,
                d.Governate,
                d.City,
                d.ConsultationFees,
                d.WorkingHours,
                d.YearsOfExperience
            }).ToList();

            return Json(result);
        }

        // Compatibility static-like helpers no longer used; kept minimal for build if referenced.
        public static Doctor? GetDoctorById(int id) => null;
        public static Doctor? GetDoctorByEmail(string email) => null;
        public static List<Doctor> GetInsuranceDoctors() => new List<Doctor>();
        public static List<Doctor> GetAllDoctors() => new List<Doctor>();
        public static List<User> GetAllUsers() => new List<User>();
    }
}
