using System;
using System.Collections.Generic; // Added for List

namespace CareConnectEgypt.Models
{
    public class ForumPost
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int UserId { get; set; } // صاحب المنشور
        public string UserName { get; set; } = string.Empty;

        // عدد الإعجابات
        public int LikesCount { get; set; } = 0;
        // هل المستخدم الحالي أعجب بالمنشور (للاستخدام في الـ View)
        public bool LikedByCurrentUser { get; set; } = false;
        // قائمة التعليقات (للاستخدام في الـ View)
        public List<Comment> Comments { get; set; } = new List<Comment>();
    }
}