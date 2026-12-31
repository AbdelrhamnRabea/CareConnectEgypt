namespace CareConnectEgypt.Services
{
    /// <summary>
    /// Gates demo-only behaviour (open oversight/refill screens, simulated OTP
    /// previews, demo seeding). Enabled only when DEMO_MODE=true, or by default
    /// in the Development environment. Always off in Production unless
    /// DEMO_MODE=true is set explicitly.
    /// </summary>
    public static class DemoMode
    {
        public static bool IsEnabled
        {
            get
            {
                var flag = Environment.GetEnvironmentVariable("DEMO_MODE");
                if (bool.TryParse(flag, out var enabled))
                    return enabled;
                return string.Equals(
                    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                    "Development",
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        public static bool SeedDemoData
        {
            get
            {
                var flag = Environment.GetEnvironmentVariable("SEED_DEMO_DATA");
                if (bool.TryParse(flag, out var seed))
                    return seed;
                return IsEnabled;
            }
        }
    }
}
