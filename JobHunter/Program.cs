using Hangfire;
using Hangfire.MemoryStorage;
using JobHunter.Application.Services;
using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;
using JobHunter.Hubs;
using JobHunter.Infrastructure.Data;
using JobHunter.Infrastructure.Repositories;
using JobHunter.Infrastructure.Services;  
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<JobHunterContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
    options.SignIn.RequireConfirmedAccount = true;
})
.AddEntityFrameworkStores<JobHunterContext>()
.AddDefaultUI()
.AddDefaultTokenProviders();

 builder.Services.AddAutoMapper(typeof(JobHunter.Application.Mappings.JobApplicationProfile).Assembly);
//builder.Services.AddStackExchangeRedisCache(options =>
//{
//    options.Configuration = "redis-15455.c80.us-east-1-2.ec2.cloud.redislabs.com:15455,password=semFuADD3VugCBOmH6Z5xrsCDY9RWyYG,ssl=false";
//    options.InstanceName = "JobHunter_";

//});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<IEmailService, EmailService>();  
builder.Services.AddScoped<INotificationHubService, NotificationHubService>(); 

builder.Services.AddScoped<DailyDigestService>();
builder.Services.AddScoped<EmployerDigestService>();

builder.Services.AddScoped<IJobRepository, JobRepository>();
builder.Services.AddScoped<JobService>();

builder.Services.AddScoped<IUserInterestRepository, UserInterestRepository>();
builder.Services.AddScoped<UserInterestService>();


builder.Services.AddScoped<IUserManagementRepository, UserManagementRepository>();
builder.Services.AddScoped<UserManagementService>();


builder.Services.AddScoped<IReportRepository, ReportRepository>();  
builder.Services.AddScoped<ReportService>(); 

builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();

builder.Services.AddHangfire(config => config
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseMemoryStorage());

builder.Services.AddHangfireServer();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

builder.Services.AddSignalR()
    .AddHubOptions<NotificationHub>(options =>
    {
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<NotificationHub>("/notificationHub");
app.UseHangfireDashboard("/hangfire");

RecurringJob.AddOrUpdate<DailyDigestService>(
    "daily-digest",
    service => service.SendDailyDigestAsync(),
    "0 18 * * *"
);

RecurringJob.AddOrUpdate<EmployerDigestService>(
    "employer-digest",
    service => service.SendEmployerDigestAsync(),
    "0 18 * * *"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roleNames = { "SuperAdmin", "Admin", "User" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole(roleName));
        }

        var superAdminEmail = "adminjobhunter@gmail.com";
        var user = await userManager.FindByEmailAsync(superAdminEmail);

        if (user == null)
        {
            var admin = new ApplicationUser
            {
                UserName = superAdminEmail,
                Email = superAdminEmail,
                FullName = "Super Admin",
                EmailConfirmed = true
            };

            var createAdmin = await userManager.CreateAsync(admin, "M!medo012729762879");
            if (createAdmin.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "SuperAdmin");
            }
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();