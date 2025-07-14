using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class Hospital
	{
		public int Id { get; set; }

		[Required]
		[Display(Name = "اسم المستشفى")]
		public string Name { get; set; } = string.Empty;

		[Required]
		[Display(Name = "نوع المستشفى")]
		public HospitalType HospitalType { get; set; }

		[Required]
		[Display(Name = "العنوان")]
		public string Address { get; set; } = string.Empty;

		[Required]
		[Display(Name = "المحافظة")]
		public string Governorate { get; set; } = string.Empty;

		[Required]
		[Display(Name = "المركز/المدينة")]
		public string Center { get; set; } = string.Empty;

		[Display(Name = "التخصصات")]
		public string Specialties { get; set; } = string.Empty;

		[Display(Name = "رقم الهاتف")]
		public string? PhoneNumber { get; set; }

		[Display(Name = "ساعات العمل")]
		public string WorkingHours { get; set; } = "طوال اليوم";

		[Display(Name = "صورة المستشفى")]
		public string? ImageUrl { get; set; }

		[Display(Name = "رابط خرائط جوجل")]
		public string? GoogleMapsUrl { get; set; }

		[Display(Name = "وصف إضافي")]
		public string? Description { get; set; }

		[Display(Name = "متوسط التقييم")]
		public double AverageRating { get; set; } = 0.0;

		[Display(Name = "عدد التقييمات")]
		public int ReviewCount { get; set; } = 0;

		[Display(Name = "نشط")]
		public bool IsActive { get; set; } = true;

		[Display(Name = "تاريخ الإنشاء")]
		public DateTime CreatedDate { get; set; } = DateTime.Now;

		// Navigation Properties
		public List<Review> Reviews { get; set; } = new List<Review>();

		// Helper methods
		public string GetHospitalTypeDisplay()
		{
			return HospitalType == HospitalType.Public ? "مستشفى حكومي" : "مستشفى خاص";
		}

		public string GetFullAddress()
		{
			return $"{Address}, {Center}, {Governorate}";
		}

		public List<string> GetSpecialtiesList()
		{
			if (string.IsNullOrEmpty(Specialties))
				return new List<string>();

			return Specialties.Split(',', StringSplitOptions.RemoveEmptyEntries)
				.Select(s => s.Trim())
				.ToList();
		}

		public bool HasSpecialty(string specialty)
		{
			return !string.IsNullOrEmpty(Specialties) && 
				   Specialties.Contains(specialty, StringComparison.OrdinalIgnoreCase);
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
	}

	public enum HospitalType
	{
		[Display(Name = "مستشفى حكومي")]
		Public = 1,

		[Display(Name = "مستشفى خاص")]
		Private = 2
	}
} 