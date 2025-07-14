using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class InsuranceRequest
	{
		public int Id { get; set; }

		// User Information
		public int UserId { get; set; }
		public string UserName { get; set; } = string.Empty;
		public string UserSSN { get; set; } = string.Empty;
		public string UserGovernate { get; set; } = string.Empty;
		public string UserCity { get; set; } = string.Empty;
		public string UserEmail { get; set; } = string.Empty;
		public string UserPhone { get; set; } = string.Empty;
		public string MedicalHistory { get; set; } = string.Empty;
		public string RequestedDiseases { get; set; } = string.Empty;

		// Request Information
		public string RequestedMedicines { get; set; } = string.Empty;
		public string RequestedSpecialty { get; set; } = string.Empty; // New field
		public string PreferredGovernate { get; set; } = string.Empty; // New field
		public string PreferredCity { get; set; } = string.Empty; // New field
		public string UserNotes { get; set; } = string.Empty;

		// File attachments
		public string? BirthCertificateUrl { get; set; }
		public string? PrescriptionUrl { get; set; }

		// Request Status
		public RequestStatuses Status { get; set; }
		public DateTime RequestDate { get; set; }

		// Doctor Response
		public int? RespondingDoctorId { get; set; }
		public string? DoctorName { get; set; }
		public DateTime? ResponseDate { get; set; }
		public string? ResponseMessage { get; set; }
		public string? ModificationRequests { get; set; }

		// Acceptance Details
		public DateTime? AppointmentDate { get; set; }
		public decimal? Fees { get; set; }
		public string? ClinicLocation { get; set; }

		// Additional doctor response property (for backward compatibility)
		public string? DoctorResponse { get; set; }

		public enum RequestStatuses
		{
			Pending = 1,
			UnderReview = 2,
			Accepted = 3,
			Rejected = 4,
			NeedsModification = 5
		}
	}
}