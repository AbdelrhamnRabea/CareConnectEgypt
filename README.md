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

Seeded by `Data/DbSeeder.cs` only when demo seeding is enabled (see below). Passwords are not published here; read them from your local seed configuration and never reuse them outside a local demo.

| Role | Email | Password | Login page |
| --- | --- | --- | --- |
| Admin | `admin@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` (`POST /User/Login`) |
| Patient | `patient@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` |
| Patient | `fatma@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` |
| Patient | `mona@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` |
| Doctor | `dr.ahmed@careconnect.com` | `[removed — set locally, do not publish]` | `/Doctor/Login` |
| Doctor | `dr.sara@careconnect.com` | `[removed — set locally, do not publish]` | `/Doctor/Login` |
| Doctor | `dr.mohamed@careconnect.com` | `[removed — set locally, do not publish]` | `/Doctor/Login` |
| Doctor | `dr.nour@careconnect.com` | `[removed — set locally, do not publish]` | `/Doctor/Login` |
| Pharmacy | `pharmacy@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` |
| Courier | `courier@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` |
| Oversight | `oversight@careconnect.com` | `[removed — set locally, do not publish]` | Login modal on `/` |

New doctors created by an admin without a password get a random temporary password shown once to the admin; there is no default password. Passwords and refill OTPs are stored only as PBKDF2 hashes.

The seed also creates 4 private clinics (one per doctor), 2 governmental clinics, 3 hospitals, 7 appointments, 3 reviews, 3 insurance requests, 3 hospital appointments, 3 forum posts, and 3 comments so every page has realistic demo content.

## Roles & medicine-delivery chain

Server-side role enforcement (`Services/RoleAuthorization.cs`, `[RequireRole]`) covers every
controller/action; navigation only shows what the signed-in role may open. Guests see public
catalogs, limited eligibility and tracking with national ID + reference code. Patients see only
their own appointments/requests/history. Doctors decide only on refills assigned to them.
Pharmacy prepares and seals approved requests, couriers accept a sealed package by its seal
code and confirm delivery with OTP + recipient national ID (beneficiary or verified guardian)
+ signature, oversight is read-only with masked personal data, and admin manages staff,
doctors and delivery exceptions (reassignment requires a written, audit-logged reason) but
cannot approve refills as a doctor or prepare/seal as pharmacy. Delivery states:
`DoctorApproved → PharmacyPreparing → PreparedSealed → AssignedCourier → OutForDelivery →
Delivered`, with `ReadyForPickup`, `DeliveryFailed` and `ReturnedToPharmacy` branches.
Admin staff management lives at `/Admin/Staff`, delivery exceptions at `/Admin/DeliveryExceptions`.

## Online access (Cloudflare Quick Tunnel)

From the workspace root run `start-online.bat`. It starts the app on port `5080` and `cloudflared.exe` with a public `https://....trycloudflare.com` URL.

- The tunnel is protected with HTTP Basic auth: user `careconnect`, password `[removed — rotate it]` (set via `TUNNEL_AUTH_USER` / `TUNNEL_AUTH_PASS` in `start-online.bat`, enforced in `Program.cs` for Cloudflare requests only).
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
| `DEMO_MODE` env var | `true` in Development, `false` otherwise | Enables only the demo guide, fraud simulation and simulated OTP previews. Role checks stay enforced. Keep `false` in Production |
| `SEED_DEMO_DATA` env var | follows `DEMO_MODE` | Seeds demo accounts/beneficiaries at startup. Keep `false` in Production |

Docker and Render deployment files (`Dockerfile`, `.dockerignore`, `render.yaml`) are included.

## Smoke QA

`qa/qa_get.py`, `qa/qa_post.py` and `qa/qa_national.py` cover every GET route, every legacy POST action, and the full national identity → OTP → doctor approval → delivery → receipt → fraud-block → audit-chain flow against an **isolated copy** of the DB. See [`qa/README.md`](qa/README.md) for the exact commands.

## National Identity & Chronic Refill Module (الوحدة الوطنية)

Additive module that extends the existing HIOC-style booking flow without touching any existing users, passwords, or login logic:

**`الرقم القومي (14) + قانون الانتفاع + الاسم الثلاثي` → «تحرى أحقية الانتفاع» → البطاقة العلاجية / مركز الإصدار / العيادة التابعة / حق القانون / حق الأم → حجز كشف بالطاقة الاستيعابية → طلب صرف متكرر دون حضور → OTP وإثبات حياة → موافقة الدكتور → تجهيز الصيدلية وتوصيل → إثبات استلام بـ OTP وتوقيع ورقم قومي → هيستوري طبي موحّد → سجل تدقيق موقّع بسلسلة Hash.**

- `Models/NationalHealthModels.cs` — 8 entities (`Beneficiary`, `GuardianContact`, `TreatmentProtocol`, `RefillRequest`, `ClinicSlotBooking`, `MedicalDocument`, `AuditEvent`, `InstitutionRequirement`).
- `Services/NationalHealthServices.cs` — `EgyptianNationalId` structural validation, swappable DI adapters (`ICivilRegistryAdapter`, `IHealthInsuranceAdapter`, `ISmsGateway`, `IShippingGateway`) implemented by `SimulatedNationalAdapters`, SHA-256 hash-chained `AuditService`, and `RefillGuardService` (`DECEASED`, `EXAM_OVERDUE`, `NO_REMOTE_APPROVAL`, `MAX_REFILLS`, `DUPLICATE`, `QUOTA`).
- `Data/NationalDbSeeder.cs` — `CREATE TABLE IF NOT EXISTS` in-place schema upgrade (safe on existing `careconnect.db` with `EnsureCreated()`) + clearly synthetic demo data; no real citizen data, and no POSTs to the live HIOC site.
- Controllers / views: `NationalIdentity` (eligibility, beneficiary card, guardians, history, capacity-aware slot booking, receipts & lookup), `Refill` (create, OTP, doctor approve/reject, pharmacy/delivery, delivery OTP + signature, tracking, fraud simulation), `Oversight` (live KPIs, institutional requirements matrix, hash-chain audit viewer + CSV export, demo guide).

### Synthetic demo beneficiaries (بيانات عرض وهمية)

| الحالة | الرقم القومي (وهمي) | قانون الانتفاع | الاسم الثلاثي | السيناريو |
| --- | --- | --- | --- | --- |
| ✅ سليمة | `28503120123456` | معاشات | هبة وليد الشاذلي | مؤهلة لصرف متكرر دون حضور + ولي أمر معتمد |
| ⚠️ كشف متأخر | `27806140124567` | موظفين | محمد السيد عبد الرحمن | `BLOCK_EXAM_OVERDUE` |
| ⛔ متوفاة | `29511201789012` | تكافل وكرامة | فاطمة حسن محمود | `BLOCK_DECEASED` (السجل المدني) |
| 🩺 موافقة الدكتور | `28204051234568` | أرامل | منى عبد الله حسن | `BLOCK_NO_REMOTE_APPROVAL` |
| 🔁 دورات مستنفدة | `29007091234569` | معاشات | سارة محمود علي | `BLOCK_MAX_REFILLS` |

Ready-made lookup codes: `RF-2026-0001` (delivered with OTP + signature), `RF-2026-0002` (pending doctor), `RF-2026-0003` (blocked after death), `BK-1001` (clinic booking receipt).

### Institutional dependencies (المطلوب من المؤسسات للتعميم)

`/Oversight/Institutions` lists 10 concrete requirements with the responsible entity, why it is needed, the ready adapter, and rollout phase (Pilot 100k → regional 5M → national 120M): HIOC beneficiary entitlement API, Civil Registry death check, Egypt Digital ID SSO, Ministry of Health / Pharmacists Syndicate remote-dispensing approval, shipping API with proof of delivery, licensed SMS/WhatsApp OTP gateway, HL7 FHIR lab integration, WORM audit + national hosting, GS1 drug serialization, and USSD/IVR channels for villages. `/Oversight/DemoGuide` is a 10-step live presentation script.

## Demo scope

This is a presentation/demo build, not yet a production deployment. Passwords/OTPs are PBKDF2-hashed, logins lock out after repeated failures, chat/eligibility/tracking are throttled (in-memory, single-instance), uploads are allowlisted (PDF/JPG/PNG/WebP, 10MB, magic-byte checked) into private storage, antiforgery tokens are enforced globally, and session/antiforgery cookies are Secure in real Production (demo off). Still missing before real patient data: a real SMS gateway, distributed rate limiting, automated CI/tests, and operational hardening. Do not reuse demo credentials outside a local demo.

---

## سريع للعرض (Arabic quick start)

1. شغّل `start-online.bat` من مجلد المشروع.
2. افتح رابط `trycloudflare.com` اللي هيظهر في نافذة Cloudflare، واكتب اليوزر `careconnect` والباسورد اللي عيّنته محليًا (مش منشور هنا).
3. على الشبكة المحلية: `http://192.168.1.7:5080` (أو عنوان Wi-Fi الحالي) بدون كلمة سر.
4. حسابات التجربة: الأدمن `admin@careconnect.com` / `[removed — set locally, do not publish]`، مريض `patient@careconnect.com` / `[removed — set locally, do not publish]`، دكتور `dr.ahmed@careconnect.com` / `[removed — set locally, do not publish]` (دخول الدكاترة من `/Doctor/Login`).
5. للعرض الوطني: ابدأ من `/Oversight/DemoGuide` أو «الهوية والصرف المتكرر» ← «تحرى أحقية الانتفاع»، واضغط على زر حالة وهمية لتعبئة الرقم القومي وقانون الانتفاع والاسم الثلاثي تلقائياً، ثم كمل المسار لحد إثبات الاستلام بـ OTP وتوقيع، وجرّب `/Refill/SimulateFraud` و`/Oversight/Institutions`.
