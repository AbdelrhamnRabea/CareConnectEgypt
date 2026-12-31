using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
    /// <summary>
    /// المنتفع المسجّل بالبطاقة العلاجية (نفس منطق منظومة حجز عيادات التأمين الصحي).
    /// البيانات دي بتيجي من سجل المنتفع / Adapter وليس من تسجيل المواطن بباسورد.
    /// </summary>
    public class Beneficiary
    {
        public int Id { get; set; }

        [Required]
        [StringLength(14, MinimumLength = 14)]
        public string SSN { get; set; } = string.Empty;

        [Required]
        public string LawOfEntitlement { get; set; } = string.Empty;

        [Required]
        public string FullNameTriple { get; set; } = string.Empty;

        public string HealthCardNumber { get; set; } = string.Empty;
        public string CardIssuingCenter { get; set; } = string.Empty;
        public string AssignedClinic { get; set; } = string.Empty;
        public string Governorate { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;

        public int? LinkedUserId { get; set; }
        public bool IsDeceased { get; set; } = false;
        public DateTime? DateOfDeath { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // حق القانون / حق الأم (زي ما بيظهر في منظومة التأمين)
        public string EntitlementRight { get; set; } = string.Empty;
        public string MotherEntitlementRight { get; set; } = string.Empty;
    }

    /// <summary>
    /// ولي الأمر / القريب المعتمد (مقابل «حق الأم / التابعين» في منظومة التأمين).
    /// </summary>
    public class GuardianContact
    {
        public int Id { get; set; }
        public int BeneficiaryId { get; set; }
        public string FullName { get; set; } = string.Empty;
        [StringLength(14)]
        public string SSN { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Relation { get; set; } = string.Empty;
        public Beneficiary? Beneficiary { get; set; }
        public bool IsVerified { get; set; } = false;
        public DateTime? VerifiedAt { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// البروتوكول العلاجي المعتمد للمريض المزمن.
    /// </summary>
    public class TreatmentProtocol
    {
        public int Id { get; set; }
        public int BeneficiaryId { get; set; }
        public int? DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public Beneficiary? Beneficiary { get; set; }
        public string Medicines { get; set; } = string.Empty;
        public string Dosage { get; set; } = string.Empty;
        public int CycleDays { get; set; } = 30;
        public int MaxRefills { get; set; } = 6;
        public int RefillsUsed { get; set; } = 0;
        public DateTime? LastExaminationDate { get; set; }
        public DateTime? NextExaminationDue { get; set; }
        public bool AllowRemoteRefill { get; set; } = true;
        public int MonthlyQuota { get; set; } = 2;
        public string DispensingPharmacy { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// طلب صرف علاج متكرر دون حضور المريض + التوصيل وإثبات الاستلام.
    /// </summary>
    public class RefillRequest
    {
        public enum RequestStages
        {
            Submitted,
            DoctorApproved,
            DoctorRejected,
            Blocked,
            // Legacy stage kept so old rows still parse; migrated to PreparedSealed on startup.
            PharmacyPrepared,
            PharmacyPreparing,
            PreparedSealed,
            ReadyForPickup,
            AssignedCourier,
            OutForDelivery,
            Delivered,
            DeliveryFailed,
            ReturnedToPharmacy
        }

        public enum DeliveryChoices
        {
            PharmacyPickup,
            Courier,
            ShippingCompany
        }

        public int Id { get; set; }
        public string ReferenceCode { get; set; } = string.Empty;

        public int BeneficiaryId { get; set; }
        public Beneficiary? Beneficiary { get; set; }
        public int ProtocolId { get; set; }
        public int? DoctorId { get; set; }
        public int? GuardianId { get; set; }

        public string RequestedBy { get; set; } = "المواطن";
        public string RequesterPhone { get; set; } = string.Empty;
        public string DeliveryMethod { get; set; } = nameof(DeliveryChoices.PharmacyPickup);
        public string DeliveryAddress { get; set; } = string.Empty;
        public string Carrier { get; set; } = string.Empty;
        public string TrackingNumber { get; set; } = string.Empty;

        public string Status { get; set; } = nameof(RequestStages.Submitted);
        public string? RejectionReason { get; set; }
        public string? BlockReason { get; set; }

        // إثبات الهوية / الحياة / الاستلام
        public string OtpCode { get; set; } = string.Empty;
        public DateTime? OtpExpiresAt { get; set; }
        public int OtpAttempts { get; set; } = 0;
        public bool IdentityConfirmed { get; set; } = false;
        public string ProofOfLifeMethod { get; set; } = string.Empty;
        public string DeliveryOtp { get; set; } = string.Empty;
        public bool DeliveryOtpVerified { get; set; } = false;
        public string RecipientName { get; set; } = string.Empty;
        public string RecipientSSN { get; set; } = string.Empty;
        public string RecipientSignature { get; set; } = string.Empty;
        public DateTime? DeliveredAt { get; set; }
        public string DeviceInfo { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;

        public string DoctorDecisionNotes { get; set; } = string.Empty;
        public DateTime? DoctorDecisionDate { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime UpdatedDate { get; set; } = DateTime.Now;

        // سلسلة تسليم الدواء: صيدلية مسندة ← ختم ← مندوب مسند ← إثبات استلام
        public int? AssignedPharmacyUserId { get; set; }
        public int? AssignedCourierUserId { get; set; }
        public string SealCode { get; set; } = string.Empty;
        public DateTime? PharmacyPreparedAt { get; set; }
        public DateTime? CourierAcceptedAt { get; set; }
        public DateTime? OutForDeliveryAt { get; set; }
        public DateTime? DeliveryOtpExpiresAt { get; set; }
        public int DeliveryOtpAttempts { get; set; } = 0;
        public string DeliveryFailureReason { get; set; } = string.Empty;
        public DateTime? DeliveryFailedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public int SealMismatchCount { get; set; } = 0;
        public string LastExceptionReason { get; set; } = string.Empty;
        public DateTime? ExceptionAt { get; set; }
    }

    /// <summary>
    /// حجز كشف إلزامي بالطاقة الاستيعابية (زي منظومة حجز عيادات التأمين).
    /// </summary>
    public class ClinicSlotBooking
    {
        public int Id { get; set; }
        public string BookingCode { get; set; } = string.Empty;
        public int BeneficiaryId { get; set; }
        public Beneficiary? Beneficiary { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public DateTime SlotDate { get; set; }
        public int Capacity { get; set; } = 5;
        public int BookedCount { get; set; } = 0;
        public string Status { get; set; } = "Confirmed";
        public string DeviceInfo { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// مستند داخل الهيستوري الطبي الموحّد (تحليل، أشعة، روشتة، تقرير).
    /// </summary>
    public class MedicalDocument
    {
        public int Id { get; set; }
        public int BeneficiaryId { get; set; }
        public string DocumentType { get; set; } = "تقرير";
        public Beneficiary? Beneficiary { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string? FileUrl { get; set; }
        public string UploadedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// سجل تدقيق موقّع بسلسلة Hash (Append-only داخل التطبيق).
    /// أي تعديل على حدث قديم يكسر السلسلة ويظهر فوراً في لوحة الرقابة.
    /// </summary>
    public class AuditEvent
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string ActorType { get; set; } = "System";
        public string ActorName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
        public string PreviousHash { get; set; } = "GENESIS";
        public string Hash { get; set; } = string.Empty;
    }

    /// <summary>
    /// المتطلبات التنظيمية/التكاملية من كل جهة عشان المشروع يخدم الجميع بدون توقف.
    /// </summary>
    public class InstitutionRequirement
    {
        public int Id { get; set; }
        public string Institution { get; set; } = string.Empty;
        public string Requirement { get; set; } = string.Empty;
        public string WhyNeeded { get; set; } = string.Empty;
        public string CurrentStatus { get; set; } = "مطلوب تفعيل رسمي";
        public string AdapterName { get; set; } = string.Empty;
        public string Phase { get; set; } = "المرحلة 1";
        public int SortOrder { get; set; } = 0;
    }
}
