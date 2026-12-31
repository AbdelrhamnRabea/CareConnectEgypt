using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class HospitalController : Controller
    {
        private readonly CareConnectContext _context;
        public HospitalController(CareConnectContext context) { _context = context; }

        public IActionResult Index(string? governorate = null, string? center = null, string? hospitalType = null, string? search = null)
        {
            var hospitals = _context.Hospitals.Where(h => h.IsActive).AsQueryable();

            if (!string.IsNullOrWhiteSpace(governorate))
                hospitals = hospitals.Where(h => h.Governorate.Contains(governorate));
            if (!string.IsNullOrWhiteSpace(center))
                hospitals = hospitals.Where(h => h.Center.Contains(center));
            if (!string.IsNullOrWhiteSpace(hospitalType))
            {
                if (hospitalType.Equals("public", StringComparison.OrdinalIgnoreCase))
                    hospitals = hospitals.Where(h => h.HospitalType == HospitalType.Public);
                else if (hospitalType.Equals("private", StringComparison.OrdinalIgnoreCase))
                    hospitals = hospitals.Where(h => h.HospitalType == HospitalType.Private);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                hospitals = hospitals.Where(h =>
                    h.Name.Contains(search) || h.Address.Contains(search) || h.Specialties.Contains(search) ||
                    h.Center.Contains(search) || h.Governorate.Contains(search));
            }

            var list = hospitals.OrderBy(h => h.HospitalType).ThenBy(h => h.Name).ToList();
            ViewBag.Governorates = _context.Hospitals.Where(h => h.IsActive).Select(h => h.Governorate).Distinct().OrderBy(g => g).ToList();
            ViewBag.SelectedGovernorate = governorate;
            ViewBag.SelectedCenter = center;
            ViewBag.SelectedHospitalType = hospitalType;
            ViewBag.SearchTerm = search;
            return View(list);
        }

        [RequireRole(Roles.Patient)]
        public IActionResult BookAppointment(int id)
        {
            if (!IsUserLoggedIn())
            {
                TempData["LoginRequired"] = "Please login to book a hospital appointment.";
                TempData["ReturnUrl"] = Request.Path + Request.QueryString;
                return Redirect((Request.Headers["Referer"].ToString() ?? "/") + "?loginPrompt=true");
            }

            var hospital = _context.Hospitals.FirstOrDefault(h => h.Id == id);
            if (hospital == null) { TempData["ErrorMessage"] = "Hospital not found."; return RedirectToAction("Index"); }

            ViewBag.Hospital = hospital;
            ViewBag.Specialties = hospital.Specialties.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult BookAppointment(HospitalAppointmentRequest request)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Index", "Home"); }

            var hospital = _context.Hospitals.FirstOrDefault(h => h.Id == request.HospitalId);
            if (hospital == null) { TempData["ErrorMessage"] = "Hospital not found."; return RedirectToAction("Index"); }
            if (request.AppointmentDate <= DateTime.Now)
            {
                TempData["ErrorMessage"] = "Please choose a future date.";
                return RedirectToAction("BookAppointment", new { id = request.HospitalId });
            }

            var booked = _context.HospitalAppointments.Any(a =>
                a.HospitalId == request.HospitalId && a.Specialty == request.Specialty &&
                a.AppointmentDate.Date == request.AppointmentDate.Date && a.AppointmentDate.Hour == request.AppointmentDate.Hour &&
                a.Status != AppointmentStatus.Cancelled);
            if (booked)
            {
                TempData["ErrorMessage"] = $"This time slot is already booked for {request.Specialty}.";
                return RedirectToAction("BookAppointment", new { id = request.HospitalId });
            }

            var appointment = new HospitalAppointment
            {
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
            _context.HospitalAppointments.Add(appointment);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Hospital appointment booked successfully.";
            return RedirectToAction("MyAppointments");
        }

        [RequireRole(Roles.Patient)]
        public IActionResult MyAppointments()
        {
            if (!IsUserLoggedIn())
            {
                TempData["LoginRequired"] = "Please login to view your hospital appointments.";
                TempData["ReturnUrl"] = Request.Path + Request.QueryString;
                return Redirect((Request.Headers["Referer"].ToString() ?? "/") + "?loginPrompt=true");
            }

            var userId = GetCurrentUserId();
            var appts = _context.HospitalAppointments.Include(a => a.Hospital)
                .Where(a => a.PatientId == userId).OrderByDescending(a => a.AppointmentDate).ToList();

            ViewBag.UpcomingAppointments = appts.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate).ToList();
            ViewBag.PastAppointments = appts.Where(a => !a.IsUpcoming()).OrderByDescending(a => a.AppointmentDate).ToList();
            return View(appts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient)]
        public IActionResult CancelAppointment(int id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Index", "Home");
            var appt = _context.HospitalAppointments.FirstOrDefault(a => a.Id == id && a.PatientId == GetCurrentUserId());
            if (appt == null) { TempData["ErrorMessage"] = "Appointment not found."; return RedirectToAction("MyAppointments"); }
            if (!appt.CanBeCancelled()) { TempData["ErrorMessage"] = "This appointment cannot be cancelled."; return RedirectToAction("MyAppointments"); }
            appt.Status = AppointmentStatus.Cancelled;
            appt.LastUpdated = DateTime.Now;
            _context.SaveChanges();
            TempData["SuccessMessage"] = "Appointment cancelled.";
            return RedirectToAction("MyAppointments");
        }

        [HttpPost]
        public IActionResult CheckAvailability([FromBody] AvailabilityCheckRequest request)
        {
            bool isAvailable = !_context.HospitalAppointments.Any(a =>
                a.HospitalId == request.HospitalId && a.Specialty == request.Specialty &&
                a.AppointmentDate.Date == request.AppointmentDate.Date && a.AppointmentDate.Hour == request.AppointmentDate.Hour &&
                a.Status != AppointmentStatus.Cancelled);
            return Json(new { isAvailable });
        }

        public class AvailabilityCheckRequest
        {
            public int HospitalId { get; set; }
            public string Specialty { get; set; } = string.Empty;
            public DateTime AppointmentDate { get; set; }
        }

        [HttpGet]
        public IActionResult GetCentersForGovernorate(string? governorate)
        {
            var centers = new List<string>();
            if (!string.IsNullOrWhiteSpace(governorate))
            {
                centers = _context.Hospitals.Where(h => h.Governorate == governorate && h.IsActive)
                    .Select(h => h.Center).Distinct().OrderBy(c => c).ToList();
            }
            return Json(new { success = true, centers });
        }

        private bool IsUserLoggedIn() => HttpContext.Session.GetInt32("UserId").HasValue;
        private int GetCurrentUserId() => HttpContext.Session.GetInt32("UserId") ?? 0;
    }
}
