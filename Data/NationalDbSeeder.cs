using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Data
{
    public static class NationalDbSeeder
    {
        /// <summary>
        /// уже существующей БД (EnsureCreated не добавляет новые таблицы للـ DB القائم).
        /// </summary>
        public static void EnsureNationalSchema(CareConnectContext context)
        {
            string[] tables =
            {
                @"CREATE TABLE IF NOT EXISTS ""Beneficiaries"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Beneficiaries"" PRIMARY KEY AUTOINCREMENT,
                    ""SSN"" TEXT NOT NULL, ""LawOfEntitlement"" TEXT NOT NULL, ""FullNameTriple"" TEXT NOT NULL,
                    ""HealthCardNumber"" TEXT NOT NULL, ""CardIssuingCenter"" TEXT NOT NULL, ""AssignedClinic"" TEXT NOT NULL,
                    ""Governorate"" TEXT NOT NULL, ""City"" TEXT NOT NULL, ""PhoneNumber"" TEXT NOT NULL,
                    ""LinkedUserId"" INTEGER NULL, ""IsDeceased"" INTEGER NOT NULL, ""DateOfDeath"" TEXT NULL,
                    ""IsActive"" INTEGER NOT NULL, ""CreatedDate"" TEXT NOT NULL,
                    ""EntitlementRight"" TEXT NOT NULL, ""MotherEntitlementRight"" TEXT NOT NULL);",
                @"CREATE TABLE IF NOT EXISTS ""GuardianContacts"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_GuardianContacts"" PRIMARY KEY AUTOINCREMENT,
                    ""BeneficiaryId"" INTEGER NOT NULL, ""FullName"" TEXT NOT NULL, ""SSN"" TEXT NOT NULL,
                    ""PhoneNumber"" TEXT NOT NULL, ""Relation"" TEXT NOT NULL, ""IsVerified"" INTEGER NOT NULL,
                    ""VerifiedAt"" TEXT NULL, ""CreatedDate"" TEXT NOT NULL,
                    CONSTRAINT ""FK_GuardianContacts_Beneficiaries_BeneficiaryId"" FOREIGN KEY (""BeneficiaryId"") REFERENCES ""Beneficiaries"" (""Id"") ON DELETE CASCADE);",
                @"CREATE TABLE IF NOT EXISTS ""TreatmentProtocols"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_TreatmentProtocols"" PRIMARY KEY AUTOINCREMENT,
                    ""BeneficiaryId"" INTEGER NOT NULL, ""DoctorId"" INTEGER NULL, ""DoctorName"" TEXT NOT NULL,
                    ""Diagnosis"" TEXT NOT NULL, ""Medicines"" TEXT NOT NULL, ""Dosage"" TEXT NOT NULL,
                    ""CycleDays"" INTEGER NOT NULL, ""MaxRefills"" INTEGER NOT NULL, ""RefillsUsed"" INTEGER NOT NULL,
                    ""LastExaminationDate"" TEXT NULL, ""NextExaminationDue"" TEXT NULL,
                    ""AllowRemoteRefill"" INTEGER NOT NULL, ""MonthlyQuota"" INTEGER NOT NULL,
                    ""DispensingPharmacy"" TEXT NOT NULL, ""Notes"" TEXT NOT NULL, ""IsActive"" INTEGER NOT NULL,
                    ""CreatedDate"" TEXT NOT NULL,
                    CONSTRAINT ""FK_TreatmentProtocols_Beneficiaries_BeneficiaryId"" FOREIGN KEY (""BeneficiaryId"") REFERENCES ""Beneficiaries"" (""Id"") ON DELETE CASCADE);",
                @"CREATE TABLE IF NOT EXISTS ""RefillRequests"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_RefillRequests"" PRIMARY KEY AUTOINCREMENT,
                    ""ReferenceCode"" TEXT NOT NULL, ""BeneficiaryId"" INTEGER NOT NULL, ""ProtocolId"" INTEGER NOT NULL,
                    ""DoctorId"" INTEGER NULL, ""GuardianId"" INTEGER NULL, ""RequestedBy"" TEXT NOT NULL,
                    ""RequesterPhone"" TEXT NOT NULL, ""DeliveryMethod"" TEXT NOT NULL, ""DeliveryAddress"" TEXT NOT NULL,
                    ""Carrier"" TEXT NOT NULL, ""TrackingNumber"" TEXT NOT NULL, ""Status"" TEXT NOT NULL,
                    ""RejectionReason"" TEXT NULL, ""BlockReason"" TEXT NULL, ""OtpCode"" TEXT NOT NULL,
                    ""OtpExpiresAt"" TEXT NULL, ""OtpAttempts"" INTEGER NOT NULL, ""IdentityConfirmed"" INTEGER NOT NULL,
                    ""ProofOfLifeMethod"" TEXT NOT NULL, ""DeliveryOtp"" TEXT NOT NULL, ""DeliveryOtpVerified"" INTEGER NOT NULL,
                    ""RecipientName"" TEXT NOT NULL, ""RecipientSSN"" TEXT NOT NULL, ""RecipientSignature"" TEXT NOT NULL,
                    ""DeliveredAt"" TEXT NULL, ""DeviceInfo"" TEXT NOT NULL, ""IpAddress"" TEXT NOT NULL,
                    ""DoctorDecisionNotes"" TEXT NOT NULL, ""DoctorDecisionDate"" TEXT NULL,
                    ""CreatedDate"" TEXT NOT NULL, ""UpdatedDate"" TEXT NOT NULL,
                    ""AssignedPharmacyUserId"" INTEGER NULL, ""AssignedCourierUserId"" INTEGER NULL,
                    ""SealCode"" TEXT NOT NULL DEFAULT '', ""PharmacyPreparedAt"" TEXT NULL,
                    ""CourierAcceptedAt"" TEXT NULL, ""OutForDeliveryAt"" TEXT NULL,
                    ""DeliveryOtpExpiresAt"" TEXT NULL, ""DeliveryOtpAttempts"" INTEGER NOT NULL DEFAULT 0,
                    ""DeliveryFailureReason"" TEXT NOT NULL DEFAULT '', ""DeliveryFailedAt"" TEXT NULL,
                    ""ReturnedAt"" TEXT NULL, ""SealMismatchCount"" INTEGER NOT NULL DEFAULT 0,
                    ""LastExceptionReason"" TEXT NOT NULL DEFAULT '', ""ExceptionAt"" TEXT NULL,
                    CONSTRAINT ""FK_RefillRequests_Beneficiaries_BeneficiaryId"" FOREIGN KEY (""BeneficiaryId"") REFERENCES ""Beneficiaries"" (""Id"") ON DELETE RESTRICT);",
                @"CREATE TABLE IF NOT EXISTS ""ClinicSlotBookings"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_ClinicSlotBookings"" PRIMARY KEY AUTOINCREMENT,
                    ""BookingCode"" TEXT NOT NULL, ""BeneficiaryId"" INTEGER NOT NULL, ""ClinicName"" TEXT NOT NULL,
                    ""Specialty"" TEXT NOT NULL, ""DoctorName"" TEXT NOT NULL, ""SlotDate"" TEXT NOT NULL,
                    ""Capacity"" INTEGER NOT NULL, ""BookedCount"" INTEGER NOT NULL, ""Status"" TEXT NOT NULL,
                    ""DeviceInfo"" TEXT NOT NULL, ""IpAddress"" TEXT NOT NULL, ""CreatedDate"" TEXT NOT NULL,
                    CONSTRAINT ""FK_ClinicSlotBookings_Beneficiaries_BeneficiaryId"" FOREIGN KEY (""BeneficiaryId"") REFERENCES ""Beneficiaries"" (""Id"") ON DELETE RESTRICT);",
                @"CREATE TABLE IF NOT EXISTS ""MedicalDocuments"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MedicalDocuments"" PRIMARY KEY AUTOINCREMENT,
                    ""BeneficiaryId"" INTEGER NOT NULL, ""DocumentType"" TEXT NOT NULL, ""Title"" TEXT NOT NULL,
                    ""Notes"" TEXT NOT NULL, ""FileUrl"" TEXT NULL, ""UploadedBy"" TEXT NOT NULL, ""CreatedDate"" TEXT NOT NULL,
                    CONSTRAINT ""FK_MedicalDocuments_Beneficiaries_BeneficiaryId"" FOREIGN KEY (""BeneficiaryId"") REFERENCES ""Beneficiaries"" (""Id"") ON DELETE CASCADE);",
                @"CREATE TABLE IF NOT EXISTS ""AuditEvents"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_AuditEvents"" PRIMARY KEY AUTOINCREMENT,
                    ""Timestamp"" TEXT NOT NULL, ""ActorType"" TEXT NOT NULL, ""ActorName"" TEXT NOT NULL,
                    ""Action"" TEXT NOT NULL, ""EntityType"" TEXT NOT NULL, ""EntityId"" TEXT NOT NULL,
                    ""Details"" TEXT NOT NULL, ""IpAddress"" TEXT NOT NULL, ""DeviceInfo"" TEXT NOT NULL,
                    ""PreviousHash"" TEXT NOT NULL, ""Hash"" TEXT NOT NULL);",
                @"CREATE TABLE IF NOT EXISTS ""InstitutionRequirements"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InstitutionRequirements"" PRIMARY KEY AUTOINCREMENT,
                    ""Institution"" TEXT NOT NULL, ""Requirement"" TEXT NOT NULL, ""WhyNeeded"" TEXT NOT NULL,
                    ""CurrentStatus"" TEXT NOT NULL, ""AdapterName"" TEXT NOT NULL, ""Phase"" TEXT NOT NULL,
                    ""SortOrder"" INTEGER NOT NULL);"
            };

            foreach (var sql in tables)
                context.Database.ExecuteSqlRaw(sql);

            EnsureRefillDeliveryColumns(context);
        }

        /// <summary>
        /// Idempotent upgrade for existing SQLite DBs: adds the delivery-chain
        /// columns to RefillRequests when missing (PRAGMA table_info check
        /// before ALTER TABLE) and migrates the legacy PharmacyPrepared stage.
        /// </summary>
        private static void EnsureRefillDeliveryColumns(CareConnectContext context)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var connection = context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            if (!wasOpen) connection.Open();
            try
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = "PRAGMA table_info(\"RefillRequests\");";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    existing.Add(reader.GetString(1));
            }
            finally
            {
                if (!wasOpen) connection.Close();
            }

            var columns = new (string Name, string Definition)[]
            {
                ("AssignedPharmacyUserId", "INTEGER NULL"),
                ("AssignedCourierUserId", "INTEGER NULL"),
                ("SealCode", "TEXT NOT NULL DEFAULT ''"),
                ("PharmacyPreparedAt", "TEXT NULL"),
                ("CourierAcceptedAt", "TEXT NULL"),
                ("OutForDeliveryAt", "TEXT NULL"),
                ("DeliveryOtpExpiresAt", "TEXT NULL"),
                ("DeliveryOtpAttempts", "INTEGER NOT NULL DEFAULT 0"),
                ("DeliveryFailureReason", "TEXT NOT NULL DEFAULT ''"),
                ("DeliveryFailedAt", "TEXT NULL"),
                ("ReturnedAt", "TEXT NULL"),
                ("SealMismatchCount", "INTEGER NOT NULL DEFAULT 0"),
                ("LastExceptionReason", "TEXT NOT NULL DEFAULT ''"),
                ("ExceptionAt", "TEXT NULL"),
            };
            foreach (var (name, definition) in columns)
            {
                if (!existing.Contains(name))
                {
                    // Column names/definitions come from the hard-coded list above, never user input.
#pragma warning disable EF1002
                    context.Database.ExecuteSqlRaw(
                        $"ALTER TABLE \"RefillRequests\" ADD COLUMN \"{name}\" {definition};");
#pragma warning restore EF1002
                }
            }

            // Legacy rows prepared before the seal chain existed.
            context.Database.ExecuteSqlRaw(
                "UPDATE \"RefillRequests\" SET \"SealCode\" = 'SEAL-LEGACY-' || \"Id\" " +
                "WHERE \"Status\" = 'PharmacyPrepared' AND (\"SealCode\" IS NULL OR \"SealCode\" = '');");
            context.Database.ExecuteSqlRaw(
                "UPDATE \"RefillRequests\" SET \"Status\" = 'PreparedSealed' WHERE \"Status\" = 'PharmacyPrepared';");
        }

        /// <summary>
        /// بيانات عرض وهمية واضحة (Demo) مطابقة لترتيب شاشات منظومة التأمين الصحي،
        /// بدون تعديل أي حساب أو باسورد موجود في النظام.
        /// </summary>
        public static void SeedNationalModule(CareConnectContext context)
        {
            EnsureNationalSchema(context);
            var audit = new AuditService(context);

            if (!context.InstitutionRequirements.Any())
            {
                context.InstitutionRequirements.AddRange(new List<InstitutionRequirement>
                {
                    new() { Institution = "الهيئة العامة للتأمين الصحي", Requirement = "واجهة استعلام عن المنتفع (الرقم القومي + قانون الانتفاع + الاسم الثلاثي) وجلب البطاقة العلاجية والعيادة التابعة والاستحقاق", WhyNeeded = "عشان المواطن ما يسجلش بياناته بنفسه، ونضمن إن الدواء يُصرف من العيادة/الصيدلية التابعة للبطاقة فقط", CurrentStatus = "جاهز كـ Adapter محاكى • محتاج تفعيل رسمي", AdapterName = "IHealthInsuranceAdapter", Phase = "المرحلة 1: Pilot", SortOrder = 1 },
                    new() { Institution = "السجل المدني / وزارة الداخلية", Requirement = "تحقق آلي من الحياة/الوفاة بالرقم القومي قبل كل صرف متكرر", WhyNeeded = "الضمانة الأساسية ضد صرف دواء مدعوم لمنتفع متوفى ومنعه من التداول في السوق السوداء", CurrentStatus = "جاهز كـ Adapter محاكى • محتاج قناة رسمية", AdapterName = "ICivilRegistryAdapter", Phase = "المرحلة 1: Pilot", SortOrder = 2 },
                    new() { Institution = "بوابة مصر الرقمية", Requirement = "تسجيل دخول موحّد (SSO) بالرقم القومي وOTP بدل الإيميل والباسورد", WhyNeeded = "هوية وطنية موثّقة لكل مواطن بدون إنشاء حسابات مكررة أو باسوردات ضعيفة", CurrentStatus = "جاهز للتوصيل • محتاج اعتماد تكامل", AdapterName = "IOAuth2IdentityProvider", Phase = "المرحلة 2: إقليمي", SortOrder = 3 },
                    new() { Institution = "وزارة الصحة / نقابة الصيادلة", Requirement = "اعتماد صرف البروتوكول المزمن دون حضور + ربط الصيدليات وترخيص الصرف والاحتفاظ بالسجل", WhyNeeded = "تقنين الصرف المتكرر وتحديد الأدوية المسموح بها والممنوع صرفها عن بُعد", CurrentStatus = "مطلوب قرار تنظيمي + ربط صيدليات", AdapterName = "IPharmacyNetworkAdapter", Phase = "المرحلة 1: Pilot", SortOrder = 4 },
                    new() { Institution = "شركات الشحن والتوصيل", Requirement = "API لإنشاء الشحنة وتتبّعها + إثبات استلام بـ OTP وتوقيع المستلم وصورة الاستلام", WhyNeeded = "إيصال الاستلام هو اللي بيقفل الصرف ويمنع إعادة البيع، مش مجرد «تم التسليم»", CurrentStatus = "جاهز كـ Adapter محاكى • محتاج عقد/API", AdapterName = "IShippingGateway", Phase = "المرحلة 1: Pilot", SortOrder = 5 },
                    new() { Institution = "مزوّد خدمات SMS / WhatsApp", Requirement = "بوابة مرخّصة لإرسال OTP للمواطن وولي الأمر وتذكيرات الكشف والصرف", WhyNeeded = "تأكيد ملكية الموبايل وإثبات الحياة الخفيف وتنبيهات قبل ميعاد البروتوكول", CurrentStatus = "جاهز كـ Adapter محاكى • محتاج بوابة مرخّصة", AdapterName = "ISmsGateway", Phase = "المرحلة 1: Pilot", SortOrder = 6 },
                    new() { Institution = "المعامل ومراكز الأشعة", Requirement = "استيراد التحاليل والنتائج بمعيار HL7 FHIR / DICOM بدل الرفع اليدوي", WhyNeeded = "يخلي الهيستوري الطبي مكتمل ويسمح للدكتور يقرر الصرف دون حضور بثقة", CurrentStatus = "مخطط • محتاج ربط معامل", AdapterName = "ILabResultsAdapter", Phase = "المرحلة 2: إقليمي", SortOrder = 7 },
                    new() { Institution = "جهات الرقابة / مركز البيانات الوطني", Requirement = "سجل تدقيق غير قابل للتعديل (WORM) + استضافة بيانات صحية داخل مصر + تقارير استهلاك الأدوية المدعومة", WhyNeeded = "مساءلة كاملة: مين صرف لمين وإمتى وبأي موافقة، ومتابعة استهلاك الدعم", CurrentStatus = "سلسلة Hash شغّالة داخل التطبيق • محتاج استضافة وطنية", AdapterName = "AuditService (Hash-Chained)", Phase = "المرحلة 2: إقليمي", SortOrder = 8 },
                    new() { Institution = "شركات الأدوية / مخزن التموين", Requirement = "تتبّع تسلسل علبة الدواء (GS1 Barcode) وربطها بطلب الصرف", WhyNeeded = "منع إعادة تعبئة أو بيع علب الدواء المدعوم في السوق السوداء", CurrentStatus = "مخطط • محتاج ربط سلسلة الإمداد", AdapterName = "IDrugSerializationAdapter", Phase = "المرحلة 3: وطني", SortOrder = 9 },
                    new() { Institution = "مزوّد قنوات USSD / IVR", Requirement = "قناة `*...#` ومكالمة صوتية للقرى اللي الإنترنت فيها ضعيف", WhyNeeded = "خدمة 120 مليون مواطن مش بس اللي معاه موبايل ذكي وإنترنت", CurrentStatus = "مخطط • محتاج ترخيص قناة", AdapterName = "IUssdNotificationAdapter", Phase = "المرحلة 3: وطني", SortOrder = 10 }
                });
                context.SaveChanges();
            }

            if (context.Beneficiaries.Any()) return;

            var ahmed = context.Doctors.FirstOrDefault(d => d.Email == "dr.ahmed@careconnect.com");
            var nour = context.Doctors.FirstOrDefault(d => d.Email == "dr.nour@careconnect.com");
            var patient = context.Users.FirstOrDefault(u => u.Email == "patient@careconnect.com");

            var b1 = new Beneficiary
            {
                SSN = "28503120123456", LawOfEntitlement = "معاشات", FullNameTriple = "هبة وليد الشاذلي",
                HealthCardNumber = "HIO-10023456", CardIssuingCenter = "مركز إصدار البطاقات العلاجية - القاهرة",
                AssignedClinic = "عيادة التأمين الصحي - مدينة نصر", Governorate = "القاهرة", City = "مدينة نصر",
                PhoneNumber = "01011112222", LinkedUserId = patient?.Id,
                EntitlementRight = "حق القانون: معاشات", MotherEntitlementRight = "حق الأم: غير مرتبط",
                IsActive = true, CreatedDate = DateTime.Now.AddDays(-120)
            };
            var b2 = new Beneficiary
            {
                SSN = "27806140124567", LawOfEntitlement = "موظفين", FullNameTriple = "محمد السيد عبد الرحمن",
                HealthCardNumber = "HIO-20034567", CardIssuingCenter = "مركز إصدار البطاقات العلاجية - الجيزة",
                AssignedClinic = "عيادة التأمين الصحي - الدقي", Governorate = "الجيزة", City = "الدقي",
                PhoneNumber = "01122223333", EntitlementRight = "حق القانون: موظفين",
                MotherEntitlementRight = "حق الأم: معاشات", IsActive = true, CreatedDate = DateTime.Now.AddDays(-90)
            };
            var b3 = new Beneficiary
            {
                SSN = "29511201789012", LawOfEntitlement = "تكافل وكرامة", FullNameTriple = "فاطمة حسن محمود",
                HealthCardNumber = "HIO-30078901", CardIssuingCenter = "مركز إصدار البطاقات العلاجية - المنوفية",
                AssignedClinic = "عيادة التأمين الصحي - قويسنا", Governorate = "المنوفية", City = "قويسنا",
                PhoneNumber = "01233334444", EntitlementRight = "حق القانون: تكافل وكرامة",
                MotherEntitlementRight = "حق الأم: غير مرتبط",
                IsDeceased = true, DateOfDeath = DateTime.Now.AddDays(-12),
                IsActive = true, CreatedDate = DateTime.Now.AddDays(-200)
            };
            var b4 = new Beneficiary
            {
                SSN = "28204051234568", LawOfEntitlement = "أرامل", FullNameTriple = "منى عبد الله حسن",
                HealthCardNumber = "HIO-40012345", CardIssuingCenter = "مركز إصدار البطاقات العلاجية - الإسكندرية",
                AssignedClinic = "عيادة التأمين الصحي - سموحة", Governorate = "الإسكندرية", City = "سموحة",
                PhoneNumber = "01044445555", EntitlementRight = "حق القانون: أرامل",
                MotherEntitlementRight = "حق الأم: غير مرتبط", IsActive = true, CreatedDate = DateTime.Now.AddDays(-70)
            };
            var b5 = new Beneficiary
            {
                SSN = "29007091234569", LawOfEntitlement = "معاشات", FullNameTriple = "سارة محمود علي",
                HealthCardNumber = "HIO-50012345", CardIssuingCenter = "مركز إصدار البطاقات العلاجية - القاهرة",
                AssignedClinic = "عيادة التأمين الصحي - المعادي", Governorate = "القاهرة", City = "المعادي",
                PhoneNumber = "01155556666", EntitlementRight = "حق القانون: معاشات",
                MotherEntitlementRight = "حق الأم: غير مرتبط", IsActive = true, CreatedDate = DateTime.Now.AddDays(-240)
            };

            context.Beneficiaries.AddRange(b1, b2, b3, b4, b5);
            context.SaveChanges();

            context.GuardianContacts.AddRange(
                new GuardianContact
                {
                    BeneficiaryId = b1.Id, FullName = "أحمد ابراهيم عمر", SSN = "30605120123451",
                    PhoneNumber = "01011112223", Relation = "الابن (ولي أمر معتمد)", IsVerified = true,
                    VerifiedAt = DateTime.Now.AddDays(-30), CreatedDate = DateTime.Now.AddDays(-30)
                },
                new GuardianContact
                {
                    BeneficiaryId = b4.Id, FullName = "خالد عبد الله حسن", SSN = "27908011234562",
                    PhoneNumber = "01044445556", Relation = "الأخ (قريب معتمد)", IsVerified = true,
                    VerifiedAt = DateTime.Now.AddDays(-10), CreatedDate = DateTime.Now.AddDays(-10)
                });
            context.SaveChanges();

            var p1 = new TreatmentProtocol
            {
                BeneficiaryId = b1.Id, DoctorId = ahmed?.Id, DoctorName = ahmed?.FullName ?? "د. أحمد حسن",
                Diagnosis = "ارتفاع ضغط الدم المزمن", Medicines = "أملوديبين 5مج + أسبيرين 75مج",
                Dosage = "قرص واحد يومياً بعد الإفطار", CycleDays = 30, MaxRefills = 6, RefillsUsed = 2,
                LastExaminationDate = DateTime.Now.AddDays(-10), NextExaminationDue = DateTime.Now.AddDays(20),
                AllowRemoteRefill = true, MonthlyQuota = 2, DispensingPharmacy = "صيدلية التأمين الصحي - مدينة نصر",
                Notes = "بروتوكول ثابت ومستقر • موافقة الصرف دون حضور سارية", IsActive = true
            };
            var p2 = new TreatmentProtocol
            {
                BeneficiaryId = b2.Id, DoctorId = ahmed?.Id, DoctorName = ahmed?.FullName ?? "د. أحمد حسن",
                Diagnosis = "السكري من النوع الثاني", Medicines = "ميتفورمين 1000مج",
                Dosage = "قرص صباحاً وقرص مساءً", CycleDays = 30, MaxRefills = 6, RefillsUsed = 3,
                LastExaminationDate = DateTime.Now.AddDays(-75), NextExaminationDue = DateTime.Now.AddDays(-15),
                AllowRemoteRefill = true, MonthlyQuota = 2, DispensingPharmacy = "صيدلية التأمين الصحي - الدقي",
                Notes = "الكشف الدوري متأخر → لازم يحضر الكشف قبل أي صرف", IsActive = true
            };
            var p3 = new TreatmentProtocol
            {
                BeneficiaryId = b3.Id, DoctorId = ahmed?.Id, DoctorName = ahmed?.FullName ?? "د. أحمد حسن",
                Diagnosis = "فشل قلبي مزمن", Medicines = "ديجوكسين + مدرات",
                Dosage = "حسب البروتوكول", CycleDays = 30, MaxRefills = 6, RefillsUsed = 4,
                LastExaminationDate = DateTime.Now.AddDays(-40), NextExaminationDue = DateTime.Now.AddDays(10),
                AllowRemoteRefill = true, MonthlyQuota = 2, DispensingPharmacy = "صيدلية التأمين الصحي - قويسنا",
                Notes = "مسجّلة كمتوفاة في السجل المدني → أي صرف موقوف تلقائياً", IsActive = true
            };
            var p4 = new TreatmentProtocol
            {
                BeneficiaryId = b4.Id, DoctorId = nour?.Id, DoctorName = nour?.FullName ?? "د. نور خالد",
                Diagnosis = "ربو مزمن", Medicines = "بخاخ فينتولين + كورتيزون",
                Dosage = "مرتين يومياً", CycleDays = 30, MaxRefills = 6, RefillsUsed = 1,
                LastExaminationDate = DateTime.Now.AddDays(-5), NextExaminationDue = DateTime.Now.AddDays(25),
                AllowRemoteRefill = false, MonthlyQuota = 2, DispensingPharmacy = "صيدلية التأمين الصحي - سموحة",
                Notes = "الدكتور قرر إن الكشف لازم يحضر قبل كل صرف", IsActive = true
            };
            var p5 = new TreatmentProtocol
            {
                BeneficiaryId = b5.Id, DoctorId = ahmed?.Id, DoctorName = ahmed?.FullName ?? "د. أحمد حسن",
                Diagnosis = "ارتفاع ضغط الدم", Medicines = "لوسارتان 50مج",
                Dosage = "قرص يومياً", CycleDays = 30, MaxRefills = 6, RefillsUsed = 6,
                LastExaminationDate = DateTime.Now.AddDays(-180), NextExaminationDue = DateTime.Now.AddDays(30),
                AllowRemoteRefill = true, MonthlyQuota = 2, DispensingPharmacy = "صيدلية التأمين الصحي - المعادي",
                Notes = "استنفدت عدد الدورات المسموحة → محتاجة كشف لتجديد البروتوكول", IsActive = true
            };
            context.TreatmentProtocols.AddRange(p1, p2, p3, p4, p5);
            context.SaveChanges();

            var delivered = new RefillRequest
            {
                ReferenceCode = "RF-2026-0001", BeneficiaryId = b1.Id, ProtocolId = p1.Id, DoctorId = ahmed?.Id,
                RequestedBy = "ولي الأمر: أحمد ابراهيم عمر", RequesterPhone = "01011112223",
                DeliveryMethod = nameof(RefillRequest.DeliveryChoices.Courier), DeliveryAddress = "12 شارع عباس العقاد، مدينة نصر، القاهرة",
                Carrier = "مندوب معتمد - صيدلية التأمين", TrackingNumber = "CC-440219",
                Status = nameof(RefillRequest.RequestStages.Delivered), IdentityConfirmed = true, ProofOfLifeMethod = "OTP موبايل + تأكيد ولي الأمر",
                OtpCode = CredentialSecurity.HashOtp("482910"), DeliveryOtp = CredentialSecurity.HashOtp("773412"), DeliveryOtpVerified = true,
                RecipientName = "هبة وليد الشاذلي", RecipientSSN = "28503120123456",
                RecipientSignature = "توقيع إلكتروني: هبة وليد الشاذلي",
                DeliveredAt = DateTime.Now.AddDays(-4),
                DoctorDecisionNotes = "البروتوكول مستقر، يُصرّف دورة واحدة دون حضور.",
                DoctorDecisionDate = DateTime.Now.AddDays(-6),
                CreatedDate = DateTime.Now.AddDays(-6), UpdatedDate = DateTime.Now.AddDays(-4),
                DeviceInfo = "Demo", IpAddress = "LOCAL"
            };
            var submitted = new RefillRequest
            {
                ReferenceCode = "RF-2026-0002", BeneficiaryId = b1.Id, ProtocolId = p1.Id, DoctorId = ahmed?.Id,
                RequestedBy = "المواطنة: هبة وليد الشاذلي", RequesterPhone = "01011112222",
                DeliveryMethod = nameof(RefillRequest.DeliveryChoices.ShippingCompany),
                DeliveryAddress = "12 شارع عباس العقاد، مدينة نصر، القاهرة",
                Carrier = "شريك توصيل معتمد (محاكاة)", TrackingNumber = "",
                Status = nameof(RefillRequest.RequestStages.Submitted), IdentityConfirmed = true, ProofOfLifeMethod = "OTP موبايل + سيلفي بتاريخ اليوم",
                OtpCode = CredentialSecurity.HashOtp("193847"), CreatedDate = DateTime.Now.AddDays(-1), UpdatedDate = DateTime.Now.AddDays(-1),
                DeviceInfo = "Demo", IpAddress = "LOCAL"
            };
            var blockedDeath = new RefillRequest
            {
                ReferenceCode = "RF-2026-0003", BeneficiaryId = b3.Id, ProtocolId = p3.Id, DoctorId = ahmed?.Id,
                RequestedBy = "طرف غير مصرّح له", RequesterPhone = "01233334444",
                DeliveryMethod = nameof(RefillRequest.DeliveryChoices.PharmacyPickup),
                DeliveryAddress = "قويسنا، المنوفية", Status = nameof(RefillRequest.RequestStages.Blocked),
                BlockReason = "المنتفع مسجّل كمتوفى في السجل المدني؛ تم إيقاف الصرف وإبلاغ جهة الرقابة.",
                IdentityConfirmed = false, CreatedDate = DateTime.Now.AddDays(-2), UpdatedDate = DateTime.Now.AddDays(-2),
                DeviceInfo = "Demo", IpAddress = "LOCAL"
            };
            var blockedExam = new RefillRequest
            {
                ReferenceCode = "RF-2026-0004", BeneficiaryId = b2.Id, ProtocolId = p2.Id, DoctorId = ahmed?.Id,
                RequestedBy = "المواطن: محمد السيد عبد الرحمن", RequesterPhone = "01122223333",
                DeliveryMethod = nameof(RefillRequest.DeliveryChoices.Courier), DeliveryAddress = "الدقي، الجيزة",
                Status = nameof(RefillRequest.RequestStages.Blocked),
                BlockReason = "موعد الكشف الإلزامي انتهى؛ لازم المريض يتكشف أولاً لتجديد البروتوكول.",
                IdentityConfirmed = true, CreatedDate = DateTime.Now.AddDays(-3), UpdatedDate = DateTime.Now.AddDays(-3),
                DeviceInfo = "Demo", IpAddress = "LOCAL"
            };
            context.RefillRequests.AddRange(delivered, submitted, blockedDeath, blockedExam);
            context.SaveChanges();

            var tomorrow = DateTime.Today.AddDays(1).AddHours(10);
            var afterTomorrow = DateTime.Today.AddDays(2).AddHours(12);
            context.ClinicSlotBookings.AddRange(
                new ClinicSlotBooking { BookingCode = "BK-1001", BeneficiaryId = b1.Id, ClinicName = b1.AssignedClinic, Specialty = "باطنة / ضغط الدم", DoctorName = ahmed?.FullName ?? "د. أحمد حسن", SlotDate = tomorrow, Capacity = 5, BookedCount = 3, Status = "Confirmed", DeviceInfo = "Demo", IpAddress = "LOCAL" },
                new ClinicSlotBooking { BookingCode = "BK-1002", BeneficiaryId = b1.Id, ClinicName = b1.AssignedClinic, Specialty = "باطنة / ضغط الدم", DoctorName = ahmed?.FullName ?? "د. أحمد حسن", SlotDate = tomorrow.AddHours(2), Capacity = 5, BookedCount = 5, Status = "Confirmed", DeviceInfo = "Demo", IpAddress = "LOCAL" },
                new ClinicSlotBooking { BookingCode = "BK-1003", BeneficiaryId = b1.Id, ClinicName = b1.AssignedClinic, Specialty = "باطنة / ضغط الدم", DoctorName = ahmed?.FullName ?? "د. أحمد حسن", SlotDate = afterTomorrow, Capacity = 4, BookedCount = 1, Status = "Confirmed", DeviceInfo = "Demo", IpAddress = "LOCAL" }
            );
            context.SaveChanges();

            context.MedicalDocuments.AddRange(
                new MedicalDocument { BeneficiaryId = b1.Id, DocumentType = "تحليل", Title = "تحليل كوليسترول ودهون الدم", Notes = "LDL: 118 mg/dL • HDL: 52 mg/dL • ضمن النطاق المقبول", UploadedBy = "معمل التأمين الصحي - مدينة نصر", CreatedDate = DateTime.Now.AddDays(-10) },
                new MedicalDocument { BeneficiaryId = b1.Id, DocumentType = "تقرير كشف", Title = "تقرير متابعة ضغط الدم", Notes = "الضغط 130/80 • استمرار البروتوكول الحالي • موافقة على الصرف دون حضور لدورتين", UploadedBy = ahmed?.FullName ?? "د. أحمد حسن", CreatedDate = DateTime.Now.AddDays(-10) },
                new MedicalDocument { BeneficiaryId = b1.Id, DocumentType = "روشتة", Title = "روشتة البروتوكول الشهري", Notes = "أملوديبين 5مج + أسبيرين 75مج لمدة 30 يوم", UploadedBy = ahmed?.FullName ?? "د. أحمد حسن", CreatedDate = DateTime.Now.AddDays(-10) },
                new MedicalDocument { BeneficiaryId = b2.Id, DocumentType = "تحليل", Title = "HbA1c", Notes = "7.4% • يوصى بمراجعة الدكتور لتأخير الكشف", UploadedBy = "معمل التأمين الصحي - الدقي", CreatedDate = DateTime.Now.AddDays(-75) }
            );
            context.SaveChanges();

            audit.Log("System", "DbSeeder", "SEED_DEMO_DATA", "NationalModule", "INIT",
                "تهيئة بيانات عرض وهمية: 5 منتفعين، 5 بروتوكولات، 4 طلبات صرف (منها حالتا رفض)، 3 مواعيد كشف بسعة محدودة، وسجل تدقيق موقّع.");
            audit.Log("Guard", "RefillGuardService", "BLOCK_DECEASED", "Beneficiary", b3.SSN,
                "تم إيقاف طلب صرف: المنتفع مسجّل كمتوفى في السجل المدني.");
            audit.Log("Guard", "RefillGuardService", "BLOCK_EXAM_OVERDUE", "Protocol", p2.Id.ToString(),
                "تم إيقاف طلب صرف: الكشف الإلزامي الدوري متأخر.");
            audit.Log("Doctor", ahmed?.FullName ?? "د. أحمد حسن", "DOCTOR_APPROVED", "RefillRequest", delivered.ReferenceCode,
                "موافقة على صرف دورة واحدة دون حضور للمواطنة هبة وليد الشاذلي.");
            audit.Log("Delivery", "مندوب معتمد", "DELIVERED_WITH_OTP_SIGNATURE", "RefillRequest", delivered.ReferenceCode,
                "تم الاستلام بعد التحقق من كود الاستلام وتوقيع المستلم ورقم البطاقة.");
        }
    }
}
