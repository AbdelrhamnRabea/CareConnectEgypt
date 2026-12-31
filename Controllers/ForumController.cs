using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt.Controllers
{
    public class ForumController : Controller
    {
        private readonly CareConnectContext _context;
        public ForumController(CareConnectContext context) { _context = context; }

        private IActionResult Forbidden()
        {
            TempData["ErrorMessage"] = "ليس لديك صلاحية لتعديل هذا المحتوى.";
            return RedirectToAction(nameof(Index));
        }

        private bool IsSessionValid()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userName = HttpContext.Session.GetString("UserName");
            var userFullName = HttpContext.Session.GetString("UserFullName");
            if (!userId.HasValue || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(userFullName)) return false;
            return _context.Users.Any(u => u.Id == userId.Value && u.IsActive);
        }

        public IActionResult Index()
        {
            var posts = _context.ForumPosts
                .Include(p => p.Comments)
                .OrderByDescending(p => p.CreatedAt)
                .ToList();
            return View(posts);
        }

        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult Create()
        {
            if (!IsSessionValid())
            {
                TempData["ErrorMessage"] = "Session expired. Please login again.";
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult Create(string Content)
        {
            if (!IsSessionValid())
            {
                TempData["ErrorMessage"] = "Session expired. Please login again.";
                return RedirectToAction("Index", "Home");
            }
            if (string.IsNullOrWhiteSpace(Content))
            {
                ViewBag.Error = "Content is required.";
                return View();
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) { TempData["ErrorMessage"] = "Please login again."; return RedirectToAction("Index", "Home"); }
            var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null) { TempData["ErrorMessage"] = "User not found. Please login again."; return RedirectToAction("Index", "Home"); }

            var trimmed = Content.Trim();
            _context.ForumPosts.Add(new ForumPost
            {
                Title = trimmed.Length > 60 ? trimmed.Substring(0, 60) : trimmed,
                Content = trimmed,
                CreatedAt = DateTime.Now,
                UserId = user.Id,
                UserName = user.FullName
            });
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult Edit(int id)
        {
            var post = _context.ForumPosts.FirstOrDefault(p => p.Id == id);
            if (post == null || !IsCurrentUserOwner(post)) return Forbidden();
            return View(post);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult Edit(int id, string Content)
        {
            var post = _context.ForumPosts.FirstOrDefault(p => p.Id == id);
            if (post == null || !IsCurrentUserOwner(post)) return Forbidden();
            if (string.IsNullOrWhiteSpace(Content)) { ViewBag.Error = "Content is required."; return View(post); }
            post.Content = Content;
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult Delete(int id)
        {
            var post = _context.ForumPosts.Include(p => p.Comments).FirstOrDefault(p => p.Id == id);
            if (post == null || !IsCurrentUserOwner(post)) return Forbidden();
            _context.Comments.RemoveRange(_context.Comments.Where(c => c.PostId == post.Id));
            _context.ForumPosts.Remove(post);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult AddComment(int postId, string commentContent)
        {
            if (!IsSessionValid()) { TempData["ErrorMessage"] = "Session expired. Please login again."; return RedirectToAction("Index", "Home"); }
            if (string.IsNullOrWhiteSpace(commentContent)) { TempData["CommentError"] = "Comment cannot be empty."; return RedirectToAction("Index"); }
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) { TempData["ErrorMessage"] = "Please login again."; return RedirectToAction("Index", "Home"); }
            var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null) { TempData["ErrorMessage"] = "User not found. Please login again."; return RedirectToAction("Index", "Home"); }

            var post = _context.ForumPosts.FirstOrDefault(p => p.Id == postId);
            if (post == null) { TempData["ErrorMessage"] = "Post not found."; return RedirectToAction("Index"); }

            _context.Comments.Add(new Comment
            {
                PostId = postId,
                UserId = user.Id,
                UserName = user.FullName,
                Content = commentContent.Trim(),
                CreatedAt = DateTime.Now
            });
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        private bool IsUserLoggedIn() => HttpContext.Session.GetInt32("UserId").HasValue;
        private bool IsCurrentUserOwner(ForumPost post)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return false;
            if (post.UserId == userId.Value) return true;
            // allow admin to manage posts
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }
        private bool IsCurrentUserCommentOwner(Comment comment)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return false;
            if (comment.UserId == userId.Value) return true;
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult EditComment(int id)
        {
            var comment = _context.Comments.FirstOrDefault(c => c.Id == id);
            if (comment == null || !IsCurrentUserCommentOwner(comment)) return Forbidden();
            return View(comment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult EditComment(int id, string Content)
        {
            var comment = _context.Comments.FirstOrDefault(c => c.Id == id);
            if (comment == null || !IsCurrentUserCommentOwner(comment)) return Forbidden();
            if (string.IsNullOrWhiteSpace(Content)) { ViewBag.Error = "Content is required."; return View(comment); }
            comment.Content = Content;
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole(Roles.Patient, Roles.Admin)]
        public IActionResult DeleteComment(int id)
        {
            var comment = _context.Comments.FirstOrDefault(c => c.Id == id);
            if (comment == null || !IsCurrentUserCommentOwner(comment)) return Forbidden();
            _context.Comments.Remove(comment);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}
