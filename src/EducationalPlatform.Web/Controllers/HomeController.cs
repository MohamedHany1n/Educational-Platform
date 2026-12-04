using System.Diagnostics;
using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Same visibility rule as the student catalog: published and not hidden by the admin.
        var published = _context.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished && !c.IsHiddenByAdmin);

        var model = new LandingViewModel
        {
            CoursesCount = await published.CountAsync(),
            LessonsCount = await published.SelectMany(c => c.Lessons).CountAsync(),
            TeachersCount = await published.Select(c => c.TeacherId).Distinct().CountAsync(),

            Courses = await published
                .OrderByDescending(c => c.CreatedAt)
                .Take(3)
                .Select(c => new LandingCourseViewModel
                {
                    Id = c.Id,
                    Title = c.Title,
                    Description = c.Description,
                    Price = c.Price,
                    ThumbnailPath = c.ThumbnailPath,
                    TeacherName = c.Teacher.FullName,
                    LessonsCount = c.Lessons.Count()
                })
                .ToListAsync(),

            Teachers = await published
                .GroupBy(c => new { c.TeacherId, c.Teacher.FullName })
                .Select(g => new LandingTeacherViewModel
                {
                    Id = g.Key.TeacherId,
                    Name = g.Key.FullName,
                    CoursesCount = g.Count()
                })
                .OrderByDescending(t => t.CoursesCount)
                .Take(4)
                .ToListAsync()
        };

        return View(model);
    }

    /// <summary>Public page: the published courses of one teacher.</summary>
    public async Task<IActionResult> Teacher(int id)
    {
        var courses = await _context.Courses
            .AsNoTracking()
            .Where(c => c.TeacherId == id && c.IsPublished && !c.IsHiddenByAdmin)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new LandingCourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                Price = c.Price,
                ThumbnailPath = c.ThumbnailPath,
                TeacherName = c.Teacher.FullName,
                LessonsCount = c.Lessons.Count()
            })
            .ToListAsync();

        if (courses.Count == 0)
        {
            return NotFound();
        }

        return View(new TeacherPageViewModel
        {
            Name = courses[0].TeacherName,
            Courses = courses
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
