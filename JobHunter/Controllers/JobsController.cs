using AutoMapper;
using iTextSharp.text.pdf;
using JobHunter.Application.DTOs;
using JobHunter.Application.Services;
using JobHunter.Domain.Entities;
using JobHunter.Hubs;
using JobHunter.Infrastructure.Data;
using JobHunter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text;
using JobHunter.Domain.Interfaces;
using System.Text.Json;
using System.Text.RegularExpressions;
using pdfParser = iTextSharp.text.pdf.parser;

namespace JobHunter.Presentation.Controllers
{
    public class JobsController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly JobService _jobService;
        private readonly IWebHostEnvironment _env;
        private readonly IMapper _mapper;
        private readonly IDistributedCache _cache;
        private readonly IEmailService _emailService;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly JobHunterContext _context;

        public JobsController(
            UserManager<ApplicationUser> userManager,
            JobService jobService,
            JobHunterContext context,
            IHubContext<NotificationHub> hubContext,
            IEmailService emailService,
            IDistributedCache cache,
            IWebHostEnvironment env,
            IMapper mapper)
        {
            _userManager = userManager;
            _jobService = jobService;
            _context = context;
            _env = env;
            _mapper = mapper;
            _cache = cache;
            _emailService = emailService;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> AllJobs(int page = 1)
        {
            int pageSize = 9;
            var version = await _cache.GetStringAsync("jobs_version") ?? "1";
            var cacheKey = $"jobs_v{version}_page_{page}";
            var cachedJobs = await _cache.GetStringAsync(cacheKey);
            List<Job> jobs;

            var user = await _userManager.GetUserAsync(User);

            if (string.IsNullOrEmpty(cachedJobs))
            {
                var allJobs = await _jobService.GetAllJobsAsync();

                if (user != null)
                {
                    var userInterests = await _context.UserInterests
                        .Where(ui => ui.UserId == user.Id)
                        .Select(ui => ui.Interest.ToLower())
                        .ToListAsync();

                    jobs = allJobs
                        .OrderByDescending(j =>
                            userInterests.Count(interest =>
                                (j.JobTitle?.ToLower().Contains(interest) ?? false) ||
                                interest.Split(' ').Any(word =>
                                    (j.JobTitle?.ToLower().Contains(word) ?? false)
                                )
                            )
                        )
                        .ThenByDescending(j => j.PostedDate)
                        .ToList();
                }
                else
                {
                    jobs = allJobs;
                }

                var totalJobs = jobs.Count;
                var serialized = JsonSerializer.Serialize(jobs);
                await _cache.SetStringAsync(cacheKey, serialized,
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                    });

                ViewBag.TotalPages = (int)Math.Ceiling(totalJobs / (double)pageSize);
            }
            else
            {
                jobs = JsonSerializer.Deserialize<List<Job>>(cachedJobs);
                var totalJobs = jobs.Count;
                ViewBag.TotalPages = (int)Math.Ceiling(totalJobs / (double)pageSize);
            }

            jobs = jobs.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            if (user != null)
            {
                var appliedJobIds = await _context.Applications
                    .Where(a => a.ApplicationUserId == user.Id)
                    .Select(a => a.JobId)
                    .ToListAsync();

                ViewBag.AppliedJobIds = appliedJobIds;
                ViewBag.CurrentUserId = user.Id;
            }
            else
            {
                ViewBag.AppliedJobIds = new List<int>();
                ViewBag.CurrentUserId = null;
            }

            ViewBag.CurrentPage = page;
            return View(jobs);
        }

        public async Task<IActionResult> Search(string jobtitle)
        {
            var user = await _userManager.GetUserAsync(User);

            var jobs = await _context.Jobs
                .AsNoTracking()
                .Where(a => a.JobTitle.ToLower().Contains(jobtitle) ||
                            a.Requirements.ToLower().Contains(jobtitle))
                .ToListAsync();

            if (user != null && !string.IsNullOrWhiteSpace(jobtitle))
            {
                var existingInterests = await _context.UserInterests
                    .Where(u => u.UserId == user.Id)
                    .OrderByDescending(u => u.Id)
                    .ToListAsync();

                bool alreadyExists = existingInterests
                    .Any(i => i.Interest.ToLower() == jobtitle.ToLower());

                if (!alreadyExists)
                {
                    if (existingInterests.Count > 3)
                    {
                        _context.UserInterests.Remove(existingInterests.First());
                    }

                    _context.UserInterests.Add(new UserInterest
                    {
                        UserId = user.Id,
                        Interest = jobtitle
                    });

                    await _context.SaveChangesAsync();
                }
            }

            if (user != null)
            {
                var appliedJobIds = await _context.Applications
                    .Where(a => a.ApplicationUserId == user.Id)
                    .Select(a => a.JobId)
                    .ToListAsync();
                ViewBag.AppliedJobIds = appliedJobIds;
                ViewBag.CurrentUserId = user.Id;
            }
            else
            {
                ViewBag.AppliedJobIds = new List<int>();
                ViewBag.CurrentUserId = null;
            }

            return View(jobs);
        }

        [Authorize]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Job job, IFormFile imageFile)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized();

            if (imageFile == null || imageFile.Length == 0)
            {
                ModelState.AddModelError("imageFile", "Please upload an image.");
                return View(job);
            }

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };
            string[] allowedMimeTypes = { "image/jpeg", "image/jpg", "image/png" };

            var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(fileExtension) || !allowedMimeTypes.Contains(imageFile.ContentType.ToLower()))
            {
                ModelState.AddModelError("imageFile", "Only JPG, JPEG, PNG files are allowed.");
                return View(job);
            }

            var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadPath))
                Directory.CreateDirectory(uploadPath);

            var fileName = $"{user.Id}_{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            job.ImagePath = $"/uploads/{fileName}";
            job.CreatedById = user.Id;

            await _jobService.CreateJobAsync(job);

            var version = await _cache.GetStringAsync("jobs_version") ?? "1";
            await _cache.SetStringAsync("jobs_version", (int.Parse(version) + 1).ToString());

            return RedirectToAction(nameof(MyPostedJobs));
        }

        [Authorize]
        public async Task<IActionResult> MyPostedJobs()
        {
            var user = await _userManager.GetUserAsync(User);
            var jobs = await _jobService.GetMyJobsAsync(user.Id);
            return View(jobs);
        }

        [Authorize]
        public async Task<IActionResult> Apply(int? id)
        {
            if (id == null) return NotFound();

            var job = await _jobService.GetJobByIdAsync(id.Value);
            if (job == null) return NotFound();

            return View(job);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int jobId, IFormFile resumeFile)
        {
            var user = await _userManager.GetUserAsync(User);
            var job = await _jobService.GetJobByIdAsync(jobId);

            if (user == null || job == null || resumeFile == null)
            {
                ModelState.AddModelError("resumeFile", "Only PDF files are allowed.");
                return View("Apply", job);
            }

            var fileExtension = Path.GetExtension(resumeFile.FileName).ToLowerInvariant();
            var fileMimeType = resumeFile.ContentType.ToLowerInvariant();

            if (fileExtension != ".pdf" || fileMimeType != "application/pdf")
            {
                ModelState.AddModelError("resumeFile", "Only PDF files are allowed.");
                return View("Apply", job);
            }

            var existingApplication = await _context.Applications
                .FirstOrDefaultAsync(a => a.ApplicationUserId == user.Id && a.JobId == jobId);

            if (existingApplication != null)
            {
                ModelState.AddModelError(string.Empty, "You have already applied for this job.");
                return View("Apply", job);
            }

            var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "resumes");
            if (!Directory.Exists(uploadPath))
                Directory.CreateDirectory(uploadPath);

            var fileName = $"{user.Id}{jobId}_{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await resumeFile.CopyToAsync(stream);
            }

            var jobApplication = new JobApplication
            {
                JobId = jobId,
                ApplicationUserId = user.Id,
                ResumeFilePath = $"/resumes/{fileName}"
            };

            _context.Applications.Add(jobApplication);
            await _context.SaveChangesAsync();

            string subject = $"Application Confirmation: {job.JobTitle}";
            string body = $@"
<div style='font-family: Arial, sans-serif; border: 1px solid #cadetblue; padding: 20px; border-radius: 10px; max-width: 600px;'>
    <h2 style='color: cadetblue;'>Hello {user.FullName},</h2>
    <p>We have successfully received your resume for the <strong>{job.JobTitle}</strong> position.</p>
    <p>Our team will review your application and get back to you as soon as possible.</p>
    <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;'>
    <p style='font-size: 0.8em; color: #777;'>Thank you for using the JobHunter platform.</p>
</div>";

            await _emailService.SendEmailAsync(user.Email, subject, body);

            var notifApplicant = new Notification
            {
                UserId = user.Id,
                Message = $"✅ We have successfully received your resume for the position {job.JobTitle} successfully!",
                Url = "/Jobs/MyApplications"
            };
            _context.Notifications.Add(notifApplicant);

            if (!string.IsNullOrEmpty(job.CreatedById))
            {
                var applicationsCount = await _context.Applications
                    .CountAsync(a => a.JobId == jobId);

                var notifEmployer = new Notification
                {
                    UserId = job.CreatedById,
                    Message = $"📋 {applicationsCount} person have applied for your job {job.JobTitle}",
                    Url = $"/Jobs/ViewApplications/{jobId}"
                };
                _context.Notifications.Add(notifEmployer);
            }

            await _context.SaveChangesAsync();

            await _hubContext.Clients.User(user.Id).SendAsync(
                "ReceiveNotification",
                notifApplicant.Message,
                1,
                notifApplicant.Url
            );

            if (!string.IsNullOrEmpty(job.CreatedById))
            {
                var count = await _context.Applications.CountAsync(a => a.JobId == jobId);
                await _hubContext.Clients.User(job.CreatedById).SendAsync(
                    "ReceiveNotification",
                    $"📋 {count} person have applied for your job {job.JobTitle}",
                    count,
                    $"/Jobs/ViewApplications/{jobId}"
                );
            }

            return RedirectToAction(nameof(AllJobs));
        }

        [Authorize]
        public async Task<IActionResult> MyApplications()
        {
            var user = await _userManager.GetUserAsync(User);
            var ids = await _context.Applications
                .Where(a => a.ApplicationUserId == user.Id)
                .Select(a => a.JobId)
                .ToListAsync();
            var jobs = await _jobService.GetAllJobsAsync();
            jobs = jobs.Where(j => ids.Contains(j.Id)).ToList();
            return View(jobs);
        }

        public async Task<IActionResult> ViewApplications(int id)
        {
            var currentUserId = _userManager.GetUserId(User);
            var job = await _jobService.GetJobByIdAsync(id);

            if (job == null) return NotFound();
            if (job.CreatedById != currentUserId) return Forbid();

            var applications = await _context.Applications
                .Include(a => a.Applicant)
                .Where(a => a.JobId == id)
                .ToListAsync();

            var requirementsText = (job.Requirements ?? "").ToLowerInvariant();
            var reqTokens = ExtractMeaningfulTokens(requirementsText);

            var result = _mapper.Map<List<CvScoreItem>>(applications);

            foreach (var item in result)
            {
                if (!string.IsNullOrEmpty(item.ResumeFilePath) && reqTokens.Any())
                {
                    try
                    {
                        var fullPath = Path.Combine(_env.WebRootPath, item.ResumeFilePath.TrimStart('/'));
                        var cvText = ReadPdfText(fullPath).ToLowerInvariant();

                        int matched = reqTokens.Count(token => cvText.Contains(token));
                        item.Score = Math.Round(Math.Min(100, 3 * (double)matched / reqTokens.Count * 100), 1);
                    }
                    catch
                    {
                        item.Score = -1;
                    }
                }
            }

            ViewBag.JobTitle = job.JobTitle;
            return View(result);
        }

        [Authorize]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var job = await _jobService.GetJobByIdAsync(id.Value);
            if (job == null) return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            if (job.CreatedById != currentUserId) return Forbid();

            return View(job);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Job job, IFormFile imageFile)
        {
            if (id != job.Id) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var existingJob = await _jobService.GetJobByIdAsync(id);
            if (existingJob == null) return NotFound();

            ModelState.Remove("imageFile");

            if (imageFile != null && imageFile.Length > 0)
            {
                string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };
                string[] allowedMimeTypes = { "image/jpeg", "image/jpg", "image/png" };

                var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension) || !allowedMimeTypes.Contains(imageFile.ContentType.ToLower()))
                {
                    ModelState.AddModelError("imageFile", "Only JPG, JPEG, PNG files are allowed.");
                    job.ImagePath = existingJob.ImagePath;
                    return View(job);
                }

                var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                if (!string.IsNullOrEmpty(existingJob.ImagePath))
                {
                    var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingJob.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldImagePath))
                        System.IO.File.Delete(oldImagePath);
                }

                var fileName = $"{user.Id}_{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                job.ImagePath = $"/uploads/{fileName}";
            }
            else
            {
                job.ImagePath = existingJob.ImagePath;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    existingJob.JobTitle = job.JobTitle;
                    existingJob.Requirements = job.Requirements;
                    existingJob.ImagePath = job.ImagePath;
                    existingJob.CreatedById = user.Id;

                    await _jobService.UpdateJobAsync(existingJob);

                    var version = await _cache.GetStringAsync("jobs_version") ?? "1";
                    await _cache.SetStringAsync("jobs_version", (int.Parse(version) + 1).ToString());
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _jobService.JobExistsAsync(job.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(MyPostedJobs));
            }
            return View(job);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var job = await _jobService.GetJobByIdAsync(id.Value);
            if (job == null) return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            if (job.CreatedById != currentUserId && !User.IsInRole("Admin"))
                return Forbid();

            return View(job);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _jobService.DeleteJobAsync(id);

            var version = await _cache.GetStringAsync("jobs_version") ?? "1";
            await _cache.SetStringAsync("jobs_version", (int.Parse(version) + 1).ToString());

            return RedirectToAction(nameof(AllJobs));
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var job = await _jobService.GetJobByIdAsync(id.Value);
            if (job == null) return NotFound();

            return View(job);
        }

        public IActionResult CV()
        {
            return View();
        }

        private string ReadPdfText(string fullPath)
        {
            var sb = new StringBuilder();
            using (var reader = new PdfReader(fullPath))
            {
                for (int i = 1; i <= reader.NumberOfPages; i++)
                {
                    sb.AppendLine(pdfParser.PdfTextExtractor.GetTextFromPage(reader, i));
                }
            }
            return sb.ToString();
        }

        private List<string> ExtractMeaningfulTokens(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new();

            var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "the","and","or","in","of","to","a","an","is","are","for","with","on",
                "at","by","from","as","be","this","that","have","has","will","should",
                "must","can","may","not","no","but","we","our","your","its","you",
                "experience","required","preferred","ability","knowledge","working",
                "strong","good","excellent","proficient","minimum","years","year",
                "month","months","work","job","position","role","team","skills","skill"
            };

            var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Match m in Regex.Matches(text, @"[a-z#\+\.]{2,}(?:\s+[a-z#\+\.]{2,}){1,2}"))
            {
                var phrase = m.Value.Trim();
                if (phrase.Split(' ').All(w => !stopWords.Contains(w)) && phrase.Length >= 4)
                    tokens.Add(phrase);
            }

            foreach (Match m in Regex.Matches(text, @"[a-z#\+][a-z0-9#\+\.\-]{1,}"))
            {
                var word = m.Value.Trim();
                if (!stopWords.Contains(word) && word.Length >= 2)
                    tokens.Add(word);
            }

            foreach (Match m in Regex.Matches(text, @"[\u0600-\u06FF]{3,}"))
            {
                var word = m.Value.Trim();
                if (!stopWords.Contains(word))
                    tokens.Add(word);
            }

            return tokens.ToList();
        }
    }
}