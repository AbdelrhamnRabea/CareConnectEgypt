using CareConnectEgypt.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.RegularExpressions;

namespace CareConnectEgypt.Services
{
    /// <summary>Canonical role names stored in Users.Role (Doctor lives in its own table).</summary>
    public static class Roles
    {
        public const string Guest = "Guest";
        public const string Patient = "Patient";
        public const string Doctor = "Doctor";
        public const string Pharmacy = "Pharmacy";
        public const string Courier = "Courier";
        public const string Oversight = "Oversight";
        public const string Admin = "Admin";

        public static readonly string[] UserRoles = { Patient, Pharmacy, Courier, Oversight, Admin };
        public static readonly string[] StaffRoles = { Pharmacy, Courier, Oversight, Admin };

        public static string Normalize(string? role) =>
            UserRoles.FirstOrDefault(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)) ?? Patient;
    }

    /// <summary>Session-based identity helpers shared by controllers and views.</summary>
    public static class CurrentActor
    {
        public static int? UserId(HttpContext http) => http.Session.GetInt32("UserId");
        public static int? DoctorId(HttpContext http) => http.Session.GetInt32("DoctorId");
        public static string? EligibilitySsn(HttpContext http) => http.Session.GetString("EligibilitySsn");

        public static string Role(HttpContext http)
        {
            if (DoctorId(http).HasValue) return Roles.Doctor;
            if (!UserId(http).HasValue) return Roles.Guest;
            return Roles.Normalize(http.Session.GetString("UserRole"));
        }

        public static bool Is(HttpContext http, params string[] roles) =>
            roles.Any(r => string.Equals(r, Role(http), StringComparison.OrdinalIgnoreCase));

        public static string DisplayName(HttpContext http) =>
            Role(http) == Roles.Doctor
                ? http.Session.GetString("DoctorName") ?? "Doctor"
                : http.Session.GetString("UserFullName") ?? http.Session.GetString("UserName") ?? Role(http);

        public static string MaskPhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone) || phone.Length < 7) return "***";
            return phone.Substring(0, 4) + "***" + phone.Substring(phone.Length - 3);
        }

        public static string MaskName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "—";
            var first = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "—";
            return first + " ***";
        }

        /// <summary>Redacts 14-digit national IDs from audit text before display/export/logging.</summary>
        public static string RedactSensitive(string? text) =>
            string.IsNullOrEmpty(text)
                ? string.Empty
                : Regex.Replace(text, @"\b\d{14}\b", m => EgyptianNationalId.Mask(m.Value));
    }

    /// <summary>Marks an action as public even when its controller requires a role.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class AllowGuestAttribute : Attribute { }

    /// <summary>
    /// Server-side role gate. Reads the session (UserRole for user accounts,
    /// DoctorId for doctors), verifies the account still exists, is active and
    /// still holds the claimed role, then allows only the listed roles.
    /// Guests are redirected to login (401 for JSON/AJAX), wrong roles get 403.
    /// AllowDemo is only for clearly demo-only screens (DemoGuide/SimulateFraud).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class RequireRoleAttribute : ActionFilterAttribute
    {
        private readonly string[] _roles;
        public bool AllowDemo { get; set; }
        /// <summary>Also allow a verified national-identity (beneficiary) session.</summary>
        public bool AllowBeneficiarySession { get; set; }

        public RequireRoleAttribute(params string[] roles) => _roles = roles;

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var http = context.HttpContext;

            if (context.ActionDescriptor.EndpointMetadata.OfType<AllowGuestAttribute>().Any())
                return;
            if (AllowDemo && DemoMode.IsEnabled)
                return;

            var role = CurrentActor.Role(http);
            var db = http.RequestServices.GetService(typeof(CareConnectContext)) as CareConnectContext;

            // The session claim must still match a live, active account.
            if (db != null && role == Roles.Doctor)
            {
                var doctorId = CurrentActor.DoctorId(http);
                if (!db.Doctors.Any(d => d.Id == doctorId && d.IsActive))
                    role = Roles.Guest;
            }
            else if (db != null && role != Roles.Guest)
            {
                var userId = CurrentActor.UserId(http);
                var accountRole = db.Users.Where(u => u.Id == userId && u.IsActive)
                    .Select(u => u.Role).FirstOrDefault();
                role = accountRole == null ? Roles.Guest : Roles.Normalize(accountRole);
            }

            if (_roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)))
                return;

            if (AllowBeneficiarySession && db != null)
            {
                var ssn = CurrentActor.EligibilitySsn(http);
                if (!string.IsNullOrEmpty(ssn) && db.Beneficiaries.Any(b => b.SSN == ssn && b.IsActive))
                    return;
            }

            if (role == Roles.Guest)
            {
                if (WantsJson(http))
                {
                    context.Result = new JsonResult(new { success = false, error = "Login required." })
                    { StatusCode = StatusCodes.Status401Unauthorized };
                }
                else if (_roles.Contains(Roles.Doctor) && _roles.Length == 1)
                {
                    context.Result = new RedirectResult("/Doctor/Login");
                }
                else
                {
                    context.Result = new RedirectResult("/?loginPrompt=true");
                }
                return;
            }

            // Logged in, but with the wrong role: hard 403 (no silent redirect home).
            if (WantsJson(http))
            {
                context.Result = new JsonResult(new { success = false, error = "Forbidden for your role." })
                { StatusCode = StatusCodes.Status403Forbidden };
            }
            else
            {
                context.Result = new ContentResult
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                    ContentType = "text/html; charset=utf-8",
                    Content = "<div dir=\"rtl\" style=\"font-family:sans-serif;padding:40px;text-align:center\">" +
                              "<h2>403 — الصفحة دي مش من صلاحيات حسابك</h2>" +
                              "<p>كل دور في النظام بيشوف اللي يخصه بس. لو شايف إن ده خطأ، تواصل مع الإدارة.</p>" +
                              "<a href=\"/\">الرجوع للرئيسية</a></div>"
                };
            }
        }

        private static bool WantsJson(HttpContext http)
        {
            var accept = http.Request.Headers.Accept.ToString();
            return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase)
                   || http.Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                   || http.Request.Path.Value?.Contains("Get", StringComparison.OrdinalIgnoreCase) == true
                      && http.Request.Path.Value!.Contains("Count", StringComparison.OrdinalIgnoreCase);
        }
    }
}
