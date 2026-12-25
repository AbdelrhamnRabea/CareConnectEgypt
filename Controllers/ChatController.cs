using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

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
                var (apiKey, apiUrl, model) = GetAiConfig();
                var masked = string.IsNullOrWhiteSpace(apiKey)
                    ? ""
                    : (apiKey.Length <= 8 ? "****" : apiKey.Substring(0, 6) + "..." + apiKey.Substring(apiKey.Length - 4));

                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    return Json(new
                    {
                        ok = false,
                        apiKeyConfigured = false,
                        apiUrl,
                        model,
                        message = "API key is missing. Set AI:ApiKey (or DeepSeek:ApiKey) in appsettings.json or environment variables."
                    });
                }

                var reply = await SendToAiAsync("قل مرحبا باختصار", new List<ChatHistoryItem>());
                return Json(new
                {
                    ok = true,
                    apiKeyConfigured = true,
                    apiKeyMasked = masked,
                    apiUrl,
                    model,
                    testReply = reply
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chat TestAPI failed");
                return Json(new { ok = false, error = ex.Message });
            }
        }

        // POST: Chat/SendMessage
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.Message))
                {
                    return BadRequest(new { success = false, error = "Message is required." });
                }

                var (apiKey, _, _) = GetAiConfig();
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    return Json(new
                    {
                        success = false,
                        reply = "خدمة الذكاء الاصطناعي غير مفعّلة حالياً. من فضلك أضف مفتاح API في الإعدادات (AI:ApiKey أو DeepSeek:ApiKey) ثم أعد المحاولة.",
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });
                }

                var history = request.History ?? new List<ChatHistoryItem>();
                var response = await SendToAiAsync(request.Message.Trim(), history);

                return Json(new
                {
                    success = true,
                    reply = response,
                    timestamp = DateTime.Now.ToString("HH:mm")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending chat message to AI");
                return Json(new
                {
                    success = false,
                    reply = "حدث خطأ أثناء الاتصال بالذكاء الاصطناعي. تأكد من مفتاح API والاتصال بالإنترنت ثم حاول مرة أخرى.",
                    timestamp = DateTime.Now.ToString("HH:mm")
                });
            }
        }

        private (string apiKey, string apiUrl, string model) GetAiConfig()
        {
            var apiKey =
                _configuration["AI:ApiKey"]
                ?? _configuration["DeepSeek:ApiKey"]
                ?? Environment.GetEnvironmentVariable("AI_API_KEY")
                ?? Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")
                ?? "";

            var apiUrl =
                _configuration["AI:ApiUrl"]
                ?? _configuration["DeepSeek:ApiUrl"]
                ?? "https://api.deepseek.com/v1/chat/completions";

            var model =
                _configuration["AI:Model"]
                ?? _configuration["DeepSeek:Model"]
                ?? "deepseek-chat";

            return (apiKey.Trim(), apiUrl.Trim(), model.Trim());
        }

        private async Task<string> SendToAiAsync(string userMessage, List<ChatHistoryItem> history)
        {
            var (apiKey, apiUrl, model) = GetAiConfig();
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Missing AI API key.");

            var systemMessage =
                "You are CareConnect AI assistant. " +
                "You can answer ANY user question (general knowledge, tech, study, daily life, medical info, etc.). " +
                "Reply in the same language as the user when possible (Arabic or English). " +
                "Be clear, helpful, and accurate. " +
                "If the question is medical, give general guidance and recommend seeing a doctor for diagnosis/emergencies. " +
                "If you are not sure, say so honestly.";

            var messages = new List<object>
            {
                new { role = "system", content = systemMessage }
            };

            // include recent history for context (last 20 messages)
            foreach (var item in history.TakeLast(20))
            {
                var role = (item.Role ?? "").Trim().ToLowerInvariant();
                if (role != "user" && role != "assistant") continue;
                var content = (item.Content ?? "").Trim();
                if (string.IsNullOrWhiteSpace(content)) continue;
                if (content.Length > 4000) content = content.Substring(0, 4000);
                messages.Add(new { role, content });
            }

            messages.Add(new { role = "user", content = userMessage });

            var requestBody = new
            {
                model,
                messages,
                temperature = 0.7,
                max_tokens = 1000,
                stream = false
            };

            var json = JsonSerializer.Serialize(requestBody);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, apiUrl);
            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
            httpRequest.Headers.Accept.ParseAdd("application/json");
            httpRequest.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(httpRequest);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("AI API error {Status}: {Body}", (int)response.StatusCode, responseContent);
                throw new InvalidOperationException($"AI API error ({(int)response.StatusCode})");
            }

            var parsed = JsonSerializer.Deserialize<AiChatResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            var reply = parsed?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();
            if (string.IsNullOrWhiteSpace(reply))
                throw new InvalidOperationException("AI response was empty.");

            return reply;
        }
    }

    public class ChatMessageRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatHistoryItem>? History { get; set; }
    }

    public class ChatHistoryItem
    {
        public string Role { get; set; } = string.Empty; // "user" or "assistant"
        public string Content { get; set; } = string.Empty;
    }

    public class AiChatResponse
    {
        [JsonPropertyName("choices")]
        public List<AiChoice>? Choices { get; set; }
    }

    public class AiChoice
    {
        [JsonPropertyName("message")]
        public AiMessage? Message { get; set; }
    }

    public class AiMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
