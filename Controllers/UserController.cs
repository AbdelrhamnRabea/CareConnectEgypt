using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class UserController : Controller
    {
        private readonly CareConnectContext _context;

        public UserController(CareConnectContext context)
        {
            _context = context;
        }

        // Compatibility for other controllers that were calling static methods
        public static void EnsureUserDataInitialized() { /* DB is seeded at startup */ }

        public static User? GetUserById(int userId)
        {
            // Fallback: not available without context; callers in this refactor should use DB.
            // This is kept to avoid build errors in untouched code paths.
            return null;
        }

        // GET: Register
        public IActionResult Register()
        {
            if (IsUserLoggedIn())
                return RedirectToAction("Index", "Home");
            return View();
        }

        // POST: Register
        [HttpPost]
        public IActionResult Register(string FirstName, string LastName, int Age, string Gender,
                            string BloodType, int Height, int Weight, string? IsSmoking = null,
                            string Email = "", string Password = "", string PhoneNumber = "", string SSN = "",
                            string? MedicalHistory = null, string Governate = "", string City = "",
                            string? medicinesList = null, string? diseasesList = null,
                            bool HasInsurance = false, string? InsuranceType = null,
                            string? InsuranceCompany = null, string? InsurancePolicyNumber = null)
        {
            try
            {
                ViewBag.FirstName = FirstName;
                ViewBag.LastName = LastName;
                ViewBag.Age = Age;
                ViewBag.Gender = Gender;
                ViewBag.BloodType = BloodType;
                ViewBag.Height = Height;
                ViewBag.Weight = Weight;
                ViewBag.IsSmoking = IsSmoking;
                ViewBag.Email = Email;
                ViewBag.PhoneNumber = PhoneNumber;
                ViewBag.SSN = SSN;
                ViewBag.MedicalHistory = MedicalHistory;
                ViewBag.Governate = Governate;
                ViewBag.City = City;
                ViewBag.MedicinesList = medicinesList;
                ViewBag.DiseasesList = diseasesList;
                ViewBag.HasInsurance = HasInsurance;
                ViewBag.InsuranceType = InsuranceType;
                ViewBag.InsuranceCompany = InsuranceCompany;
                ViewBag.InsurancePolicyNumber = InsurancePolicyNumber;

                if (string.IsNullOrWhiteSpace(FirstName)) ModelState.AddModelError("FirstName", "First name is required");
                if (string.IsNullOrWhiteSpace(LastName)) ModelState.AddModelError("LastName", "Last name is required");
                if (Age <= 0 || Age > 110) ModelState.AddModelError("Age", "Age must be between 1 and 110");
                if (string.IsNullOrWhiteSpace(Gender)) ModelState.AddModelError("Gender", "Gender is required");
                if (string.IsNullOrWhiteSpace(BloodType)) ModelState.AddModelError("BloodType", "Blood type is required");
                if (string.IsNullOrWhiteSpace(Email)) ModelState.AddModelError("Email", "Email is required");
                else if (_context.Users.Any(u => u.Email.ToLower() == Email.Trim().ToLower()))
                    ModelState.AddModelError("Email", "Email already exists");
                var passwordError = CredentialSecurity.PasswordPolicyError(Password);
                if (passwordError != null) ModelState.AddModelError("Password", passwordError);
                if (string.IsNullOrWhiteSpace(PhoneNumber)) ModelState.AddModelError("PhoneNumber", "Phone number is required");
                if (string.IsNullOrWhiteSpace(SSN)) ModelState.AddModelError("SSN", "SSN is required");
                else if (_context.Users.Any(u => u.SSN == SSN.Trim()))
                    ModelState.AddModelError("SSN", "SSN already exists");
                if (string.IsNullOrWhiteSpace(Governate)) ModelState.AddModelError("Governate", "Governorate is required");
                if (string.IsNullOrWhiteSpace(City)) ModelState.AddModelError("City", "City is required");

                if (!ModelState.IsValid)
                {
                    Console.WriteLine("REGISTER INVALID: " + string.Join(" | ", ModelState.SelectMany(kv => kv.Value.Errors.Select(e => kv.Key + ": " + (e.ErrorMessage ?? e.Exception?.Message)))));
                    return View();
                }

                if (!Enum.TryParse<User.Genders>(Gender, out var userGender))
                {
                    ModelState.AddModelError("Gender", "Invalid gender");
                    return View();
                }
                if (!Enum.TryParse<User.BloodTypes>(BloodType, out var userBloodType))
                {
                    ModelState.AddModelError("BloodType", "Invalid blood type");
                    return View();
                }

                bool.TryParse(IsSmoking, out var isSmoking);

                var newUser = new User
                {
                    FirstName = FirstName.Trim(),
                    LastName = LastName.Trim(),
                    Age = Age,
                    Gender = userGender,
                    BloodType = userBloodType,
                    Height = Height,
                    Weight = Weight,
                    IsSmoking = isSmoking,
                    MedicinesList = medicinesList?.Trim(),
                    DiseasesList = diseasesList?.Trim(),
                    MedicalHistory = MedicalHistory?.Trim() ?? "",
                    Email = Email.Trim(),
                    Password = CredentialSecurity.HashPassword(Password),
                    PhoneNumber = PhoneNumber.Trim(),
                    SSN = SSN.Trim(),
                    Governate = Governate.Trim(),
                    City = City.Trim(),
                    HasInsurance = HasInsurance,
                    InsuranceType = InsuranceType,
                    InsuranceCompany = InsuranceCompany,
                    InsurancePolicyNumber = InsurancePolicyNumber,
                    Role = "Patient",
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                _context.Users.Add(newUser);
                _context.SaveChanges();

                LoginUser(newUser);

                TempData["SuccessMessage"] = $"Welcome {newUser.FirstName}! Account created successfully.";
                TempData["WelcomeMessage"] = $"Welcome, {newUser.FirstName}";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                Console.WriteLine("REGISTER ERROR: " + ex);
                ModelState.AddModelError("", "An error occurred while registering. Please try again.");
                ViewBag.RegistrationError = "An error occurred while registering. Please try again.";
                return View();
            }
        }

        // POST: Login (patient/admin)
        [HttpPost]
        public IActionResult Login(string email, string password, string? returnUrl = null)
        {
            var emailNorm = (email ?? "").Trim().ToLower();
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var lockKey = $"login:user:{emailNorm}|{ip}";
            if (AttemptLimiter.IsLocked(lockKey))
            {
                TempData["ErrorMessage"] = "محاولات دخول كتير غلط. استنى شوية وحاول تاني.";
                return RedirectToAction("Index", "Home");
            }
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == emailNorm && u.IsActive);
            var needsRehash = false;
            var passwordOk = user != null &&
                CredentialSecurity.VerifyPassword(user.Password, password, out needsRehash);

            if (user != null && passwordOk)
            {
                AttemptLimiter.RecordSuccess(lockKey);
                if (needsRehash)
                    user.Password = CredentialSecurity.HashPassword(password);
                LoginUser(user);
                user.LastLoginDate = DateTime.Now;
                _context.SaveChanges();

                TempData["SuccessMessage"] = $"Welcome {user.FirstName}!";

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return Roles.Normalize(user.Role) switch
                {
                    Roles.Admin => RedirectToAction("Index", "Admin"),
                    Roles.Pharmacy => RedirectToAction("PharmacyQueue", "Refill"),
                    Roles.Courier => RedirectToAction("CourierQueue", "Refill"),
                    Roles.Oversight => RedirectToAction("Index", "Oversight"),
                    _ => RedirectToAction("Index", "Home")
                };
            }

            AttemptLimiter.RecordFailure(lockKey, 5, TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15));
            TempData["ErrorMessage"] = "Invalid email or password";
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
                return Redirect(referer + (referer.Contains("?") ? "&" : "?") + "loginPrompt=true");
            return RedirectToAction("Index", "Home");
        }

        // GET: Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "Logged out successfully";
            return RedirectToAction("Index", "Home");
        }

        private void LoginUser(User user)
        {
            // One identity per session: a user login ends any doctor session.
            HttpContext.Session.Remove("DoctorId");
            HttpContext.Session.Remove("DoctorName");
            HttpContext.Session.Remove("DoctorEmail");
            HttpContext.Session.Remove("DoctorSpecialty");
            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserName", user.FirstName);
            HttpContext.Session.SetString("UserFullName", user.FullName);
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserRole", Roles.Normalize(user.Role));
        }

        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId").HasValue;
        }

        public User? GetCurrentUser()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId.HasValue)
                return _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            return null;
        }

        [HttpGet]
        public IActionResult GetCurrentUserInfo()
        {
            var user = GetCurrentUser();
            if (user != null)
            {
                return Json(new
                {
                    isLoggedIn = true,
                    name = user.FirstName,
                    fullName = user.FullName,
                    email = user.Email,
                    role = user.Role
                });
            }
            return Json(new { isLoggedIn = false });
        }
    }
}
