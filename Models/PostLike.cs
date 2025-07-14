using System;

namespace CareConnectEgypt.Models
{
    public class PostLike
    {
        public int Id { get; set; }
        public int PostId { get; set; } // معرف المنشور
        public int UserId { get; set; } // معرف المستخدم الذي أعجب
    }
}