using System.ComponentModel.DataAnnotations;

namespace CareConnectEgypt.Models
{
	public class Message
	{
		public int Id { get; set; }

		[Required]
		public int SenderId { get; set; }

		[Required]
		public int ReceiverId { get; set; }

		[Required]
		[StringLength(1000)]
		public string Content { get; set; } = string.Empty;

		public DateTime SentDate { get; set; } = DateTime.Now;

		public bool IsRead { get; set; } = false;

		public MessageType Type { get; set; } = MessageType.General;

		// Navigation Properties
		public User Sender { get; set; } = new User();
		public User Receiver { get; set; } = new User();

		// Helper methods
		public string GetTimeAgo()
		{
			var timeSpan = DateTime.Now - SentDate;

			if (timeSpan.Days > 0)
				return $"منذ {timeSpan.Days} يوم";
			else if (timeSpan.Hours > 0)
				return $"منذ {timeSpan.Hours} ساعة";
			else if (timeSpan.Minutes > 0)
				return $"منذ {timeSpan.Minutes} دقيقة";
			else
				return "منذ لحظات";
		}
	}

	public enum MessageType
	{
		General = 1,
		Appointment = 2,
		Review = 3,
		System = 4
	}
}