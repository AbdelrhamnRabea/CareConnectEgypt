# 🏥 CareConnect Egypt

ASP.NET Core 8 MVC healthcare platform for the Egyptian healthcare system: patients, doctors, clinics (private & governmental), hospitals, appointments, insurance requests, reviews, a community forum, and a real Groq-powered AI chat.

## Stack

- **Backend:** .NET 8 MVC, Entity Framework Core, SQLite (`careconnect.db`)
- **Auth:** session-based, role-aware (Admin / Doctor / Patient)
- **AI:** Groq OpenAI-compatible API (`openai/gpt-oss-20b`)
- **Frontend:** Razor views, Bootstrap 5, Arabic RTL layout with mobile account menu

## Quick start

```bash
dotnet restore
dotnet run --no-launch-profile --urls "http://0.0.0.0:5080;http://[::1]:5080"
```

Open `http://localhost:5080` (or on the LAN: `http://192.168.1.7:5080` — use your current Wi-Fi IPv4 if it changes).

On first run the app calls `DbSeeder.Seed` (`EnsureCreated()` + seed data), so `careconnect.db` is created and populated automatically — no migrations needed. The DB and data-protection keys are gitignored.

### AI chat setup (Groq)

Put your Groq key in the gitignored `appsettings.Local.json`:

```json
{
  "AI": {
    "ApiKey": "gsk_YOUR_KEY",
    "ApiUrl": "https://api.groq.com/openai/v1/chat/completions",
    "Model": "openai/gpt-oss-20b"
  }
}
```

You can also supply `AI__ApiKey` as an environment variable. Without a key the chat UI still loads but replies with a "service not configured" message. `/Chat/TestAPI` is a diagnostic endpoint that sends a test request to the configured AI provider.

## Demo accounts

Seeded by `Data/DbSeeder.cs` (same passwords in every seeded record):

| Role | Email | Password | Login page |
| --- | --- | --- | --- |
| Admin | `admin@careconnect.com` | `Admin@123` | Login modal on `/` (`POST /User/Login`) |
| Patient | `patient@careconnect.com` | `Patient@123` | Login modal on `/` |
| Patient | `fatma@careconnect.com` | `Patient@123` | Login modal on `/` |
| Patient | `mona@careconnect.com` | `Patient@123` | Login modal on `/` |
| Doctor | `dr.ahmed@careconnect.com` | `Doctor@123` | `/Doctor/Login` |
| Doctor | `dr.sara@careconnect.com` | `Doctor@123` | `/Doctor/Login` |
| Doctor | `dr.mohamed@careconnect.com` | `Doctor@123` | `/Doctor/Login` |
| Doctor | `dr.nour@careconnect.com` | `Doctor@123` | `/Doctor/Login` |

New doctors created by an admin get the default password `Doctor@123`.

The seed also creates 4 private clinics (one per doctor), 2 governmental clinics, 3 hospitals, 7 appointments, 3 reviews, 3 insurance requests, 3 hospital appointments, 3 forum posts, and 3 comments so every page has realistic demo content.

## Online access (Cloudflare Quick Tunnel)

From the workspace root run `start-online.bat`. It starts the app on port `5080` and `cloudflared.exe` with a public `https://....trycloudflare.com` URL.

- The tunnel is protected with HTTP Basic auth: user `careconnect`, password `CareConnect#2026` (set via `TUNNEL_AUTH_USER` / `TUNNEL_AUTH_PASS` in `start-online.bat`, enforced in `Program.cs` for Cloudflare requests only).
- LAN access (`http://192.168.1.7:5080`, or your current Wi-Fi IPv4) stays open without the prompt.
- Quick tunnel URLs change every time `cloudflared` restarts, and the PC must stay on while presenting.

## Configuration

| Setting | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `Data Source=careconnect.db` | SQLite DB path |
| `DB_PATH` env var | — | Overrides the DB path (used by smoke QA) |
| `DP_KEYS_PATH` env var | `App_Data/keys` | Persists data-protection keys so sessions survive restarts |
| `TUNNEL_AUTH_USER` / `TUNNEL_AUTH_PASS` | — | Basic auth for Cloudflare tunnel requests |
| `AI:ApiKey` / `AI:ApiUrl` / `AI:Model` | empty | Groq chat configuration |

Docker and Render deployment files (`Dockerfile`, `.dockerignore`, `render.yaml`) are included.

## Smoke QA

`qa/qa_get.py` and `qa/qa_post.py` cover every GET route and every POST action across Guest, Patient, Doctor, and Admin roles against an **isolated copy** of the DB. See [`qa/README.md`](qa/README.md) for the exact commands.

## Demo scope

This is a presentation/demo build, not a production deployment: passwords are stored in plain text, there is no rate limiting or password hashing, and no automated CI. Do not expose it to untrusted users or reuse credentials from real accounts.

---

## سريع للعرض (Arabic quick start)

1. شغّل `start-online.bat` من مجلد المشروع.
2. افتح رابط `trycloudflare.com` اللي هيظهر في نافذة Cloudflare، واكتب اليوزر `careconnect` والباسورد `CareConnect#2026`.
3. على الشبكة المحلية: `http://192.168.1.7:5080` (أو عنوان Wi-Fi الحالي) بدون كلمة سر.
4. حسابات التجربة: الأدمن `admin@careconnect.com` / `Admin@123`، مريض `patient@careconnect.com` / `Patient@123`، دكتور `dr.ahmed@careconnect.com` / `Doctor@123` (دخول الدكاترة من `/Doctor/Login`).
