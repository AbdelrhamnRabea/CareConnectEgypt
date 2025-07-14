using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
    public class HospitalAppointmentRequest
    {
        [Required]
        public int HospitalId { get; set; }
        
        [Required(ErrorMessage = "يجب اختيار التخصص")]
        [Display(Name = "التخصص")]
        public string Specialty { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "يجب اختيار تاريخ الموعد")]
        [Display(Name = "تاريخ ووقت الموعد")]
        public DateTime AppointmentDate { get; set; }
        
        [Display(Name = "ملاحظات إضافية")]
        [StringLength(500, ErrorMessage = "الملاحظات يجب ألا تزيد عن 500 حرف")]
        public string? PatientNotes { get; set; }
        
        [Display(Name = "حالة طارئة")]
        public bool IsEmergency { get; set; }
    }
} 