using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
    public class HospitalAppointment
    {
        public int Id { get; set; }
        
        [Required]
        public int HospitalId { get; set; }
        
        [Required]
        public int PatientId { get; set; }
        
        [Required]
        [Display(Name = "التخصص")]
        public string Specialty { get; set; } = string.Empty;
        
        [Required]
        [Display(Name = "تاريخ الموعد")]
        public DateTime AppointmentDate { get; set; }
        
        [Display(Name = "ملاحظات المريض")]
        [StringLength(500)]
        public string? PatientNotes { get; set; }
        
        [Display(Name = "حالة طارئة")]
        public bool IsEmergency { get; set; }
        
        [Required]
        public AppointmentStatus Status { get; set; }
        
        public DateTime CreatedDate { get; set; }
        public DateTime LastUpdated { get; set; }
        
        // Navigation properties
        public Hospital? Hospital { get; set; }
        public User? Patient { get; set; }
        
        // Helper methods
        public string GetStatusDisplay()
        {
            return Status switch
            {
                AppointmentStatus.Pending => "في الانتظار",
                AppointmentStatus.Confirmed => "مؤكد",
                AppointmentStatus.Completed => "مكتمل",
                AppointmentStatus.Cancelled => "ملغي",
                AppointmentStatus.NoShow => "عدم حضور",
                _ => "غير محدد"
            };
        }
        
        public string GetStatusCssClass()
        {
            return Status switch
            {
                AppointmentStatus.Pending => "warning",
                AppointmentStatus.Confirmed => "primary",
                AppointmentStatus.Completed => "success",
                AppointmentStatus.Cancelled => "danger",
                AppointmentStatus.NoShow => "secondary",
                _ => "light"
            };
        }
        
        public bool IsUpcoming()
        {
            return AppointmentDate > DateTime.Now && Status != AppointmentStatus.Cancelled;
        }
        
        public bool CanBeCancelled()
        {
            return IsUpcoming() && Status == AppointmentStatus.Pending;
        }
        
        public string GetFormattedDate()
        {
            return AppointmentDate.ToString("dd/MM/yyyy - hh:tt", System.Globalization.CultureInfo.CreateSpecificCulture("ar-EG"));
        }
        
        public string GetTimeUntilAppointment()
        {
            if (!IsUpcoming()) return "";
            
            var timeSpan = AppointmentDate - DateTime.Now;
            
            if (timeSpan.TotalDays >= 1)
            {
                return $"خلال {(int)timeSpan.TotalDays} يوم";
            }
            else if (timeSpan.TotalHours >= 1)
            {
                return $"خلال {(int)timeSpan.TotalHours} ساعة";
            }
            else
            {
                return $"خلال {(int)timeSpan.TotalMinutes} دقيقة";
            }
        }
    }
} 