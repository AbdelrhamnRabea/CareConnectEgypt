using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    [RequireRole(Roles.Doctor)]
    public class DoctorController : Controller
    {
        private readonly CareConnectContext _context;

        public DoctorController(CareConnectContext context)
        {
            _context = context;
        }

        // GET: Doctor login page
        [AllowGuest]
        public IActionResult Login()
        {
            if (IsDoctorLoggedIn())
                return RedirectToAction("Dashboard");
            return View();
        }

        // POST: Handle doctor login
        [AllowGuest]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["ErrorMessage"] = "Please enter email and password.";
                return View();
            }

            var emailNorm = email.Trim().ToLower();
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var lockKey = $"login:doctor:{emailNorm}|{ip}";
            if (AttemptLimiter.IsLocked(lockKey))
            {
                TempData["ErrorMessage"] = "محاولات دخول كتير غلط. استنى شوية وحاول تاني.";
                return View();
            }
            var doctor = _context.Doctors.FirstOrDefault(d => d.Email.ToLower() == emailNorm);

            if (doctor == null || !doctor.IsActive)
            {
                AttemptLimiter.RecordFailure(lockKey, 5, TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15));
                TempData["ErrorMessage"] = "Invalid email or password.";
                return View();
            }

            // Hashed passwords; legacy plaintext verifies once and is rehashed.
            // No default/blank-password acceptance.
            var ok = CredentialSecurity.VerifyPassword(doctor.Password, password, out var needsRehash);
            if (!ok)
            {
                AttemptLimiter.RecordFailure(lockKey, 5, TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15));
                TempData["ErrorMessage"] = "Invalid email or password.";
                return View();
            }
            AttemptLimiter.RecordSuccess(lockKey);
            if (needsRehash)
            {
                doctor.Password = CredentialSecurity.HashPassword(password);
                _context.SaveChanges();
            }

            // One identity per session: a doctor login ends any user session.
            HttpContext.Session.Remove("UserId");
            HttpContext.Session.Remove("UserName");
            HttpContext.Session.Remove("UserFullName");
            HttpContext.Session.Remove("UserEmail");
            HttpContext.Session.Remove("UserRole");
            HttpContext.Session.SetInt32("DoctorId", doctor.Id);
            HttpContext.Session.SetString("DoctorName", doctor.FullName);
            HttpContext.Session.SetString("DoctorEmail", doctor.Email);
            HttpContext.Session.SetString("DoctorSpecialty", doctor.Specialty);

            TempData["SuccessMessage"] = $"Welcome Dr. {doctor.FullName}";
            return RedirectToAction("Dashboard");
        }

        // GET: Doctor dashboard
        public IActionResult Dashboard()
        {
            if (!IsDoctorLoggedIn())
            {
                TempData["ErrorMessage"] = "Please login first.";
                return RedirectToAction("Login");
            }

            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null)
            {
                TempData["ErrorMessage"] = "Doctor account not found.";
                return RedirectToAction("Login");
            }

            var clinics = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).ToList();
            var clinicIds = clinics.Select(c => c.Id).ToList();

            var appointments = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Clinic)
                .Where(a => clinicIds.Contains(a.ClinicId))
                .OrderByDescending(a => a.AppointmentDate)
                .ToList();

            var today = DateTime.Now.Date;
            var todaysAppointments = appointments.Where(a => a.AppointmentDate.Date == today && a.Status != AppointmentStatus.Cancelled).OrderBy(a => a.AppointmentDate).ToList();
            var upcomingAppointments = appointments.Where(a => a.AppointmentDate > DateTime.Now && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)).OrderBy(a => a.AppointmentDate).ToList();
            var allReviews = _context.Reviews
                .Include(r => r.User)
                .Where(r => clinicIds.Contains(r.ClinicId))
                .OrderByDescending(r => r.ReviewDate)
                .Take(5)
                .ToList();

            ViewBag.Clinics = clinics;
            ViewBag.TodaysAppointments = todaysAppointments;
            ViewBag.UpcomingAppointments = upcomingAppointments;
            ViewBag.RecentReviews = allReviews;
            ViewBag.TotalAppointments = appointments.Count;

            return View(currentDoctor);
        }

        // GET: Doctor profile
        public IActionResult Profile()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");
            return View(currentDoctor);
        }

        // POST: Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("DoctorId");
            HttpContext.Session.Remove("DoctorName");
            HttpContext.Session.Remove("DoctorEmail");
            HttpContext.Session.Remove("DoctorSpecialty");
            TempData["SuccessMessage"] = "Logged out successfully.";
            return RedirectToAction("Login");
        }

        private bool IsDoctorLoggedIn() => HttpContext.Session.GetInt32("DoctorId").HasValue;

        private Doctor? GetCurrentDoctor()
        {
            var doctorId = HttpContext.Session.GetInt32("DoctorId");
            if (!doctorId.HasValue) return null;
            return _context.Doctors.Include(d => d.Clinics).FirstOrDefault(d => d.Id == doctorId.Value);
        }

        // GET: Doctor appointments
        public IActionResult Appointments()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinicIds = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).Select(c => c.Id).ToList();
            var appointments = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Clinic)
                .Where(a => clinicIds.Contains(a.ClinicId))
                .OrderByDescending(a => a.AppointmentDate)
                .ToList();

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
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var appointment = _context.Appointments.Include(a => a.Clinic).FirstOrDefault(a => a.Id == appointmentId);
            if (appointment == null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction("Appointments");
            }

            var ownsClinic = _context.Clinics.Any(c => c.Id == appointment.ClinicId && c.DoctorId == currentDoctor.Id);
            if (!ownsClinic)
            {
                TempData["ErrorMessage"] = "You are not authorized to update this appointment.";
                return RedirectToAction("Appointments");
            }

            appointment.Status = status;
            appointment.LastUpdated = DateTime.Now;
            _context.SaveChanges();
            TempData["SuccessMessage"] = "Appointment status updated.";
            return RedirectToAction("Appointments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmAppointment(int id) => UpdateAppointmentStatus(id, AppointmentStatus.Confirmed);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CompleteAppointment(int id)
        {
            var result = UpdateAppointmentStatus(id, AppointmentStatus.Completed);
            if (result is RedirectToActionResult)
                TempData["SuccessMessage"] = "Appointment completed. Patient can now submit a review.";
            return result;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CancelAppointment(int id) => UpdateAppointmentStatus(id, AppointmentStatus.Cancelled);

        // GET: Clinic settings
        public IActionResult ClinicSettings()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinics = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).ToList();
            ViewBag.Clinics = clinics;
            return View(currentDoctor);
        }

        // POST: Update clinic working hours
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateClinicHours(string workingHours)
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            currentDoctor.WorkingHours = workingHours ?? "";
            var clinics = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).ToList();
            foreach (var clinic in clinics)
                clinic.WorkingHours = workingHours ?? "";

            _context.SaveChanges();
            TempData["SuccessMessage"] = "Working hours updated.";
            return RedirectToAction("ClinicSettings");
        }

        // GET: Manage clinics
        public IActionResult ManageClinics()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinics = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).OrderBy(c => c.Id).ToList();
            ViewBag.Clinics = clinics;
            return View(currentDoctor);
        }

        // GET: Add clinic
        public IActionResult AddClinic()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinic = new Clinic
            {
                DoctorId = currentDoctor.Id,
                Name = $"Clinic - {currentDoctor.FullName}",
                Address = currentDoctor.ClinicAddress,
                Governorate = currentDoctor.Governate,
                City = currentDoctor.City,
                PhoneNumber = currentDoctor.PhoneNumber,
                ConsultationFees = currentDoctor.ConsultationFees,
                WorkingHours = currentDoctor.WorkingHours,
                ClinicType = ClinicType.Private,
                IsActive = true
            };
            return View(clinic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddClinic(Clinic clinic)
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            clinic.DoctorId = currentDoctor.Id;
            clinic.CreatedDate = DateTime.Now;
            if (string.IsNullOrWhiteSpace(clinic.Name)) clinic.Name = $"Clinic - {currentDoctor.FullName}";
            ModelState.Remove("Doctor");
            ModelState.Remove("Appointments");
            ModelState.Remove("Reviews");
            if (!ModelState.IsValid) return View(clinic);

            _context.Clinics.Add(clinic);
            _context.SaveChanges();
            TempData["SuccessMessage"] = "Clinic added successfully.";
            return RedirectToAction("ManageClinics");
        }

        // GET: Edit clinic
        public IActionResult EditClinic(int id)
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinic = _context.Clinics.FirstOrDefault(c => c.Id == id && c.DoctorId == currentDoctor.Id);
            if (clinic == null)
            {
                TempData["ErrorMessage"] = "Clinic not found.";
                return RedirectToAction("ManageClinics");
            }
            return View(clinic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditClinic(Clinic clinic)
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var existing = _context.Clinics.FirstOrDefault(c => c.Id == clinic.Id && c.DoctorId == currentDoctor.Id);
            if (existing == null)
            {
                TempData["ErrorMessage"] = "Clinic not found.";
                return RedirectToAction("ManageClinics");
            }

            existing.Name = clinic.Name;
            existing.ClinicType = clinic.ClinicType;
            existing.Address = clinic.Address;
            existing.Governorate = clinic.Governorate;
            existing.City = clinic.City;
            existing.PhoneNumber = clinic.PhoneNumber;
            existing.ConsultationFees = clinic.ConsultationFees;
            existing.WorkingHours = clinic.WorkingHours;
            existing.Notes = clinic.Notes;
            existing.IsActive = clinic.IsActive;
            existing.Floor = clinic.Floor;
            existing.UnitNumber = clinic.UnitNumber;
            existing.NearbyLandmark = clinic.NearbyLandmark;
            existing.AdditionalInfo = clinic.AdditionalInfo;

            _context.SaveChanges();
            TempData["SuccessMessage"] = "Clinic updated successfully.";
            return RedirectToAction("ManageClinics");
        }

        // GET: Clinic appointments (for a specific clinic)
        public IActionResult ClinicAppointments(int id)
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinic = _context.Clinics.FirstOrDefault(c => c.Id == id && c.DoctorId == currentDoctor.Id);
            if (clinic == null)
            {
                TempData["ErrorMessage"] = "Clinic not found.";
                return RedirectToAction("ManageClinics");
            }

            var appointments = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Clinic)
                .Where(a => a.ClinicId == clinic.Id)
                .OrderByDescending(a => a.AppointmentDate)
                .ToList();

            ViewBag.Clinic = clinic;
            ViewBag.TodaysAppointments = appointments.Where(a => a.IsToday() && a.Status != AppointmentStatus.Cancelled).OrderBy(a => a.AppointmentDate).ToList();
            ViewBag.UpcomingAppointments = appointments.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate).ToList();
            ViewBag.PastAppointments = appointments.Where(a => !a.IsUpcoming() && !a.IsToday()).OrderByDescending(a => a.AppointmentDate).ToList();
            return View(appointments);
        }

        public IActionResult Settings()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            return RedirectToAction("ClinicSettings");
        }

        public IActionResult Patients()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinicIds = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).Select(c => c.Id).ToList();
            var patientIds = _context.Appointments.Where(a => clinicIds.Contains(a.ClinicId)).Select(a => a.PatientId).Distinct().ToList();
            var patients = _context.Users.Where(u => patientIds.Contains(u.Id)).OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ToList();

            ViewBag.AppointmentCounts = _context.Appointments
                .Where(a => clinicIds.Contains(a.ClinicId))
                .GroupBy(a => a.PatientId)
                .Select(g => new { PatientId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.PatientId, x => x.Count);

            return View(patients);
        }

        public IActionResult Reports()
        {
            if (!IsDoctorLoggedIn()) return RedirectToAction("Login");
            var currentDoctor = GetCurrentDoctor();
            if (currentDoctor == null) return RedirectToAction("Login");

            var clinicIds = _context.Clinics.Where(c => c.DoctorId == currentDoctor.Id).Select(c => c.Id).ToList();
            var appointments = _context.Appointments.Where(a => clinicIds.Contains(a.ClinicId)).ToList();
            var reviews = _context.Reviews.Where(r => clinicIds.Contains(r.ClinicId)).ToList();

            ViewBag.TotalAppointments = appointments.Count;
            ViewBag.Pending = appointments.Count(a => a.Status == AppointmentStatus.Pending);
            ViewBag.Confirmed = appointments.Count(a => a.Status == AppointmentStatus.Confirmed);
            ViewBag.Completed = appointments.Count(a => a.Status == AppointmentStatus.Completed);
            ViewBag.Cancelled = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
            ViewBag.TotalReviews = reviews.Count;
            ViewBag.AverageRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
            ViewBag.ClinicsCount = clinicIds.Count;
            return View(currentDoctor);
        }
    }
}
