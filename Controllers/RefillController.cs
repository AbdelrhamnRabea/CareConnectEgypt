using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CareConnectEgypt.Controllers
{
    /// <summary>
    /// مسار صرف العلاج المتكرر دون حضور المريض:
    /// تحقق تلقائي → OTP/إثبات حياة → موافقة الدكتور → تجهيز الصيدلية → توصيل → إثبات استلام بـ OTP وتوقيع.
    /// </summary>
    public class RefillController : Controller
    {
        private readonly CareConnectContext _db;
        private readonly ISmsGateway _sms;
        private readonly IShippingGateway _shipping;
        private readonly AuditService _audit;
        private readonly RefillGuardService _guard;

        public RefillController(CareConnectContext db, ISmsGateway sms, IShippingGateway shipping,
            AuditService audit, RefillGuardService guard)
        {
            _db = db;
            _sms = sms;
            _shipping = shipping;
            _audit = audit;
            _guard = guard;
        }

        private string? CurrentSsn => HttpContext.Session.GetString("EligibilitySsn");

        private Beneficiary? CurrentBeneficiary => string.IsNullOrEmpty(CurrentSsn)
            ? null : _db.Beneficiaries.FirstOrDefault(b => b.SSN == CurrentSsn && b.IsActive);

        private static string NewCode(string prefix) => prefix + "-" + RandomNumberGenerator.GetInt32(100000, 999999);
        private static string NewOtp() => RandomNumberGenerator.GetInt32(100000, 999999).ToString();

        public IActionResult Create()
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index", "NationalIdentity");
            ViewBag.Protocols = _db.TreatmentProtocols.Where(p => p.BeneficiaryId == person.Id && p.IsActive).ToList();
            ViewBag.Guardians = _db.GuardianContacts.Where(g => g.BeneficiaryId == person.Id && g.IsVerified).ToList();
            ViewBag.Checks = ViewBag.Protocols is List<TreatmentProtocol> list
                ? list.ToDictionary(p => p.Id, p => _guard.Check(person, p, person.FullNameTriple, logAudit: false))
                : new Dictionary<int, (bool allowed, string reason, string code)>();
            return View(person);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(int protocolId, string deliveryMethod, string deliveryAddress,
            string requesterType, int? guardianId, string proofOfLifeMethod)
        {
            var person = CurrentBeneficiary;
            if (person == null) return RedirectToAction("Index", "NationalIdentity");

            var protocol = _db.TreatmentProtocols.FirstOrDefault(p => p.Id == protocolId && p.BeneficiaryId == person.Id);
            if (protocol == null)
            {
                TempData["ErrorMessage"] = "البروتوكول العلاجي غير موجود.";
                return RedirectToAction("Create");
            }

            var actor = guardianId.HasValue
                ? _db.GuardianContacts.FirstOrDefault(g => g.Id == guardianId.Value && g.BeneficiaryId == person.Id)?.FullName ?? person.FullNameTriple
                : person.FullNameTriple;

            // بوابة منع التلاعب: كل سبب رفض بيتسجّل في سجل التدقيق قبل أي صرف
            var check = _guard.Check(person, protocol, actor);
            if (!check.allowed)
            {
                var blocked = new RefillRequest
                {
                    ReferenceCode = NewCode("BLK"), BeneficiaryId = person.Id, ProtocolId = protocol.Id,
                    DoctorId = protocol.DoctorId, GuardianId = guardianId,
                    RequestedBy = actor, RequesterPhone = person.PhoneNumber,
                    DeliveryMethod = string.IsNullOrWhiteSpace(deliveryMethod) ? nameof(RefillRequest.DeliveryChoices.PharmacyPickup) : deliveryMethod,
                    DeliveryAddress = (deliveryAddress ?? string.Empty).Trim(),
                    Status = nameof(RefillRequest.RequestStages.Blocked), BlockReason = check.reason,
                    DeviceInfo = HttpContext.Request.Headers["User-Agent"].ToString().Truncate(140),
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "LOCAL"
                };
                _db.RefillRequests.Add(blocked);
                _db.SaveChanges();
                ViewBag.Reason = check.reason;
                ViewBag.Code = check.code;
                ViewBag.Request = blocked;
                return View("Blocked");
            }

            var otp = NewOtp();
            var request = new RefillRequest
            {
                ReferenceCode = NewCode("RF"),
                BeneficiaryId = person.Id, ProtocolId = protocol.Id, DoctorId = protocol.DoctorId,
                GuardianId = guardianId, RequestedBy = actor, RequesterPhone = person.PhoneNumber,
                DeliveryMethod = string.IsNullOrWhiteSpace(deliveryMethod) ? nameof(RefillRequest.DeliveryChoices.PharmacyPickup) : deliveryMethod,
                DeliveryAddress = string.IsNullOrWhiteSpace(deliveryAddress) ? person.AssignedClinic : deliveryAddress.Trim(),
                Status = nameof(RefillRequest.RequestStages.Submitted),
                OtpCode = otp, OtpExpiresAt = DateTime.Now.AddMinutes(10),
                ProofOfLifeMethod = string.IsNullOrWhiteSpace(proofOfLifeMethod) ? "OTP موبايل" : proofOfLifeMethod.Trim(),
                DeviceInfo = HttpContext.Request.Headers["User-Agent"].ToString().Truncate(140),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "LOCAL"
            };
            _db.RefillRequests.Add(request);
            _db.SaveChanges();

            var sms = _sms.SendOtp(request.RequesterPhone, otp, "تأكيد طلب الصرف المتكرر");
            ViewBag.SmsPreview = sms;
            _audit.Log("Citizen", actor, "REFILL_SUBMITTED", "RefillRequest", request.ReferenceCode,
                $"طلب صرف متكرر ({request.DeliveryMethod}) • إثبات الحياة: {request.ProofOfLifeMethod} • {sms}", HttpContext);
            return RedirectToAction("VerifyIdentity", new { id = request.Id });
        }

        public IActionResult VerifyIdentity(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            if (person == null || person.SSN != CurrentSsn) return RedirectToAction("Index", "NationalIdentity");
            if (request.IdentityConfirmed) return RedirectToAction("Track", new { code = request.ReferenceCode });
            ViewBag.SmsPreview = _sms.SendOtp(request.RequesterPhone, request.OtpCode, "تأكيد طلب الصرف المتكرر");
            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyIdentity(int id, string otpCode)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            if (person == null || person.SSN != CurrentSsn) return RedirectToAction("Index", "NationalIdentity");

            request.OtpAttempts++;
            if (request.OtpExpiresAt.HasValue && request.OtpExpiresAt.Value < DateTime.Now)
            {
                ViewBag.Error = "انتهت صلاحية الكود. ابدأ طلباً جديداً.";
                return View(request);
            }
            if ((otpCode ?? string.Empty).Trim() != request.OtpCode || request.OtpAttempts > 5)
            {
                _audit.Log("Citizen", request.RequestedBy, "REFILL_OTP_FAILED", "RefillRequest", request.ReferenceCode,
                    $"محاولة تأكيد هوية فاشلة ({request.OtpAttempts}/5).", HttpContext);
                ViewBag.Error = "الكود غير صحيح أو تجاوزت عدد المحاولات المسموحة.";
                return View(request);
            }

            request.IdentityConfirmed = true;
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Citizen", request.RequestedBy, "IDENTITY_AND_LIFE_CONFIRMED", "RefillRequest", request.ReferenceCode,
                $"تم تأكيد OTP وإثبات الحياة ({request.ProofOfLifeMethod}) • الطلب بانتظار موافقة الدكتور.", HttpContext);
            TempData["SuccessMessage"] = "تم تأكيد الهوية وإثبات الحياة، والطلب بانتظار موافقة الدكتور.";
            return RedirectToAction("Track", new { code = request.ReferenceCode });
        }

        public IActionResult DoctorRequests()
        {
            var doctorId = HttpContext.Session.GetInt32("DoctorId");
            var all = doctorId.HasValue
                ? _db.RefillRequests.Include(r => r.Beneficiary).Where(r => r.DoctorId == doctorId.Value || r.Status == nameof(RefillRequest.RequestStages.Blocked)).ToList()
                : _db.RefillRequests.Include(r => r.Beneficiary).ToList();
            ViewBag.IsDoctor = doctorId.HasValue;
            ViewBag.Pending = all.Where(r => r.Status == nameof(RefillRequest.RequestStages.Submitted)).ToList();
            ViewBag.History = all.Where(r => r.Status != nameof(RefillRequest.RequestStages.Submitted)).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DoctorApprove(int id, string doctorNotes)
        {
            var doctorId = HttpContext.Session.GetInt32("DoctorId");
            var doctor = doctorId.HasValue ? _db.Doctors.FirstOrDefault(d => d.Id == doctorId.Value) : null;
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            if (request.Status != nameof(RefillRequest.RequestStages.Submitted))
            {
                TempData["ErrorMessage"] = "لا يمكن الموافقة على طلب تمت معالجته بالفعل.";
                return RedirectToAction("DoctorRequests");
            }
            if (!request.IdentityConfirmed)
            {
                TempData["ErrorMessage"] = "لا يمكن الموافقة قبل تأكيد OTP وإثبات الحياة من المواطن/ولي الأمر.";
                return RedirectToAction("DoctorRequests");
            }

            request.Status = doctor == null
                ? nameof(RefillRequest.RequestStages.PharmacyPrepared)
                : nameof(RefillRequest.RequestStages.DoctorApproved);
            request.DoctorId = doctor?.Id ?? request.DoctorId;
            request.DoctorDecisionNotes = string.IsNullOrWhiteSpace(doctorNotes) ? "البروتوكول مستقر، يُوافق على دورة واحدة دون حضور." : doctorNotes.Trim();
            request.DoctorDecisionDate = DateTime.Now;
            request.DeliveryOtp = NewOtp();
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();

            var actor = doctor?.FullName ?? "د. أحمد حسن (وضع العرض)";
            _audit.Log("Doctor", actor, "DOCTOR_APPROVED", "RefillRequest", request.ReferenceCode,
                $"موافقة على صرف دورة واحدة • {request.DoctorDecisionNotes} • كود استلام محاكى {request.DeliveryOtp}", HttpContext);
            TempData["SuccessMessage"] = $"تمت الموافقة على {request.ReferenceCode}، وجاهز للتجهيز والتوصيل.";
            return RedirectToAction("DoctorRequests");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DoctorReject(int id, string doctorNotes)
        {
            var doctorId = HttpContext.Session.GetInt32("DoctorId");
            var doctor = doctorId.HasValue ? _db.Doctors.FirstOrDefault(d => d.Id == doctorId.Value) : null;
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            request.Status = nameof(RefillRequest.RequestStages.DoctorRejected);
            request.RejectionReason = string.IsNullOrWhiteSpace(doctorNotes) ? "يرى الدكتور أن الحالة تحتاج كشفاً حضورياً قبل الصرف." : doctorNotes.Trim();
            request.DoctorDecisionNotes = request.RejectionReason;
            request.DoctorDecisionDate = DateTime.Now;
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Doctor", doctor?.FullName ?? "الدكتور", "DOCTOR_REJECTED", "RefillRequest", request.ReferenceCode,
                request.RejectionReason, HttpContext);
            TempData["InfoMessage"] = $"تم رفض {request.ReferenceCode} وتسجيل السبب في سجل التدقيق.";
            return RedirectToAction("DoctorRequests");
        }

        public IActionResult PharmacyQueue()
        {
            ViewBag.Ready = _db.RefillRequests.Where(r =>
                r.Status == nameof(RefillRequest.RequestStages.DoctorApproved) ||
                r.Status == nameof(RefillRequest.RequestStages.PharmacyPrepared) ||
                r.Status == nameof(RefillRequest.RequestStages.OutForDelivery)).ToList();
            ViewBag.Delivered = _db.RefillRequests.Where(r => r.Status == nameof(RefillRequest.RequestStages.Delivered))
                .OrderByDescending(r => r.DeliveredAt).Take(10).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Advance(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();

            if (request.Status == nameof(RefillRequest.RequestStages.DoctorApproved))
            {
                request.Status = nameof(RefillRequest.RequestStages.PharmacyPrepared);
                _audit.Log("Pharmacy", "صيدلية التأمين الصحي", "PHARMACY_PREPARED", "RefillRequest", request.ReferenceCode,
                    "تم تجهيز الدواء حسب البروتوكول المعتمد ومطابقة الكمية.", HttpContext);
            }
            else if (request.Status == nameof(RefillRequest.RequestStages.PharmacyPrepared))
            {
                var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
                var shipment = _shipping.CreateShipment(person?.FullNameTriple ?? "", request.DeliveryAddress, request.RequesterPhone);
                request.Carrier = request.DeliveryMethod == nameof(RefillRequest.DeliveryChoices.PharmacyPickup)
                    ? "صيدلية البطاقة العلاجية (تسليم شباك)"
                    : shipment.carrier;
                request.TrackingNumber = shipment.trackingNumber;
                request.Status = nameof(RefillRequest.RequestStages.OutForDelivery);
                _audit.Log("Logistics", request.Carrier, "SHIPMENT_CREATED", "RefillRequest", request.ReferenceCode,
                    $"رقم التتبّع {shipment.trackingNumber} • {request.DeliveryMethod}", HttpContext);
            }
            else if (request.Status == nameof(RefillRequest.RequestStages.OutForDelivery))
            {
                return RedirectToAction("ConfirmDelivery", new { id = request.Id });
            }

            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            TempData["SuccessMessage"] = "تم تحديث حالة الطلب وتسجيل الحدث في سجل التدقيق.";
            return RedirectToAction("PharmacyQueue");
        }

        public IActionResult ConfirmDelivery(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            ViewBag.Beneficiary = person;
            ViewBag.SmsPreview = _sms.SendOtp(request.RequesterPhone, request.DeliveryOtp, "كود استلام الدواء");
            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmDelivery(int id, string deliveryOtp, string recipientName, string recipientSSN, string recipientSignature)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);

            if ((deliveryOtp ?? string.Empty).Trim() != request.DeliveryOtp)
            {
                ViewBag.Error = "كود الاستلام غير صحيح؛ لا يُقفل الطلب إلا بإثبات الاستلام.";
                ViewBag.Beneficiary = person;
                return View(request);
            }
            if (string.IsNullOrWhiteSpace(recipientSignature))
            {
                ViewBag.Error = "يرجى كتابة توقيع المستلم لإتمام إثبات الاستلام.";
                ViewBag.Beneficiary = person;
                return View(request);
            }
            if (!string.IsNullOrWhiteSpace(recipientSSN) && person != null &&
                !string.Equals(recipientSSN.Trim(), person.SSN, StringComparison.Ordinal) &&
                !_db.GuardianContacts.Any(g => g.BeneficiaryId == person.Id && g.SSN == recipientSSN.Trim() && g.IsVerified))
            {
                _audit.Log("Logistics", "المندوب", "BLOCK_RECIPIENT_MISMATCH", "RefillRequest", request.ReferenceCode,
                    "رقم قومي المستلم لا يطابق المنتفع ولا ولي أمر معتمد؛ تم إيقاف التسليم.", HttpContext);
                ViewBag.Error = "رقم قومي المستلم لا يطابق المنتفع ولا ولي أمر معتمد. تم تسجيل المحاولة في سجل التدقيق.";
                ViewBag.Beneficiary = person;
                return View(request);
            }

            request.DeliveryOtpVerified = true;
            request.RecipientName = string.IsNullOrWhiteSpace(recipientName) ? person?.FullNameTriple ?? "" : recipientName.Trim();
            request.RecipientSSN = (recipientSSN ?? string.Empty).Trim();
            request.RecipientSignature = recipientSignature.Trim();
            request.DeliveredAt = DateTime.Now;
            request.Status = nameof(RefillRequest.RequestStages.Delivered);
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();

            var protocol = _db.TreatmentProtocols.FirstOrDefault(p => p.Id == request.ProtocolId);
            if (protocol != null)
            {
                protocol.RefillsUsed++;
                _db.SaveChanges();
            }
            _audit.Log("Logistics", request.Carrier, "DELIVERED_WITH_OTP_SIGNATURE", "RefillRequest", request.ReferenceCode,
                $"استلام مؤكد بـ OTP وتوقيع «{request.RecipientName}» • رقم القومي {EgyptianNationalId.Mask(request.RecipientSSN)} • عهدة {request.Carrier}", HttpContext);
            return RedirectToAction("Receipt", "NationalIdentity", new { code = request.ReferenceCode });
        }

        public IActionResult Track(string? code, int? id)
        {
            var request = id.HasValue
                ? _db.RefillRequests.FirstOrDefault(r => r.Id == id.Value)
                : !string.IsNullOrWhiteSpace(code)
                    ? _db.RefillRequests.FirstOrDefault(r => r.ReferenceCode == code.Trim().ToUpperInvariant())
                    : null;
            if (request == null) return View(null);
            ViewBag.Beneficiary = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            ViewBag.Protocol = _db.TreatmentProtocols.FirstOrDefault(p => p.Id == request.ProtocolId);
            ViewBag.Doctor = request.DoctorId.HasValue ? _db.Doctors.FirstOrDefault(d => d.Id == request.DoctorId.Value) : null;
            ViewBag.Events = _db.AuditEvents.Where(e => e.EntityId == request.ReferenceCode).OrderBy(e => e.Id).ToList();
            return View(request);
        }

        public IActionResult SimulateFraud()
        {
            ViewBag.Beneficiaries = _db.Beneficiaries.OrderBy(b => b.Id).ToList();
            ViewBag.Protocols = _db.TreatmentProtocols.Include(p => p.Beneficiary).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SimulateFraud(int beneficiaryId, int protocolId)
        {
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == beneficiaryId);
            var protocol = _db.TreatmentProtocols.FirstOrDefault(p => p.Id == protocolId && p.BeneficiaryId == beneficiaryId);
            if (person == null || protocol == null)
            {
                TempData["ErrorMessage"] = "اختر منتفعاً وبروتوكولاً صحيحين.";
                return RedirectToAction("SimulateFraud");
            }
            var check = _guard.Check(person, protocol, "محاكاة عرض قدام الجهة");
            ViewBag.Result = check;
            ViewBag.Person = person;
            ViewBag.Protocol = protocol;
            return View("SimulateFraudResult");
        }
    }
}
