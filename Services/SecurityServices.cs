using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace CareConnectEgypt.Services
{
    /// <summary>
    /// Password and OTP hashing (PBKDF2-HMAC-SHA256, per-secret random salt).
    /// Stored formats are self-describing so parameters can be raised later:
    ///   pwd1$iterations$saltB64$hashB64
    ///   otp1$iterations$saltB64$hashB64
    /// Legacy plaintext password rows verify once and are flagged for
    /// transparent rehashing on successful login. Legacy plaintext OTPs are
    /// never accepted (they are treated as expired/invalid).
    /// </summary>
    public static class CredentialSecurity
    {
        private const int PasswordIterations = 210_000;
        private const int OtpIterations = 50_000;
        private const int SaltBytes = 16;
        private const int HashBytes = 32;

        public static string HashPassword(string password) => Hash("pwd1", password, PasswordIterations);
        public static string HashOtp(string code) => Hash("otp1", (code ?? string.Empty).Trim(), OtpIterations);

        public static bool IsHashedPassword(string? stored) =>
            !string.IsNullOrEmpty(stored) && stored.StartsWith("pwd1$", StringComparison.Ordinal);

        public static bool IsHashedOtp(string? stored) =>
            !string.IsNullOrEmpty(stored) && stored.StartsWith("otp1$", StringComparison.Ordinal);

        /// <summary>Verify a password; needsRehash=true for legacy plaintext or weak parameters.</summary>
        public static bool VerifyPassword(string? stored, string? provided, out bool needsRehash)
        {
            needsRehash = false;
            if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(provided))
                return false;

            if (IsHashedPassword(stored))
            {
                var ok = Verify(stored, provided, out var iterations);
                needsRehash = ok && iterations < PasswordIterations;
                return ok;
            }

            // Legacy plaintext row: constant-time compare, then caller rehashes.
            var okLegacy = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(stored), Encoding.UTF8.GetBytes(provided));
            needsRehash = okLegacy;
            return okLegacy;
        }

        /// <summary>Verify an OTP against its hash. Plaintext (legacy) values never match.</summary>
        public static bool VerifyOtp(string? storedHash, string? provided)
        {
            if (!IsHashedOtp(storedHash) || string.IsNullOrWhiteSpace(provided))
                return false;
            return Verify(storedHash!, provided.Trim(), out _);
        }

        private static string Hash(string prefix, string secret, int iterations)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltBytes);
            var hash = Rfc2898DeriveBytes.Pbkdf2(secret, salt, iterations, HashAlgorithmName.SHA256, HashBytes);
            return $"{prefix}${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        private static bool Verify(string stored, string provided, out int iterations)
        {
            iterations = 0;
            try
            {
                var parts = stored.Split('$');
                if (parts.Length != 4 || !int.TryParse(parts[1], out iterations) || iterations <= 0)
                    return false;
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                if (salt.Length == 0 || expected.Length == 0)
                    return false;
                var actual = Rfc2898DeriveBytes.Pbkdf2(provided, salt, iterations,
                    HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>Minimum password policy for registration / staff / doctor creation.</summary>
        public static string? PasswordPolicyError(string? password)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 10)
                return "كلمة المرور لازم تكون 10 حروف على الأقل.";
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                return "كلمة المرور لازم تحتوي على حروف وأرقام.";
            return null;
        }

        /// <summary>Random one-time temporary password shown once to the creating admin.</summary>
        public static string NewTemporaryPassword()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnpqrstuvwxyz";
            const string digits = "23456789";
            const string symbols = "!@#$%*?";
            var all = upper + lower + digits + symbols;
            var chars = new List<char>
            {
                upper[RandomNumberGenerator.GetInt32(upper.Length)],
                lower[RandomNumberGenerator.GetInt32(lower.Length)],
                digits[RandomNumberGenerator.GetInt32(digits.Length)],
                symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
            };
            while (chars.Count < 16)
                chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
            // Fisher-Yates shuffle with a cryptographic RNG.
            for (var i = chars.Count - 1; i > 0; i--)
            {
                var j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }
            return new string(chars.ToArray());
        }
    }

    /// <summary>
    /// Demo-only in-memory OTP preview. The DB stores only the hash; in demo
    /// mode the generated code is kept in process memory so the simulated SMS
    /// preview can still be shown. Never populated outside DemoMode.
    /// </summary>
    public static class DemoOtpPreviewStore
    {
        private static readonly ConcurrentDictionary<string, string> Codes = new();

        public static void Set(string kind, int requestId, string code)
        {
            if (DemoMode.IsEnabled)
                Codes[$"{kind}:{requestId}"] = code;
        }

        public static string? Get(string kind, int requestId) =>
            DemoMode.IsEnabled && Codes.TryGetValue($"{kind}:{requestId}", out var code) ? code : null;
    }

    /// <summary>
    /// Small in-memory attempt limiter (login lockout, chat and eligibility/
    /// tracking throttling). Single-instance only: a multi-instance deployment
    /// needs a shared store (e.g. Redis) or the ASP.NET Core rate-limiting
    /// middleware backed by a distributed partition.
    /// </summary>
    public static class AttemptLimiter
    {
        private sealed class Entry
        {
            public int Count;
            public DateTime WindowStart;
            public DateTime LockedUntil;
        }

        private static readonly ConcurrentDictionary<string, Entry> Entries = new();
        private static readonly object Gate = new();

        public static bool IsLocked(string key)
        {
            lock (Gate)
                return Entries.TryGetValue(key, out var e) && e.LockedUntil > DateTime.UtcNow;
        }

        public static TimeSpan LockRemaining(string key)
        {
            lock (Gate)
            {
                if (Entries.TryGetValue(key, out var e) && e.LockedUntil > DateTime.UtcNow)
                    return e.LockedUntil - DateTime.UtcNow;
                return TimeSpan.Zero;
            }
        }

        /// <summary>Record a failed attempt; returns true when this failure triggers lockout.</summary>
        public static bool RecordFailure(string key, int maxFailures, TimeSpan window, TimeSpan lockDuration)
        {
            lock (Gate)
            {
                CleanupLocked();
                var now = DateTime.UtcNow;
                var entry = Entries.GetOrAdd(key, _ => new Entry { WindowStart = now });
                if (entry.LockedUntil > now)
                    return true;
                if (now - entry.WindowStart > window)
                {
                    entry.Count = 0;
                    entry.WindowStart = now;
                }
                entry.Count++;
                if (entry.Count >= maxFailures)
                {
                    entry.LockedUntil = now + lockDuration;
                    entry.Count = 0;
                    entry.WindowStart = now;
                    return true;
                }
                return false;
            }
        }

        public static void RecordSuccess(string key)
        {
            lock (Gate)
                Entries.TryRemove(key, out _);
        }

        /// <summary>Fixed-window quota (chat / eligibility / tracking). False when over quota.</summary>
        public static bool TryAcquire(string key, int maxPerWindow, TimeSpan window)
        {
            lock (Gate)
            {
                CleanupLocked();
                var now = DateTime.UtcNow;
                var entry = Entries.GetOrAdd(key, _ => new Entry { WindowStart = now });
                if (now - entry.WindowStart > window)
                {
                    entry.Count = 0;
                    entry.WindowStart = now;
                }
                if (entry.Count >= maxPerWindow)
                    return false;
                entry.Count++;
                return true;
            }
        }

        private static void CleanupLocked()
        {
            if (Entries.Count < 10_000)
                return;
            var cutoff = DateTime.UtcNow.AddHours(-1);
            foreach (var pair in Entries)
            {
                if (pair.Value.WindowStart < cutoff && pair.Value.LockedUntil < DateTime.UtcNow)
                    Entries.TryRemove(pair.Key, out _);
            }
        }
    }

    /// <summary>
    /// Upload validation for insurance/clinic attachments: extension allowlist,
    /// declared content-type match, 10MB cap, and magic-byte sniffing so a
    /// renamed executable/script is rejected even with a forged extension.
    /// Files keep living in private App_Data storage behind authorized download.
    /// </summary>
    public static class UploadValidator
    {
        public const long MaxBytes = 10 * 1024 * 1024;

        private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = new[] { "application/pdf" },
            [".jpg"] = new[] { "image/jpeg" },
            [".jpeg"] = new[] { "image/jpeg" },
            [".png"] = new[] { "image/png" },
            [".webp"] = new[] { "image/webp" }
        };

        /// <summary>Returns an Arabic error message, or null when the file is acceptable/absent.</summary>
        public static string? Validate(IFormFile? file, string label)
        {
            if (file == null || file.Length == 0)
                return null;
            if (file.Length > MaxBytes)
                return $"ملف {label} أكبر من الحد المسموح (10 ميجا). صغّر حجم الملف وحاول تاني.";

            var ext = Path.GetExtension(file.FileName ?? string.Empty);
            if (!Allowed.TryGetValue(ext, out var contentTypes))
                return $"نوع ملف {label} غير مسموح. المسموح: PDF أو صورة JPG/PNG/WebP بس.";

            var declared = (file.ContentType ?? string.Empty).Split(';')[0].Trim();
            if (!contentTypes.Contains(declared, StringComparer.OrdinalIgnoreCase))
                return $"نوع ملف {label} مش مطابق لامتداده. ارفع PDF أو صورة صحيحة.";

            Span<byte> header = stackalloc byte[12];
            int read;
            using (var stream = file.OpenReadStream())
                read = stream.Read(header);
            var head = header[..read];
            var magicOk = ext.ToLowerInvariant() switch
            {
                ".pdf" => head.Length >= 4 && head[0] == (byte)'%' && head[1] == (byte)'P' &&
                          head[2] == (byte)'D' && head[3] == (byte)'F',
                ".jpg" or ".jpeg" => head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF,
                ".png" => head.Length >= 8 && head[0] == 0x89 && head[1] == (byte)'P' &&
                          head[2] == (byte)'N' && head[3] == (byte)'G',
                ".webp" => head.Length >= 12 &&
                           Encoding.ASCII.GetString(head[..4]) == "RIFF" &&
                           Encoding.ASCII.GetString(head.Slice(8, 4)) == "WEBP",
                _ => false
            };
            return magicOk ? null : $"محتوى ملف {label} مش مطابق لنوعه. ارفع PDF أو صورة صحيحة.";
        }

        /// <summary>Save a validated file under a random name; returns the stored file name.</summary>
        public static string Save(IFormFile file, string directory, string prefix)
        {
            Directory.CreateDirectory(directory);
            var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            var fileName = $"{prefix}_{Guid.NewGuid():N}{ext}";
            using var fs = new FileStream(Path.Combine(directory, fileName), FileMode.Create);
            file.CopyTo(fs);
            return fileName;
        }
    }
}
