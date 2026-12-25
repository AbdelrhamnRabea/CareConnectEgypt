# 🏥 CareConnect Egypt - Healthcare Platform

[![.NET](https://img.shields.io/badge/.NET-8.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-8.0-green.svg)](https://dotnet.microsoft.com/apps/aspnet)
[![License](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A comprehensive healthcare platform designed specifically for the Egyptian healthcare system, connecting patients with healthcare providers, insurance services, and medical resources.

## 🌟 Features

### 👥 User Management
- Patient registration and profile management
- Medical history tracking
- Personal health information storage
- Insurance status management

### 👨‍⚕️ Doctor & Clinic Management
- Doctor profiles with specialties and experience
- Clinic listings (Private & Governmental)
- Working hours and consultation fees
- Location-based search and filtering

### 🏥 Hospital Services
- Hospital directory with specialties
- Appointment booking system
- Emergency appointment requests
- Hospital ratings and reviews

### 📅 Appointment System
- Easy appointment booking
- Appointment status tracking
- Doctor and patient notes
- Emergency appointment handling

### 🛡️ Insurance Services
- Insurance request management
- Medicine coverage requests
- Specialty-based insurance
- Request status tracking

### 💬 Community Features
- Health forum for discussions
- Q&A platform
- Community engagement
- Health tips and advice

### 🤖 AI-Powered Chat
- Medical consultation chatbot
- Symptom analysis
- Health guidance
- Integration with DeepSeek AI

### ⭐ Review & Rating System
- Patient reviews for clinics and doctors
- Rating system
- Helpful review tracking
- Quality assurance

### 🧮 Health Tools
- BMI calculator
- Health metrics tracking
- First aid information
- Health calculators

## 🚀 Getting Started

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 or VS Code
- SQL Server (for production) or SQLite (for development)

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/yourusername/CareConnectEgypt.git
   cd CareConnectEgypt
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Configure the application**
   - Copy `appsettings.Development.json` and modify as needed
   - Set up your database connection string
   - Configure DeepSeek API key (optional)

4. **Run the application**
   ```bash
   dotnet run
   ```

5. **Access the application**
   - Open your browser and navigate to `https://localhost:5001` or `http://localhost:5000`

## 🔧 Configuration

### DeepSeek AI Integration
To enable AI-powered medical chat, configure your DeepSeek API key in `appsettings.json`:

```json
{
  "DeepSeek": {
    "ApiKey": "your-api-key-here",
    "ApiUrl": "https://api.deepseek.com/v1/chat/completions"
  }
}
```

For detailed setup instructions, see [DEEPSEEK_SETUP.md](DEEPSEEK_SETUP.md).

### Database Configuration
The application uses Entity Framework Core. Configure your connection string in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CareConnectEgypt;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

## 📁 Project Structure

```
CareConnectEgypt/
├── Controllers/          # MVC Controllers
│   ├── AdminController.cs
│   ├── ChatController.cs
│   ├── ClinicController.cs
│   ├── DoctorController.cs
│   ├── ForumController.cs
│   ├── HomeController.cs
│   ├── HospitalController.cs
│   ├── InsuranceController.cs
│   ├── ReviewController.cs
│   └── UserController.cs
├── Models/              # Data Models
│   ├── User.cs
│   ├── Doctor.cs
│   ├── Clinic.cs
│   ├── Hospital.cs
│   ├── Appointment.cs
│   ├── InsuranceRequest.cs
│   ├── Review.cs
│   ├── ForumPost.cs
│   └── Message.cs
├── Views/               # Razor Views
│   ├── Home/
│   ├── Clinic/
│   ├── Hospital/
│   ├── Doctor/
│   ├── Insurance/
│   ├── Forum/
│   └── Shared/
├── wwwroot/            # Static Files
│   ├── css/
│   ├── js/
│   ├── img/
│   └── vendor/
├── Program.cs          # Application Entry Point
└── appsettings.json    # Configuration
```

## 🎯 Key Features Explained

### Multi-language Support
The platform supports both Arabic and English interfaces, making it accessible to all Egyptian users.

### Location-based Services
Users can find healthcare providers based on their governorate and city, ensuring convenient access to medical services.

### Comprehensive Booking System
- Clinic appointments
- Hospital appointments
- Emergency appointments
- Insurance requests

### Community Engagement
- Health forum for discussions
- Patient reviews and ratings
- Community-driven content

### AI-Powered Assistance
- Medical consultation chatbot
- Symptom analysis
- Health guidance and tips

## 🔒 Security Features

- Session management with secure cookies
- HTTPS enforcement in production
- Input validation and sanitization
- Secure API key management

## 🚀 Deployment

### Development
```bash
dotnet run --environment Development
```

### Production
```bash
dotnet publish -c Release
dotnet run --environment Production
```

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📝 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- Egyptian Ministry of Health for healthcare standards
- DeepSeek for AI integration
- Bootstrap for responsive design
- FontAwesome for icons

## 📞 Support

For support and questions:
- Create an issue in the GitHub repository
- Contact the development team
- Check the FAQ section in the application

## 🔄 Version History

- **v1.0.0** - Initial release with core healthcare features
- **v1.1.0** - Added AI chat integration
- **v1.2.0** - Enhanced insurance services
- **v1.3.0** - Improved community features

---

**CareConnect Egypt** - Connecting Egyptians to better healthcare services. 🇪🇬🏥 
