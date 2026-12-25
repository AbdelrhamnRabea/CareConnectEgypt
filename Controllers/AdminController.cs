using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class AdminController : Controller
    {
        private readonly CareConnectContext _context;

        public AdminController(CareConnectContext context)
        {
            _context = context;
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
            var guard = RequireAdmin();
            if (guard != null) return guard;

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
            return View();
        }

        // GET: List all doctors
        public IActionResult DoctorsList()
        {
            var guard = RequireAdmin();
            if (guard != null) return guard;

            var doctors = _context.Doctors.OrderBy(d => d.FullName).ToList();
            return View(doctors);
        }

        // GET: Create new doctor
        public IActionResult CreateDoctor()
        {
            var guard = RequireAdmin();
            if (guard != null) return guard;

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
            var guard = RequireAdmin();
            if (guard != null) return guard;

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
                if (string.IsNullOrWhiteSpace(doctor.Password)) doctor.Password = "Doctor@123";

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

                TempData["SuccessMessage"] = $"Doctor {doctor.FullName} added successfully.";
                return RedirectToAction(nameof(DoctorsList));
            }

            doctor.AvailableSpecialties = DoctorConstants.Specialties;
            doctor.AvailableGovernorates = DoctorConstants.Governorates;
            return View(doctor);
        }

        // GET: Edit doctor
        public IActionResult EditDoctor(int id)
        {
            var guard = RequireAdmin();
            if (guard != null) return guard;

            var doctor = _context.Doctors.FirstOrDefault(d => d.Id == id);
            if (doctor == null)
            {
                TempData["ErrorMessage"] = "Doctor not found";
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
            var guard = RequireAdmin();
            if (guard != null) return guard;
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
                    existingDoctor.Password = doctor.Password;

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
            var guard = RequireAdmin();
            if (guard != null) return guard;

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
            var guard = RequireAdmin();
            if (guard != null) return guard;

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
            var guard = RequireAdmin();
            if (guard != null) return guard;

            var doctor = _context.Doctors.FirstOrDefault(d => d.Id == id);
            if (doctor == null)
            {
                TempData["ErrorMessage"] = "Doctor not found";
                return RedirectToAction(nameof(DoctorsList));
            }

            return View(doctor);
        }

        // API: Get doctors for insurance
        [HttpGet]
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
