using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using JobHunter.Domain.Entities;

namespace JobHunter.Infrastructure.Data
{
    public class JobHunterContext : IdentityDbContext<ApplicationUser>
    {
        public JobHunterContext(DbContextOptions<JobHunterContext> options)
            : base(options)
        {
        }

        public DbSet<Job> Jobs { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<UserInterest> UserInterests { get; set; }
        public DbSet<JobApplication> Applications { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Report> Reports { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<JobApplication>()
           .Property(j => j.Id)
           .ValueGeneratedOnAdd();

            builder.Entity<Job>()
            .HasIndex(j => new { j.JobTitle, j.PostedDate });
        }
    }
}












