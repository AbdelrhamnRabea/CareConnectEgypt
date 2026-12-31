namespace CareConnectEgypt.Services
{
    /// <summary>
    /// Built-in "how to use the site" answers for the medical chat.
    /// Keyword-based and deterministic, so common site-usage questions get a
    /// correct Arabic step-by-step answer even when no AI API key is set.
    /// Only triggers on clear site-intent questions (إزاي/فين/خطوات + topic),
    /// so general/medical questions still go to the AI assistant.
    /// </summary>
    public static class SiteGuideFaq
    {
        public const string SiteGuideForPrompt = """
            CareConnect Egypt site guide (use it to explain step by step in Arabic when asked how to use the site):
            - Roles: guest (public pages), patient, doctor, pharmacy, courier, oversight (read-only), admin. Each role only sees its own pages. Login: top menu "حسابي" for patient/staff (pharmacy/courier/oversight/admin), and the "طبيب" choice / /Doctor/Login for doctors. Register: /User/Register.
            - Book a clinic visit: menu "العيادات الخاصة" -> /Clinic/AllClinics (tabs: all/private/governmental/hospitals), filter by specialty/governorate/city, open a clinic, choose day then a free time slot, review, confirm. Patient login required. My clinic appointments: /Clinic/MyAppointments (cancel/rebook there).
            - Book a hospital visit: menu "المستشفيات" -> /Hospital/Index, filter type/governorate/center, choose hospital + specialty + day/time, confirm. My hospital appointments: /Hospital/MyAppointments.
            - Insurance medicine request: menu "خدمات التأمين" -> /Insurance/RequestInsurance. Prepare birth certificate + prescription files, fill medicines/specialty, submit. Track status and next step in /Insurance/MyRequests; doctor replies there.
            - Eligibility check (تحرى أحقية الانتفاع): menu "الهوية والصرف المتكرر" -> /NationalIdentity/Index. Enter national ID (14 digits) + entitlement law + triple name. Then beneficiary card, assigned clinic, protocols, history (/NationalIdentity/History), guardians (/NationalIdentity/Guardians), mandatory clinic slot booking (/NationalIdentity/BookSlot).
            - Chronic refill: /Refill/Create after eligibility. Choose protocol, delivery method (courier or pharmacy pickup), address/phone, confirm identity with OTP sent to the registered phone. Then assigned doctor approves, pharmacy prepares and seals the package, courier accepts by seal code, delivery confirmed with delivery OTP + recipient national ID matching beneficiary/verified guardian + signature. Pickup: pharmacy hands over with the same OTP/ID/signature checks.
            - Track a request/receipt: /NationalIdentity/Track needs national ID + reference/receipt code together (code alone reveals nothing). Timeline shows doctor approval, sealing, courier, delivery.
            - Forum: /Forum/Index, login to post/comment, edit/delete own posts only. Experiences are not medical advice.
            - First aid: /Home/FirstAid. BMI calculator: /Home/Calculate. Emergencies: call 123.
            - Never ask the user for passwords, full national ID, or OTP codes in chat.
            """;

        private static string Normalize(string s)
        {
            s = s.Trim().ToLowerInvariant();
            foreach (var (a, b) in new[] { ("إ", "ا"), ("أ", "ا"), ("آ", "ا"), ("ى", "ي"), ("ة", "ه"), ("ؤ", "و"), ("ئ", "ي") })
                s = s.Replace(a, b);
            return s;
        }

        private static bool Has(string s, params string[] words) => words.Any(s.Contains);

        public static string? TryAnswer(string? message)
        {
            if (string.IsNullOrWhiteSpace(message)) return null;
            var s = Normalize(message);
            var siteIntent = Has(s, "ازاي", "كيف", "فين", "اين", "طريقه", "خطوات", "استخدم", "الموقع", "اسجل", "ادخل", "اوصل", "اعمل ايه");
            if (!siteIntent) return null;

            if (Has(s, "اتابع", "تتبع", "تابع طلب", "حاله الطلب", "وصل لفين"))
                return "عشان تتابع طلب الصرف أو الإيصال:\n1) من القائمة فوق اختار «الهوية والصرف المتكرر» ثم «استعلام عن طلب/إيصال» (/NationalIdentity/Track).\n2) اكتب الرقم القومي وكود الطلب/الإيصال مع بعض — الكود لوحده مش هيكشف أي بيانات.\n3) هيظهر خط زمني: موافقة الدكتور، تجهيز وختم الصيدلية، استلام المندوب، والتسليم.\nلو معاك حساب مريض، تقدر كمان تتابع طلبات التأمين من «طلباتي» (/Insurance/MyRequests).";

            if (Has(s, "صرف", "علاجي المتكرر", "العلاج المتكرر", "اصرف"))
                return "عشان تطلب صرف علاجك المتكرر:\n1) الأول اعمل «تحرى أحقية الانتفاع» من قائمة «الهوية والصرف المتكرر» (/NationalIdentity/Index) بالرقم القومي وقانون الانتفاع والاسم الثلاثي.\n2) ادخل «طلب صرف متكرر» (/Refill/Create) واختار البروتوكول وطريقة الاستلام: توصيل بمندوب أو استلام من الصيدلية.\n3) أكّد هويتك بكود OTP اللي هيوصلك على موبايلك المسجل — ما تشاركش الكود مع أي حد.\n4) الدكتور المسند يوافق، الصيدلية تجهّز وتختم الكيس، والمندوب يستلم برقم الختم.\n5) عند التسليم هتحتاج OTP الاستلام والرقم القومي للمستلم والتوقيع.\nوتقدر تتابع كل خطوة من صفحة الاستعلام بالرقم القومي وكود الطلب.";

            if (Has(s, "احقيه", "الانتفاع", "بطاقه علاجيه", "منتفع"))
                return "عشان تستعلم عن أحقية الانتفاع:\n1) من القائمة فوق اختار «الهوية والصرف المتكرر» ثم «تحرى أحقية الانتفاع» (/NationalIdentity/Index).\n2) اكتب الرقم القومي (14 رقم) وقانون الانتفاع والاسم الثلاثي زي البطاقة بالظبط.\n3) لو البيانات صح هتظهر بطاقتك العلاجية والعيادة التابعة والبروتوكولات، وتقدر تكمل لطلب الصرف أو حجز الكشف الإلزامي أو الهيستوري الطبي.\nما تبعتش رقمك القومي هنا في الشات، اكتبه في صفحة الاستعلام بس.";

            if (Has(s, "تامين", "مستندات"))
                return "عشان تعمل طلب دواء من التأمين:\n1) سجّل دخول كمريض من «حسابي» فوق.\n2) من قائمة «خدمات التأمين» اختار «طلب دواء من التأمين» (/Insurance/RequestInsurance).\n3) جهّز شهادة الميلاد والروشتة كملفات واضحة، واملأ الأدوية المطلوبة والتخصص.\n4) ابعت الطلب وتابع حالته والخطوة الجاية ورد الدكتور من «طلباتي» (/Insurance/MyRequests).";

            if (Has(s, "مستشفي", "مستشفى"))
                return "عشان تحجز في مستشفى:\n1) من القائمة فوق اختار «المستشفيات» (/Hospital/Index).\n2) صفّي بالنوع (حكومي/خاص) والمحافظة والمركز.\n3) اختار المستشفى ثم التخصص واليوم والمعاد، وراجع بياناتك وأكّد الحجز (لازم تسجيل دخول كمريض).\n4) مواعيدك والإلغاء من «مواعيدي في المستشفيات» (/Hospital/MyAppointments).";

            if (Has(s, "احجز", "حجز", "كشف", "عياده", "موعد"))
                return "عشان تحجز كشف في عيادة:\n1) سجّل دخول كمريض من «حسابي» فوق، أو اعمل حساب جديد لو لسه معندكش.\n2) من قائمة «العيادات الخاصة» ادخل «كل العيادات» (/Clinic/AllClinics)، وفيه تبويبات: الكل / خاصة / حكومية / المستشفيات.\n3) صفّي بالتخصص والمحافظة والمدينة، واختار العيادة المناسبة.\n4) اختار اليوم، وبعدها معاد فاضي من المواعيد المعروضة، راجع بياناتك وأكّد الحجز.\n5) مواعيدك والإلغاء وإعادة الحجز من «مواعيدي في العيادات» (/Clinic/MyAppointments).";

            if (Has(s, "الغي", "الغاء", "مواعيدي"))
                return "مواعيدك كلها في مكانين: مواعيد العيادات من «مواعيدي في العيادات» (/Clinic/MyAppointments)، ومواعيد المستشفيات من «مواعيدي في المستشفيات» (/Hospital/MyAppointments). من هناك تقدر تشوف القادم والسابق وتلغي الموعد القادم قبل ميعاده.";

            if (Has(s, "دخول", "تسجيل", "حساب", "كلمه المرور", "باسورد"))
                return "تسجيل الدخول حسب نوع حسابك:\n• مريض أو موظف (صيدلية/مندوب/رقابة/إدارة): من «حسابي» فوق، اختار «مريض / موظف» واكتب الإيميل وكلمة المرور.\n• دكتور: اختار «طبيب» أو ادخل /Doctor/Login مباشرة.\n• معندكش حساب؟ اعمل حساب مريض جديد من «إنشاء حساب جديد» (/User/Register).\nكل دور بيشوف صفحاته بس، فلو دخلت بحساب مريض مش هتظهر لك صفحات الإدارة أو الصيدلية.\nما تشاركش كلمة المرور مع أي حد، ولا هنا في الشات.";

            if (Has(s, "توصيل", "مندوب", "استلام", "ختم", "otp", "كود التحقق"))
                return "التوصيل والاستلام بيتموا بأمان كده:\n1) الصيدلية تجهّز الدواء وتقفل الكيس برقم ختم مربوط بطلبك.\n2) المندوب يستلم الكيس برقم الختم الصح بس، والعنوان والموبايل بيظهروا له بعد الاستلام.\n3) عند التسليم لازم OTP الاستلام + الرقم القومي للمستلم (انت أو ولي أمر معتمد) + التوقيع.\n4) لو اخترت استلام من الصيدلية، نفس التحقق بيتم عند الشباك.\nما تشاركش OTP مع أي حد قبل لحظة التسليم، ولو الختم مفتوح أو مختلف ارفض الاستلام وبلّغ الإدارة.";

            if (Has(s, "منتدى", "منشور", "تعليق"))
                return "المنتدى الطبي من القائمة فوق (/Forum/Index): تقدر تقرأ وتدور وتفلتر بالتصنيفات، وتسجيل الدخول مطلوب عشان تنشر أو تعلّق. تقدر تعدّل أو تحذف مشاركاتك انت بس. خليك فاكر إن تجارب المنتدى مش بديل عن كشف دكتور.";

            if (Has(s, "اسعافات", "طوارئ", "bmi", "كتله الجسم", "وزن"))
                return "الإسعافات الأولية من قائمة «خدمات أخرى» (/Home/FirstAid)، وحاسبة مؤشر كتلة الجسم من نفس القائمة (/Home/Calculate). دي إرشادات عامة بس: في أي حالة خطيرة اتصل بالإسعاف فورًا على 123 أو روح أقرب طوارئ.";

            if (Has(s, "ولي امر", "تابعين", "نيابه"))
                return "ولي الأمر المعتمد يقدر يطلب ويستلم نيابة عن المريض غير القادر. بعد تحرى الأحقية، ادخل صفحة «ولي الأمر والتابعين» (/NationalIdentity/Guardians) وأضف شخص موثوق ببياناته، وهيتم توثيقه قبل ما يقدر يستلم.";

            if (Has(s, "هيستوري", "تاريخ طبي", "ملفي"))
                return "الهيستوري الطبي الموحّد بيظهر بعد تحرى الأحقية من قائمة «الهوية والصرف المتكرر» ثم «الهيستوري الطبي» (/NationalIdentity/History)، وبيجمع الكشوفات والبروتوكولات وطلبات الصرف والمستندات في خط زمني واحد.";

            return "أقدر أشرحلك استخدام الموقع خطوة بخطوة. جرّب تسألني عن: حجز كشف، حجز مستشفى، طلب صرف علاج متكرر، متابعة طلب، تحرى أحقية الانتفاع، طلب تأمين، تسجيل الدخول، أو التوصيل والاستلام. ولو سؤالك طبي عام، اكتبه وهساعدك بمعلومات عامة مع التنبيه إنها مش بديل عن دكتور.";
        }
    }
}
