using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
    public class OfferUsage
    {
        public int Id { get; set; }

        [Required]
        public int OfferId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [Display(Name = "تاريخ الاستخدام")]
        public DateTime UsedDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "المبلغ الأصلي")]
        public decimal OriginalAmount { get; set; }

        [Required]
        [Display(Name = "قيمة الخصم")]
        public decimal DiscountAmount { get; set; }

        [Required]
        [Display(Name = "المبلغ النهائي")]
        public decimal FinalAmount { get; set; }

        [Display(Name = "نوع الخدمة")]
        public ServiceType ServiceType { get; set; }

        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }

        [Display(Name = "حالة الاستخدام")]
        public UsageStatus Status { get; set; } = UsageStatus.Used;

        // Navigation Properties
        public Offer Offer { get; set; } = new Offer();
        public User User { get; set; } = new User();
    }

    public enum UsageStatus
    {
        [Display(Name = "مستخدم")]
        Used,
        [Display(Name = "ملغي")]
        Cancelled,
        [Display(Name = "مرفوض")]
        Rejected,
        [Display(Name = "معلق")]
        Pending
    }
}