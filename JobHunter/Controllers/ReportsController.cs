using JobHunter.Application.Services;
using JobHunter.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace JobHunter.Controllers
{
    [Authorize(Roles = "Admin, SuperAdmin")]
    public class ReportsController : Controller
    {
        private readonly ReportService _reportService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReportsController(ReportService reportService, UserManager<ApplicationUser> userManager)
        {
            _reportService = reportService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var allReports = await _reportService.GetAllReportsAsync();
            return View(allReports);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Create(int jobId)
        {
            var model = new Report { JobId = jobId };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Report report)
        {
            var userId = _userManager.GetUserId(User);
            report.UserId = userId;
            report.CreatedAt = DateTime.Now;
            report.IsResolved = false;

            ModelState.Remove("User");
            ModelState.Remove("Job");

            var admins = (await _userManager.GetUsersInRoleAsync("Admin")).ToList();

            await _reportService.CreateReportAsync(report, admins);

            TempData["Success"] = "Your report has been submitted successfully and will be reviewed by the admin.";
            return RedirectToAction("AllJobs", "Jobs");
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsResolved(int id)
        {
            await _reportService.MarkAsResolvedAsync(id);
            return RedirectToAction("Index");
        }
    }
}