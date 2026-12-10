using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;

namespace JobHunter.Application.Services
{
    public class EmployerDigestService
    {
        private readonly IJobRepository _jobRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly INotificationHubService _hubService;

        public EmployerDigestService(
            IJobRepository jobRepository,
            INotificationRepository notificationRepository,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService,
            INotificationHubService hubService)
        {
            _jobRepository = jobRepository;
            _notificationRepository = notificationRepository;
            _userManager = userManager;
            _emailService = emailService;
            _hubService = hubService;
        }

        public async Task SendEmployerDigestAsync()
        {
            var todayApplications = await _jobRepository.GetTodayApplicationsWithJobDetailsAsync();

            if (!todayApplications.Any()) return;

            var groupedByEmployer = todayApplications
                .Where(a => a.Job != null && a.Job.CreatedById != null)
                .GroupBy(a => a.Job.CreatedById)
                .ToList();

            foreach (var employerGroup in groupedByEmployer)
            {
                var employerId = employerGroup.Key;
                var employer = await _userManager.FindByIdAsync(employerId);

                if (employer == null) continue;

                var jobSummaries = employerGroup
                    .Where(a => a.Job != null)
                    .GroupBy(a => a.Job)
                    .Select(g => new { Job = g.Key, Count = g.Count() })
                    .ToList();

                var totalApplications = jobSummaries.Sum(j => j.Count);
                var notificationsList = new List<Notification>();

                foreach (var summary in jobSummaries)
                {
                    var notification = new Notification
                    {
                        UserId = employerId,
                        Message = $"📋 {summary.Count} person have applied for your job {summary.Job.JobTitle}",
                        Url = $"/Jobs/ViewApplications/{summary.Job.Id}",
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    };

                    notificationsList.Add(notification);

                    await _hubService.SendNotificationAsync(
                        employerId,
                        notification.Message,
                        summary.Count,
                        notification.Url
                    );
                }

                if (notificationsList.Any())
                {
                    await _notificationRepository.AddRangeAsync(notificationsList);
                    await _notificationRepository.SaveChangesAsync();
                }

                if (!string.IsNullOrEmpty(employer.Email))
                {
                    var emailBody = BuildEmployerEmail(employer,
                        jobSummaries.Select(j => (j.Job, j.Count)).ToList(),
                        totalApplications);

                    await _emailService.SendEmailAsync(
                        employer.Email,
                        $"📋 JobHunter — {totalApplications} Application Confirmation For Your Jobs Today",
                        emailBody
                    );
                }
            }
        }

        private string BuildEmployerEmail(ApplicationUser employer, List<(Job Job, int Count)> jobSummaries, int total)
        {
            var jobRows = string.Join("", jobSummaries.Select(j => $@"
                <div style='background: white; border-radius: 10px; padding: 20px;
                            margin: 12px 0; border-left: 4px solid cadetblue;
                            box-shadow: 0 2px 8px rgba(0,0,0,0.06);'>
                    <div style='display: flex; justify-content: space-between; align-items: center;'>
                        <div>
                            <h3 style='color: cadetblue; margin: 0 0 4px 0;'>{j.Job.JobTitle}</h3>
                            <p style='color: #aaa; font-size: .78rem; margin: 0;'>
                                Posted: {j.Job.PostedDate:MMM dd, yyyy}
                            </p>
                        </div>
                        <div style='background: cadetblue; color: white; border-radius: 50px;
                                    padding: 8px 18px; font-weight: bold; font-size: 1.1rem;'>
                            {j.Count} Applications
                        </div>
                    </div>
                    <div style='margin-top: 12px;'>
                        <a href='https://jobhunter.runasp.net/Jobs/ViewApplications/{j.Job.Id}'
                           style='background: cadetblue; color: white; padding: 8px 20px;
                                  border-radius: 50px; text-decoration: none;
                                  font-size: .85rem;'>
                              Show Applicants
                        </a>
                    </div>
                </div>"));

            return $@"
                <div style='font-family: Segoe UI, sans-serif; max-width: 600px; margin: auto;
                            background: #f0f2f5; padding: 20px; border-radius: 16px;'>
                    <div style='background: cadetblue; padding: 30px;
                                text-align: center; border-radius: 12px 12px 0 0;'>
                        <h1 style='color: white; margin: 0; font-size: 1.6rem;'>📋 Employer Daily Digest</h1>
                        <p style='color: rgba(255,255,255,0.85); margin: 8px 0 0 0;'>
                            {DateTime.Today:MMMM dd, yyyy}
                        </p>
                    </div>
                    <div style='background: #f9f9f9; padding: 30px; border-radius: 0 0 12px 12px;'>
                        <p style='font-size: 1rem;'>
                            Hi <strong>{employer.FullName ?? employer.UserName}</strong>,
                        </p>
                        <p style='color: #555;'>
                           You have received <strong>{total} applications</strong> for your jobs today.
                          </p>
                        {jobRows}
                        <p style='color: #bbb; font-size: .75rem; margin-top: 30px; text-align: center;'>
                            JobHunter Platform
                        </p>
                    </div>
                </div>";
        }
    }
}