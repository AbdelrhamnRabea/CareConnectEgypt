using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
    public class Offer
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "عنوان العرض")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Display(Name = "وصف العرض")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "نوع العرض")]
        public OfferType OfferType { get; set; }

        [Required]
        [Display(Name = "نسبة الخصم")]
        [Range(0, 100, ErrorMessage = "نسبة الخصم يجب أن تكون بين 0 و 100")]
        public decimal DiscountPercentage { get; set; }

        [Display(Name = "قيمة الخصم الثابتة")]
        [Range(0, double.MaxValue, ErrorMessage = "قيمة الخصم يجب أن تكون إيجابية")]
        public decimal? FixedDiscountAmount { get; set; }

        [Required]
        [Display(Name = "تاريخ بداية العرض")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "تاريخ انتهاء العرض")]
        public DateTime EndDate { get; set; }

        [Display(Name = "الحد الأقصى للاستخدام")]
        public int? MaxUsageCount { get; set; }

        [Display(Name = "عدد مرات الاستخدام الحالي")]
        public int CurrentUsageCount { get; set; } = 0;

        [Display(Name = "كود الخصم")]
        public string? CouponCode { get; set; }

        [Display(Name = "الحد الأدنى للطلب")]
        [Range(0, double.MaxValue, ErrorMessage = "الحد الأدنى يجب أن يكون إيجابي")]
        public decimal? MinimumOrderAmount { get; set; }

        [Display(Name = "نشط")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "تاريخ الإنشاء")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "صورة العرض")]
        public string? ImageUrl { get; set; }

        // Target Audience
        [Display(Name = "المستخدمين المستهدفين")]
        public List<int> TargetUserIds { get; set; } = new List<int>();

        [Display(Name = "المحافظات المستهدفة")]
        public List<string> TargetGovernorates { get; set; } = new List<string>();

        [Display(Name = "الفئات العمرية المستهدفة")]
        public List<string> TargetAgeGroups { get; set; } = new List<string>();

        // Service Types
        [Display(Name = "أنواع الخدمات المشمولة")]
        public List<ServiceType> ApplicableServices { get; set; } = new List<ServiceType>();

        // Foreign Keys
        [Display(Name = "معرف العيادة")]
        public int? ClinicId { get; set; }

        [Display(Name = "معرف المستشفى")]
        public int? HospitalId { get; set; }

        [Display(Name = "معرف الطبيب")]
        public int? DoctorId { get; set; }

        // Navigation Properties
        public Clinic? Clinic { get; set; }
        public Hospital? Hospital { get; set; }
        public Doctor? Doctor { get; set; }
        public List<OfferUsage> OfferUsages { get; set; } = new List<OfferUsage>();

        // Helper Methods
        public bool IsValid()
        {
            return IsActive &&
                   DateTime.Now >= StartDate &&
                   DateTime.Now <= EndDate &&
                   (MaxUsageCount == null || CurrentUsageCount < MaxUsageCount);
        }

        public decimal CalculateDiscount(decimal originalAmount)
        {
            if (FixedDiscountAmount.HasValue)
            {
                return Math.Min(FixedDiscountAmount.Value, originalAmount);
            }

            return originalAmount * (DiscountPercentage / 100);
        }

        public bool CanBeUsedByUser(User user)
        {
            // Check if user is in target list
            if (TargetUserIds.Any() && !TargetUserIds.Contains(user.Id))
                return false;

            // Check governorate
            if (TargetGovernorates.Any() && !TargetGovernorates.Contains(user.Governate))
                return false;

            // Check age group
            if (TargetAgeGroups.Any())
            {
                var ageGroup = GetAgeGroup(user.Age);
                if (!TargetAgeGroups.Contains(ageGroup))
                    return false;
            }

            return true;
        }

        private string GetAgeGroup(int age)
        {
            return age switch
            {
                < 18 => "Children",
                < 30 => "Young Adults",
                < 50 => "Adults",
                < 65 => "Middle Aged",
                _ => "Seniors"
            };
        }
    }

    public enum OfferType
    {
        [Display(Name = "خصم على الاستشارة")]
        ConsultationDiscount,
        [Display(Name = "خصم على الفحوصات")]
        ExaminationDiscount,
        [Display(Name = "خصم على الأدوية")]
        MedicineDiscount,
        [Display(Name = "خصم على التأمين")]
        InsuranceDiscount,
        [Display(Name = "عرض خاص")]
        SpecialOffer,
        [Display(Name = "عرض موسمي")]
        SeasonalOffer,
        [Display(Name = "عرض للعملاء الجدد")]
        NewCustomerOffer,
        [Display(Name = "عرض الولاء")]
        LoyaltyOffer
    }

    public enum ServiceType
    {
        [Display(Name = "استشارة طبية")]
        MedicalConsultation,
        [Display(Name = "فحص طبي")]
        MedicalExamination,
        [Display(Name = "تحليل مخبري")]
        LaboratoryTest,
        [Display(Name = "أشعة")]
        Radiology,
        [Display(Name = "جراحة")]
        Surgery,
        [Display(Name = "علاج طبيعي")]
        PhysicalTherapy,
        [Display(Name = "طب الأسنان")]
        Dentistry,
        [Display(Name = "طب العيون")]
        Ophthalmology,
        [Display(Name = "طب القلب")]
        Cardiology,
        [Display(Name = "طب الأطفال")]
        Pediatrics,
        [Display(Name = "طب النساء")]
        Gynecology,
        [Display(Name = "طب الجلد")]
        Dermatology,
        [Display(Name = "طب الأعصاب")]
        Neurology,
        [Display(Name = "طب العظام")]
        Orthopedics,
        [Display(Name = "طب النفس")]
        Psychiatry,
        [Display(Name = "طب الطوارئ")]
        EmergencyMedicine,
        [Display(Name = "طب الأسرة")]
        FamilyMedicine
    }
}