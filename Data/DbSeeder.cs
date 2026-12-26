using CareConnectEgypt.Models;

namespace CareConnectEgypt.Data
{
    public static class DbSeeder
    {
        public static void Seed(CareConnectContext context)
        {
            context.Database.EnsureCreated();

            var hasUsers = context.Users.Any();
            var hasDoctors = context.Doctors.Any();
            var hasHospitals = context.Hospitals.Any();

            if (!hasUsers)
            {
                var users = new List<User>
                {
                    new User
                    {
                        FirstName = "Admin",
                        LastName = "System",
                        Age = 30,
                        Gender = User.Genders.Male,
                        BloodType = User.BloodTypes.Oplus,
                        Height = 175,
                        Weight = 75,
                        Email = "admin@careconnect.com",
                        Password = "Admin@123",
                        PhoneNumber = "01000000001",
                        SSN = "30001010000001",
                        Governate = "Cairo",
                        City = "Nasr City",
                        Role = "Admin",
                        IsActive = true,
                        CreatedDate = DateTime.Now,
                        MedicalHistory = "System administrator account"
                    },
                    new User
                    {
                        FirstName = "Ahmed",
                        LastName = "Mohamed",
                        Age = 35,
                        Gender = User.Genders.Male,
                        BloodType = User.BloodTypes.Aplus,
                        Height = 175,
                        Weight = 80,
                        IsSmoking = false,
                        MedicinesList = "Panadol,Vitamin D",
                        DiseasesList = "Hypertension",
                        MedicalHistory = "Hypertension follow up for 5 years",
                        Email = "patient@careconnect.com",
                        Password = "Patient@123",
                        PhoneNumber = "01012345678",
                        SSN = "29801011234567",
                        Governate = "Cairo",
                        City = "Heliopolis",
                        Role = "Patient",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new User
                    {
                        FirstName = "Fatma",
                        LastName = "Ali",
                        Age = 28,
                        Gender = User.Genders.Female,
                        BloodType = User.BloodTypes.Oplus,
                        Height = 165,
                        Weight = 60,
                        IsSmoking = false,
                        MedicinesList = "Iron,Vitamin C",
                        DiseasesList = "Anemia",
                        MedicalHistory = "Seasonal allergy",
                        Email = "fatma@careconnect.com",
                        Password = "Patient@123",
                        PhoneNumber = "01098765432",
                        SSN = "29505051234567",
                        Governate = "Alexandria",
                        City = "Smouha",
                        Role = "Patient",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new User
                    {
                        FirstName = "Mona",
                        LastName = "Hassan",
                        Age = 42,
                        Gender = User.Genders.Female,
                        BloodType = User.BloodTypes.Bplus,
                        Height = 160,
                        Weight = 70,
                        IsSmoking = false,
                        MedicinesList = "Metformin",
                        DiseasesList = "Diabetes",
                        MedicalHistory = "Type 2 diabetes",
                        Email = "mona@careconnect.com",
                        Password = "Patient@123",
                        PhoneNumber = "01122334455",
                        SSN = "28203031234567",
                        Governate = "Giza",
                        City = "Dokki",
                        Role = "Patient",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    }
                };
                context.Users.AddRange(users);
                context.SaveChanges();
            }

            if (!hasDoctors)
            {
                var doctors = new List<Doctor>
                {
                    new Doctor
                    {
                        FullName = "Dr. Ahmed Hassan",
                        Specialty = "Cardiology",
                        Governate = "Cairo",
                        City = "Nasr City",
                        ClinicAddress = "12 Abbas El Akkad St, Nasr City",
                        PhoneNumber = "01012345001",
                        Email = "dr.ahmed@careconnect.com",
                        Password = "Doctor@123",
                        YearsOfExperience = 15,
                        ConsultationFees = 300,
                        WorkType = WorkType.ClinicAndInsurance,
                        WorkingHours = "Sat-Thu: 5:00 PM - 10:00 PM",
                        Notes = "Cardiology consultant",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new Doctor
                    {
                        FullName = "Dr. Sara Ali",
                        Specialty = "Dermatology",
                        Governate = "Alexandria",
                        City = "Smouha",
                        ClinicAddress = "45 Fawzy Moaz St, Smouha",
                        PhoneNumber = "01012345002",
                        Email = "dr.sara@careconnect.com",
                        Password = "Doctor@123",
                        YearsOfExperience = 10,
                        ConsultationFees = 250,
                        WorkType = WorkType.ClinicAndInsurance,
                        WorkingHours = "Sat-Wed: 4:00 PM - 9:00 PM",
                        Notes = "Dermatology and laser specialist",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new Doctor
                    {
                        FullName = "Dr. Mohamed Ibrahim",
                        Specialty = "Orthopedics",
                        Governate = "Giza",
                        City = "6th of October",
                        ClinicAddress = "Central Axis, 6th of October",
                        PhoneNumber = "01012345003",
                        Email = "dr.mohamed@careconnect.com",
                        Password = "Doctor@123",
                        YearsOfExperience = 12,
                        ConsultationFees = 350,
                        WorkType = WorkType.ClinicOnly,
                        WorkingHours = "Sun-Thu: 6:00 PM - 10:00 PM",
                        Notes = "Orthopedics and sports injuries",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new Doctor
                    {
                        FullName = "Dr. Nour Khaled",
                        Specialty = "Pediatrics",
                        Governate = "Cairo",
                        City = "Maadi",
                        ClinicAddress = "9 Road 233, Maadi",
                        PhoneNumber = "01012345004",
                        Email = "dr.nour@careconnect.com",
                        Password = "Doctor@123",
                        YearsOfExperience = 8,
                        ConsultationFees = 200,
                        WorkType = WorkType.ClinicAndInsurance,
                        WorkingHours = "Sat-Thu: 2:00 PM - 8:00 PM",
                        Notes = "Pediatrics and newborn care",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    }
                };
                context.Doctors.AddRange(doctors);
                context.SaveChanges();

                var clinics = doctors.Select(d => new Clinic
                {
                    ClinicType = ClinicType.Private,
                    Name = $"Clinic - {d.FullName}",
                    Address = d.ClinicAddress,
                    Governorate = d.Governate,
                    City = d.City,
                    PhoneNumber = d.PhoneNumber,
                    ConsultationFees = d.ConsultationFees,
                    WorkingHours = d.WorkingHours,
                    PhotoUrl = "/img/clinic_default.png",
                    IsActive = d.IsActive,
                    DoctorId = d.Id,
                    CreatedDate = DateTime.Now,
                    Notes = d.Notes
                }).ToList();

                context.Clinics.AddRange(clinics);
                context.SaveChanges();
            }
            else
            {
                // Ensure every doctor has at least one clinic
                var doctors = context.Doctors.ToList();
                foreach (var d in doctors)
                {
                    var hasClinic = context.Clinics.Any(c => c.DoctorId == d.Id);
                    if (!hasClinic)
                    {
                        context.Clinics.Add(new Clinic
                        {
                            ClinicType = ClinicType.Private,
                            Name = $"Clinic - {d.FullName}",
                            Address = d.ClinicAddress,
                            Governorate = d.Governate,
                            City = d.City,
                            PhoneNumber = d.PhoneNumber,
                            ConsultationFees = d.ConsultationFees,
                            WorkingHours = d.WorkingHours,
                            PhotoUrl = "/img/clinic_default.png",
                            IsActive = d.IsActive,
                            DoctorId = d.Id,
                            CreatedDate = DateTime.Now,
                            Notes = d.Notes
                        });
                    }
                }
                context.SaveChanges();
            }

            if (!hasHospitals)
            {
                context.Hospitals.AddRange(new List<Hospital>
                {
                    new Hospital
                    {
                        Name = "Quesna Central Hospital",
                        HospitalType = HospitalType.Public,
                        Address = "El Qanater St, Quesna, Menoufia",
                        Governorate = "Menoufia",
                        Center = "Quesna",
                        Specialties = "Pediatrics, General Surgery, Internal Medicine, Emergency",
                        PhoneNumber = "048-1234567",
                        WorkingHours = "24/7",
                        ImageUrl = "/img/Quesna.jpg",
                        GoogleMapsUrl = "https://maps.app.goo.gl/3RVnfLLFMSvgE5TD7",
                        Description = "Public hospital serving Quesna and surrounding areas.",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new Hospital
                    {
                        Name = "El Araby Hospital",
                        HospitalType = HospitalType.Private,
                        Address = "Abdel Mohsen El Abbasi St, Quesna, Menoufia",
                        Governorate = "Menoufia",
                        Center = "Quesna",
                        Specialties = "Pediatrics, Internal Medicine, Orthopedics",
                        PhoneNumber = "048-7654321",
                        WorkingHours = "24/7",
                        ImageUrl = "/img/elaraby.webp",
                        GoogleMapsUrl = "https://maps.app.goo.gl/qwKuxsGotaRTUXS89",
                        Description = "Private hospital with advanced medical services.",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    },
                    new Hospital
                    {
                        Name = "Shebin El Kom Teaching Hospital",
                        HospitalType = HospitalType.Public,
                        Address = "Gamal Abdel Nasser St, Shebin El Kom, Menoufia",
                        Governorate = "Menoufia",
                        Center = "Shebin El Kom",
                        Specialties = "Surgery, Internal Medicine, Pediatrics, Ophthalmology, ENT",
                        PhoneNumber = "048-2222222",
                        WorkingHours = "24/7",
                        ImageUrl = "/img/hospital_default.png",
                        Description = "Teaching hospital providing specialized care.",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    }
                });
                context.SaveChanges();
            }

            if (!context.ForumPosts.Any())
            {
                var admin = context.Users.FirstOrDefault(u => u.Role == "Admin");
                var patient = context.Users.FirstOrDefault(u => u.Role == "Patient");
                if (admin != null && patient != null)
                {
                    context.ForumPosts.AddRange(new List<ForumPost>
                    {
                        new ForumPost
                        {
                            Content = "Welcome to CareConnect Egypt! Share your health questions and experiences respectfully.",
                            CreatedAt = DateTime.Now.AddHours(-5),
                            UserId = admin.Id,
                            UserName = admin.FullName
                        },
                        new ForumPost
                        {
                            Content = "Does anyone recommend a good dermatologist in Alexandria?",
                            CreatedAt = DateTime.Now.AddHours(-2),
                            UserId = patient.Id,
                            UserName = patient.FullName
                        }
                    });
                    context.SaveChanges();
                }
            }
        }
    }
}
