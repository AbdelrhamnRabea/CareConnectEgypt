using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class ClinicController : Controller
    {
        private readonly CareConnectContext _context;

        public ClinicController(CareConnectContext context)
        {
            _context = context;
        }

        // GET: Clinic/AllClinics
        public IActionResult AllClinics(string? specialty = null, string? governorate = null, string? city = null, string? search = null)
        {
            var clinics = _context.Clinics
                .Include(c => c.Doctor)
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Private && c.Doctor != null && c.Doctor.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(specialty))
                clinics = clinics.Where(c => c.Doctor.Specialty.Contains(specialty));
            if (!string.IsNullOrWhiteSpace(governorate))
                clinics = clinics.Where(c => c.Governorate.Contains(governorate));
            if (!string.IsNullOrWhiteSpace(city))
                clinics = clinics.Where(c => c.City.Contains(city));
            if (!string.IsNullOrWhiteSpace(search))
            {
                clinics = clinics.Where(c =>
                    c.Name.Contains(search) ||
                    c.Doctor.FullName.Contains(search) ||
                    c.Doctor.Specialty.Contains(search) ||
                    c.Address.Contains(search) ||
                    c.City.Contains(search) ||
                    c.Governorate.Contains(search));
            }

            var list = clinics.OrderBy(c => c.Doctor.FullName).ToList();

            ViewBag.Specialties = _context.Clinics.Include(c => c.Doctor)
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Private && c.Doctor != null)
                .Select(c => c.Doctor.Specialty).Distinct().OrderBy(s => s).ToList();
            ViewBag.Governorates = _context.Clinics
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Private)
                .Select(c => c.Governorate).Distinct().OrderBy(g => g).ToList();

            ViewBag.SelectedSpecialty = specialty;
            ViewBag.SelectedGovernorate = governorate;
            ViewBag.SelectedCity = city;
            ViewBag.SearchTerm = search;

            return View(list);
        }

        public IActionResult PrivateClinics(string? specialty = null, string? governorate = null, string? city = null, string? search = null)
        {
            return RedirectToAction("AllClinics", new { specialty, governorate, city, search });
        }

        // GET: Clinic/GovernmentalClinics
        public IActionResult GovernmentalClinics(string? specialty = null, string? governorate = null, string? city = null, string? search = null)
        {
            var clinics = _context.Clinics
                .Include(c => c.Doctor)
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Governmental && c.Doctor != null && c.Doctor.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(specialty))
                clinics = clinics.Where(c => c.Doctor.Specialty.Contains(specialty));
            if (!string.IsNullOrWhiteSpace(governorate))
                clinics = clinics.Where(c => c.Governorate.Contains(governorate));
            if (!string.IsNullOrWhiteSpace(city))
                clinics = clinics.Where(c => c.City.Contains(city));
            if (!string.IsNullOrWhiteSpace(search))
            {
                clinics = clinics.Where(c =>
                    c.Name.Contains(search) ||
                    c.Doctor.FullName.Contains(search) ||
                    c.Doctor.Specialty.Contains(search) ||
                    c.Address.Contains(search) ||
                    c.City.Contains(search) ||
                    c.Governorate.Contains(search));
            }

            var list = clinics.OrderBy(c => c.Doctor.FullName).ToList();
            ViewBag.Specialties = _context.Clinics.Include(c => c.Doctor)
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Governmental && c.Doctor != null)
                .Select(c => c.Doctor.Specialty).Distinct().OrderBy(s => s).ToList();
            ViewBag.Governorates = _context.Clinics
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Governmental)
                .Select(c => c.Governorate).Distinct().OrderBy(g => g).ToList();
            ViewBag.Cities = _context.Clinics
                .Where(c => c.IsActive && c.ClinicType == ClinicType.Governmental)
                .Select(c => c.City).Distinct().OrderBy(c => c).ToList();
            ViewBag.SelectedSpecialty = specialty;
            ViewBag.SelectedGovernorate = governorate;
            ViewBag.SelectedCity = city;
            ViewBag.SearchTerm = search;
            return View(list);
        }

        // GET: Clinic/BookAppointment/5
        [RequireRole(Roles.Patient)]
        public IActionResult BookAppointment(int id)
        {
            if (!IsUserLoggedIn())
            {
                TempData["LoginRequired"] = "Please login to book an appointment.";
                TempData["ReturnUrl"] = Request.Path + Request.QueryString;
                return Redirect((Request.Headers["Referer"].ToString() ?? "/") + "?loginPrompt=true");
            }

            var clinic = _context.Clinics.Include(c => c.Doctor).FirstOrDefault(c => c.Id == id && c.IsActive);
            if (clinic == null)
            {
                TempData["ErrorMessage"] = "Clinic not found.";
                return RedirectToAction("AllClinics");
            }

            ViewBag.Clinic = clinic;
            ViewBag.MinDate = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd");
            ViewBag.MaxDate = DateTime.Now.AddDays(30).ToString("yyyy-MM-dd");
            return View();
        }

        // POST: Clinic/BookAppointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult BookAppointment(AppointmentBookingRequest request)
        {
            if (!IsUserLoggedIn())
            {
                TempData["ErrorMessage"] = "Please login first.";
                return RedirectToAction("Index", "Home");
            }

            var clinic = _context.Clinics.Include(c => c.Doctor).FirstOrDefault(c => c.Id == request.ClinicId);
            if (clinic == null)
            {
                TempData["ErrorMessage"] = "Clinic not found.";
                return RedirectToAction("AllClinics");
            }

            if (request.AppointmentDate <= DateTime.Now)
            {
                TempData["ErrorMessage"] = "Please choose a future appointment date.";
                return RedirectToAction("BookAppointment", new { id = request.ClinicId });
            }

            var booked = _context.Appointments.Any(a =>
                a.ClinicId == request.ClinicId &&
                a.AppointmentDate.Date == request.AppointmentDate.Date &&
                a.AppointmentDate.Hour == request.AppointmentDate.Hour &&
                a.Status != AppointmentStatus.Cancelled);
            if (booked)
            {
                TempData["ErrorMessage"] = "This time slot is already booked.";
                return RedirectToAction("BookAppointment", new { id = request.ClinicId });
            }

            if (clinic.ClinicType == ClinicType.Governmental)
            {
                if (string.IsNullOrWhiteSpace(request.InsuranceCardNumber) || string.IsNullOrWhiteSpace(request.InsuranceType))
                {
                    TempData["ErrorMessage"] = "Insurance details are required for governmental clinics.";
                    return RedirectToAction("BookAppointment", new { id = request.ClinicId });
                }
            }

            var clinicUploadError = UploadValidator.Validate(request.InsuranceFile, "مستند التأمين");
            if (clinicUploadError != null)
            {
                TempData["ErrorMessage"] = clinicUploadError;
                return RedirectToAction("BookAppointment", new { id = request.ClinicId });
            }

            var appointment = new Appointment
            {
                AppointmentDate = request.AppointmentDate,
                PatientId = GetCurrentUserId(),
                ClinicId = request.ClinicId,
                PatientNotes = request.PatientNotes ?? request.Description ?? request.Notes,
                IsEmergency = request.IsEmergency,
                InsuranceCardNumber = request.InsuranceCardNumber ?? request.InsuranceNumber,
                InsuranceType = request.InsuranceType,
                Status = AppointmentStatus.Pending,
                CreatedDate = DateTime.Now,
                LastUpdated = DateTime.Now
            };

            if (request.InsuranceFile != null && request.InsuranceFile.Length > 0)
            {
                var uploads = Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "uploads", "insurance");
                appointment.InsuranceFilePath = UploadValidator.Save(request.InsuranceFile, uploads, "insurance");
            }

            _context.Appointments.Add(appointment);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Appointment booked successfully.";
            return RedirectToAction("MyAppointments");
        }

        // GET: Clinic/MyAppointments
        [RequireRole(Roles.Patient)]
        public IActionResult MyAppointments()
        {
            if (!IsUserLoggedIn())
            {
                TempData["LoginRequired"] = "Please login to view your appointments.";
                TempData["ReturnUrl"] = Request.Path + Request.QueryString;
                return Redirect((Request.Headers["Referer"].ToString() ?? "/") + "?loginPrompt=true");
            }

            var userId = GetCurrentUserId();
            var appointments = _context.Appointments
                .Include(a => a.Clinic).ThenInclude(c => c.Doctor)
                .Include(a => a.Review)
                .Where(a => a.PatientId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToList();

            ViewBag.CurrentUserId = userId;
            ViewBag.UpcomingAppointments = appointments.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate).ToList();
            ViewBag.PastAppointments = appointments.Where(a => !a.IsUpcoming()).OrderByDescending(a => a.AppointmentDate).ToList();
            return View(appointments);
        }

        // POST: Clinic/CancelAppointment/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult CancelAppointment(int id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Index", "Home");

            var appointment = _context.Appointments.FirstOrDefault(a => a.Id == id && a.PatientId == GetCurrentUserId());
            if (appointment == null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction("MyAppointments");
            }
            if (!appointment.CanBeCancelled())
            {
                TempData["ErrorMessage"] = "This appointment cannot be cancelled.";
                return RedirectToAction("MyAppointments");
            }

            appointment.Status = AppointmentStatus.Cancelled;
            appointment.LastUpdated = DateTime.Now;
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Appointment cancelled.";
            return RedirectToAction("MyAppointments");
        }

        // GET: Clinic/GetAvailableTimeSlots
        [HttpGet]
        public IActionResult GetAvailableTimeSlots(int clinicId, DateTime date)
        {
            var clinic = _context.Clinics.Include(c => c.Appointments).FirstOrDefault(c => c.Id == clinicId);
            if (clinic == null)
                return Json(new { success = false, message = "Clinic not found" });

            // Build slots manually using appointments in DB
            var slots = new List<object>();
            var start = clinic.ClinicType == ClinicType.Governmental ? 9 : 10;
            var end = clinic.ClinicType == ClinicType.Governmental ? 17 : 20;
            for (int hour = start; hour < end; hour++)
            {
                var booked = _context.Appointments.Any(a =>
                    a.ClinicId == clinicId &&
                    a.AppointmentDate.Date == date.Date &&
                    a.AppointmentDate.Hour == hour &&
                    a.Status != AppointmentStatus.Cancelled);
                if (!booked)
                {
                    slots.Add(new { time = $"{hour:00}:00", display = $"{hour:00}:00" });
                }
            }
            return Json(new { success = true, timeSlots = slots });
        }

        // GET: Clinic/GetCitiesForGovernorate
        [HttpGet]
        public IActionResult GetCitiesForGovernorate(string? governorate)
        {
            var cities = new List<string>();
            if (!string.IsNullOrWhiteSpace(governorate))
            {
                cities = _context.Clinics
                    .Where(c => c.Governorate == governorate && c.IsActive)
                    .Select(c => c.City)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
            }
            return Json(new { success = true, cities });
        }

        // AJAX for layout badge
        [HttpGet]
        [RequireRole(Roles.Patient)]
        public IActionResult GetUpcomingAppointmentsCount()
        {
            if (!IsUserLoggedIn()) return Json(new { count = 0 });
            var userId = GetCurrentUserId();
            var count = _context.Appointments.Count(a => a.PatientId == userId &&
                a.AppointmentDate > DateTime.Now &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));
            return Json(new { count });
        }

        [HttpGet]
        [RequireRole(Roles.Patient)]
        public IActionResult GetAppointmentReminders()
        {
            if (!IsUserLoggedIn()) return Json(new { hasReminders = false, urgentCount = 0 });
            var userId = GetCurrentUserId();
            var soon = DateTime.Now.AddHours(24);
            var urgentCount = _context.Appointments.Count(a => a.PatientId == userId &&
                a.Status == AppointmentStatus.Confirmed &&
                a.AppointmentDate > DateTime.Now && a.AppointmentDate <= soon);
            return Json(new { hasReminders = urgentCount > 0, urgentCount });
        }

        private bool IsUserLoggedIn() => HttpContext.Session.GetInt32("UserId").HasValue;
        private int GetCurrentUserId() => HttpContext.Session.GetInt32("UserId") ?? 0;
    }
}
