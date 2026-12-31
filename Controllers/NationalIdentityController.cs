using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CareConnectEgypt.Controllers
{
    /// <summary>
    /// بوابة الهوية الوطنية: نفس ترتيب منظومة حجز عيادات التأمين الصحي
    /// (رقم قومي + قانون انتفاع + اسم ثلاثي ← تحرى أحقية الانتفاع ← البطاقة والعيادة التابعة).
    /// </summary>
    public class NationalIdentityController : Controller
    {
        private readonly CareConnectContext _db;
        private readonly ICivilRegistryAdapter _civil;
        private readonly IHealthInsuranceAdapter _insurance;
        private readonly ISmsGateway _sms;
        private readonly AuditService _audit;
        private readonly RefillGuardService _guard;

        public NationalIdentityController(CareConnectContext db, ICivilRegistryAdapter civil,
            IHealthInsuranceAdapter insurance, ISmsGateway sms, AuditService audit, RefillGuardService guard)
        {
            _db = db;
            _civil = civil;
            _insurance = insurance;
            _sms = sms;
            _audit = audit;
            _guard = guard;
        }

        private string? CurrentSsn => HttpContext.Session.GetString("EligibilitySsn");
        private Beneficiary? CurrentBeneficiary => string.IsNullOrEmpty(CurrentSsn)
            ? null : _db.Beneficiaries.FirstOrDefault(b => b.SSN == CurrentSsn && b.IsActive);

        public IActionResult Index()
        {
            ViewBag.Laws = _insurance.AvailableLaws();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eligibility(string ssn, string lawOfEntitlement, string fullNameTriple)
        {
            ViewBag.Laws = _insurance.AvailableLaws();
            var eligibilityIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (!AttemptLimiter.TryAcquire($"eligibility:{eligibilityIp}", 20, TimeSpan.FromMinutes(10)))
            {
                ViewBag.Error = "محاولات استعلام كتير في وقت قصير. استنى شوية وحاول تاني.";
                return View("Index");
            }
            ssn = (ssn ?? string.Empty).Trim();
            lawOfEntitlement = (lawOfEntitlement ?? string.Empty).Trim();
            fullNameTriple = (fullNameTriple ?? string.Empty).Trim();

            if (!EgyptianNationalId.IsStructurallyValid(ssn, out var reason, out _, out _))
            {
                _audit.Log("Citizen", "تسجيل دخول وطني", "ELIGIBILITY_BAD_SSN", "NationalId", ssn, reason, HttpContext);
                ViewBag.Error = reason;
                return View("Index");
            }

            var person = _insurance.LookupBeneficiary(ssn, lawOfEntitlement, fullNameTriple);
            if (person == null)
            {
                _audit.Log("Citizen", fullNameTriple, "ELIGIBILITY_FAILED", "NationalId", EgyptianNationalId.Mask(ssn),
                    "عدم مطابقة الرقم القومي + قانون الانتفاع + الاسم الثلاثي مع سجل المنتفعين.", HttpContext);
                ViewBag.Error = "لا توجد مطابقة بين الرقم القومي وقانون الانتفاع والاسم الثلاثي في سجل المنتفعين. تأكد من بيانات البطاقة العلاجية.";
                ViewBag.Ssn = ssn;
                ViewBag.Law = lawOfEntitlement;
                ViewBag.Name = fullNameTriple;
                return View("Index");
            }

            HttpContext.Session.SetString("EligibilitySsn", person.SSN);
            HttpContext.Session.SetString("EligibilityName", person.FullNameTriple);
            _audit.Log("Citizen", person.FullNameTriple, "ELIGIBILITY_VERIFIED", "Beneficiary", person.SSN,
                $"تحرى أحقية الانتفاع نجح • قانون: {person.LawOfEntitlement} • بطاقة: {person.HealthCardNumber} • عيادة تابعة: {person.AssignedClinic}", HttpContext);
            return RedirectToAction("Beneficiary");
        }

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult Beneficiary()
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");

            var protocols = _db.TreatmentProtocols.Where(p => p.BeneficiaryId == person.Id).ToList();
            var requests = _db.RefillRequests.Where(r => r.BeneficiaryId == person.Id)
                .OrderByDescending(r => r.CreatedDate).ToList();
            var guardians = _db.GuardianContacts.Where(g => g.BeneficiaryId == person.Id).ToList();
            var slots = _db.ClinicSlotBookings.Where(s => s.SlotDate > DateTime.Now && s.Status == "Confirmed")
                .OrderBy(s => s.SlotDate).Take(6).ToList();
            var docs = _db.MedicalDocuments.Where(d => d.BeneficiaryId == person.Id)
                .OrderByDescending(d => d.CreatedDate).Take(5).ToList();

            ViewBag.Protocols = protocols;
            ViewBag.Requests = requests;
            ViewBag.Guardians = guardians;
            ViewBag.Slots = slots;
            ViewBag.Docs = docs;
            ViewBag.Deceased = _civil.IsDeceased(person.SSN, out _);
            ViewBag.ProtocolChecks = protocols.ToDictionary(p => p.Id, p => _guard.Check(person, p, person.FullNameTriple, logAudit: false));
            return View(person);
        }

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult Guardians()
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");
            ViewBag.Guardians = _db.GuardianContacts.Where(g => g.BeneficiaryId == person.Id).ToList();
            return View(person);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult AddGuardian(string fullName, string ssn, string phoneNumber, string relation)
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(relation))
            {
                TempData["ErrorMessage"] = "يرجى إدخال اسم ولي الأمر ورقم الموبايل وصلة القرابة.";
                return RedirectToAction("Guardians");
            }

            if (!string.IsNullOrWhiteSpace(ssn) && !EgyptianNationalId.IsStructurallyValid(ssn, out var reason, out _, out _))
            {
                TempData["ErrorMessage"] = reason;
                return RedirectToAction("Guardians");
            }

            var guardian = new GuardianContact
            {
                BeneficiaryId = person.Id,
                FullName = fullName.Trim(),
                SSN = (ssn ?? string.Empty).Trim(),
                PhoneNumber = phoneNumber.Trim(),
                Relation = relation.Trim(),
                IsVerified = true,
                VerifiedAt = DateTime.Now,
                CreatedDate = DateTime.Now
            };
            _db.GuardianContacts.Add(guardian);
            _db.SaveChanges();
            _sms.SendOtp(guardian.PhoneNumber, "GUARD-OK", "توثيق ولي الأمر");
            _audit.Log("Citizen", person.FullNameTriple, "GUARDIAN_ADDED", "GuardianContact", guardian.Id.ToString(),
                $"تم اعتماد ولي الأمر {guardian.FullName} ({guardian.Relation}) • تم إرسال رسالة توثيق", HttpContext);
            TempData["SuccessMessage"] = $"تم اعتماد ولي الأمر «{guardian.FullName}» وتوثيقه برقم الموبايل.";
            return RedirectToAction("Guardians");
        }

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult History()
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");

            var docs = _db.MedicalDocuments.Where(d => d.BeneficiaryId == person.Id)
                .OrderByDescending(d => d.CreatedDate).ToList();
            var appointments = _db.ClinicSlotBookings.Where(b => b.BeneficiaryId == person.Id)
                .OrderByDescending(b => b.SlotDate).ToList();
            var refills = _db.RefillRequests.Where(r => r.BeneficiaryId == person.Id)
                .OrderByDescending(r => r.CreatedDate).ToList();
            var protocols = _db.TreatmentProtocols.Where(p => p.BeneficiaryId == person.Id).ToList();

            ViewBag.Documents = docs;
            ViewBag.SlotBookings = appointments;
            ViewBag.Refills = refills;
            ViewBag.Protocols = protocols;
            return View(person);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult AddDocument(string documentType, string title, string notes)
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");
            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["ErrorMessage"] = "يرجى إدخال عنوان المستند.";
                return RedirectToAction("History");
            }
            _db.MedicalDocuments.Add(new MedicalDocument
            {
                BeneficiaryId = person.Id,
                DocumentType = string.IsNullOrWhiteSpace(documentType) ? "تقرير" : documentType.Trim(),
                Title = title.Trim(),
                Notes = (notes ?? string.Empty).Trim(),
                UploadedBy = person.FullNameTriple,
                CreatedDate = DateTime.Now
            });
            _db.SaveChanges();
            _audit.Log("Citizen", person.FullNameTriple, "MEDICAL_DOCUMENT_ADDED", "MedicalDocument", title.Trim(),
                "إضافة مستند إلى الهيستوري الطبي الموحّد.", HttpContext);
            TempData["SuccessMessage"] = "تمت إضافة المستند إلى الهيستوري الطبي.";
            return RedirectToAction("History");
        }

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult BookSlot()
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");

            var slots = _db.ClinicSlotBookings.Where(s => s.SlotDate > DateTime.Now && s.Status == "Confirmed")
                .OrderBy(s => s.SlotDate).ToList();
            ViewBag.Slots = slots;
            return View(person);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult ConfirmSlot(int slotId)
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index");

            var slot = _db.ClinicSlotBookings.FirstOrDefault(s => s.Id == slotId && s.SlotDate > DateTime.Now);
            if (slot == null)
            {
                TempData["ErrorMessage"] = "الموعد غير موجود.";
                return RedirectToAction("BookSlot");
            }
            if (slot.BookedCount >= slot.Capacity)
            {
                _audit.Log("Citizen", person.FullNameTriple, "BLOCK_SLOT_FULL", "ClinicSlotBooking", slot.BookingCode,
                    "الطاقة الاستيعابية للموعد مكتملة حسب الحجوزات السابقة.", HttpContext);
                TempData["ErrorMessage"] = "الطاقة الاستيعابية لهذا الموعد اكتملت بناءً على الحجوزات السابقة. اختر موعداً آخر.";
                return RedirectToAction("BookSlot");
            }
            if (!string.Equals(slot.ClinicName, person.AssignedClinic, StringComparison.OrdinalIgnoreCase))
            {
                _audit.Log("Citizen", person.FullNameTriple, "BLOCK_CLINIC_MISMATCH", "ClinicSlotBooking", slot.BookingCode,
                    "محاولة حجز في عيادة غير تابعة للبطاقة العلاجية.", HttpContext);
                TempData["ErrorMessage"] = "لا يُعتد بحجز في عيادة غير التابعة للبطاقة العلاجية، يرجى التوجه لمركز إصدار البطاقات لتحديث البيان.";
                return RedirectToAction("BookSlot");
            }

            slot.BookedCount++;
            var code = "BK-" + RandomNumberGenerator.GetInt32(100000, 999999);
            slot.BookingCode = code;
            slot.BeneficiaryId = person.Id;
            slot.DeviceInfo = HttpContext.Request.Headers["User-Agent"].ToString().Truncate(140);
            slot.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "LOCAL";
            _db.SaveChanges();
            _audit.Log("Citizen", person.FullNameTriple, "CLINIC_SLOT_BOOKED", "ClinicSlotBooking", code,
                $"حجز كشف إلزامي في {slot.ClinicName} • {slot.SlotDate:yyyy-MM-dd HH:mm} • المتبقي {slot.Capacity - slot.BookedCount} من {slot.Capacity}", HttpContext);
            return RedirectToAction("Receipt", new { code });
        }

        public IActionResult Receipt(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return NotFound();
            var booking = _db.ClinicSlotBookings.FirstOrDefault(b => b.BookingCode == code);
            var refill = _db.RefillRequests.FirstOrDefault(r => r.ReferenceCode == code);
            if (booking == null && refill == null) return NotFound();

            var beneficiaryId = booking?.BeneficiaryId ?? refill!.BeneficiaryId;
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == beneficiaryId);
            var role = CurrentActor.Role(HttpContext);
            var userId = CurrentActor.UserId(HttpContext);
            var isOwnerSession = person != null && CurrentSsn == person.SSN;
            var isInvolvedStaff = refill != null && userId.HasValue &&
                (refill.AssignedPharmacyUserId == userId.Value || refill.AssignedCourierUserId == userId.Value);
            var isAssignedDoctor = refill?.DoctorId.HasValue == true &&
                refill.DoctorId.Value == CurrentActor.DoctorId(HttpContext);
            if (!isOwnerSession && !isInvolvedStaff && !isAssignedDoctor &&
                role != Roles.Admin && role != Roles.Oversight)
            {
                TempData["ErrorMessage"] = "الإيصال متاح للمنتفع نفسه أو للفريق المسؤول عن الطلب بس. استخدم الاستعلام بالرقم القومي وكود الطلب.";
                return RedirectToAction("Track");
            }

            ViewBag.Booking = booking;
            ViewBag.Refill = refill;
            ViewBag.Beneficiary = person;
            return View();
        }

        public IActionResult Track()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Track(string ssn, string referenceCode)
        {
            var trackIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (!AttemptLimiter.TryAcquire($"track:{trackIp}", 20, TimeSpan.FromMinutes(10)))
            {
                ViewBag.Error = "محاولات استعلام كتير في وقت قصير. استنى شوية وحاول تاني.";
                return View();
            }
            ssn = (ssn ?? string.Empty).Trim();
            referenceCode = (referenceCode ?? string.Empty).Trim().ToUpperInvariant();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.SSN == ssn && b.IsActive);
            // Both factors are mandatory: a reference code alone (or with an
            // unknown SSN) must never reveal a request.
            var request = person == null ? null
                : _db.RefillRequests.FirstOrDefault(r => r.ReferenceCode.ToUpper() == referenceCode &&
                    r.BeneficiaryId == person.Id);
            if (request == null)
            {
                ViewBag.Error = "لا يوجد طلب مطابق للرقم القومي وكود الاستعلام. تأكد من البيانات.";
                return View();
            }
            var b = _db.Beneficiaries.FirstOrDefault(x => x.Id == request.BeneficiaryId);
            ViewBag.Beneficiary = b;
            ViewBag.Protocol = _db.TreatmentProtocols.FirstOrDefault(p => p.Id == request.ProtocolId);
            ViewBag.SmsPreview = null; // tracking never echoes the phone number back
            ViewBag.Events = _db.AuditEvents.Where(e => e.EntityId == request.ReferenceCode).OrderBy(e => e.Id).ToList()
                .Select(e => new AuditEvent { Id = e.Id, Timestamp = e.Timestamp, ActorType = e.ActorType,
                    ActorName = e.ActorName, Action = e.Action, EntityType = e.EntityType, EntityId = e.EntityId,
                    Details = CurrentActor.RedactSensitive(e.Details) }).ToList();
            _audit.Log("Citizen", b?.FullNameTriple ?? "مستعلم", "TRACK_REFILL_REQUEST", "RefillRequest", request.ReferenceCode,
                "استعلام عن حالة طلب صرف/توصيل.", HttpContext);
            return View("TrackResult", request);
        }
    }
}
