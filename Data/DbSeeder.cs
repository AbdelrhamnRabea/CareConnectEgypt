using CareConnectEgypt.Models;
using CareConnectEgypt.Services;

namespace CareConnectEgypt.Data
{
    public static class DbSeeder
    {
        public static void Seed(CareConnectContext context)
        {
            context.Database.EnsureCreated();
            NationalDbSeeder.EnsureNationalSchema(context);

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
                        Password = CredentialSecurity.HashPassword("Admin@123"),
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
                        Password = CredentialSecurity.HashPassword("Patient@123"),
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
                        Password = CredentialSecurity.HashPassword("Patient@123"),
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
                        Password = CredentialSecurity.HashPassword("Patient@123"),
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
                        Password = CredentialSecurity.HashPassword("Doctor@123"),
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
                        Password = CredentialSecurity.HashPassword("Doctor@123"),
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
                        Password = CredentialSecurity.HashPassword("Doctor@123"),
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
                        Password = CredentialSecurity.HashPassword("Doctor@123"),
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

            // Governmental clinics so the public/governmental clinic listings are populated
            if (!context.Clinics.Any(c => c.ClinicType == ClinicType.Governmental))
            {
                var nour = context.Doctors.FirstOrDefault(d => d.Email == "dr.nour@careconnect.com");
                var sara = context.Doctors.FirstOrDefault(d => d.Email == "dr.sara@careconnect.com");
                var governmentalClinics = new List<Clinic>();
                if (nour != null)
                {
                    governmentalClinics.Add(new Clinic
                    {
                        ClinicType = ClinicType.Governmental,
                        Name = "Governmental Pediatrics Clinic - Quesna Central Hospital",
                        Address = "El Qanater St, Quesna, Menoufia",
                        Governorate = "Menoufia",
                        City = "Quesna",
                        PhoneNumber = "048-1234567",
                        ConsultationFees = 80,
                        WorkingHours = "Sat-Thu: 9:00 AM - 2:00 PM",
                        PhotoUrl = "/img/hospital_default.png",
                        IsActive = true,
                        DoctorId = nour.Id,
                        CreatedDate = DateTime.Now,
                        Notes = "Governmental pediatric consultations"
                    });
                }
                if (sara != null)
                {
                    governmentalClinics.Add(new Clinic
                    {
                        ClinicType = ClinicType.Governmental,
                        Name = "Governmental Dermatology Clinic - Shebin El Kom Teaching Hospital",
                        Address = "Gamal Abdel Nasser St, Shebin El Kom, Menoufia",
                        Governorate = "Menoufia",
                        City = "Shebin El Kom",
                        PhoneNumber = "048-2222222",
                        ConsultationFees = 80,
                        WorkingHours = "Sun-Thu: 9:00 AM - 2:00 PM",
                        PhotoUrl = "/img/hospital_default.png",
                        IsActive = true,
                        DoctorId = sara.Id,
                        CreatedDate = DateTime.Now,
                        Notes = "Governmental dermatology consultations"
                    });
                }
                if (governmentalClinics.Any())
                {
                    context.Clinics.AddRange(governmentalClinics);
                    context.SaveChanges();
                }
            }

            if (!context.Appointments.Any())
            {
                var ahmed = context.Users.FirstOrDefault(u => u.Email == "patient@careconnect.com");
                var fatma = context.Users.FirstOrDefault(u => u.Email == "fatma@careconnect.com");
                var mona = context.Users.FirstOrDefault(u => u.Email == "mona@careconnect.com");
                var clinic1 = context.Clinics.FirstOrDefault(c => c.Doctor != null && c.Doctor.Email == "dr.ahmed@careconnect.com" && c.ClinicType == ClinicType.Private);
                var clinic2 = context.Clinics.FirstOrDefault(c => c.Doctor != null && c.Doctor.Email == "dr.sara@careconnect.com" && c.ClinicType == ClinicType.Private);
                var clinic3 = context.Clinics.FirstOrDefault(c => c.Doctor != null && c.Doctor.Email == "dr.mohamed@careconnect.com" && c.ClinicType == ClinicType.Private);
                var clinic4 = context.Clinics.FirstOrDefault(c => c.Doctor != null && c.Doctor.Email == "dr.nour@careconnect.com" && c.ClinicType == ClinicType.Private);

                var appointments = new List<Appointment>();
                if (ahmed != null && clinic1 != null)
                {
                    appointments.Add(new Appointment { PatientId = ahmed.Id, ClinicId = clinic1.Id, AppointmentDate = DateTime.Now.AddDays(-6).Date.AddHours(18), Status = AppointmentStatus.Completed, PatientNotes = "فحص ضغط الدم ومتابعة", IsEmergency = false, CreatedDate = DateTime.Now.AddDays(-8), LastUpdated = DateTime.Now.AddDays(-6) });
                    appointments.Add(new Appointment { PatientId = ahmed.Id, ClinicId = clinic1.Id, AppointmentDate = DateTime.Now.AddDays(3).Date.AddHours(19), Status = AppointmentStatus.Confirmed, PatientNotes = "متابعة دورية", IsEmergency = false, CreatedDate = DateTime.Now.AddDays(-1), LastUpdated = DateTime.Now.AddDays(-1) });
                    appointments.Add(new Appointment { PatientId = ahmed.Id, ClinicId = clinic4?.Id ?? clinic1.Id, AppointmentDate = DateTime.Now.AddDays(1).Date.AddHours(16), Status = AppointmentStatus.Confirmed, PatientNotes = "فحص دوري للطفل", IsEmergency = false, CreatedDate = DateTime.Now.AddDays(-2), LastUpdated = DateTime.Now.AddDays(-2) });
                }
                if (fatma != null && clinic2 != null)
                {
                    appointments.Add(new Appointment { PatientId = fatma.Id, ClinicId = clinic2.Id, AppointmentDate = DateTime.Now.AddDays(-8).Date.AddHours(17), Status = AppointmentStatus.Completed, PatientNotes = "استشارة جلدية", IsEmergency = false, CreatedDate = DateTime.Now.AddDays(-10), LastUpdated = DateTime.Now.AddDays(-8) });
                    appointments.Add(new Appointment { PatientId = fatma.Id, ClinicId = clinic2.Id, AppointmentDate = DateTime.Now.AddDays(4).Date.AddHours(18), Status = AppointmentStatus.Pending, PatientNotes = "متابعة الحساسية", IsEmergency = false, CreatedDate = DateTime.Now, LastUpdated = DateTime.Now });
                }
                if (mona != null && clinic3 != null)
                {
                    appointments.Add(new Appointment { PatientId = mona.Id, ClinicId = clinic3.Id, AppointmentDate = DateTime.Now.AddDays(2).Date.AddHours(20), Status = AppointmentStatus.Pending, PatientNotes = "ألم بسيط في الركبة", IsEmergency = false, CreatedDate = DateTime.Now, LastUpdated = DateTime.Now });
                }
                if (mona != null && clinic4 != null)
                {
                    appointments.Add(new Appointment { PatientId = mona.Id, ClinicId = clinic4.Id, AppointmentDate = DateTime.Now.AddDays(-4).Date.AddHours(15), Status = AppointmentStatus.Completed, PatientNotes = "متابعة السكري", IsEmergency = false, CreatedDate = DateTime.Now.AddDays(-6), LastUpdated = DateTime.Now.AddDays(-4) });
                }

                if (appointments.Any())
                {
                    context.Appointments.AddRange(appointments);
                    context.SaveChanges();

                    var completed = appointments.Where(a => a.Status == AppointmentStatus.Completed).ToList();
                    var demoReviews = new List<Review>();
                    if (completed.Count > 0 && ahmed != null)
                        demoReviews.Add(new Review { UserId = ahmed.Id, ClinicId = completed[0].ClinicId, AppointmentId = completed[0].Id, Rating = 5, Comment = "الطبيب ممتاز والعيادة منظمة جداً، شرح الحالة بوضوح.", ReviewDate = DateTime.Now.AddDays(-5), UpdatedDate = DateTime.Now.AddDays(-5), HelpfulCount = 3 });
                    if (completed.Count > 1 && fatma != null)
                        demoReviews.Add(new Review { UserId = fatma.Id, ClinicId = completed[1].ClinicId, AppointmentId = completed[1].Id, Rating = 5, Comment = "تعامل راقي وموعد دقيق، أنصح بها.", ReviewDate = DateTime.Now.AddDays(-7), UpdatedDate = DateTime.Now.AddDays(-7), HelpfulCount = 2 });
                    if (completed.Count > 2 && mona != null)
                        demoReviews.Add(new Review { UserId = mona.Id, ClinicId = completed[2].ClinicId, AppointmentId = completed[2].Id, Rating = 4, Comment = "خدمة جيدة وانتظار قصير، أتمنى توفر مواعيد أكثر.", ReviewDate = DateTime.Now.AddDays(-3), UpdatedDate = DateTime.Now.AddDays(-3), HelpfulCount = 1 });
                    if (demoReviews.Any())
                    {
                        context.Reviews.AddRange(demoReviews);
                        context.SaveChanges();
                        foreach (var group in demoReviews.GroupBy(r => r.ClinicId))
                        {
                            var clinic = context.Clinics.FirstOrDefault(c => c.Id == group.Key);
                            if (clinic != null)
                            {
                                clinic.ReviewCount = group.Count();
                                clinic.AverageRating = group.Average(r => r.Rating);
                            }
                        }
                        context.SaveChanges();
                    }
                }
            }

            if (!context.HospitalAppointments.Any())
            {
                var ahmed = context.Users.FirstOrDefault(u => u.Email == "patient@careconnect.com");
                var fatma = context.Users.FirstOrDefault(u => u.Email == "fatma@careconnect.com");
                var mona = context.Users.FirstOrDefault(u => u.Email == "mona@careconnect.com");
                var h1 = context.Hospitals.FirstOrDefault(h => h.Name == "Quesna Central Hospital");
                var h2 = context.Hospitals.FirstOrDefault(h => h.Name == "El Araby Hospital");
                var h3 = context.Hospitals.FirstOrDefault(h => h.Name == "Shebin El Kom Teaching Hospital");
                var hospitalAppointments = new List<HospitalAppointment>();
                if (fatma != null && h1 != null)
                    hospitalAppointments.Add(new HospitalAppointment { HospitalId = h1.Id, PatientId = fatma.Id, Specialty = "Pediatrics", AppointmentDate = DateTime.Now.AddDays(3).Date.AddHours(10), PatientNotes = "فحص دوري للطفل", IsEmergency = false, Status = AppointmentStatus.Pending, CreatedDate = DateTime.Now, LastUpdated = DateTime.Now });
                if (mona != null && h2 != null)
                    hospitalAppointments.Add(new HospitalAppointment { HospitalId = h2.Id, PatientId = mona.Id, Specialty = "Internal Medicine", AppointmentDate = DateTime.Now.AddDays(4).Date.AddHours(12).AddMinutes(30), PatientNotes = "استشارة متابعة", IsEmergency = false, Status = AppointmentStatus.Confirmed, CreatedDate = DateTime.Now.AddDays(-1), LastUpdated = DateTime.Now.AddDays(-1) });
                if (ahmed != null && h3 != null)
                    hospitalAppointments.Add(new HospitalAppointment { HospitalId = h3.Id, PatientId = ahmed.Id, Specialty = "Emergency", AppointmentDate = DateTime.Now.AddDays(1).Date.AddHours(9).AddMinutes(15), PatientNotes = "حالة طارئة", IsEmergency = true, Status = AppointmentStatus.Confirmed, CreatedDate = DateTime.Now, LastUpdated = DateTime.Now });
                if (hospitalAppointments.Any())
                {
                    context.HospitalAppointments.AddRange(hospitalAppointments);
                    context.SaveChanges();
                }
            }

            if (!context.InsuranceRequests.Any())
            {
                var ahmed = context.Users.FirstOrDefault(u => u.Email == "patient@careconnect.com");
                var fatma = context.Users.FirstOrDefault(u => u.Email == "fatma@careconnect.com");
                var sara = context.Doctors.FirstOrDefault(d => d.Email == "dr.sara@careconnect.com");
                var requests = new List<InsuranceRequest>();
                if (ahmed != null)
                {
                    requests.Add(new InsuranceRequest
                    {
                        UserId = ahmed.Id, UserName = ahmed.FullName, UserSSN = ahmed.SSN,
                        UserGovernate = ahmed.Governate, UserCity = ahmed.City,
                        UserEmail = ahmed.Email, UserPhone = ahmed.PhoneNumber,
                        MedicalHistory = "ارتفاع ضغط الدم", RequestedDiseases = "Hypertension",
                        RequestedMedicines = "Panadol, Vitamin D", RequestedSpecialty = "Cardiology",
                        PreferredGovernate = "Cairo", PreferredCity = "Heliopolis",
                        UserNotes = "أحتاج موعد قريب لمراجعة ضغط الدم",
                        Status = InsuranceRequest.RequestStatuses.Pending,
                        RequestDate = DateTime.Now.AddDays(-1)
                    });
                    requests.Add(new InsuranceRequest
                    {
                        UserId = ahmed.Id, UserName = ahmed.FullName, UserSSN = ahmed.SSN,
                        UserGovernate = ahmed.Governate, UserCity = ahmed.City,
                        UserEmail = ahmed.Email, UserPhone = ahmed.PhoneNumber,
                        MedicalHistory = "لا توجد أمراض مزمنة", RequestedDiseases = "Seasonal flu",
                        RequestedMedicines = "Paracetamol", RequestedSpecialty = "Pediatrics",
                        PreferredGovernate = "Cairo", PreferredCity = "Maadi",
                        UserNotes = "استشارة للطفل",
                        Status = InsuranceRequest.RequestStatuses.UnderReview,
                        RequestDate = DateTime.Now.AddDays(-2)
                    });
                }
                if (fatma != null && sara != null)
                {
                    requests.Add(new InsuranceRequest
                    {
                        UserId = fatma.Id, UserName = fatma.FullName, UserSSN = fatma.SSN,
                        UserGovernate = fatma.Governate, UserCity = fatma.City,
                        UserEmail = fatma.Email, UserPhone = fatma.PhoneNumber,
                        MedicalHistory = "حساسية جلدية", RequestedDiseases = "Allergy",
                        RequestedMedicines = "Iron, Vitamin C", RequestedSpecialty = "Dermatology",
                        PreferredGovernate = "Alexandria", PreferredCity = "Smouha",
                        UserNotes = "متابعة الحساسية",
                        Status = InsuranceRequest.RequestStatuses.Accepted,
                        RequestDate = DateTime.Now.AddDays(-4),
                        RespondingDoctorId = sara.Id, DoctorName = sara.FullName,
                        ResponseDate = DateTime.Now.AddDays(-3),
                        ResponseMessage = "تم قبول الطلب، الموعد مناسب",
                        AppointmentDate = DateTime.Now.AddDays(2).Date.AddHours(17),
                        Fees = 250, ClinicLocation = sara.ClinicAddress,
                        DoctorResponse = "Accepted"
                    });
                }
                if (requests.Any())
                {
                    context.InsuranceRequests.AddRange(requests);
                    context.SaveChanges();
                }
            }

            if (!context.ForumPosts.Any())
            {
                var admin = context.Users.FirstOrDefault(u => u.Role == "Admin");
                var ahmed = context.Users.FirstOrDefault(u => u.Email == "patient@careconnect.com");
                var fatma = context.Users.FirstOrDefault(u => u.Email == "fatma@careconnect.com");
                if (admin != null && ahmed != null && fatma != null)
                {
                    var welcome = new ForumPost
                    {
                        Title = "مرحباً بكم في CareConnect Egypt",
                        Content = "مرحباً بكم في مجتمع CareConnect Egypt! شاركوا أسئلتكم وخبراتكم الصحية باحترام، ويرجى عدم نشر البيانات الشخصية أو المعلومات الطبية الحساسة.",
                        CreatedAt = DateTime.Now.AddDays(-5),
                        UserId = admin.Id,
                        UserName = admin.FullName,
                        LikesCount = 4
                    };
                    var cold = new ForumPost
                    {
                        Title = "نصائح للوقاية من نزلات البرد",
                        Content = "ما هي أفضل الطرق للوقاية من نزلات البرد في فصل الشتاء؟ وهل يساعد فيتامين C على الوقاية حقاً؟",
                        CreatedAt = DateTime.Now.AddDays(-3),
                        UserId = ahmed.Id,
                        UserName = ahmed.FullName,
                        LikesCount = 2
                    };
                    var derm = new ForumPost
                    {
                        Title = "استشارة حول أخصائية جلدية بالإسكندرية",
                        Content = "هل تنصحون بأخصائية جلدية جيدة في منطقة Smouha بالإسكندرية؟ أبحث عن طبيبة متخصصة في علاج الحساسية الجلدية.",
                        CreatedAt = DateTime.Now.AddDays(-1),
                        UserId = fatma.Id,
                        UserName = fatma.FullName,
                        LikesCount = 1
                    };
                    context.ForumPosts.AddRange(welcome, cold, derm);
                    context.SaveChanges();
                    context.Comments.AddRange(
                        new Comment { PostId = cold.Id, UserId = fatma.Id, UserName = fatma.FullName, Content = "الغسل المنتظم لليدين والنوم الكافي أهم خطوات الوقاية، مع استشارة الطبيب قبل أي مكملات.", CreatedAt = DateTime.Now.AddDays(-2) },
                        new Comment { PostId = cold.Id, UserId = admin.Id, UserName = admin.FullName, Content = "ينصح بارتداء الكمامة في الأماكن المزدحمة وشرب السوائل الدافئة بانتظام.", CreatedAt = DateTime.Now.AddDays(-2).AddHours(1) },
                        new Comment { PostId = derm.Id, UserId = ahmed.Id, UserName = ahmed.FullName, Content = "جرّبت د. سارة علي في Smouha وتعاملها كان ممتازاً، أنصح بها.", CreatedAt = DateTime.Now.AddHours(-12) }
                    );
                    context.SaveChanges();
                }
            }
            // Demo staff accounts (pharmacy / courier / oversight). Seeded only
            // from DbSeeder, which itself only runs when demo seeding is on.
            SeedDemoStaff(context);

            // National module last so protocols/beneficiaries link to the
            // seeded doctors and patient account.
            NationalDbSeeder.SeedNationalModule(context);
        }

        private static void SeedDemoStaff(CareConnectContext context)
        {
            var staff = new[]
            {
                new User { FirstName = "Pharmacy", LastName = "Demo", Age = 32, Gender = User.Genders.Female,
                    BloodType = User.BloodTypes.Oplus, Height = 165, Weight = 62,
                    Email = "pharmacy@careconnect.com", Password = CredentialSecurity.HashPassword("Pharmacy@123"),
                    PhoneNumber = "01000000002", SSN = "30001010000002",
                    Governate = "Cairo", City = "Nasr City", Role = "Pharmacy",
                    IsActive = true, CreatedDate = DateTime.Now, MedicalHistory = "Demo pharmacy account" },
                new User { FirstName = "Courier", LastName = "Demo", Age = 29, Gender = User.Genders.Male,
                    BloodType = User.BloodTypes.Aplus, Height = 178, Weight = 76,
                    Email = "courier@careconnect.com", Password = CredentialSecurity.HashPassword("Courier@123"),
                    PhoneNumber = "01000000003", SSN = "30001010000003",
                    Governate = "Cairo", City = "Nasr City", Role = "Courier",
                    IsActive = true, CreatedDate = DateTime.Now, MedicalHistory = "Demo courier account" },
                new User { FirstName = "Oversight", LastName = "Demo", Age = 40, Gender = User.Genders.Female,
                    BloodType = User.BloodTypes.Bplus, Height = 168, Weight = 68,
                    Email = "oversight@careconnect.com", Password = CredentialSecurity.HashPassword("Oversight@123"),
                    PhoneNumber = "01000000004", SSN = "30001010000004",
                    Governate = "Cairo", City = "Nasr City", Role = "Oversight",
                    IsActive = true, CreatedDate = DateTime.Now, MedicalHistory = "Demo oversight account" },
            };
            foreach (var member in staff)
            {
                if (!context.Users.Any(u => u.Email == member.Email))
                    context.Users.Add(member);
            }
            context.SaveChanges();
        }
    }
}
