using System.Security.Cryptography;
using System.Text;
using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Services
{
    /// <summary>
    /// تحقق محلي من البنية الرقمية للرقم القومي المصري (14 رقم):
    /// قرن + سنة + شهر + يوم + كود المحافظة + تسلسل + رقم التحقق.
    /// التحقق النهائي من الأحقية/الوفاة يتم عبر Adapter السجل المدني الرسمي.
    /// </summary>
    public static class EgyptianNationalId
    {
        public static readonly Dictionary<string, string> Governorates = new()
        {
            ["01"] = "القاهرة", ["02"] = "الإسكندرية", ["03"] = "بورسعيد", ["04"] = "السويس",
            ["11"] = "دمياط", ["12"] = "الدقهلية", ["13"] = "الشرقية", ["14"] = "القليوبية",
            ["15"] = "كفر الشيخ", ["16"] = "الغربية", ["17"] = "المنوفية", ["18"] = "البحيرة",
            ["19"] = "الإسماعيلية", ["21"] = "الجيزة", ["22"] = "بني سويف", ["23"] = "الفيوم",
            ["24"] = "المنيا", ["25"] = "أسيوط", ["26"] = "سوهاج", ["27"] = "قنا",
            ["28"] = "الأقصر", ["29"] = "أسوان", ["31"] = "البحر الأحمر", ["32"] = "الوادي الجديد",
            ["33"] = "مطروح", ["34"] = "شمال سيناء", ["35"] = "جنوب سيناء", ["88"] = "خارج الجمهورية"
        };

        public static bool IsStructurallyValid(string? ssn, out string reason, out DateTime birthDate, out string governorate)
        {
            reason = string.Empty;
            birthDate = DateTime.MinValue;
            governorate = string.Empty;

            if (string.IsNullOrWhiteSpace(ssn) || ssn.Length != 14 || !ssn.All(char.IsDigit))
            {
                reason = "الرقم القومي يجب أن يتكون من 14 رقماً فقط.";
                return false;
            }

            var centuryDigit = ssn[0];
            if (centuryDigit != '2' && centuryDigit != '3')
            {
                reason = "كود القرن غير صحيح (يبدأ بـ 2 لمواليد 1900s أو 3 لمواليد 2000s).";
                return false;
            }

            var century = centuryDigit == '2' ? 1900 : 2000;
            var year = century + int.Parse(ssn.Substring(1, 2));
            var month = int.Parse(ssn.Substring(3, 2));
            var day = int.Parse(ssn.Substring(5, 2));
            var govCode = ssn.Substring(7, 2);
            var serial = ssn.Substring(9, 3);

            if (month < 1 || month > 12 || day < 1 || day > 31)
            {
                reason = "تاريخ الميلاد داخل الرقم القومي غير صحيح.";
                return false;
            }

            try { birthDate = new DateTime(year, month, day); }
            catch { reason = "تاريخ الميلاد داخل الرقم القومي غير صحيح."; return false; }

            if (birthDate > DateTime.Today)
            {
                reason = "تاريخ الميلاد لا يمكن أن يكون في المستقبل.";
                return false;
            }

            if (!Governorates.TryGetValue(govCode, out governorate!))
            {
                reason = "كود المحافظة داخل الرقم القومي غير معروف.";
                return false;
            }

            if (serial == "000")
            {
                reason = "التسلسل داخل الرقم القومي غير صحيح.";
                return false;
            }

            return true;
        }

        public static string Mask(string ssn) =>
            string.IsNullOrEmpty(ssn) || ssn.Length < 6 ? "**************" : ssn.Substring(0, 2) + "********" + ssn.Substring(10);
    }

    /// <summary>
    /// عقود التكامل مع الجهات الخارجية. النسخة الحالية محاكاة جاهزة للعرض،
    /// واستبدالها بواجهات رسمية بيكون بتغيير التسجيل (DI) فقط بدون تعديل منطق الصرف.
    /// </summary>
    public interface ICivilRegistryAdapter
    {
        bool IsDeceased(string ssn, out DateTime? dateOfDeath);
        bool MatchesName(string ssn, string fullNameTriple);
    }

    public interface IHealthInsuranceAdapter
    {
        Beneficiary? LookupBeneficiary(string ssn, string lawOfEntitlement, string fullNameTriple);
        List<string> AvailableLaws();
    }

    public interface ISmsGateway
    {
        string SendOtp(string phone, string code, string purpose);
    }

    public interface IShippingGateway
    {
        (string carrier, string trackingNumber) CreateShipment(string beneficiaryName, string address, string phone);
    }

    public class SimulatedNationalAdapters : ICivilRegistryAdapter, IHealthInsuranceAdapter, ISmsGateway, IShippingGateway
    {
        private readonly CareConnectContext _db;

        public SimulatedNationalAdapters(CareConnectContext db) => _db = db;

        public bool IsDeceased(string ssn, out DateTime? dateOfDeath)
        {
            var person = _db.Beneficiaries.FirstOrDefault(b => b.SSN == ssn);
            dateOfDeath = person?.DateOfDeath;
            return person?.IsDeceased ?? false;
        }

        public bool MatchesName(string ssn, string fullNameTriple)
        {
            var person = _db.Beneficiaries.FirstOrDefault(b => b.SSN == ssn);
            return person != null &&
                   string.Equals(Normalize(person.FullNameTriple), Normalize(fullNameTriple), StringComparison.Ordinal);
        }

        public Beneficiary? LookupBeneficiary(string ssn, string lawOfEntitlement, string fullNameTriple)
        {
            var person = _db.Beneficiaries.FirstOrDefault(b => b.SSN == ssn && b.IsActive);
            if (person == null) return null;
            if (!string.Equals(person.LawOfEntitlement, lawOfEntitlement, StringComparison.OrdinalIgnoreCase)) return null;
            if (!MatchesName(ssn, fullNameTriple)) return null;
            return person;
        }

        public List<string> AvailableLaws() => new()
        {
            "معاشات", "موظفين", "أرامل", "طلبة", "مواليد 123",
            "المرأة المعيلة", "معاشات خاصة", "عمال المقاولات",
            "معاشات مبكرة", "تكافل وكرامة", "أسر الشهداء", "انتهت مدته قبل المعاش"
        };

        public string SendOtp(string phone, string code, string purpose)
        {
            // في وضع العرض: تظهر الرسالة للمستخدم داخل الواجهة كـ «بوابة SMS محاكاة».
            return $"[بوابة SMS محاكاة] إلى {phone}: كود {purpose} هو {code} (صالح 10 دقائق)";
        }

        public (string carrier, string trackingNumber) CreateShipment(string beneficiaryName, string address, string phone)
        {
            var suffix = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            return ("شريك توصيل معتمد (محاكاة)", "CC-" + suffix);
        }

        private static string Normalize(string value) =>
            string.Join(" ", (value ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public class AuditService
    {
        private readonly CareConnectContext _db;

        public AuditService(CareConnectContext db) => _db = db;

        public AuditEvent Log(string actorType, string actorName, string action, string entityType,
            string entityId, string details, HttpContext? http = null)
        {
            var last = _db.AuditEvents.OrderByDescending(e => e.Id).FirstOrDefault();
            var now = DateTime.Now;
            var evt = new AuditEvent
            {
                Timestamp = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerMillisecond, now.Kind),
                ActorType = actorType,
                ActorName = actorName,
                Action = action,
                EntityType = entityType,
                // Never persist a full national ID in the audit trail.
                EntityId = CurrentActor.RedactSensitive(entityId),
                Details = CurrentActor.RedactSensitive(details),
                IpAddress = http?.Connection.RemoteIpAddress?.ToString() ?? "LOCAL",
                DeviceInfo = http?.Request.Headers["User-Agent"].ToString().Truncate(140) ?? "DEMO",
                PreviousHash = last?.Hash ?? "GENESIS"
            };
            evt.Hash = ComputeHash(evt);
            _db.AuditEvents.Add(evt);
            _db.SaveChanges();
            return evt;
        }

        public static string ComputeHash(AuditEvent e)
        {
            var payload = string.Join("|",
                e.PreviousHash,
                e.Timestamp.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                e.ActorType, e.ActorName, e.Action,
                e.EntityType, e.EntityId, e.Details, e.IpAddress, e.DeviceInfo);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        }

        public (bool valid, int checkedCount, int brokenId) VerifyChain()
        {
            var events = _db.AuditEvents.OrderBy(e => e.Id).ToList();
            string prev = "GENESIS";
            foreach (var e in events)
            {
                if (e.PreviousHash != prev || e.Hash != ComputeHash(e))
                    return (false, events.Count, e.Id);
                prev = e.Hash;
            }
            return (true, events.Count, 0);
        }
    }

    /// <summary>
    /// قواعد منع التلاعب قبل السماح بأي صرف متكرر.
    /// </summary>
    public class RefillGuardService
    {
        private readonly CareConnectContext _db;
        private readonly ICivilRegistryAdapter _civil;
        private readonly AuditService _audit;

        public RefillGuardService(CareConnectContext db, ICivilRegistryAdapter civil, AuditService audit)
        {
            _db = db;
            _civil = civil;
            _audit = audit;
        }

        public (bool allowed, string reason, string code) Check(Beneficiary beneficiary, TreatmentProtocol protocol,
            string actor, bool logAudit = true)
        {
            void Audit(string action, string entityType, string entityId, string message)
            {
                if (logAudit) _audit.Log("Guard", actor, action, entityType, entityId, message);
            }

            // 1) التحقق من السجل المدني (وفاة)
            if (_civil.IsDeceased(beneficiary.SSN, out var deathDate) || beneficiary.IsDeceased)
            {
                var reason = $"تم إيقاف الصرف: المنتفع مسجّل كمتوفى في السجل المدني{(deathDate.HasValue ? $" ({deathDate.Value:yyyy-MM-dd})" : "")}.";
                Audit("BLOCK_DECEASED", "Beneficiary", beneficiary.SSN, reason);
                return (false, reason, "DECEASED");
            }

            // 2) الكشف الإلزامي الدوري
            if (protocol.NextExaminationDue.HasValue && protocol.NextExaminationDue.Value.Date < DateTime.Today)
            {
                var reason = $"لازم المريض يتكشف أولاً: موعد الكشف الإلزامي انتهى في {protocol.NextExaminationDue.Value:yyyy-MM-dd}.";
                Audit("BLOCK_EXAM_OVERDUE", "Protocol", protocol.Id.ToString(), reason);
                return (false, reason, "EXAM_OVERDUE");
            }

            // 3) موافقة الدكتور على الصرف دون حضور
            if (!protocol.AllowRemoteRefill)
            {
                const string reason = "الدكتور لم يفعّل الصرف دون حضور لهذا البروتوكول.";
                Audit("BLOCK_NO_REMOTE_APPROVAL", "Protocol", protocol.Id.ToString(), reason);
                return (false, reason, "NO_REMOTE_APPROVAL");
            }

            // 4) عدد الدورات المسموحة
            if (protocol.RefillsUsed >= protocol.MaxRefills)
            {
                var reason = $"استنفد المريض عدد الدورات المصرّح بها ({protocol.MaxRefills})، ومحتاج كشف جديد لتجديد البروتوكول.";
                Audit("BLOCK_MAX_REFILLS", "Protocol", protocol.Id.ToString(), reason);
                return (false, reason, "MAX_REFILLS");
            }

            // 5) منع طلب مكرر في نفس اليوم لنفس البروتوكول
            var today = DateTime.Today;
            var duplicate = _db.RefillRequests.Any(r => r.ProtocolId == protocol.Id &&
                r.CreatedDate.Date == today &&
                r.Status != nameof(RefillRequest.RequestStages.Blocked) &&
                r.Status != nameof(RefillRequest.RequestStages.DoctorRejected));
            if (duplicate)
            {
                const string reason = "يوجد طلب صرف نشط لنفس البروتوكول اليوم؛ ممنوع تكرار الصرف في نفس اليوم.";
                Audit("BLOCK_DUPLICATE", "Protocol", protocol.Id.ToString(), reason);
                return (false, reason, "DUPLICATE");
            }

            // 6) الحصة الشهرية للصيدلية/البروتوكول (تُحتسب الصرفيات الفعلية فقط، مش الطلبات قيد المراجعة)
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var dispensed = new[]
            {
                nameof(RefillRequest.RequestStages.DoctorApproved),
                nameof(RefillRequest.RequestStages.PharmacyPrepared),
                nameof(RefillRequest.RequestStages.PharmacyPreparing),
                nameof(RefillRequest.RequestStages.PreparedSealed),
                nameof(RefillRequest.RequestStages.ReadyForPickup),
                nameof(RefillRequest.RequestStages.AssignedCourier),
                nameof(RefillRequest.RequestStages.OutForDelivery),
                nameof(RefillRequest.RequestStages.DeliveryFailed),
                nameof(RefillRequest.RequestStages.ReturnedToPharmacy),
                nameof(RefillRequest.RequestStages.Delivered)
            };
            var usedThisMonth = _db.RefillRequests.Count(r => r.ProtocolId == protocol.Id &&
                r.CreatedDate >= monthStart && dispensed.Contains(r.Status));
            if (usedThisMonth >= protocol.MonthlyQuota)
            {
                var reason = $"تم استنفاد حصة الشهر ({protocol.MonthlyQuota} دورات) لهذا البروتوكول.";
                Audit("BLOCK_QUOTA", "Protocol", protocol.Id.ToString(), reason);
                return (false, reason, "QUOTA");
            }

            Audit("ALLOW_REFILL_CHECK", "Protocol", protocol.Id.ToString(),
                "كل ضوابط الصرف المتكرر مستوفاة، الطلب جاهز لموافقة الدكتور.");
            return (true, "كل الضوابط مستوفاة", "OK");
        }
    }

    public static class StringExtensions
    {
        public static string Truncate(this string value, int max) =>
            string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value.Substring(0, max));
    }
}
