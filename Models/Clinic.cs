using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class Clinic
	{
		public int Id { get; set; }

		[Required]
		[Display(Name = "نوع العيادة")]
		public ClinicType ClinicType { get; set; }

		[Required]
		[Display(Name = "اسم العيادة")]
		public string Name { get; set; } = string.Empty;

		[Required]
		[Display(Name = "العنوان")]
		public string Address { get; set; } = string.Empty;

		[Required]
		[Display(Name = "المحافظة")]
		public string Governorate { get; set; } = string.Empty;

		[Required]
		[Display(Name = "المدينة")]
		public string City { get; set; } = string.Empty;

		[Required]
		[Display(Name = "رقم الهاتف")]
		public string PhoneNumber { get; set; } = string.Empty;

		[Display(Name = "الرسوم")]
		public decimal? ConsultationFees { get; set; }

		[Display(Name = "ساعات العمل")]
		public string WorkingHours { get; set; } = string.Empty;

		[Display(Name = "ملاحظات")]
		public string? Notes { get; set; }

		[Display(Name = "صورة العيادة")]
		public string? PhotoUrl { get; set; }

		[Display(Name = "نشط")]
		public bool IsActive { get; set; } = true;

		[Display(Name = "تاريخ الإنشاء")]
		public DateTime CreatedDate { get; set; } = DateTime.Now;

		// New fields for better location and clinic management
		[Display(Name = "معلومات إضافية")]
		public string? AdditionalInfo { get; set; }

		[Display(Name = "المترو أو المحطة القريبة")]
		public string? NearbyLandmark { get; set; }

		[Display(Name = "رقم الطابق")]
		public string? Floor { get; set; }

		[Display(Name = "رقم الشقة/العيادة")]
		public string? UnitNumber { get; set; }

		[Display(Name = "متوسط التقييم")]
		public double AverageRating { get; set; } = 0.0;

		[Display(Name = "عدد التقييمات")]
		public int ReviewCount { get; set; } = 0;

		// Foreign Key
		[Required]
		public int DoctorId { get; set; }

		// Navigation Properties
		public Doctor Doctor { get; set; } = new Doctor();
		public List<Appointment> Appointments { get; set; } = new List<Appointment>();
		public List<Review> Reviews { get; set; } = new List<Review>();

		// Helper methods
		public bool IsOpenToday()
		{
			var today = DateTime.Now.DayOfWeek;

			if (ClinicType == ClinicType.Governmental)
			{
				// Governmental clinics are closed on Friday and Saturday
				return today != DayOfWeek.Friday && today != DayOfWeek.Saturday;
			}

			// Private clinics working hours are set by the doctor
			return true; // This would need to be checked against the doctor's schedule
		}

		public List<TimeSlot> GetAvailableTimeSlots(DateTime date)
		{
			var timeSlots = new List<TimeSlot>();

			if (ClinicType == ClinicType.Governmental)
			{
				// Governmental clinics work 9 AM to 5 PM
				for (int hour = 9; hour < 17; hour++)
				{
					timeSlots.Add(new TimeSlot
					{
						Time = new TimeSpan(hour, 0, 0),
						IsAvailable = !IsTimeSlotBooked(date, hour)
					});
				}
			}
			else
			{
				// Private clinics - parse working hours from WorkingHours property
				// This would need to be implemented based on the format of WorkingHours
				// For now, default to 10 AM to 8 PM
				for (int hour = 10; hour < 20; hour++)
				{
					timeSlots.Add(new TimeSlot
					{
						Time = new TimeSpan(hour, 0, 0),
						IsAvailable = !IsTimeSlotBooked(date, hour)
					});
				}
			}

			return timeSlots;
		}

		private bool IsTimeSlotBooked(DateTime date, int hour)
		{
			return Appointments.Any(a =>
				a.AppointmentDate.Date == date.Date &&
				a.AppointmentDate.Hour == hour &&
				a.Status != AppointmentStatus.Cancelled);
		}

		public string GetDisplayName()
		{
			if (ClinicType == ClinicType.Governmental)
			{
				return $"العيادة الحكومية - {Doctor.FullName}";
			}
			else
			{
				return $"العيادة الخاصة - {Doctor.FullName}";
			}
		}

		public string GetFormattedWorkingHours()
		{
			if (ClinicType == ClinicType.Governmental)
			{
				return "الأحد - الخميس: 9:00 ص - 5:00 م";
			}
			else
			{
				return !string.IsNullOrEmpty(WorkingHours) ? WorkingHours : "غير محدد";
			}
		}

		public string GetFullAddress()
		{
			var address = Address;
			if (!string.IsNullOrEmpty(Floor))
				address += $"، الطابق {Floor}";
			if (!string.IsNullOrEmpty(UnitNumber))
				address += $"، رقم {UnitNumber}";
			if (!string.IsNullOrEmpty(NearbyLandmark))
				address += $"، بالقرب من {NearbyLandmark}";

			return $"{address}، {City}، {Governorate}";
		}

		public string GetRatingDisplay()
		{
			if (ReviewCount == 0)
				return "لا توجد تقييمات";

			return $"{AverageRating:F1} ({ReviewCount} تقييم)";
		}

		public void UpdateRating()
		{
			if (Reviews.Any())
			{
				AverageRating = Reviews.Average(r => r.Rating);
				ReviewCount = Reviews.Count;
			}
			else
			{
				AverageRating = 0.0;
				ReviewCount = 0;
			}
		}

		public string GetClinicTypeDisplay()
		{
			return ClinicType switch
			{
				ClinicType.Private => "عيادة خاصة",
				ClinicType.Governmental => "عيادة حكومية",
				_ => "غير محدد"
			};
		}
	}

	public enum ClinicType
	{
		[Display(Name = "عيادة خاصة")]
		Private = 1,

		[Display(Name = "عيادة حكومية")]
		Governmental = 2
	}

	public class TimeSlot
	{
		public TimeSpan Time { get; set; }
		public bool IsAvailable { get; set; }

		public string TimeString => Time.ToString(@"hh\:mm");
		public string DisplayTime => $"{Time.Hours:00}:{Time.Minutes:00}";
	}
}