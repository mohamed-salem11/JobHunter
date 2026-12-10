using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;

namespace JobHunter.Application.Services
{
    public class DailyDigestService
    {
        private readonly IJobRepository _jobRepository;
        private readonly IUserInterestRepository _interestRepository;
        private readonly IEmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;

        public DailyDigestService(
            IJobRepository jobRepository,
            IUserInterestRepository interestRepository,
            IEmailService emailService,
            UserManager<ApplicationUser> userManager)
        {
            _jobRepository = jobRepository;
            _interestRepository = interestRepository;
            _emailService = emailService;
            _userManager = userManager;
        }

        public async Task SendDailyDigestAsync()
        {
            var todayJobs = await _jobRepository.GetJobsPostedTodayAsync();

            if (!todayJobs.Any()) return;

            var usersWithInterests = await _interestRepository.GetAllWithUsersAsync();

            foreach (var userGroup in usersWithInterests)
            {
                var user = userGroup.Key;
                if (user == null) continue;

                var interests = userGroup
                    .Where(ui => ui != null && !string.IsNullOrEmpty(ui.Interest))
                    .Select(ui => ui.Interest.ToLower())
                    .ToList();

                if (!interests.Any()) continue;

                var matchingJobs = todayJobs.Where(job =>
                    job.CreatedById != user.Id &&
                    interests.Any(interest =>
                        interest.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                            .Any(word => (job.JobTitle?.ToLower() ?? "").Contains(word) || (job.Requirements?.ToLower() ?? "").Contains(word))
                        || (job.JobTitle?.ToLower() ?? "").Contains(interest)
                        || (job.Requirements?.ToLower() ?? "").Contains(interest)
                    )
                ).ToList();

                if (!matchingJobs.Any()) continue;

                if (!string.IsNullOrEmpty(user.Email))
                {
                    var emailBody = BuildDigestEmail(user, matchingJobs);
                    await _emailService.SendEmailAsync(
                        user.Email,
                        $"🔔 JobHunter Daily Digest — {matchingJobs.Count} New Jobs For You!",
                        emailBody
                    );
                }
            }
        }

        private string BuildDigestEmail(ApplicationUser user, List<Job> jobs)
        {
            var jobCards = string.Join("", jobs.Select(job => $@"
                <div style='background: white; border-radius: 10px; padding: 20px;
                            margin: 12px 0; border-left: 4px solid cadetblue;
                            box-shadow: 0 2px 8px rgba(0,0,0,0.06);'>
                    <h3 style='color: cadetblue; margin: 0 0 8px 0;'>{job.JobTitle}</h3>
                    <p style='color: #666; margin: 0; font-size: .9rem;'>
                        {(job.Requirements?.Length > 120 ? job.Requirements.Substring(0, 120) + "..." : job.Requirements)}
                    </p>
                    <p style='color: #aaa; font-size: .78rem; margin: 8px 0 0 0;'>
                        Posted: {job.PostedDate:MMM dd, yyyy}
                    </p>
                </div>"));

            return $@"
                <div style='font-family: Segoe UI, sans-serif; max-width: 600px; margin: auto; background: #f0f2f5; padding: 20px; border-radius: 16px;'>
                    <div style='background: cadetblue; padding: 30px; text-align: center; border-radius: 12px 12px 0 0;'>
                        <h1 style='color: white; margin: 0; font-size: 1.6rem;'>🔔 Daily Job Digest</h1>
                        <p style='color: rgba(255,255,255,0.85); margin: 8px 0 0 0;'>
                            {DateTime.Today:MMMM dd, yyyy}
                        </p>
                    </div>
                    <div style='background: #f9f9f9; padding: 30px; border-radius: 0 0 12px 12px;'>
                        <p style='font-size: 1rem;'>
                            Hi <strong>{user.FullName ?? user.UserName}</strong>,
                        </p>
                        <p style='color: #555;'>
                            Here are <strong>{jobs.Count} new job{(jobs.Count > 1 ? "s" : "")}</strong>
                            posted today that match your interests:
                        </p>
                        {jobCards}
                        <div style='text-align: center; margin-top: 25px;'>
                            <a href='https://jobhunter.runasp.net/Jobs/AllJobs'
                               style='background: cadetblue; color: white; padding: 14px 35px;
                                      border-radius: 50px; text-decoration: none;
                                      font-weight: bold; font-size: 1rem;'>
                                View All Jobs
                            </a>
                        </div>
                        <p style='color: #bbb; font-size: .75rem; margin-top: 30px; text-align: center;'>
                            You received this email because it matches your interests on JobHunter.
                        </p>
                    </div>
                </div>";
        }
    }
}