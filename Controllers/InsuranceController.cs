using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class InsuranceController : Controller
    {
        private readonly CareConnectContext _context;
        public InsuranceController(CareConnectContext context) { _context = context; }

        public IActionResult RequestInsurance()
        {
            if (!IsUserLoggedIn())
            {
                TempData["ErrorMessage"] = "Please login to request insurance.";
                return RedirectToAction("Index", "Home");
            }

            var currentUser = GetCurrentUser();
            if (currentUser != null)
            {
                ViewBag.UserName = currentUser.FullName;
                ViewBag.UserSSN = currentUser.SSN;
                ViewBag.UserGovernate = currentUser.Governate;
                ViewBag.UserCity = currentUser.City;
                ViewBag.UserEmail = currentUser.Email;
                ViewBag.UserPhone = currentUser.PhoneNumber;
                ViewBag.MedicalHistory = currentUser.MedicalHistory;
                ViewBag.Medicines = currentUser.MedicinesList ?? "";
                ViewBag.Diseases = currentUser.DiseasesList ?? "";
            }

            var insuranceDoctors = _context.Doctors.Where(d => d.IsActive && d.WorkType == WorkType.ClinicAndInsurance).ToList();
            ViewBag.AvailableSpecialties = (insuranceDoctors.Any() ? insuranceDoctors.Select(d => d.Specialty).Distinct().OrderBy(s => s).ToList() : DoctorConstants.Specialties.Take(6).ToList());
            ViewBag.AvailableGovernorates = (insuranceDoctors.Any() ? insuranceDoctors.Select(d => d.Governate).Distinct().OrderBy(g => g).ToList() : DoctorConstants.Governorates.Take(8).ToList());
            ViewBag.AllGovernorates = DoctorConstants.Governorates;
            return View();
        }

        [HttpPost]
        public IActionResult RequestInsurance(string UserName, string RequestedMedicines, string RequestedSpecialty,
                                            string PreferredGovernate, string PreferredCity, string AdditionalNotes,
                                            IFormFile? BirthCertificate, IFormFile? Prescription)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Index", "Home"); }
            var currentUser = GetCurrentUser();
            if (currentUser == null) { TempData["ErrorMessage"] = "User not found."; return View(); }

            if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(RequestedMedicines) ||
                string.IsNullOrWhiteSpace(RequestedSpecialty) || string.IsNullOrWhiteSpace(PreferredGovernate))
            {
                TempData["ErrorMessage"] = "Please fill all required fields.";
                return RedirectToAction("RequestInsurance");
            }

            string? birthCertPath = null;
            string? prescriptionPath = null;
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadDir);
            if (BirthCertificate != null && BirthCertificate.Length > 0)
            {
                var fn = $"birth_{Guid.NewGuid():N}_{Path.GetFileName(BirthCertificate.FileName)}";
                using var fs = new FileStream(Path.Combine(uploadDir, fn), FileMode.Create);
                BirthCertificate.CopyTo(fs);
                birthCertPath = $"uploads/{fn}";
            }
            if (Prescription != null && Prescription.Length > 0)
            {
                var fn = $"prescription_{Guid.NewGuid():N}_{Path.GetFileName(Prescription.FileName)}";
                using var fs = new FileStream(Path.Combine(uploadDir, fn), FileMode.Create);
                Prescription.CopyTo(fs);
                prescriptionPath = $"uploads/{fn}";
            }

            var req = new InsuranceRequest
            {
                UserId = currentUser.Id,
                UserName = UserName.Trim(),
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
                RequestedDiseases = currentUser.DiseasesList ?? "",
                BirthCertificateUrl = birthCertPath,
                PrescriptionUrl = prescriptionPath,
                UserNotes = AdditionalNotes?.Trim() ?? "",
                Status = InsuranceRequest.RequestStatuses.Pending,
                RequestDate = DateTime.Now
            };
            _context.InsuranceRequests.Add(req);
            _context.SaveChanges();

            TempData["SuccessMessage"] = $"Insurance request #{req.Id} submitted successfully.";
            return RedirectToAction("MyRequests");
        }

        public IActionResult EditRequest(int id)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Index", "Home"); }
            var currentUser = GetCurrentUser();
            if (currentUser == null) return RedirectToAction("Index", "Home");

            var existingRequest = _context.InsuranceRequests.FirstOrDefault(r => r.Id == id && r.UserId == currentUser.Id);
            if (existingRequest == null) { TempData["ErrorMessage"] = "Request not found."; return RedirectToAction("MyRequests"); }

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

            var insuranceDoctors = _context.Doctors.Where(d => d.IsActive && d.WorkType == WorkType.ClinicAndInsurance).ToList();
            ViewBag.AvailableSpecialties = (insuranceDoctors.Any() ? insuranceDoctors.Select(d => d.Specialty).Distinct().OrderBy(s => s).ToList() : DoctorConstants.Specialties.Take(6).ToList());
            ViewBag.AvailableGovernorates = (insuranceDoctors.Any() ? insuranceDoctors.Select(d => d.Governate).Distinct().OrderBy(g => g).ToList() : DoctorConstants.Governorates.Take(8).ToList());
            ViewBag.AllGovernorates = DoctorConstants.Governorates;
            return View("RequestInsurance");
        }

        [HttpPost]
        public IActionResult UpdateRequest(int RequestId, string UserName, string RequestedMedicines, string RequestedSpecialty,
                                         string PreferredGovernate, string PreferredCity, string AdditionalNotes,
                                         IFormFile? BirthCertificate, IFormFile? Prescription)
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Index", "Home"); }
            var currentUser = GetCurrentUser();
            if (currentUser == null) return RedirectToAction("Index", "Home");
            var existingRequest = _context.InsuranceRequests.FirstOrDefault(r => r.Id == RequestId && r.UserId == currentUser.Id);
            if (existingRequest == null) { TempData["ErrorMessage"] = "Request not found."; return RedirectToAction("MyRequests"); }

            if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(RequestedMedicines) || string.IsNullOrWhiteSpace(RequestedSpecialty) || string.IsNullOrWhiteSpace(PreferredGovernate))
            {
                TempData["ErrorMessage"] = "Please fill all required fields.";
                return RedirectToAction("EditRequest", new { id = RequestId });
            }

            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadDir);
            if (BirthCertificate != null && BirthCertificate.Length > 0)
            {
                var fn = $"birth_{Guid.NewGuid():N}_{Path.GetFileName(BirthCertificate.FileName)}";
                using var fs = new FileStream(Path.Combine(uploadDir, fn), FileMode.Create);
                BirthCertificate.CopyTo(fs);
                existingRequest.BirthCertificateUrl = $"uploads/{fn}";
            }
            if (Prescription != null && Prescription.Length > 0)
            {
                var fn = $"prescription_{Guid.NewGuid():N}_{Path.GetFileName(Prescription.FileName)}";
                using var fs = new FileStream(Path.Combine(uploadDir, fn), FileMode.Create);
                Prescription.CopyTo(fs);
                existingRequest.PrescriptionUrl = $"uploads/{fn}";
            }

            existingRequest.UserName = UserName.Trim();
            existingRequest.RequestedMedicines = RequestedMedicines.Trim();
            existingRequest.RequestedSpecialty = RequestedSpecialty.Trim();
            existingRequest.PreferredGovernate = PreferredGovernate.Trim();
            existingRequest.PreferredCity = PreferredCity?.Trim() ?? "";
            existingRequest.UserNotes = AdditionalNotes?.Trim() ?? "";
            existingRequest.Status = InsuranceRequest.RequestStatuses.Pending;
            existingRequest.DoctorResponse = null;
            existingRequest.ResponseDate = null;
            existingRequest.RequestDate = DateTime.Now;
            _context.SaveChanges();

            TempData["SuccessMessage"] = $"Insurance request #{existingRequest.Id} updated successfully.";
            return RedirectToAction("MyRequests");
        }

        public IActionResult MyRequests()
        {
            if (!IsUserLoggedIn()) { TempData["ErrorMessage"] = "Please login first."; return RedirectToAction("Index", "Home"); }
            var currentUser = GetCurrentUser();
            if (currentUser == null) return RedirectToAction("Index", "Home");

            var userRequests = _context.InsuranceRequests.Where(r => r.UserId == currentUser.Id).OrderByDescending(r => r.RequestDate).ToList();
            ViewBag.RequestNumbers = userRequests.Select((r, i) => new { r.Id, Num = i + 1 }).ToDictionary(x => x.Id, x => x.Num);
            return View(userRequests);
        }

        public IActionResult RequestDetails(int id)
        {
            if (!IsUserLoggedIn()) return RedirectToAction("Index", "Home");
            var currentUser = GetCurrentUser();
            var request = _context.InsuranceRequests.FirstOrDefault(r => r.Id == id && r.UserId == currentUser!.Id);
            if (request == null) { TempData["ErrorMessage"] = "Request not found."; return RedirectToAction("MyRequests"); }
            return View(request);
        }

        public IActionResult DoctorDashboard(int? doctorId = null)
        {
            var loggedInDoctor = GetLoggedInDoctor();
            if (loggedInDoctor == null) { TempData["ErrorMessage"] = "Doctor login required."; return RedirectToAction("Login", "Doctor"); }
            if (doctorId.HasValue && doctorId.Value != loggedInDoctor.Id) return RedirectToAction("Dashboard", "Doctor");
            if (loggedInDoctor.WorkType != WorkType.ClinicAndInsurance)
            {
                TempData["ErrorMessage"] = "This doctor does not accept insurance requests.";
                return RedirectToAction("Profile", "Doctor");
            }

            var pendingRequests = _context.InsuranceRequests
                .Where(r => (r.Status == InsuranceRequest.RequestStatuses.Pending || r.Status == InsuranceRequest.RequestStatuses.UnderReview) &&
                    r.RequestedSpecialty == loggedInDoctor.Specialty && r.PreferredGovernate == loggedInDoctor.Governate)
                .OrderBy(r => r.RequestDate).ToList();

            ViewBag.CurrentDoctor = loggedInDoctor;
            ViewBag.DoctorId = loggedInDoctor.Id;
            return View(pendingRequests);
        }

        [HttpPost]
        public IActionResult RespondToRequest(int requestId, int? doctorId = null, string action = "", string responseMessage = "",
                                            DateTime? appointmentDate = null, decimal? fees = null, string? clinicLocation = null)
        {
            var loggedInDoctor = GetLoggedInDoctor();
            if (loggedInDoctor == null) { TempData["ErrorMessage"] = "Doctor login required."; return RedirectToAction("Login", "Doctor"); }
            if (loggedInDoctor.WorkType != WorkType.ClinicAndInsurance) { TempData["ErrorMessage"] = "Not authorized."; return RedirectToAction("Profile", "Doctor"); }

            var request = _context.InsuranceRequests.FirstOrDefault(r => r.Id == requestId);
            if (request == null) { TempData["ErrorMessage"] = "Request not found."; return RedirectToAction("DoctorDashboard"); }
            if (request.RequestedSpecialty != loggedInDoctor.Specialty || request.PreferredGovernate != loggedInDoctor.Governate)
            { TempData["ErrorMessage"] = "You cannot respond to this request."; return RedirectToAction("DoctorDashboard"); }
            if (string.IsNullOrWhiteSpace(responseMessage) || string.IsNullOrWhiteSpace(action))
            { TempData["ErrorMessage"] = "Action and response message are required."; return RedirectToAction("DoctorDashboard"); }

            request.RespondingDoctorId = loggedInDoctor.Id;
            request.DoctorName = loggedInDoctor.FullName;
            request.ResponseDate = DateTime.Now;
            request.ResponseMessage = responseMessage.Trim();

            switch (action.ToLower())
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
                    TempData["ErrorMessage"] = "Invalid action.";
                    return RedirectToAction("DoctorDashboard");
            }

            _context.SaveChanges();
            TempData["SuccessMessage"] = "Response saved.";
            return RedirectToAction("DoctorDashboard");
        }

        private bool IsUserLoggedIn() => HttpContext.Session.GetInt32("UserId").HasValue;
        private User? GetCurrentUser()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return null;
            return _context.Users.FirstOrDefault(u => u.Id == userId.Value);
        }
        private Doctor? GetLoggedInDoctor()
        {
            var doctorId = HttpContext.Session.GetInt32("DoctorId");
            if (!doctorId.HasValue) return null;
            return _context.Doctors.FirstOrDefault(d => d.Id == doctorId.Value);
        }

        [HttpGet]
        public IActionResult GetUnreadRequestsCount()
        {
            if (!IsUserLoggedIn()) return Json(new { count = 0 });
            var currentUser = GetCurrentUser();
            if (currentUser == null) return Json(new { count = 0 });
            var unreadCount = _context.InsuranceRequests.Count(r => r.UserId == currentUser.Id && r.Status != InsuranceRequest.RequestStatuses.Pending && r.ResponseDate.HasValue && r.ResponseDate > DateTime.Now.AddDays(-7));
            return Json(new { count = unreadCount });
        }

        public IActionResult GetAllRequests() => Json(_context.InsuranceRequests.OrderByDescending(r => r.RequestDate).ToList());

        [HttpGet]
        public IActionResult GetPendingRequestsCount()
        {
            var loggedInDoctor = GetLoggedInDoctor();
            if (loggedInDoctor == null || loggedInDoctor.WorkType != WorkType.ClinicAndInsurance) return Json(new { count = 0 });
            var pendingCount = _context.InsuranceRequests.Count(r =>
                (r.Status == InsuranceRequest.RequestStatuses.Pending || r.Status == InsuranceRequest.RequestStatuses.UnderReview) &&
                r.RequestedSpecialty == loggedInDoctor.Specialty && r.PreferredGovernate == loggedInDoctor.Governate);
            return Json(new { count = pendingCount });
        }
    }
}
