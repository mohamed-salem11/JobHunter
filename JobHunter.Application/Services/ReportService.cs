using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobHunter.Application.Services
{
    public class ReportService
    {
        private readonly IReportRepository _reportRepository;
        private readonly IJobRepository _jobRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly INotificationHubService _hubService;

        public ReportService(
            IReportRepository reportRepository,
            IJobRepository jobRepository,
            INotificationRepository notificationRepository,
            INotificationHubService hubService)
        {
            _reportRepository = reportRepository;
            _jobRepository = jobRepository;
            _notificationRepository = notificationRepository;
            _hubService = hubService;
        }

        public async Task<List<Report>> GetAllReportsAsync()
        {
            return await _reportRepository.GetAllWithDetailsAsync();
        }

        public async Task CreateReportAsync(Report report, List<ApplicationUser> admins)
        {
            await _reportRepository.AddAsync(report);

            var job = await _jobRepository.GetByIdAsync(report.JobId);
            string jobTitle = job?.JobTitle ?? "Unknown Job";

            if (admins != null && admins.Any())
            {
                var notificationsList = new List<Notification>();

                foreach (var admin in admins)
                {
                    var adminNotification = new Notification
                    {
                        UserId = admin.Id,
                        Message = $"⚠️ New Report submitted for job: {jobTitle}",
                        Url = "/Reports/Index",
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    };

                    notificationsList.Add(adminNotification);

                    await _hubService.SendNotificationAsync(
                        admin.Id,
                        adminNotification.Message,
                        1,
                        adminNotification.Url
                    );
                }

                await _notificationRepository.AddRangeAsync(notificationsList);
                await _notificationRepository.SaveChangesAsync();
            }

            await _reportRepository.SaveChangesAsync();
        }

        public async Task MarkAsResolvedAsync(int id)
        {
            var report = await _reportRepository.GetByIdAsync(id);
            if (report != null)
            {
                report.IsResolved = true;
                  _reportRepository.Update(report);
                await _reportRepository.SaveChangesAsync();
            }
        }
    }
}