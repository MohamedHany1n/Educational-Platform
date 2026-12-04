using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Repositories;
using EducationalPlatform.Web.Services;
using Xunit;

namespace EducationalPlatform.Tests;

/// <summary>FR-09 (admin hides / deletes courses) and FR-27 (report numbers).</summary>
public class AdminCoursesAndReportsTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly AdminRepository _repo;
    private readonly AdminService _service;

    public AdminCoursesAndReportsTests()
    {
        _repo = new AdminRepository(_db.Context);
        // Course and report-row logic does not use the user manager or the receipt storage.
        _service = new AdminService(_repo, null!, null!);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetCourses_ListsEveryCourse_WithTeacherAndCounts()
    {
        var teacher = _db.AddUser("Teacher");
        var student = _db.AddUser("Student");
        var published = _db.AddCourse(teacher, title: "Published", published: true);
        _db.AddCourse(teacher, title: "Draft", published: false);
        _db.AddLesson(published, 1);
        _db.Enroll(student, published);

        var courses = await _service.GetCoursesAsync();

        Assert.Equal(2, courses.Count);
        var row = courses.Single(c => c.Title == "Published");
        Assert.Equal("Teacher", row.TeacherName);
        Assert.Equal(1, row.LessonsCount);
        Assert.Equal(1, row.EnrollmentsCount);
    }

    [Fact]
    public async Task ToggleVisibility_HidesThenShowsTheCourse()
    {
        var course = _db.AddCourse(_db.AddUser("Teacher"));

        var hide = await _service.ToggleCourseVisibilityAsync(course.Id);
        Assert.True(hide.Success);
        Assert.True((await _repo.GetCourseByIdAsync(course.Id))!.IsHiddenByAdmin);

        var show = await _service.ToggleCourseVisibilityAsync(course.Id);
        Assert.True(show.Success);
        Assert.False((await _repo.GetCourseByIdAsync(course.Id))!.IsHiddenByAdmin);
    }

    [Fact]
    public async Task ToggleVisibility_UnknownCourse_Fails()
    {
        var result = await _service.ToggleCourseVisibilityAsync(9999);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task HiddenCourse_DisappearsFromStudentCatalogAndDetails()
    {
        var teacher = _db.AddUser("Teacher");
        var student = _db.AddUser("Student");
        var course = _db.AddCourse(teacher, published: true);
        var studentRepo = new StudentCourseRepository(_db.Context);
        Assert.Single(await studentRepo.GetCatalogAsync(student.Id));

        await _service.ToggleCourseVisibilityAsync(course.Id);

        Assert.Empty(await studentRepo.GetCatalogAsync(student.Id));
        Assert.Null(await studentRepo.GetCourseDetailsAsync(course.Id, student.Id));
        Assert.Null(await studentRepo.GetPublishedCourseAsync(course.Id));
    }

    [Fact]
    public async Task Delete_EmptyCourse_RemovesIt()
    {
        var course = _db.AddCourse(_db.AddUser("Teacher"));

        var result = await _service.DeleteCourseAsync(course.Id);

        Assert.True(result.Success);
        Assert.Null(await _repo.GetCourseByIdAsync(course.Id));
    }

    [Fact]
    public async Task Delete_CourseWithEnrollment_IsRefused()
    {
        var course = _db.AddCourse(_db.AddUser("Teacher"));
        _db.Enroll(_db.AddUser("Student"), course);

        var result = await _service.DeleteCourseAsync(course.Id);

        Assert.False(result.Success);
        Assert.NotNull(await _repo.GetCourseByIdAsync(course.Id));
    }

    [Fact]
    public async Task PaymentStatusCounts_GroupRequestsByStatus()
    {
        var teacher = _db.AddUser("Teacher");
        var course = _db.AddCourse(teacher);
        _db.AddPayment(_db.AddUser("S1"), course, "T1", PaymentStatus.Pending);
        _db.AddPayment(_db.AddUser("S2"), course, "T2", PaymentStatus.Pending);
        _db.AddPayment(_db.AddUser("S3"), course, "T3", PaymentStatus.Approved);
        _db.AddPayment(_db.AddUser("S4"), course, "T4", PaymentStatus.Rejected);

        var counts = await _repo.GetPaymentStatusCountsAsync();

        Assert.Equal(2, counts[PaymentStatus.Pending]);
        Assert.Equal(1, counts[PaymentStatus.Approved]);
        Assert.Equal(1, counts[PaymentStatus.Rejected]);
    }

    [Fact]
    public async Task CourseReportRows_CountEnrollments_AndSumOnlyApprovedRevenue()
    {
        var teacher = _db.AddUser("Teacher");
        var busy = _db.AddCourse(teacher, price: 100m, title: "Busy");
        var quiet = _db.AddCourse(teacher, price: 50m, title: "Quiet");
        var s1 = _db.AddUser("S1");
        var s2 = _db.AddUser("S2");
        _db.Enroll(s1, busy);
        _db.Enroll(s2, busy);
        _db.AddPayment(s1, busy, "A1", PaymentStatus.Approved);
        _db.AddPayment(s2, busy, "A2", PaymentStatus.Approved);
        _db.AddPayment(_db.AddUser("S3"), busy, "A3", PaymentStatus.Pending);   // not revenue
        _db.AddPayment(_db.AddUser("S4"), quiet, "A4", PaymentStatus.Rejected); // not revenue

        var rows = await _repo.GetCourseReportRowsAsync();

        Assert.Equal("Busy", rows[0].Title);            // most enrollments first
        Assert.Equal(2, rows[0].EnrollmentsCount);
        Assert.Equal(200m, rows[0].Revenue);
        Assert.Equal(0, rows[1].EnrollmentsCount);
        Assert.Equal(0m, rows[1].Revenue);
    }
}
