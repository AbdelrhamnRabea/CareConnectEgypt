using CareConnectEgypt.Models;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Data
{
	public class CareConnectContext : DbContext
	{
		public CareConnectContext(DbContextOptions<CareConnectContext> options) : base(options)
		{
		}

		public DbSet<User> Users => Set<User>();
		public DbSet<Doctor> Doctors => Set<Doctor>();
		public DbSet<Clinic> Clinics => Set<Clinic>();
		public DbSet<Appointment> Appointments => Set<Appointment>();
		public DbSet<Hospital> Hospitals => Set<Hospital>();
		public DbSet<HospitalAppointment> HospitalAppointments => Set<HospitalAppointment>();
		public DbSet<InsuranceRequest> InsuranceRequests => Set<InsuranceRequest>();
		public DbSet<Review> Reviews => Set<Review>();
		public DbSet<ForumPost> ForumPosts => Set<ForumPost>();
		public DbSet<Comment> Comments => Set<Comment>();

		// National identity & chronic-care refill module
		public DbSet<Beneficiary> Beneficiaries => Set<Beneficiary>();
		public DbSet<GuardianContact> GuardianContacts => Set<GuardianContact>();
		public DbSet<TreatmentProtocol> TreatmentProtocols => Set<TreatmentProtocol>();
		public DbSet<RefillRequest> RefillRequests => Set<RefillRequest>();
		public DbSet<ClinicSlotBooking> ClinicSlotBookings => Set<ClinicSlotBooking>();
		public DbSet<MedicalDocument> MedicalDocuments => Set<MedicalDocument>();
		public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
		public DbSet<InstitutionRequirement> InstitutionRequirements => Set<InstitutionRequirement>();

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<User>().Ignore(u => u.Medicines);
			modelBuilder.Entity<User>().Ignore(u => u.Diseases);
			modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
			modelBuilder.Entity<User>().HasIndex(u => u.SSN).IsUnique();

			modelBuilder.Entity<Doctor>().Ignore(d => d.AvailableSpecialties);
			modelBuilder.Entity<Doctor>().Ignore(d => d.AvailableGovernorates);
			modelBuilder.Entity<Doctor>().HasIndex(d => d.Email).IsUnique();

			modelBuilder.Entity<Clinic>()
				.HasOne(c => c.Doctor)
				.WithMany(d => d.Clinics)
				.HasForeignKey(c => c.DoctorId)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<Appointment>()
				.HasOne(a => a.Patient)
				.WithMany()
				.HasForeignKey(a => a.PatientId)
				.OnDelete(DeleteBehavior.Restrict);

			modelBuilder.Entity<Appointment>()
				.HasOne(a => a.Clinic)
				.WithMany(c => c.Appointments)
				.HasForeignKey(a => a.ClinicId)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<Review>()
				.HasOne(r => r.User)
				.WithMany()
				.HasForeignKey(r => r.UserId)
				.OnDelete(DeleteBehavior.Restrict);

			modelBuilder.Entity<Review>()
				.HasOne(r => r.Clinic)
				.WithMany(c => c.Reviews)
				.HasForeignKey(r => r.ClinicId)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<Review>()
				.HasOne(r => r.Appointment)
				.WithOne(a => a.Review)
				.HasForeignKey<Review>(r => r.AppointmentId)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<Hospital>().Ignore(h => h.Reviews);

			modelBuilder.Entity<HospitalAppointment>()
				.HasOne(a => a.Hospital)
				.WithMany()
				.HasForeignKey(a => a.HospitalId)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<HospitalAppointment>()
				.HasOne(a => a.Patient)
				.WithMany()
				.HasForeignKey(a => a.PatientId)
				.OnDelete(DeleteBehavior.Restrict);

			modelBuilder.Entity<ForumPost>().Ignore(p => p.LikedByCurrentUser);
			modelBuilder.Entity<ForumPost>()
				.HasMany(p => p.Comments)
				.WithOne()
				.HasForeignKey(c => c.PostId)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<Beneficiary>().HasIndex(b => b.SSN).IsUnique();
			modelBuilder.Entity<GuardianContact>()
				.HasOne(g => g.Beneficiary)
				.WithMany()
				.HasForeignKey(g => g.BeneficiaryId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<TreatmentProtocol>()
				.HasOne(p => p.Beneficiary)
				.WithMany()
				.HasForeignKey(p => p.BeneficiaryId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<RefillRequest>().HasIndex(r => r.ReferenceCode).IsUnique();
			modelBuilder.Entity<RefillRequest>()
				.HasOne(r => r.Beneficiary)
				.WithMany()
				.HasForeignKey(r => r.BeneficiaryId)
				.OnDelete(DeleteBehavior.Restrict);
			modelBuilder.Entity<ClinicSlotBooking>()
				.HasOne(b => b.Beneficiary)
				.WithMany()
				.HasForeignKey(b => b.BeneficiaryId)
				.OnDelete(DeleteBehavior.Restrict);
			modelBuilder.Entity<MedicalDocument>()
				.HasOne(d => d.Beneficiary)
				.WithMany()
				.HasForeignKey(d => d.BeneficiaryId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<AuditEvent>().HasIndex(a => a.Timestamp);
		}
	}
}
