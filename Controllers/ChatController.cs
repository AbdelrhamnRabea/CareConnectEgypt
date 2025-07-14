using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace CareConnectEgypt.Controllers
{
    public class ChatController : Controller
    {
        private readonly ILogger<ChatController> _logger;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public ChatController(ILogger<ChatController> logger, IConfiguration configuration, HttpClient httpClient)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClient = httpClient;
        }

        // GET: Chat/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Chat/Test
        public IActionResult Test()
        {
            return View();
        }

        // GET: Chat/TestAPI
        public async Task<IActionResult> TestAPI()
        {
            try
            {
                var apiKey = _configuration["DeepSeek:ApiKey"];
                var apiUrl = _configuration["DeepSeek:ApiUrl"];

                // اختبار API فعلي
                if (!string.IsNullOrEmpty(apiKey))
                {
                    var response = await SendToDeepSeek("مرحبا");
                    var result = new
                    {
                        ApiKeyExists = true,
                        ApiKeyLength = apiKey.Length,
                        ApiUrl = apiUrl,
                        TestMessage = "اختبار الاتصال",
                        ApiResponse = response
                    };
                    return Json(result);
                }
                else
                {
                    var result = new
                    {
                        ApiKeyExists = false,
                        ApiKeyLength = 0,
                        ApiUrl = apiUrl,
                        TestMessage = "اختبار الاتصال",
                        ApiResponse = "لا يوجد مفتاح API"
                    };
                    return Json(result);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    Error = ex.Message,
                    StackTrace = ex.StackTrace
                });
            }
        }

        // POST: Chat/SendMessage
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Message))
                {
                    return BadRequest(new { error = "الرسالة مطلوبة" });
                }

                // إرسال الرسالة إلى DeepSeek API
                var response = await SendToDeepSeek(request.Message);

                return Json(new
                {
                    success = true,
                    reply = response,
                    timestamp = DateTime.Now.ToString("HH:mm")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في إرسال الرسالة إلى DeepSeek");
                return Json(new
                {
                    success = false,
                    reply = "عذراً، حدث خطأ في الاتصال. يرجى المحاولة مرة أخرى.",
                    timestamp = DateTime.Now.ToString("HH:mm")
                });
            }
        }

        private async Task<string> SendToDeepSeek(string userMessage)
        {
            try
            {
                // الحصول على مفتاح API من الإعدادات
                var apiKey = _configuration["DeepSeek:ApiKey"];
                var apiUrl = _configuration["DeepSeek:ApiUrl"] ?? "https://api.deepseek.com/v1/chat/completions";

                if (string.IsNullOrEmpty(apiKey))
                {
                    // إذا لم يكن هناك مفتاح API، استخدم الردود المحلية
                    return GetLocalResponse(userMessage);
                }

                // إعداد رسالة النظام للبوت الطبي
                var systemMessage = @"أنت مساعد طبي ذكي باللغة العربية. مهمتك:
1. تقديم معلومات طبية عامة ونصائح صحية
2. الإجابة على الأسئلة الطبية البسيطة
3. توجيه المستخدم لمراجعة الطبيب في الحالات الخطرة
4. عدم تقديم تشخيص نهائي أو وصف أدوية محددة
5. التأكيد دائماً على أهمية استشارة الطبيب المتخصص

أجب باللغة العربية وبأسلوب ودي ومهني.";

                // إعداد طلب API
                var requestBody = new
                {
                    model = "deepseek-chat",
                    messages = new[]
                    {
                        new { role = "system", content = systemMessage },
                        new { role = "user", content = userMessage }
                    },
                    max_tokens = 500,
                    temperature = 0.7
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // إعداد headers
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
                _httpClient.DefaultRequestHeaders.Add("User-Agent", "CareConnectEgypt/1.0");

                // إرسال الطلب
                _logger.LogInformation($"إرسال طلب إلى DeepSeek API: {apiUrl}");
                _logger.LogInformation($"مفتاح API: {apiKey?.Substring(0, 10)}...");
                _logger.LogInformation($"نموذج المستخدم: deepseek-coder");
                _logger.LogInformation($"رسالة المستخدم: {userMessage}");

                var response = await _httpClient.PostAsync(apiUrl, content);

                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"استجابة DeepSeek: Status={response.StatusCode}");
                _logger.LogInformation($"محتوى الاستجابة: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    var responseObject = JsonSerializer.Deserialize<DeepSeekResponse>(responseContent);

                    if (responseObject?.choices?.Length > 0)
                    {
                        return responseObject.choices[0].message.content;
                    }
                    else
                    {
                        _logger.LogWarning("استجابة DeepSeek لا تحتوي على choices");
                        return GetLocalResponse(userMessage);
                    }
                }
                else
                {
                    _logger.LogError($"خطأ في DeepSeek API: {response.StatusCode} - {responseContent}");
                    return GetLocalResponse(userMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في الاتصال مع DeepSeek API");
                return GetLocalResponse(userMessage);
            }
        }

        private string GetLocalResponse(string userMessage)
        {
            var msg = userMessage.ToLower();
            var reply = "عذرًا، أعد سؤالك!";

            if (msg.Contains("اهلا") || msg.Contains("السلام"))
                reply = "أهلاً بك! اسألني عن أي شيء طبي.";
            else if (msg.Contains("صداع"))
                reply = "إذا كنت تعاني من صداع، حاول شرب الماء كثيرًا والراحة. إذا استمر الصداع أو كان شديدًا، استشر الطبيب.";
            else if (msg.Contains("سخونية") || msg.Contains("حرارة"))
                reply = "السخونة قد تكون بسبب برد أو عدوى. راقب الحرارة واستشر الطبيب لو استمرت أو زادت عن 38.5°.";
            else if (msg.Contains("سعال") || msg.Contains("كحة"))
                reply = "إذا كنت تعاني من سعال مستمر، تناول سوائل دافئة وراحة. إذا استمر السعال أكثر من أسبوعين، استشر الطبيب.";
            else if (msg.Contains("مغص") || msg.Contains("ألم بطن") || msg.Contains("وجع بطن"))
                reply = "المغص له أسباب كثيرة. حاول الراحة وتناول سوائل دافئة. إذا كان الألم شديدًا أو مصحوبًا بقيء أو حرارة، راجع الطبيب فورًا.";
            else if (msg.Contains("إسهال"))
                reply = "الإسهال قد يكون بسبب عدوى أو أكل ملوث. اشرب سوائل كثيرة لتعويض الفاقد. إذا استمر أكثر من يومين أو صاحبه دم أو حرارة، استشر الطبيب.";
            else if (msg.Contains("برد") || msg.Contains("انفلونزا"))
                reply = "أعراض البرد: رشح، عطس، كحة، أحيانًا حرارة. الراحة وشرب السوائل مهم. إذا ظهرت أعراض شديدة أو صعوبة تنفس، راجع الطبيب.";
            else if (msg.Contains("ضغط") || msg.Contains("ضغط الدم"))
                reply = "ارتفاع ضغط الدم يحتاج متابعة منتظمة. قلل الملح، مارس الرياضة، وتابع مع طبيبك لو الأعراض مستمرة.";
            else if (msg.Contains("سكر") || msg.Contains("سكري"))
                reply = "مرض السكري يحتاج متابعة السكر بانتظام، الالتزام بالأدوية، وتجنب الحلويات بكثرة. استشر طبيبك لأي أعراض جديدة.";
            else if (msg.Contains("ألم ظهر") || msg.Contains("وجع ظهر"))
                reply = "ألم الظهر شائع. حاول الراحة وتجنب حمل أشياء ثقيلة. إذا استمر الألم أو صاحبه تنميل أو ضعف، راجع الطبيب.";
            else if (msg.Contains("دوخة") || msg.Contains("دوار"))
                reply = "الدوخة لها أسباب كثيرة: انخفاض ضغط، أنيميا، إرهاق. إذا تكررت أو صاحبتها أعراض أخرى، استشر الطبيب.";
            else if (msg.Contains("طفح") || msg.Contains("حساسية"))
                reply = "الطفح الجلدي أو الحساسية قد يكون بسبب أكل أو دواء أو عدوى. إذا كان الطفح شديد أو صاحبه ضيق تنفس، راجع الطبيب فورًا.";
            else if (msg.Contains("ألم صدر") || msg.Contains("وجع صدر"))
                reply = "ألم الصدر يجب عدم إهماله. إذا كان الألم شديد أو مع ضيق تنفس أو عرق أو غثيان، اتجه للطوارئ فورًا.";
            else if (msg.Contains("حموضة"))
                reply = "الحموضة شائعة. تجنب الأكل الدسم، وقلل القهوة. إذا استمرت الأعراض أو صاحبتها صعوبة بلع، راجع الطبيب.";
            else if (msg.Contains("إمساك"))
                reply = "الإمساك يعالج بالإكثار من الألياف (خضار وفاكهة) وشرب الماء. إذا استمر أو صاحبه ألم شديد، استشر الطبيب.";
            else if (msg.Contains("حامل") || msg.Contains("حمل"))
                reply = "مبروك الحمل! اهتمي بالتغذية الجيدة، المتابعة الدورية، وتجنبي الأدوية بدون استشارة الطبيب.";
            else if (msg.Contains("أطفال") || msg.Contains("طفل"))
                reply = "صحة الأطفال مهمة. التطعيمات، التغذية السليمة، والراحة ضرورية. لأي أعراض غير معتادة، استشيري طبيب الأطفال.";
            else if (msg.Contains("أسنان"))
                reply = "مشاكل الأسنان شائعة. نظافة الفم مهمة. إذا كان هناك ألم أو تورم، راجع طبيب الأسنان.";
            else if (msg.Contains("عين"))
                reply = "مشاكل العين تحتاج عناية. إذا كان هناك ألم، احمرار، أو ضعف رؤية مفاجئ، راجع طبيب العيون فورًا.";
            else if (msg.Contains("ضغط نفسي") || msg.Contains("توتر") || msg.Contains("قلق"))
                reply = "الصحة النفسية مهمة. حاول الاسترخاء، مارس الرياضة، وتحدث مع من تثق به. إذا استمر القلق أو أثر على حياتك، استشر مختص نفسي.";
            else if (msg.Contains("أنيميا") || msg.Contains("فقر دم"))
                reply = "الأنيميا تؤدي للإرهاق والدوخة. تناول أطعمة غنية بالحديد مثل السبانخ والكبدة، واستشر طبيبك لتحليل الدم.";
            else if (msg.Contains("غدة"))
                reply = "مشاكل الغدة الدرقية تؤثر على الوزن والطاقة. إذا كنت تشعر بخمول أو توتر زائد، اطلب تحليل هرمونات الغدة الدرقية.";
            else if (msg.Contains("روماتويد") || msg.Contains("مفاصل"))
                reply = "الروماتويد مرض مناعي يسبب آلام المفاصل. الراحة والمتابعة مع طبيب روماتيزم ضروريين.";
            else if (msg.Contains("دوالي"))
                reply = "الدوالي تظهر كعروق زرقاء متوسعة بالساق. تجنب الوقوف الطويل، وارفع رجليك، واستشر طبيب أوعية دموية.";
            else if (msg.Contains("جيوب أنفية"))
                reply = "التهاب الجيوب الأنفية يسبب صداع واحتقان. حاول استنشاق بخار، واستخدم بخاخات الأنف، وراجع الطبيب لو استمرت الأعراض.";
            else if (msg.Contains("قولون"))
                reply = "القولون العصبي يسبب انتفاخ ومغص بعد الأكل. قلل الأكل الدسم، وابتعد عن التوتر، وتابع مع مختص جهاز هضمي.";
            else if (msg.Contains("رعشة") || msg.Contains("رجفة"))
                reply = "الرعشة قد تكون بسبب توتر أو ضعف في الأعصاب. إذا كانت متكررة أو تزداد، راجع طبيب أعصاب.";
            else if (msg.Contains("نوم") || msg.Contains("أرق"))
                reply = "اضطرابات النوم تؤثر على التركيز والمزاج. حافظ على روتين نوم منتظم وقلل الكافيين. إذا استمر الأرق، استشر طبيب.";
            else if (msg.Contains("جلطة"))
                reply = "علامات الجلطة: ضعف مفاجئ، تنميل، صعوبة كلام، تدلي وجه. إذا لاحظت أي من هذه العلامات، اتصل بالإسعاف فورًا.";
            else if (msg.Contains("سرطان"))
                reply = "الكشف المبكر عن السرطان مهم. انتبه لأي أعراض غير معتادة أو كتل أو نزيف غير مبرر، وراجع الطبيب للفحص.";
            else if (msg.Contains("أذن") || msg.Contains("طنين"))
                reply = "مشاكل الأذن تشمل الطنين أو انسداد. تجنب إدخال أدوات بالأذن، وإذا استمرت الأعراض، راجع طبيب أنف وأذن.";
            else if (msg.Contains("شكرا") || msg.Contains("شكرًا") || msg.Contains("تمام") || msg.Contains("اوكي") || msg.Contains("أوكي") || msg.Contains("اوك") || msg.Contains("أوك") || msg.Contains("ماشي") || msg.Contains("thx") || msg.Contains("thanks") || msg.Contains("ok"))
                reply = "على الرحب والسعة! إذا احتجت أي مساعدة أخرى أنا هنا في أي وقت.";

            return reply;
        }
    }

    // نماذج البيانات
    public class ChatMessageRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class DeepSeekResponse
    {
        public Choice[] choices { get; set; } = Array.Empty<Choice>();
    }

    public class Choice
    {
        public Message message { get; set; } = new Message();
    }

    public class Message
    {
        public string content { get; set; } = string.Empty;
    }
}