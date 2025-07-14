using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class Review
	{
		public int Id { get; set; }

		[Required]
		[Display(Name = "معرف المريض")]
		public int UserId { get; set; }

		[Required]
		[Display(Name = "معرف العيادة")]
		public int ClinicId { get; set; }

		[Required]
		[Display(Name = "معرف الموعد")]
		public int AppointmentId { get; set; }

		[Required]
		[Range(1, 5, ErrorMessage = "التقييم يجب أن يكون بين 1 و 5")]
		[Display(Name = "التقييم")]
		public int Rating { get; set; }

		[Required]
		[StringLength(1000, ErrorMessage = "التعليق يجب أن لا يتجاوز 1000 حرف")]
		[Display(Name = "التعليق")]
		public string Comment { get; set; } = string.Empty;

		[Display(Name = "تاريخ التقييم")]
		public DateTime ReviewDate { get; set; } = DateTime.Now;

		[Display(Name = "تاريخ التحديث")]
		public DateTime UpdatedDate { get; set; } = DateTime.Now;

		[Display(Name = "هل التقييم مفيد؟")]
		public bool IsHelpful { get; set; } = false;

		[Display(Name = "عدد الإعجابات")]
		public int HelpfulCount { get; set; } = 0;

		// Navigation Properties
		public User User { get; set; } = new User();
		public Clinic Clinic { get; set; } = new Clinic();
		public Appointment Appointment { get; set; } = new Appointment();

		// Helper methods
		public string GetRatingStars()
		{
			return new string('★', Rating) + new string('☆', 5 - Rating);
		}

		public string GetRatingText()
		{
			return Rating switch
			{
				1 => "سيء جداً",
				2 => "سيء",
				3 => "متوسط",
				4 => "جيد",
				5 => "ممتاز",
				_ => "غير محدد"
			};
		}

		public string GetFormattedDate()
		{
			return ReviewDate.ToString("dd/MM/yyyy");
		}

		public string GetTimeAgo()
		{
			var timeSpan = DateTime.Now - ReviewDate;

			if (timeSpan.Days > 0)
				return $"منذ {timeSpan.Days} يوم";
			else if (timeSpan.Hours > 0)
				return $"منذ {timeSpan.Hours} ساعة";
			else if (timeSpan.Minutes > 0)
				return $"منذ {timeSpan.Minutes} دقيقة";
			else
				return "منذ لحظات";
		}

		public bool CanEdit(int currentUserId)
		{
			return UserId == currentUserId && (DateTime.Now - ReviewDate).Days <= 7;
		}
	}

	// DTO for review submission
	public class ReviewSubmissionRequest
	{
		[Required(ErrorMessage = "معرف الموعد مطلوب")]
		public int AppointmentId { get; set; }

		[Required(ErrorMessage = "التقييم مطلوب")]
		[Range(1, 5, ErrorMessage = "التقييم يجب أن يكون بين 1 و 5")]
		public int Rating { get; set; }

		[Required(ErrorMessage = "التعليق مطلوب")]
		[StringLength(1000, ErrorMessage = "التعليق يجب أن لا يتجاوز 1000 حرف")]
		public string Comment { get; set; } = string.Empty;
	}

	// DTO for review filters
	public class ReviewFilters
	{
		public int? Rating { get; set; }
		public string? SortBy { get; set; } = "newest"; // newest, oldest, highest, lowest
		public int PageSize { get; set; } = 10;
		public int PageNumber { get; set; } = 1;
	}
}