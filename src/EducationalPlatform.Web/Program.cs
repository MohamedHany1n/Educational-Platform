using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<EducationalPlatform.Web.Repositories.IAdminRepository, EducationalPlatform.Web.Repositories.AdminRepository>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.IAdminService, EducationalPlatform.Web.Services.AdminService>();
builder.Services.AddScoped<EducationalPlatform.Web.Repositories.ITeacherCourseRepository, EducationalPlatform.Web.Repositories.TeacherCourseRepository>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.ITeacherCourseService, EducationalPlatform.Web.Services.TeacherCourseService>();
builder.Services.AddScoped<EducationalPlatform.Web.Repositories.ITeacherLessonRepository, EducationalPlatform.Web.Repositories.TeacherLessonRepository>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.ITeacherLessonService, EducationalPlatform.Web.Services.TeacherLessonService>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.IReceiptStorage, EducationalPlatform.Web.Services.ReceiptStorage>();
builder.Services.AddScoped<EducationalPlatform.Web.Repositories.IStudentCourseRepository, EducationalPlatform.Web.Repositories.StudentCourseRepository>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.IStudentCourseService, EducationalPlatform.Web.Services.StudentCourseService>();
builder.Services.AddScoped<EducationalPlatform.Web.Repositories.IStudentLearningRepository, EducationalPlatform.Web.Repositories.StudentLearningRepository>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.IStudentLearningService, EducationalPlatform.Web.Services.StudentLearningService>();
builder.Services.AddScoped<EducationalPlatform.Web.Repositories.IParentRepository, EducationalPlatform.Web.Repositories.ParentRepository>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.IParentService, EducationalPlatform.Web.Services.ParentService>();
builder.Services.AddScoped<EducationalPlatform.Web.Services.INotificationService, EducationalPlatform.Web.Services.NotificationService>();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Every page requires a logged-in user unless the controller or action is marked [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
