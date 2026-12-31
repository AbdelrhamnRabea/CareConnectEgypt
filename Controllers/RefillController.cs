using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CareConnectEgypt.Controllers
{
    /// <summary>
    /// مسار صرف العلاج المتكرر دون حضور المريض، بفصل صلاحيات كامل:
    /// منتفع يطلب ويؤكد هويته ← دكتور مسند يوافق ← صيدلية تجهّز وتختم ←
    /// مندوب مسند يستلم بالختم ويسلّم بـ OTP + رقم قومي + توقيع (أو استلام من الصيدلية).
    /// الأدمن يراقب الاستثناءات ويعيد الإسناد بسبب موثّق، لكنه لا يوافق ولا يجهّز.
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
        private int? CurrentUserId => CurrentActor.UserId(HttpContext);
        private string ActorName => CurrentActor.DisplayName(HttpContext);

        private Beneficiary? CurrentBeneficiary => string.IsNullOrEmpty(CurrentSsn)
            ? null : _db.Beneficiaries.FirstOrDefault(b => b.SSN == CurrentSsn && b.IsActive);

        private static string NewCode(string prefix) => prefix + "-" + RandomNumberGenerator.GetInt32(100000, 999999);
        private static string NewOtp() => RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        private static string NewSealCode() => "SEAL-" + RandomNumberGenerator.GetInt32(100000, 999999);

        private IActionResult WrongState(string message, string action = "PharmacyQueue")
        {
            TempData["ErrorMessage"] = message;
            return RedirectToAction(action);
        }

        // ---------------- Beneficiary: create + identity ----------------

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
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

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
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
                OtpCode = CredentialSecurity.HashOtp(otp), OtpExpiresAt = DateTime.Now.AddMinutes(10),
                ProofOfLifeMethod = string.IsNullOrWhiteSpace(proofOfLifeMethod) ? "OTP موبايل" : proofOfLifeMethod.Trim(),
                DeviceInfo = HttpContext.Request.Headers["User-Agent"].ToString().Truncate(140),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "LOCAL"
            };
            _db.RefillRequests.Add(request);
            _db.SaveChanges();
            DemoOtpPreviewStore.Set("identity", request.Id, otp);

            var sms = _sms.SendOtp(request.RequesterPhone, otp, "تأكيد طلب الصرف المتكرر");
            ViewBag.SmsPreview = DemoMode.IsEnabled ? sms : null;
            _audit.Log("Citizen", actor, "REFILL_SUBMITTED", "RefillRequest", request.ReferenceCode,
                $"طلب صرف متكرر ({request.DeliveryMethod}) • إثبات الحياة: {request.ProofOfLifeMethod} • تم إرسال OTP", HttpContext);
            return RedirectToAction("VerifyIdentity", new { id = request.Id });
        }

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        public IActionResult VerifyIdentity(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            if (person == null || person.SSN != CurrentSsn) return RedirectToAction("Index", "NationalIdentity");
            if (request.IdentityConfirmed) return RedirectToAction("Track", new { code = request.ReferenceCode });
            var demoIdentityCode = DemoOtpPreviewStore.Get("identity", request.Id);
            ViewBag.SmsPreview = demoIdentityCode == null ? null
                : _sms.SendOtp(request.RequesterPhone, demoIdentityCode, "تأكيد طلب الصرف المتكرر");
            return View(request);
        }

        [RequireRole(Roles.Patient, AllowBeneficiarySession = true)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyIdentity(int id, string otpCode)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            if (person == null || person.SSN != CurrentSsn) return RedirectToAction("Index", "NationalIdentity");

            if (request.OtpExpiresAt.HasValue && request.OtpExpiresAt.Value < DateTime.Now)
            {
                ViewBag.Error = "انتهت صلاحية الكود. ابدأ طلباً جديداً.";
                return View(request);
            }
            if (request.OtpAttempts >= 5)
            {
                ViewBag.Error = "تجاوزت عدد المحاولات المسموحة. ابدأ طلباً جديداً.";
                return View(request);
            }
            if (!CredentialSecurity.VerifyOtp(request.OtpCode, otpCode))
            {
                request.OtpAttempts++;
                _db.SaveChanges();
                _audit.Log("Citizen", request.RequestedBy, "REFILL_OTP_FAILED", "RefillRequest", request.ReferenceCode,
                    $"محاولة تأكيد هوية فاشلة ({request.OtpAttempts}/5).", HttpContext);
                ViewBag.Error = "الكود غير صحيح أو تجاوزت عدد المحاولات المسموحة.";
                return View(request);
            }

            request.IdentityConfirmed = true;
            request.OtpCode = string.Empty; // one-time code consumed
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Citizen", request.RequestedBy, "IDENTITY_AND_LIFE_CONFIRMED", "RefillRequest", request.ReferenceCode,
                $"تم تأكيد OTP وإثبات الحياة ({request.ProofOfLifeMethod}) • الطلب بانتظار موافقة الدكتور.", HttpContext);
            TempData["SuccessMessage"] = "تم تأكيد الهوية وإثبات الحياة، والطلب بانتظار موافقة الدكتور.";
            return RedirectToAction("Track", new { code = request.ReferenceCode });
        }

        // ---------------- Doctor: assigned approvals only ----------------

        [RequireRole(Roles.Doctor)]
        public IActionResult DoctorRequests()
        {
            var doctorId = CurrentActor.DoctorId(HttpContext)!.Value;
            var all = _db.RefillRequests.Include(r => r.Beneficiary)
                .Where(r => r.DoctorId == doctorId).ToList();
            ViewBag.IsDoctor = true;
            ViewBag.Pending = all.Where(r => r.Status == nameof(RefillRequest.RequestStages.Submitted)).ToList();
            ViewBag.History = all.Where(r => r.Status != nameof(RefillRequest.RequestStages.Submitted)).ToList();
            return View();
        }

        private (RefillRequest? request, Doctor? doctor, IActionResult? error) AssignedDoctorRequest(int id)
        {
            var doctorId = CurrentActor.DoctorId(HttpContext)!.Value;
            var doctor = _db.Doctors.FirstOrDefault(d => d.Id == doctorId);
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return (null, doctor, NotFound());
            if (request.DoctorId.HasValue && request.DoctorId.Value != doctorId)
            {
                TempData["ErrorMessage"] = "الطلب ده مسند لدكتور تاني، ما تقدرش تقرر فيه.";
                return (null, doctor, RedirectToAction("DoctorRequests"));
            }
            return (request, doctor, null);
        }

        [RequireRole(Roles.Doctor)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DoctorApprove(int id, string doctorNotes)
        {
            var (request, doctor, error) = AssignedDoctorRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.Submitted))
                return WrongState("لا يمكن الموافقة على طلب تمت معالجته بالفعل.", "DoctorRequests");
            if (!request.IdentityConfirmed)
                return WrongState("لا يمكن الموافقة قبل تأكيد OTP وإثبات الحياة من المواطن/ولي الأمر.", "DoctorRequests");

            request.Status = nameof(RefillRequest.RequestStages.DoctorApproved);
            request.DoctorId = doctor!.Id;
            request.DoctorDecisionNotes = string.IsNullOrWhiteSpace(doctorNotes) ? "البروتوكول مستقر، يُوافق على دورة واحدة دون حضور." : doctorNotes.Trim();
            request.DoctorDecisionDate = DateTime.Now;
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Doctor", doctor.FullName, "DOCTOR_APPROVED", "RefillRequest", request.ReferenceCode,
                $"موافقة على صرف دورة واحدة • {request.DoctorDecisionNotes}", HttpContext);
            TempData["SuccessMessage"] = $"تمت الموافقة على {request.ReferenceCode}، وبانتظار تجهيز الصيدلية.";
            return RedirectToAction("DoctorRequests");
        }

        [RequireRole(Roles.Doctor)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DoctorReject(int id, string doctorNotes)
        {
            var (request, doctor, error) = AssignedDoctorRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.Submitted))
                return WrongState("لا يمكن رفض طلب تمت معالجته بالفعل.", "DoctorRequests");
            request.Status = nameof(RefillRequest.RequestStages.DoctorRejected);
            request.DoctorId = doctor!.Id;
            request.RejectionReason = string.IsNullOrWhiteSpace(doctorNotes) ? "يرى الدكتور أن الحالة تحتاج كشفاً حضورياً قبل الصرف." : doctorNotes.Trim();
            request.DoctorDecisionNotes = request.RejectionReason;
            request.DoctorDecisionDate = DateTime.Now;
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Doctor", doctor.FullName, "DOCTOR_REJECTED", "RefillRequest", request.ReferenceCode,
                request.RejectionReason, HttpContext);
            TempData["InfoMessage"] = $"تم رفض {request.ReferenceCode} وتسجيل السبب في سجل التدقيق.";
            return RedirectToAction("DoctorRequests");
        }

        // ---------------- Pharmacy: prepare, seal, dispatch, pickup ----------------

        [RequireRole(Roles.Pharmacy, Roles.Admin)]
        public IActionResult PharmacyQueue()
        {
            var isAdmin = CurrentActor.Is(HttpContext, Roles.Admin);
            var me = CurrentUserId;
            var query = _db.RefillRequests.Include(r => r.Beneficiary).AsQueryable();
            if (!isAdmin)
                query = query.Where(r => r.AssignedPharmacyUserId == null || r.AssignedPharmacyUserId == me);
            var activeStages = new[]
            {
                nameof(RefillRequest.RequestStages.DoctorApproved),
                nameof(RefillRequest.RequestStages.PharmacyPreparing),
                nameof(RefillRequest.RequestStages.PreparedSealed),
                nameof(RefillRequest.RequestStages.ReadyForPickup),
                nameof(RefillRequest.RequestStages.AssignedCourier),
                nameof(RefillRequest.RequestStages.OutForDelivery),
                nameof(RefillRequest.RequestStages.DeliveryFailed),
                nameof(RefillRequest.RequestStages.ReturnedToPharmacy)
            };
            ViewBag.Ready = query.Where(r => activeStages.Contains(r.Status))
                .OrderBy(r => r.CreatedDate).ToList();
            ViewBag.Delivered = query.Where(r => r.Status == nameof(RefillRequest.RequestStages.Delivered))
                .OrderByDescending(r => r.DeliveredAt).Take(10).ToList();
            ViewBag.Couriers = _db.Users.Where(u => u.Role == "Courier" && u.IsActive).ToList();
            ViewBag.Protocols = _db.TreatmentProtocols.ToDictionary(p => p.Id);
            ViewBag.IsAdmin = isAdmin;
            ViewBag.CurrentUserId = me;
            return View();
        }

        private (RefillRequest? request, IActionResult? error) PharmacyRequest(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return (null, NotFound());
            if (request.AssignedPharmacyUserId.HasValue &&
                request.AssignedPharmacyUserId.Value != CurrentUserId)
                return (null, WrongState("الطلب ده مسند لصيدلية تانية."));
            return (request, null);
        }

        private string IssueDeliveryOtp(RefillRequest request)
        {
            var code = NewOtp();
            request.DeliveryOtp = CredentialSecurity.HashOtp(code);
            request.DeliveryOtpExpiresAt = DateTime.Now.AddHours(4);
            request.DeliveryOtpAttempts = 0;
            request.DeliveryOtpVerified = false;
            DemoOtpPreviewStore.Set("delivery", request.Id, code);
            return code;
        }

        private string? DeliverySmsPreview(RefillRequest request)
        {
            var code = DemoOtpPreviewStore.Get("delivery", request.Id);
            return code == null ? null : _sms.SendOtp(request.RequesterPhone, code, "كود استلام الدواء");
        }

        [RequireRole(Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult StartPreparing(int id)
        {
            var (request, error) = PharmacyRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.DoctorApproved))
                return WrongState("التجهيز يبدأ بس بعد موافقة الدكتور.");
            request.AssignedPharmacyUserId = CurrentUserId;
            request.Status = nameof(RefillRequest.RequestStages.PharmacyPreparing);
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Pharmacy", ActorName, "PHARMACY_PREPARING", "RefillRequest", request.ReferenceCode,
                "بدأت الصيدلية تجهيز الدواء حسب البروتوكول المعتمد.", HttpContext);
            TempData["SuccessMessage"] = $"بدأ تجهيز {request.ReferenceCode}.";
            return RedirectToAction("PharmacyQueue");
        }

        [RequireRole(Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SealPackage(int id)
        {
            var (request, error) = PharmacyRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.PharmacyPreparing))
                return WrongState("الختم بيتم بعد بدء التجهيز بس.");
            request.AssignedPharmacyUserId = CurrentUserId;
            request.SealCode = NewSealCode();
            request.PharmacyPreparedAt = DateTime.Now;
            request.Status = nameof(RefillRequest.RequestStages.PreparedSealed);
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Pharmacy", ActorName, "PACKAGE_SEALED", "RefillRequest", request.ReferenceCode,
                $"تم تجهيز الدواء ومطابقة الكمية وختم الكيس برقم {request.SealCode}.", HttpContext);
            TempData["SuccessMessage"] = $"تم ختم {request.ReferenceCode} برقم {request.SealCode}.";
            return RedirectToAction("PharmacyQueue");
        }

        [RequireRole(Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkReadyForPickup(int id)
        {
            var (request, error) = PharmacyRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.PreparedSealed))
                return WrongState("الاستلام من الصيدلية بيكون بعد الختم بس.");
            if (request.DeliveryMethod != nameof(RefillRequest.DeliveryChoices.PharmacyPickup))
                return WrongState("الطلب ده توصيل بمندوب، مش استلام من الصيدلية.");
            var pickupOtp = IssueDeliveryOtp(request);
            request.Carrier = "صيدلية البطاقة العلاجية (تسليم شباك)";
            request.Status = nameof(RefillRequest.RequestStages.ReadyForPickup);
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _sms.SendOtp(request.RequesterPhone, pickupOtp, "كود استلام الدواء من الصيدلية");
            _audit.Log("Pharmacy", ActorName, "READY_FOR_PICKUP", "RefillRequest", request.ReferenceCode,
                $"الكيس المختوم {request.SealCode} جاهز للاستلام من شباك الصيدلية • تم إرسال OTP الاستلام.", HttpContext);
            TempData["SuccessMessage"] = $"{request.ReferenceCode} جاهز للاستلام من الصيدلية.";
            return RedirectToAction("PharmacyQueue");
        }

        [RequireRole(Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AssignCourier(int id, int courierUserId)
        {
            var (request, error) = PharmacyRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.PreparedSealed) &&
                request.Status != nameof(RefillRequest.RequestStages.ReturnedToPharmacy))
                return WrongState("إسناد المندوب بيكون بعد ختم الكيس بس.");
            if (request.DeliveryMethod == nameof(RefillRequest.DeliveryChoices.PharmacyPickup))
                return WrongState("الطلب ده استلام من الصيدلية، مش توصيل.");
            var courier = _db.Users.FirstOrDefault(u => u.Id == courierUserId && u.Role == "Courier" && u.IsActive);
            if (courier == null) return WrongState("اختر مندوب توصيل مفعّل.");

            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            var shipment = _shipping.CreateShipment(person?.FullNameTriple ?? "", request.DeliveryAddress, request.RequesterPhone);
            request.AssignedCourierUserId = courier.Id;
            request.Carrier = courier.FullName;
            request.TrackingNumber = shipment.trackingNumber;
            request.CourierAcceptedAt = null;
            request.OutForDeliveryAt = null;
            request.Status = nameof(RefillRequest.RequestStages.AssignedCourier);
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Pharmacy", ActorName, "COURIER_ASSIGNED", "RefillRequest", request.ReferenceCode,
                $"أُسندت الشحنة المختومة {request.SealCode} إلى المندوب {courier.FullName} • تتبّع {shipment.trackingNumber}.", HttpContext);
            TempData["SuccessMessage"] = $"أُسند {request.ReferenceCode} إلى المندوب {courier.FullName}.";
            return RedirectToAction("PharmacyQueue");
        }

        /// <summary>Backward-compatible single-step advance used by older links.</summary>
        [RequireRole(Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Advance(int id, int? courierUserId)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            return request.Status switch
            {
                nameof(RefillRequest.RequestStages.DoctorApproved) => StartPreparing(id),
                nameof(RefillRequest.RequestStages.PharmacyPreparing) => SealPackage(id),
                nameof(RefillRequest.RequestStages.PreparedSealed) =>
                    request.DeliveryMethod == nameof(RefillRequest.DeliveryChoices.PharmacyPickup)
                        ? MarkReadyForPickup(id)
                        : courierUserId.HasValue
                            ? AssignCourier(id, courierUserId.Value)
                            : WrongState("اختر المندوب أولاً."),
                nameof(RefillRequest.RequestStages.OutForDelivery) =>
                    RedirectToAction("ConfirmDelivery", new { id = request.Id }),
                _ => WrongState("لا توجد خطوة تالية متاحة للحالة الحالية.")
            };
        }

        // ---------------- Courier: accept by seal, deliver, fail ----------------

        [RequireRole(Roles.Courier, Roles.Admin)]
        public IActionResult CourierQueue()
        {
            var isAdmin = CurrentActor.Is(HttpContext, Roles.Admin);
            var me = CurrentUserId;
            var query = _db.RefillRequests.Include(r => r.Beneficiary).AsQueryable();
            if (!isAdmin)
                query = query.Where(r => r.AssignedCourierUserId == me);
            ViewBag.Assigned = query.Where(r =>
                    r.Status == nameof(RefillRequest.RequestStages.AssignedCourier) ||
                    r.Status == nameof(RefillRequest.RequestStages.OutForDelivery) ||
                    r.Status == nameof(RefillRequest.RequestStages.DeliveryFailed))
                .OrderBy(r => r.UpdatedDate).ToList();
            ViewBag.Delivered = query.Where(r => r.Status == nameof(RefillRequest.RequestStages.Delivered))
                .OrderByDescending(r => r.DeliveredAt).Take(10).ToList();
            ViewBag.IsAdmin = isAdmin;
            return View();
        }

        private (RefillRequest? request, IActionResult? error) CourierRequest(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return (null, NotFound());
            if (request.AssignedCourierUserId != CurrentUserId)
                return (null, WrongState("الشحنة دي مش مسندة ليك.", "CourierQueue"));
            return (request, null);
        }

        [RequireRole(Roles.Courier)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CourierAccept(int id, string sealCode)
        {
            var (request, error) = CourierRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.AssignedCourier))
                return WrongState("الاستلام بيكون للشحنات المسندة بس.", "CourierQueue");
            if (!string.Equals((sealCode ?? string.Empty).Trim(), request.SealCode, StringComparison.OrdinalIgnoreCase))
            {
                request.SealMismatchCount++;
                request.LastExceptionReason = "رقم ختم غير مطابق عند استلام المندوب";
                request.ExceptionAt = DateTime.Now;
                request.UpdatedDate = DateTime.Now;
                _db.SaveChanges();
                _audit.Log("Courier", ActorName, "SEAL_MISMATCH", "RefillRequest", request.ReferenceCode,
                    "رقم الختم المدخل لا يطابق ختم الكيس؛ لم تتحرك الشحنة.", HttpContext);
                return WrongState("رقم الختم غير مطابق، الشحنة ما اتحركتش. راجع الصيدلية.", "CourierQueue");
            }
            var deliveryOtpCode = IssueDeliveryOtp(request);
            request.CourierAcceptedAt = DateTime.Now;
            request.OutForDeliveryAt = DateTime.Now;
            request.Status = nameof(RefillRequest.RequestStages.OutForDelivery);
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _sms.SendOtp(request.RequesterPhone, deliveryOtpCode, "كود استلام الدواء");
            _audit.Log("Courier", ActorName, "COURIER_ACCEPTED_SEALED_PACKAGE", "RefillRequest", request.ReferenceCode,
                $"استلم المندوب الكيس المختوم {request.SealCode} وخرج للتوصيل • تم إرسال OTP الاستلام.", HttpContext);
            TempData["SuccessMessage"] = $"استلمت {request.ReferenceCode}، العنوان ظاهر ليك دلوقتي في قائمة التوصيل.";
            return RedirectToAction("CourierQueue");
        }

        [RequireRole(Roles.Courier)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkDeliveryFailed(int id, string failureReason)
        {
            var (request, error) = CourierRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.OutForDelivery))
                return WrongState("فشل التسليم بيتسجل أثناء التوصيل بس.", "CourierQueue");
            if (string.IsNullOrWhiteSpace(failureReason))
                return WrongState("اكتب سبب فشل التسليم.", "CourierQueue");
            request.Status = nameof(RefillRequest.RequestStages.DeliveryFailed);
            request.DeliveryFailureReason = failureReason.Trim();
            request.DeliveryFailedAt = DateTime.Now;
            request.LastExceptionReason = failureReason.Trim();
            request.ExceptionAt = DateTime.Now;
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Courier", ActorName, "DELIVERY_FAILED", "RefillRequest", request.ReferenceCode,
                $"فشل التسليم: {request.DeliveryFailureReason} • الكيس المختوم {request.SealCode} في عهدة المندوب لحين إرجاعه للصيدلية.", HttpContext);
            TempData["InfoMessage"] = $"اتسجل فشل تسليم {request.ReferenceCode}. رجّع الكيس المختوم للصيدلية.";
            return RedirectToAction("CourierQueue");
        }

        /// <summary>Pharmacy receives a failed delivery back and re-checks the seal.</summary>
        [RequireRole(Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmReturn(int id, string sealCode)
        {
            var (request, error) = PharmacyRequest(id);
            if (error != null) return error;
            if (request!.Status != nameof(RefillRequest.RequestStages.DeliveryFailed))
                return WrongState("المرتجع بيكون لطلب فشل تسليمه بس.");
            if (!string.Equals((sealCode ?? string.Empty).Trim(), request.SealCode, StringComparison.OrdinalIgnoreCase))
            {
                request.SealMismatchCount++;
                request.LastExceptionReason = "رقم ختم غير مطابق عند إرجاع الشحنة للصيدلية";
                request.ExceptionAt = DateTime.Now;
                request.UpdatedDate = DateTime.Now;
                _db.SaveChanges();
                _audit.Log("Pharmacy", ActorName, "SEAL_MISMATCH_ON_RETURN", "RefillRequest", request.ReferenceCode,
                    "رقم ختم المرتجع لا يطابق الختم الأصلي؛ الطلب يحتاج مراجعة إدارة.", HttpContext);
                return WrongState("رقم ختم المرتجع غير مطابق، الطلب اتعلّم كاستثناء للإدارة.");
            }
            request.Status = nameof(RefillRequest.RequestStages.ReturnedToPharmacy);
            request.ReturnedAt = DateTime.Now;
            request.UpdatedDate = DateTime.Now;
            _db.SaveChanges();
            _audit.Log("Pharmacy", ActorName, "RETURNED_TO_PHARMACY", "RefillRequest", request.ReferenceCode,
                $"رجع الكيس المختوم {request.SealCode} للصيدلية وتمت مطابقة الختم.", HttpContext);
            TempData["SuccessMessage"] = $"رجع {request.ReferenceCode} للصيدلية والختم سليم. تقدر تعيد إسناده لمندوب.";
            return RedirectToAction("PharmacyQueue");
        }

        // ---------------- Delivery confirmation (courier or pickup window) ----------------

        private bool CanConfirm(RefillRequest request)
        {
            var role = CurrentActor.Role(HttpContext);
            if (role == Roles.Courier)
                return request.AssignedCourierUserId == CurrentUserId &&
                       request.Status == nameof(RefillRequest.RequestStages.OutForDelivery);
            if (role == Roles.Pharmacy)
                return request.AssignedPharmacyUserId == CurrentUserId &&
                       request.Status == nameof(RefillRequest.RequestStages.ReadyForPickup);
            return false;
        }

        [RequireRole(Roles.Courier, Roles.Pharmacy)]
        public IActionResult ConfirmDelivery(int id)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            if (!CanConfirm(request))
            {
                TempData["ErrorMessage"] = "تأكيد الاستلام متاح بس للمندوب المسند أثناء التوصيل، أو لشباك الصيدلية عند الاستلام منها.";
                return RedirectToAction(CurrentActor.Is(HttpContext, Roles.Courier) ? "CourierQueue" : "PharmacyQueue");
            }
            ViewBag.Beneficiary = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            ViewBag.SmsPreview = DeliverySmsPreview(request);
            return View(request);
        }

        [RequireRole(Roles.Courier, Roles.Pharmacy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmDelivery(int id, string deliveryOtp, string recipientName, string recipientSSN, string recipientSignature)
        {
            var request = _db.RefillRequests.FirstOrDefault(r => r.Id == id);
            if (request == null) return NotFound();
            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            if (!CanConfirm(request))
            {
                TempData["ErrorMessage"] = "مش مسموح ليك تأكد استلام الطلب ده في حالته الحالية.";
                return RedirectToAction(CurrentActor.Is(HttpContext, Roles.Courier) ? "CourierQueue" : "PharmacyQueue");
            }

            IActionResult Fail(string message)
            {
                ViewBag.Error = message;
                ViewBag.Beneficiary = person;
                ViewBag.SmsPreview = DeliverySmsPreview(request);
                return View(request);
            }

            if (request.DeliveryOtpAttempts >= 5)
                return Fail("تم قفل تأكيد الاستلام بعد 5 محاولات فاشلة. الطلب محتاج تدخل الإدارة.");
            if (request.DeliveryOtpExpiresAt.HasValue && request.DeliveryOtpExpiresAt.Value < DateTime.Now)
            {
                _audit.Log(CurrentActor.Role(HttpContext), ActorName, "DELIVERY_OTP_EXPIRED", "RefillRequest",
                    request.ReferenceCode, "انتهت صلاحية OTP الاستلام قبل التأكيد.", HttpContext);
                return Fail("انتهت صلاحية كود الاستلام. لازم الصيدلية تعيد إصدار الشحنة.");
            }
            if (string.IsNullOrWhiteSpace(recipientSignature) || string.IsNullOrWhiteSpace(recipientName))
                return Fail("اسم المستلم وتوقيعه مطلوبين لإثبات الاستلام.");

            var ssn = (recipientSSN ?? string.Empty).Trim();
            var ssnOk = person != null && ssn.Length == 14 &&
                (ssn == person.SSN ||
                 _db.GuardianContacts.Any(g => g.BeneficiaryId == person.Id && g.SSN == ssn && g.IsVerified));
            var otpOk = CredentialSecurity.VerifyOtp(request.DeliveryOtp, deliveryOtp);

            if (!otpOk || !ssnOk)
            {
                request.DeliveryOtpAttempts++;
                request.LastExceptionReason = !otpOk ? "محاولة OTP استلام فاشلة" : "رقم قومي مستلم غير مطابق";
                request.ExceptionAt = DateTime.Now;
                request.UpdatedDate = DateTime.Now;
                _db.SaveChanges();
                _audit.Log(CurrentActor.Role(HttpContext), ActorName,
                    !otpOk ? "DELIVERY_OTP_FAILED" : "BLOCK_RECIPIENT_MISMATCH",
                    "RefillRequest", request.ReferenceCode,
                    $"محاولة تأكيد استلام فاشلة ({request.DeliveryOtpAttempts}/5)؛ لم يُسلَّم الدواء.", HttpContext);
                return Fail(!otpOk
                    ? "كود الاستلام غير صحيح؛ الدواء ما اتسلّمش."
                    : "رقم قومي المستلم لا يطابق المنتفع ولا ولي أمر معتمد؛ الدواء ما اتسلّمش واتسجلت المحاولة.");
            }

            request.DeliveryOtpVerified = true;
            request.DeliveryOtp = string.Empty; // one-time code consumed
            request.RecipientName = recipientName.Trim();
            request.RecipientSSN = ssn;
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
            _audit.Log(CurrentActor.Role(HttpContext), ActorName, "DELIVERED_WITH_OTP_SIGNATURE",
                "RefillRequest", request.ReferenceCode,
                $"استلام مؤكد بـ OTP وتوقيع «{request.RecipientName}» • رقم قومي {EgyptianNationalId.Mask(request.RecipientSSN)} • ختم {request.SealCode}",
                HttpContext);
            return RedirectToAction("Receipt", "NationalIdentity", new { code = request.ReferenceCode });
        }

        // ---------------- Tracking (owner session or involved staff) ----------------

        public IActionResult Track(string? code, int? id)
        {
            var request = id.HasValue
                ? _db.RefillRequests.FirstOrDefault(r => r.Id == id.Value)
                : !string.IsNullOrWhiteSpace(code)
                    ? _db.RefillRequests.FirstOrDefault(r => r.ReferenceCode == code.Trim().ToUpperInvariant())
                    : null;
            if (request == null) return View(null);

            var person = _db.Beneficiaries.FirstOrDefault(b => b.Id == request.BeneficiaryId);
            var role = CurrentActor.Role(HttpContext);
            var allowed =
                (person != null && CurrentSsn == person.SSN) ||
                role == Roles.Admin || role == Roles.Oversight ||
                (role == Roles.Doctor && request.DoctorId == CurrentActor.DoctorId(HttpContext)) ||
                (role == Roles.Pharmacy && request.AssignedPharmacyUserId == CurrentUserId) ||
                (role == Roles.Courier && request.AssignedCourierUserId == CurrentUserId);
            if (!allowed)
            {
                TempData["ErrorMessage"] = "تتبّع الطلب متاح لصاحبه أو للفريق المسؤول عنه. للاستعلام كزائر استخدم الرقم القومي وكود الطلب.";
                return RedirectToAction("Track", "NationalIdentity");
            }

            ViewBag.Beneficiary = person;
            ViewBag.Protocol = _db.TreatmentProtocols.FirstOrDefault(p => p.Id == request.ProtocolId);
            ViewBag.Doctor = request.DoctorId.HasValue ? _db.Doctors.FirstOrDefault(d => d.Id == request.DoctorId.Value) : null;
            ViewBag.Events = _db.AuditEvents.Where(e => e.EntityId == request.ReferenceCode).OrderBy(e => e.Id).ToList()
                .Select(e => new AuditEvent
                {
                    Id = e.Id, Timestamp = e.Timestamp, ActorType = e.ActorType, ActorName = e.ActorName,
                    Action = e.Action, EntityType = e.EntityType, EntityId = e.EntityId,
                    Details = CurrentActor.RedactSensitive(e.Details)
                }).ToList();
            return View(request);
        }

        // ---------------- Demo-only fraud simulation ----------------

        [RequireRole(Roles.Admin, AllowDemo = true)]
        public IActionResult SimulateFraud()
        {
            ViewBag.Beneficiaries = _db.Beneficiaries.OrderBy(b => b.Id).ToList();
            ViewBag.Protocols = _db.TreatmentProtocols.Include(p => p.Beneficiary).ToList();
            return View();
        }

        [RequireRole(Roles.Admin, AllowDemo = true)]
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
