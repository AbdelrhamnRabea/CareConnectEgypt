using System.Diagnostics;
using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;

namespace CareConnectEgypt.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Booking()
        {
            return View("Booking");
        }
        public IActionResult PrivateClinics()
        {
            return RedirectToAction("PrivateClinics", "Clinic");
        }

        public IActionResult PublicClinics()
        {
            return RedirectToAction("GovernmentalClinics", "Clinic");
        }


        public IActionResult About()
        {
            return View();
        }
        public IActionResult HospitalsMap()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
        public IActionResult Hospitals()
        {
            return View();
        }

        public IActionResult Chat()
        {
            return RedirectToAction("Index", "Chat");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        [HttpPost]
        public IActionResult SubmitBooking(string Name, string Doctor, string Clinic, string Governorate, string Condition)
        {
            ViewBag.Message = "تم إرسال بياناتك بنجاح. سنقوم بالتواصل معك قريبًا!";
            return View("BookingConfirmation");
        }



        public IActionResult FirstAid()
        {

            List<FirstAid> firstAidList = new List<FirstAid>
            {
                new FirstAid { Id = 1, Condition = "التوقف المفاجئ لعضلة القلب", Steps = "اجعل المصاب يجلس واتصل بالإسعاف فورًا... <a href='https://www.youtube.com/watch?v=ye3IJWHaVEo' style='color:#3fbbc0;'>CPR</a>" },
                new FirstAid { Id = 2, Condition = "الاختناق", Steps = "إذا لم يستطع التنفس، استخدم... <a href='https://www.youtube.com/watch?v=A6rVDJkof7M' style='color:#3fbbc0;'>Heimlich Maneuver</a>" },
                new FirstAid { Id = 3, Condition = "الإغماء", Steps = "ضع المصاب مستلقيًا واجعل قدميه في مستوى أعلى من رأسه... <a href='https://www.youtube.com/watch?v=I_VvlaeMqLI' style='color:#3fbbc0;'>Coma</a>"  },
                new FirstAid { Id = 4, Condition = "بلع اللسان", Steps = "إذا لم يستطع التنفس، استخدم... <a href='https://www.youtube.com/watch?v=J32OUfi-l7g' style='color:#3fbbc0;'>Masako Maneuver</a>" },
                new FirstAid { Id = 4, Condition = "غيبوبة السكر المرتفع", Steps = "... <a href='https://www.youtube.com/watch?v=X2vEig6BV4Y' style='color:#3fbbc0;'>DKA</a>" },
                new FirstAid { Id = 4, Condition = "غيبوبة السكر المنخفض", Steps = "... <a href='https://www.youtube.com/watch?v=L_R4xDvUq7U' style='color:#3fbbc0;'>Hypoglycemia Coma</a>" },
                new FirstAid { Id = 4, Condition = "الاسعافات الاولية للحروق", Steps = "... <a href='https://youtu.be/paQSOi42Gv4?si=YY23f5HJmGM1IDJ0' style='color:#3fbbc0;'>Burns</a>" },
                new FirstAid { Id = 4, Condition = "الاسعافات الاولية لنزيف الانف", Steps = "... <a href='https://youtu.be/Dmd5MpoAH_o' style='color:#3fbbc0;'>Epistaxis</a>" },
                new FirstAid { Id = 4, Condition = "الاسعافات الاولية للغريق", Steps = "... <a href='https://youtu.be/d-LIZx-fQDY' style='color:#3fbbc0;'>Pulmonary Edema</a>" },
                new FirstAid { Id = 4, Condition = "الغيبوبة الكبدية", Steps = "... <a href='https://youtu.be/ynUmkE5lI3g?si=DYSh5Ld_6MPAcJBm' style='color:#3fbbc0;'>Hepatic Encephalopathy</a>" },
                new FirstAid { Id = 4, Condition = "الاسعافات الاولية لنوبة الصرع", Steps = "... <a href='https://youtu.be/gynQdWDHbeI' style='color:#3fbbc0;'>Seizure</a>" }
            };
            return View(firstAidList);
        }


        public IActionResult Calculate(HealthCalculator model)
        {
            if (model.Height > 0 && model.Weight > 0)
            {
                model.BMI = model.Weight / ((model.Height * model.Height) / (10000));
                model.Calories = model.Gender == "ذكر"
                    ? (10 * model.Weight) + (6.25 * model.Height) - (5 * model.Age) + 5
                    : (10 * model.Weight) + (6.25 * model.Height) - (5 * model.Age) - 161;

                model.Recommendation = model.BMI switch
                {
                    < 18.5 => "وزنك أقل من الطبيعي، يُفضل استشارة مختص غذائي لزيادة الوزن بشكل صحي.",
                    >= 18.5 and < 24.9 => "وزنك مثالي، استمر في العادات الصحية!",
                    >= 25 and < 29.9 => "لديك زيادة في الوزن، يجب ممارسة الرياضة واتباع نظام غذائي متوازن لتفادي الوصول إلى السمنة.",
                    >= 30 and < 39.9 => "تعاني من السمنة، يُفضل مراجعة طبيب تغذية لاتخاذ الخطوات المناسبة",
                    _ => "استشر طبيبًا فورًا لتصميم خطة متكاملة تشمل نظامًا غذائيًا متوازنًا، تمارين منتظمة، وبرامج تخفيف وزن مُشَرعَة، مع تجنب الحميات القاسية غير المدعومة طبياً لضمان خسارة وزن آمنة ومستدامة."


                };
            }
            return View(model);
        }

    }
}

