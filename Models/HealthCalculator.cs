namespace CareConnectEgypt.Models
{
	public class HealthCalculator
	{
		public double Weight { get; set; } // الوزن بالكيلوجرام
		public double Height { get; set; } // الطول بالمتر
		public int Age { get; set; } // العمر
		public string Gender { get; set; } // النوع (ذكر/أنثى)
		public double BMI { get; set; } // مؤشر كتلة الجسم
		public double Calories { get; set; } // السعرات الحرارية اليومية
		public string Recommendation { get; set; } // النصيحة بناءً على BMI
	}
}
