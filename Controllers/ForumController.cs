using CareConnectEgypt.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CareConnectEgypt.Controllers
{
    public class ForumController : Controller
    {
        private static List<ForumPost> _posts = new List<ForumPost>();
        private static int _nextId = 1;
        private static List<Comment> _comments = new List<Comment>();
        private static int _nextCommentId = 1;

        // دالة مساعدة للتحقق من صحة الجلسة
        private bool IsSessionValid()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userName = HttpContext.Session.GetString("UserName");
            var userFullName = HttpContext.Session.GetString("UserFullName");

            // التحقق من وجود البيانات الأساسية في الجلسة
            if (!userId.HasValue || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(userFullName))
            {
                return false;
            }

            // التحقق من أن المستخدم موجود في قاعدة البيانات
            var user = UserController.GetUserById(userId.Value);
            return user != null;
        }

        // عرض كل المنشورات
        public IActionResult Index()
        {
            // Ensure user data is initialized
            UserController.EnsureUserDataInitialized();

            // إضافة منشورين ثابتين كمثال إذا كانت القائمة فارغة
            if (_posts.Count == 0)
            {
                _posts.Add(new ForumPost
                {
                    Id = _nextId++,
                    Content = "مرحباً بالجميع! أود مشاركة بعض النصائح المهمة للوقاية من أمراض القلب:\n<ul><li>ممارسة الرياضة بانتظام لمدة 30 دقيقة يومياً</li><li>تجنب التدخين والكحول</li><li>تناول نظام غذائي صحي غني بالخضروات والفواكه</li><li>الفحص الدوري للكوليسترول وضغط الدم</li></ul>هل لديكم أسئلة حول هذا الموضوع؟",
                    CreatedAt = DateTime.Now.AddHours(-2),
                    UserId = 1,
                    UserName = "د. أحمد محمد"
                });
                _posts.Add(new ForumPost
                {
                    Id = _nextId++,
                    Content = "أبحث عن طبيب أسنان جيد في منطقة المعادي. هل يمكن لأحد أن يوصي بطبيب موثوق؟ أحتاج لعلاج تقويم الأسنان وأريد طبيباً ذو خبرة في هذا المجال.",
                    CreatedAt = DateTime.Now.AddHours(-3),
                    UserId = 2,
                    UserName = "فاطمة علي"
                });
                // إضافة تعليقات ثابتة للمنشورين
                _comments.Add(new Comment
                {
                    Id = _nextCommentId++,
                    PostId = 1,
                    UserId = 3,
                    UserName = "سارة أحمد",
                    Content = "شكرًا دكتور على هذه النصائح المفيدة! هل المشي السريع يعتبر رياضة كافية؟",
                    CreatedAt = DateTime.Now.AddHours(-1)
                });
                _comments.Add(new Comment
                {
                    Id = _nextCommentId++,
                    PostId = 1,
                    UserId = 1,
                    UserName = "د. أحمد محمد",
                    Content = "نعم سارة، المشي السريع ممتاز! خاصة إذا كان لمدة 30-45 دقيقة يومياً.",
                    CreatedAt = DateTime.Now.AddMinutes(-30)
                });
                _comments.Add(new Comment
                {
                    Id = _nextCommentId++,
                    PostId = 2,
                    UserId = 4,
                    UserName = "محمد حسن",
                    Content = "أوصي بد. خالد عبدالله في شارع 9، عنده خبرة ممتازة في التقويم",
                    CreatedAt = DateTime.Now.AddMinutes(-90)
                });
                _comments.Add(new Comment
                {
                    Id = _nextCommentId++,
                    PostId = 2,
                    UserId = 5,
                    UserName = "نورا أحمد",
                    Content = "د. سارة محمود في شارع النصر ممتازة أيضاً! عالجت أسناني عندها",
                    CreatedAt = DateTime.Now.AddMinutes(-60)
                });
            }
            return View(_posts.OrderByDescending(p => p.CreatedAt).ToList());
        }

        // عرض نموذج إضافة منشور
        public IActionResult Create()
        {
            // Ensure user data is initialized
            UserController.EnsureUserDataInitialized();

            if (!IsSessionValid())
            {
                TempData["ErrorMessage"] = "انتهت جلسة العمل. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // إضافة منشور جديد
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(string Content)
        {
            // Ensure user data is initialized
            UserController.EnsureUserDataInitialized();

            if (!IsSessionValid())
            {
                TempData["ErrorMessage"] = "انتهت جلسة العمل. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }
            if (string.IsNullOrWhiteSpace(Content))
            {
                ViewBag.Error = "المحتوى مطلوب";
                return View();
            }
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "انتهت جلسة العمل. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }
            // التحقق من أن المستخدم موجود في قاعدة البيانات
            var user = UserController.GetUserById(userId.Value);
            if (user == null)
            {
                TempData["ErrorMessage"] = "المستخدم غير موجود. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }

            var post = new ForumPost
            {
                Id = _nextId++,
                Content = Content,
                CreatedAt = DateTime.Now,
                UserId = userId.Value,
                UserName = $"{user.FirstName} {user.LastName}"
            };
            _posts.Add(post);
            return RedirectToAction("Index");
        }

        // عرض نموذج التعديل
        public IActionResult Edit(int id)
        {
            var post = _posts.FirstOrDefault(p => p.Id == id);
            if (post == null || !IsCurrentUserOwner(post))
                return Forbid();
            return View(post);
        }

        // تنفيذ التعديل
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, string Content)
        {
            var post = _posts.FirstOrDefault(p => p.Id == id);
            if (post == null || !IsCurrentUserOwner(post))
                return Forbid();
            if (string.IsNullOrWhiteSpace(Content))
            {
                ViewBag.Error = "المحتوى مطلوب";
                return View(post);
            }
            post.Content = Content;
            return RedirectToAction("Index");
        }

        // حذف منشور
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var post = _posts.FirstOrDefault(p => p.Id == id);
            if (post == null || !IsCurrentUserOwner(post))
                return Forbid();
            _posts.Remove(post);
            return RedirectToAction("Index");
        }

        // إضافة تعليق جديد
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddComment(int postId, string commentContent)
        {
            // Ensure user data is initialized
            UserController.EnsureUserDataInitialized();

            if (!IsSessionValid())
            {
                TempData["ErrorMessage"] = "انتهت جلسة العمل. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }
            if (string.IsNullOrWhiteSpace(commentContent))
            {
                TempData["CommentError"] = "لا يمكن إضافة تعليق فارغ";
                return RedirectToAction("Index");
            }
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                TempData["ErrorMessage"] = "انتهت جلسة العمل. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }
            // التحقق من أن المستخدم موجود في قاعدة البيانات
            var user = UserController.GetUserById(userId.Value);
            if (user == null)
            {
                TempData["ErrorMessage"] = "المستخدم غير موجود. يرجى تسجيل الدخول مرة أخرى";
                return RedirectToAction("Index", "Home");
            }

            var comment = new Comment
            {
                Id = _nextCommentId++,
                PostId = postId,
                UserId = userId.Value,
                UserName = $"{user.FirstName} {user.LastName}",
                Content = commentContent,
                CreatedAt = DateTime.Now
            };
            _comments.Add(comment);
            return RedirectToAction("Index");
        }

        // التحقق من تسجيل الدخول
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId").HasValue;
        }

        // التحقق من ملكية المنشور
        private bool IsCurrentUserOwner(ForumPost post)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return false;
            return post.UserId == userId.Value;
        }

        // التحقق من ملكية التعليق
        private bool IsCurrentUserCommentOwner(Comment comment)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return false;
            return comment.UserId == userId.Value;
        }

        // عرض نموذج تعديل التعليق
        public IActionResult EditComment(int id)
        {
            var comment = _comments.FirstOrDefault(c => c.Id == id);
            if (comment == null || !IsCurrentUserCommentOwner(comment))
                return Forbid();
            return View(comment);
        }

        // تنفيذ تعديل التعليق
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditComment(int id, string Content)
        {
            var comment = _comments.FirstOrDefault(c => c.Id == id);
            if (comment == null || !IsCurrentUserCommentOwner(comment))
                return Forbid();
            if (string.IsNullOrWhiteSpace(Content))
            {
                ViewBag.Error = "المحتوى مطلوب";
                return View(comment);
            }
            comment.Content = Content;
            return RedirectToAction("Index");
        }

        // حذف تعليق
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteComment(int id)
        {
            var comment = _comments.FirstOrDefault(c => c.Id == id);
            if (comment == null || !IsCurrentUserCommentOwner(comment))
                return Forbid();
            _comments.Remove(comment);
            return RedirectToAction("Index");
        }
    }
}