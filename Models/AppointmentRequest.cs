using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CareConnectEgypt.Models
{
	public class AppointmentRequest
	{
		// ID for the request
		public int Id { get; set; }

		// Required fields
		[Required(ErrorMessage = "الاسم الكامل مطلوب")]
		public string FullName { get; set; } = string.Empty;

		[Required(ErrorMessage = "رقم الهوية مطلوب")]
		public string NationalId { get; set; } = string.Empty;

		[Required(ErrorMessage = "رتبة الطبيب مطلوبة")]
		public string DoctorRank { get; set; } = string.Empty;

		[Required(ErrorMessage = "التخصص مطلوب")]
		public string Specialization { get; set; } = string.Empty;

		[Required(ErrorMessage = "اسم العيادة مطلوب")]
		public string Clinic { get; set; } = string.Empty;

		[Required(ErrorMessage = "المحافظة مطلوبة")]
		public string Governorate { get; set; } = string.Empty;

		// Age range - could be a string like "25-30"
		public int Age { get; set; }

		[Required(ErrorMessage = "موعد الحجز مطلوب")]
		public string AppointmentTime { get; set; } = string.Empty;

		// Timestamps
		public DateTime CreatedDate { get; set; } = DateTime.Now;
		public DateTime? UpdatedDate { get; set; }
	}
}
