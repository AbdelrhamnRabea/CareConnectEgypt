using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace CareConnectEgypt.Models
{
	public class Doctor
	{
		public int Id { get; set; }

		[Required]
		[Display(Name = "الاسم الكامل")]
		public string FullName { get; set; } = string.Empty;

		[Required]
		[Display(Name = "التخصص")]
		public string Specialty { get; set; } = string.Empty;

		[Required]
		[Display(Name = "المحافظة")]
		public string Governate { get; set; } = string.Empty;

		[Required]
		[Display(Name = "المدينة")]
		public string City { get; set; } = string.Empty;

		[Required]
		[Display(Name = "عنوان العيادة")]
		public string ClinicAddress { get; set; } = string.Empty;

		[Required]
		[Display(Name = "رقم الهاتف")]
		public string PhoneNumber { get; set; } = string.Empty;

		[Required]
		[EmailAddress]
		[Display(Name = "البريد الإلكتروني")]
		public string Email { get; set; } = string.Empty;

		[ValidateNever]
		[Display(Name = "كلمة المرور")]
		public string Password { get; set; } = string.Empty; // PBKDF2 hash, never plaintext/default

		[Display(Name = "سنوات الخبرة")]
		public int YearsOfExperience { get; set; }

		[Display(Name = "الرسوم")]
		public decimal ConsultationFees { get; set; }

		[Required]
		[Display(Name = "نوع العمل")]
		public WorkType WorkType { get; set; }

		[Display(Name = "ساعات العمل")]
		public string WorkingHours { get; set; } = string.Empty;

		[Display(Name = "ملاحظات إضافية")]
		public string? Notes { get; set; }

		[Display(Name = "نشط")]
		public bool IsActive { get; set; } = true;

		[Display(Name = "تاريخ الإنشاء")]
		public DateTime CreatedDate { get; set; } = DateTime.Now;

		// Navigation properties
		public List<string> AvailableSpecialties { get; set; } = new List<string>();
		public List<string> AvailableGovernorates { get; set; } = new List<string>();
		public List<Clinic> Clinics { get; set; } = new List<Clinic>();

		// Helper methods
		public bool HasPrivateClinic()
		{
			return Clinics.Any(c => c.ClinicType == ClinicType.Private);
		}

		public bool HasGovernmentalClinic()
		{
			return Clinics.Any(c => c.ClinicType == ClinicType.Governmental);
		}

		public Clinic? GetPrivateClinic()
		{
			return Clinics.FirstOrDefault(c => c.ClinicType == ClinicType.Private);
		}

		public Clinic? GetGovernmentalClinic()
		{
			return Clinics.FirstOrDefault(c => c.ClinicType == ClinicType.Governmental);
		}

		public int GetTotalAppointments()
		{
			return Clinics.Sum(c => c.Appointments.Count);
		}

		public int GetTodaysAppointments()
		{
			var today = DateTime.Now.Date;
			return Clinics.Sum(c => c.Appointments.Count(a => a.AppointmentDate.Date == today && a.Status != AppointmentStatus.Cancelled));
		}

		public int GetUpcomingAppointments()
		{
			var now = DateTime.Now;
			return Clinics.Sum(c => c.Appointments.Count(a => a.AppointmentDate > now && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)));
		}
	}

	public enum WorkType
	{
		[Display(Name = "عيادة خاصة فقط")]
		ClinicOnly = 1,

		[Display(Name = "عيادة خاصة + تأمين")]
		ClinicAndInsurance = 2
	}

	public static class DoctorConstants
	{
		public static readonly List<string> Specialties = new List<string>
		{
			"الطب الباطني",
			"طب الأطفال",
			"طب النساء والولادة",
			"طب العيون",
			"طب الأسنان",
			"طب الجلدية",
			"طب القلب",
			"طب الأعصاب",
			"الطب النفسي",
			"طب العظام",
			"طب الأنف والأذن والحنجرة",
			"الجراحة العامة",
			"جراحة المسالك البولية",
			"طب الأشعة",
			"طب التخدير",
			"طب الطوارئ",
			"الطب الوقائي",
			"طب المختبرات",
			"طب الأورام",
			"الطب الرياضي"
		};

		public static readonly List<string> Governorates = new List<string>
		{
			"القاهرة",
			"الجيزة",
			"الإسكندرية",
			"الدقهلية",
			"الشرقية",
			"القليوبية",
			"كفر الشيخ",
			"الغربية",
			"المنوفية",
			"البحيرة",
			"الإسماعيلية",
			"بورسعيد",
			"السويس",
			"المنيا",
			"بني سويف",
			"الفيوم",
			"أسيوط",
			"سوهاج",
			"قنا",
			"الأقصر",
			"أسوان",
			"البحر الأحمر",
			"الوادي الجديد",
			"مطروح",
			"شمال سيناء",
			"جنوب سيناء"
		};
	}
}