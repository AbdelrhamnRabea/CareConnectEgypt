using System;

namespace CareConnectEgypt.Models
{
    public class Comment
    {
        public int Id { get; set; }
        public int PostId { get; set; } // معرف المنشور المرتبط
        public int UserId { get; set; } // معرف المستخدم
        public string UserName { get; set; } // اسم المستخدم
        public string Content { get; set; } // نص التعليق
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}