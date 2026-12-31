using CareConnectEgypt.Data;
using CareConnectEgypt.Models;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace CareConnectEgypt.Controllers
{
    /// <summary>
    /// لوحة الرقابة للجهة + شاشة «إيه اللي محتاجينه من المؤسسات» عشان المشروع يكمل بدون توقف.
    /// </summary>
    [RequireRole(Roles.Oversight, Roles.Admin)]
    public class OversightController : Controller
    {
        private readonly CareConnectContext _db;
        private readonly AuditService _audit;

        public OversightController(CareConnectContext db, AuditService audit)
        {
            _db = db;
            _audit = audit;
        }


        public IActionResult Index()
        {
            var chain = _audit.VerifyChain();
            ViewBag.Chain = chain;
            ViewBag.Beneficiaries = _db.Beneficiaries.Count();
            ViewBag.Deceased = _db.Beneficiaries.Count(b => b.IsDeceased);
            ViewBag.Protocols = _db.TreatmentProtocols.Count(p => p.IsActive);
            ViewBag.RemoteEnabled = _db.TreatmentProtocols.Count(p => p.IsActive && p.AllowRemoteRefill);
            ViewBag.TotalRequests = _db.RefillRequests.Count();
            ViewBag.Delivered = _db.RefillRequests.Count(r => r.Status == nameof(RefillRequest.RequestStages.Delivered));
            ViewBag.Blocked = _db.RefillRequests.Count(r => r.Status == nameof(RefillRequest.RequestStages.Blocked));
            ViewBag.PendingDoctor = _db.RefillRequests.Count(r => r.Status == nameof(RefillRequest.RequestStages.Submitted));
            ViewSlotCounts();

            ViewBag.Recent = _db.RefillRequests.Include(r => r.Beneficiary)
                .OrderByDescending(r => r.CreatedDate).Take(8).ToList();
            ViewBag.LastEvents = Sanitize(_db.AuditEvents.OrderByDescending(e => e.Id).Take(10).ToList());
            return View();
        }

        private void ViewSlotCounts()
        {
            ViewBag.BlockedReasons = _db.RefillRequests
                .Where(r => r.Status == nameof(RefillRequest.RequestStages.Blocked))
                .GroupBy(r => r.BlockReason ?? "غير محدد")
                .Select(g => new { Reason = g.Key, Count = g.Count() }).ToList();
            ViewBag.StatusCounts = _db.RefillRequests
                .GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() }).ToList();
        }

        public IActionResult Institutions()
        {
            ViewBag.Requirements = _db.InstitutionRequirements.OrderBy(r => r.SortOrder).ToList();
            ViewBag.Beneficiaries = _db.Beneficiaries.Count();
            ViewBag.Protocols = _db.TreatmentProtocols.Count();
            ViewBag.AdaptersReady = _db.InstitutionRequirements.Count(r => r.CurrentStatus.Contains("Adapter") || r.CurrentStatus.Contains("Hash"));
            return View();
        }

        public IActionResult Audit([FromQuery(Name = "action")] string? actionFilter,
            [FromQuery(Name = "actor")] string? actorFilter)
        {
            var query = _db.AuditEvents.AsQueryable();
            if (!string.IsNullOrWhiteSpace(actionFilter)) query = query.Where(e => e.Action.Contains(actionFilter));
            if (!string.IsNullOrWhiteSpace(actorFilter)) query = query.Where(e => e.ActorName.Contains(actorFilter) || e.ActorType.Contains(actorFilter));
            ViewBag.Events = Sanitize(query.OrderByDescending(e => e.Id).Take(200).ToList());
            ViewBag.Chain = _audit.VerifyChain();
            ViewBag.Action = actionFilter;
            ViewBag.Actor = actorFilter;
            return View();
        }

        [RequireRole(Roles.Admin)]
        public IActionResult ExportAudit()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id,Timestamp,ActorType,ActorName,Action,EntityType,EntityId,Details,IpAddress,PreviousHash,Hash");
            foreach (var e in _db.AuditEvents.OrderBy(e => e.Id).ToList())
            {
                sb.AppendLine(string.Join(",",
                    e.Id, e.Timestamp.ToString("O"), Csv(e.ActorType), Csv(e.ActorName), Csv(e.Action),
                    Csv(e.EntityType), Csv(CurrentActor.RedactSensitive(e.EntityId)), Csv(CurrentActor.RedactSensitive(e.Details)), Csv(e.IpAddress), e.PreviousHash, e.Hash));
            }
            return File(Encoding.UTF8.GetBytes("\uFEFF" + sb.ToString()), "text/csv", "careconnect-audit-log.csv");
        }

        private static List<AuditEvent> Sanitize(List<AuditEvent> events) => events.Select(e => new AuditEvent
        {
            Id = e.Id, Timestamp = e.Timestamp, ActorType = e.ActorType, ActorName = e.ActorName,
            Action = e.Action, EntityType = e.EntityType,
            EntityId = CurrentActor.RedactSensitive(e.EntityId),
            Details = CurrentActor.RedactSensitive(e.Details),
            IpAddress = e.IpAddress, PreviousHash = e.PreviousHash, Hash = e.Hash
        }).ToList();

        private static string Csv(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";

        [RequireRole(Roles.Oversight, Roles.Admin, AllowDemo = true)]
        public IActionResult DemoGuide()
        {
            ViewBag.Beneficiaries = _db.Beneficiaries.OrderBy(b => b.Id).ToList();
            return View();
        }
    }
}
