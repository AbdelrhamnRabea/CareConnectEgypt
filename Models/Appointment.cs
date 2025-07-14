using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class Appointment
	{
		public int Id { get; set; }

		[Required]
		[Display(Name = "تاريخ الحجز")]
		public DateTime AppointmentDate { get; set; }

		[Required]
		[Display(Name = "حالة الحجز")]
		public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

		[Display(Name = "ملاحظات المريض")]
		public string? PatientNotes { get; set; }

		[Display(Name = "ملاحظات الطبيب")]
		public string? DoctorNotes { get; set; }

		[Display(Name = "نوع الحجز")]
		public bool IsEmergency { get; set; } = false;

		[Display(Name = "تاريخ الإنشاء")]
		public DateTime CreatedDate { get; set; } = DateTime.Now;

		[Display(Name = "آخر تحديث")]
		public DateTime LastUpdated { get; set; } = DateTime.Now;

		// Insurance related fields for governmental clinics
		[Display(Name = "رقم بطاقة التأمين")]
		public string? InsuranceCardNumber { get; set; }

		[Display(Name = "نوع التأمين")]
		public string? InsuranceType { get; set; }

		[Display(Name = "ملف التأمين")]
		public string? InsuranceFilePath { get; set; }

		// Foreign Keys
		[Required]
		public int PatientId { get; set; }

		[Required]
		public int ClinicId { get; set; }

		// Navigation Properties
		public User Patient { get; set; } = new User();
		public Clinic Clinic { get; set; } = new Clinic();
		public Review? Review { get; set; }

		// Helper methods
		public string GetStatusDisplayName()
		{
			return Status switch
			{
				AppointmentStatus.Pending => "في الانتظار",
				AppointmentStatus.Confirmed => "مؤكد",
				AppointmentStatus.Cancelled => "ملغي",
				AppointmentStatus.Completed => "مكتمل",
				AppointmentStatus.NoShow => "لم يحضر",
				_ => "غير محدد"
			};
		}

		public string GetStatusColor()
		{
			return Status switch
			{
				AppointmentStatus.Pending => "#fbbf24",
				AppointmentStatus.Confirmed => "#10b981",
				AppointmentStatus.Cancelled => "#ef4444",
				AppointmentStatus.Completed => "#3b82f6",
				AppointmentStatus.NoShow => "#6b7280",
				_ => "#6b7280"
			};
		}

		public bool CanBeCancelled()
		{
			return Status == AppointmentStatus.Pending || Status == AppointmentStatus.Confirmed;
		}

		public bool CanBeConfirmed()
		{
			return Status == AppointmentStatus.Pending;
		}

		public bool RequiresInsurance()
		{
			return Clinic.ClinicType == ClinicType.Governmental;
		}

		public bool IsUpcoming()
		{
			return AppointmentDate > DateTime.Now && (Status == AppointmentStatus.Pending || Status == AppointmentStatus.Confirmed);
		}

		public bool IsToday()
		{
			return AppointmentDate.Date == DateTime.Now.Date;
		}

		public string GetFormattedDateTime()
		{
			return AppointmentDate.ToString("dd/MM/yyyy - HH:mm");
		}

		public string GetFormattedTime()
		{
			return AppointmentDate.ToString("HH:mm");
		}

		public string GetFormattedDate()
		{
			return AppointmentDate.ToString("dd/MM/yyyy");
		}

		public bool CanBeReviewed()
		{
			// CRITICAL: Only allow reviews for completed appointments without existing reviews
			return Status == AppointmentStatus.Completed && Review == null;
		}

		public bool HasReview()
		{
			return Review != null;
		}
	}

	public enum AppointmentStatus
	{
		[Display(Name = "في الانتظار")]
		Pending = 1,

		[Display(Name = "مؤكد")]
		Confirmed = 2,

		[Display(Name = "ملغي")]
		Cancelled = 3,

		[Display(Name = "مكتمل")]
		Completed = 4,

		[Display(Name = "لم يحضر")]
		NoShow = 5
	}

	// DTO for appointment booking requests
	public class AppointmentBookingRequest
	{
		[Required]
		public int ClinicId { get; set; }

		[Required]
		public DateTime AppointmentDate { get; set; }

		public string TimeSlot { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
		public string Notes { get; set; } = string.Empty;
		public string? PatientNotes { get; set; }

		public bool IsEmergency { get; set; } = false;

		// Insurance fields for governmental clinics
		public string? InsuranceCardNumber { get; set; }
		public string? InsuranceNumber { get; set; }
		public string? InsuranceType { get; set; }
		public IFormFile? InsuranceFile { get; set; }
	}
}