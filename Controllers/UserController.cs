using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;

namespace CareConnectEgypt.Controllers
{
	public class UserController : Controller
	{
		private static List<User> _users = new List<User>();
		private static bool _isUserDataInitialized = false;

		// Initialize sample user data
		public static void EnsureUserDataInitialized()
		{
			if (!_isUserDataInitialized)
			{
				InitializeSampleUsers();
				_isUserDataInitialized = true;
			}
		}

		private static void InitializeSampleUsers()
		{
			_users.Clear();

			_users.AddRange(new List<CareConnectEgypt.Models.User>
			{
				new CareConnectEgypt.Models.User
				{
					Id = 1,
					FirstName = "أحمد",
					LastName = "محمد علي",
					Age = 35,
					Gender = CareConnectEgypt.Models.User.Genders.Male,
					BloodType = CareConnectEgypt.Models.User.BloodTypes.Aplus,
					Height = 175,
					Weight = 80,
					IsSmoking = false,
					Medicines = new List<string> { "إنسولين", "ميتفورمين" },
					Diseases = new List<string> { "السكري", "ضغط الدم" },
					MedicalHistory = "تاريخ مرضي للسكري من النوع الثاني منذ 5 سنوات",
					Email = "ahmed@example.com",
					Password = "123456",
					PhoneNumber = "01012345678",
					SSN = "29801011234567",
					Governate = "القاهرة",
					City = "مدينة نصر"
				},
				new CareConnectEgypt.Models.User
				{
					Id = 2,
					FirstName = "فاطمة",
					LastName = "أحمد سالم",
					Age = 28,
					Gender = CareConnectEgypt.Models.User.Genders.Female,
					BloodType = CareConnectEgypt.Models.User.BloodTypes.Oplus,
					Height = 165,
					Weight = 60,
					IsSmoking = false,
					Medicines = new List<string> { "فنتولين", "سيتريزين" },
					Diseases = new List<string> { "الربو", "الحساسية" },
					MedicalHistory = "ربو مزمن وحساسية موسمية",
					Email = "fatima@example.com",
					Password = "123456",
					PhoneNumber = "01098765432",
					SSN = "29505051234567",
					Governate = "الإسكندرية",
					City = "سموحة"
				}
			});
		}

		// GET: Show the registration form
		public IActionResult Register()
		{
			// If user is already logged in, redirect to home
			if (IsUserLoggedIn())
			{
				return RedirectToAction("Index", "Home");
			}
			return View();
		}

		// POST: Handle form submission
		[HttpPost]
		public IActionResult Register(string FirstName, string LastName, int Age, string Gender,
							string BloodType, int Height, int Weight, string IsSmoking,
							string Email, string Password, string PhoneNumber, string SSN,
							string MedicalHistory, string Governate, string City,
							string medicinesList, string diseasesList)
		{
			try
			{
				// Ensure user data is initialized
				EnsureUserDataInitialized();
				// Store all form data in ViewBag to preserve user input
				ViewBag.FirstName = FirstName;
				ViewBag.LastName = LastName;
				ViewBag.Age = Age;
				ViewBag.Gender = Gender;
				ViewBag.BloodType = BloodType;
				ViewBag.Height = Height;
				ViewBag.Weight = Weight;
				ViewBag.IsSmoking = IsSmoking;
				ViewBag.Email = Email;
				ViewBag.Password = Password;
				ViewBag.PhoneNumber = PhoneNumber;
				ViewBag.SSN = SSN;
				ViewBag.MedicalHistory = MedicalHistory;
				ViewBag.Governate = Governate;
				ViewBag.City = City;
				ViewBag.MedicinesList = medicinesList;
				ViewBag.DiseasesList = diseasesList;

				// Validate required fields
				if (string.IsNullOrEmpty(FirstName))
					ModelState.AddModelError("FirstName", "الاسم الأول مطلوب");

				if (string.IsNullOrEmpty(LastName))
					ModelState.AddModelError("LastName", "الاسم الأخير مطلوب");

				if (Age <= 0 || Age > 110)
					ModelState.AddModelError("Age", "العمر يجب أن يكون بين 1 و 110 سنة");

				if (string.IsNullOrEmpty(Gender))
					ModelState.AddModelError("Gender", "الجنس مطلوب");

				if (string.IsNullOrEmpty(BloodType))
					ModelState.AddModelError("BloodType", "فصيلة الدم مطلوبة");

				if (string.IsNullOrEmpty(Email))
					ModelState.AddModelError("Email", "البريد الإلكتروني مطلوب");
				else
				{
					// Check if email already exists
					if (_users.Any(u => u.Email.Equals(Email, StringComparison.OrdinalIgnoreCase)))
					{
						ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم بالفعل");
					}
				}

				if (string.IsNullOrEmpty(Password))
					ModelState.AddModelError("Password", "كلمة المرور مطلوبة");

				if (string.IsNullOrEmpty(PhoneNumber))
					ModelState.AddModelError("PhoneNumber", "رقم الهاتف مطلوب");

				if (string.IsNullOrEmpty(SSN))
					ModelState.AddModelError("SSN", "الرقم القومي مطلوب");
				else
				{
					// Check if SSN already exists
					if (_users.Any(u => u.SSN == SSN))
					{
						ModelState.AddModelError("SSN", "الرقم القومي مستخدم بالفعل");
					}
				}

				if (string.IsNullOrEmpty(Governate))
					ModelState.AddModelError("Governate", "المحافظة مطلوبة");

				if (string.IsNullOrEmpty(City))
					ModelState.AddModelError("City", "المدينة مطلوبة");

				// If there are validation errors, return to the form with preserved data
				if (!ModelState.IsValid)
				{
					return View();
				}

				// Parse Gender enum
				if (!Enum.TryParse<User.Genders>(Gender, out User.Genders userGender))
				{
					ModelState.AddModelError("Gender", "الجنس المحدد غير صحيح");
					return View();
				}

				// Parse BloodType enum
				if (!Enum.TryParse<User.BloodTypes>(BloodType, out User.BloodTypes userBloodType))
				{
					ModelState.AddModelError("BloodType", "فصيلة الدم المحددة غير صحيحة");
					return View();
				}

				// Parse smoking status
				bool isSmoking = false;
				if (!string.IsNullOrEmpty(IsSmoking))
				{
					bool.TryParse(IsSmoking, out isSmoking);
				}

				// Parse medicines list
				List<string> medicines = new List<string>();
				if (!string.IsNullOrEmpty(medicinesList))
				{
					medicines = medicinesList.Split(',')
										   .Where(m => !string.IsNullOrWhiteSpace(m))
										   .Select(m => m.Trim())
										   .ToList();
				}

				// Parse diseases list
				List<string> diseases = new List<string>();
				if (!string.IsNullOrEmpty(diseasesList))
				{
					diseases = diseasesList.Split(',')
										 .Where(d => !string.IsNullOrWhiteSpace(d))
										 .Select(d => d.Trim())
										 .ToList();
				}

				// Create new user with ID
				var newUser = new User
				{
					Id = _users.Count + 1, // Simple ID generation
					FirstName = FirstName.Trim(),
					LastName = LastName.Trim(),
					Age = Age,
					Gender = userGender,
					BloodType = userBloodType,
					Height = Height,
					Weight = Weight,
					IsSmoking = isSmoking,
					Medicines = medicines,
					Diseases = diseases,
					MedicalHistory = MedicalHistory?.Trim() ?? "",
					Email = Email.Trim(),
					Password = Password,
					PhoneNumber = PhoneNumber.Trim(),
					SSN = SSN.Trim(),
					Governate = Governate.Trim(),
					City = City.Trim()
				};

				// Add user to static list
				_users.Add(newUser);

				// Log the user in automatically after registration
				LoginUser(newUser);

				// Success message
				TempData["SuccessMessage"] = $"مرحباً {FirstName} {LastName}! تم تسجيلك بنجاح";
				TempData["WelcomeMessage"] = $"أهلاً وسهلاً {FirstName}";

				// Redirect to home page
				return RedirectToAction("Index", "Home");
			}
			catch (Exception ex)
			{
				ModelState.AddModelError("", "حدث خطأ أثناء التسجيل. يرجى المحاولة مرة أخرى.");
				return View();
			}
		}

		// Login method
		[HttpPost]
		public IActionResult Login(string email, string password, string? returnUrl = null)
		{
			// Ensure user data is initialized
			EnsureUserDataInitialized();

			var user = _users.FirstOrDefault(u =>
				u.Email.Equals(email, StringComparison.OrdinalIgnoreCase) &&
				u.Password == password);

			if (user != null)
			{
				LoginUser(user);
				TempData["SuccessMessage"] = $"مرحباً {user.FirstName}! تم تسجيل الدخول بنجاح";

				// Redirect to the original requested URL if available
				if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
				{
					return Redirect(returnUrl);
				}

				// Default redirect to home
				return RedirectToAction("Index", "Home");
			}

			TempData["ErrorMessage"] = "البريد الإلكتروني أو كلمة المرور غير صحيحة";

			// Return to the referring page with login prompt if login failed
			string referer = Request.Headers["Referer"].ToString();
			if (!string.IsNullOrEmpty(referer))
			{
				return Redirect(referer + "?loginPrompt=true");
			}

			return RedirectToAction("Index", "Home");
		}

		// Logout method
		public IActionResult Logout()
		{
			HttpContext.Session.Clear();
			TempData["SuccessMessage"] = "تم تسجيل الخروج بنجاح";
			return RedirectToAction("Index", "Home");
		}

		// Helper method to login user (set session)
		private void LoginUser(User user)
		{
			// تعيين بيانات الجلسة
			HttpContext.Session.SetInt32("UserId", user.Id);
			HttpContext.Session.SetString("UserName", user.FirstName);
			HttpContext.Session.SetString("UserFullName", $"{user.FirstName} {user.LastName}");
			HttpContext.Session.SetString("UserEmail", user.Email);

			// التحقق من أن الجلسة تم تعيينها بنجاح
			var sessionUserId = HttpContext.Session.GetInt32("UserId");
			var sessionUserName = HttpContext.Session.GetString("UserName");

			if (!sessionUserId.HasValue || sessionUserId.Value != user.Id || string.IsNullOrEmpty(sessionUserName))
			{
				throw new InvalidOperationException("فشل في تعيين بيانات الجلسة");
			}
		}

		// Helper method to check if user is logged in
		private bool IsUserLoggedIn()
		{
			return HttpContext.Session.GetInt32("UserId").HasValue;
		}

		// Method to get current user info (can be called from views)
		public User GetCurrentUser()
		{
			// Ensure user data is initialized
			EnsureUserDataInitialized();

			var userId = HttpContext.Session.GetInt32("UserId");
			if (userId.HasValue)
			{
				return _users.FirstOrDefault(u => u.Id == userId.Value);
			}
			return null;
		}

		// API method to get current user info for AJAX calls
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
					fullName = $"{user.FirstName} {user.LastName}",
					email = user.Email
				});
			}
			return Json(new { isLoggedIn = false });
		}

		// Static method to get user by ID (for other controllers to access)
		public static User? GetUserById(int userId)
		{
			EnsureUserDataInitialized();
			return _users.FirstOrDefault(u => u.Id == userId);
		}
	}
}
