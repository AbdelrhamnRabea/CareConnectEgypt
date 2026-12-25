using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class User
	{
		public enum Genders
		{
			Male, Female
		}

		public enum BloodTypes
		{
			Aplus, Aminus, Bplus, Bminus,
			Oplus, Ominus, ABplus, ABminus
		}

		// Primary Key
		public int Id { get; set; }

		// Personal Information
		public string FirstName { get; set; } = string.Empty;
		public string LastName { get; set; } = string.Empty;
		public int Age { get; set; }
		public Genders Gender { get; set; }

		// Medical Information
		public BloodTypes BloodType { get; set; }
		public int Height { get; set; }
		public int Weight { get; set; }
		public string? MedicinesList { get; set; }
		public string? DiseasesList { get; set; }
		public bool IsSmoking { get; set; }
		public List<string> Medicines { get; set; } = new List<string>();
		public List<string> Diseases { get; set; } = new List<string>();
		public string MedicalHistory { get; set; } = string.Empty;

		// Insurance Information
		[Display(Name = "هل لديك تأمين صحي؟")]
		public bool HasInsurance { get; set; } = false;

		[Display(Name = "نوع التأمين")]
		public string? InsuranceType { get; set; }

		[Display(Name = "رقم بوليصة التأمين")]
		public string? InsurancePolicyNumber { get; set; }

		[Display(Name = "اسم شركة التأمين")]
		public string? InsuranceCompany { get; set; }

		// Contact & Authentication
		public string Email { get; set; } = string.Empty;
		public string PhoneNumber { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;
		public string SSN { get; set; } = string.Empty;

		// Computed Properties
		public string FullName => $"{FirstName} {LastName}".Trim();

		// Location
		public string Governate { get; set; } = string.Empty;
		public string City { get; set; } = string.Empty;

		// System Properties
		public DateTime CreatedDate { get; set; } = DateTime.Now;
		public DateTime LastLoginDate { get; set; }
		public bool IsActive { get; set; } = true;

		// Patient or Admin
		public string Role { get; set; } = "Patient";
	}
}