using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Tests;

/// <summary>An in-memory SQLite database built from the real model, plus small seeding helpers.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    private int _counter;

    public ApplicationDbContext Context { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Context = NewContext();
        Context.Database.EnsureCreated();
    }

    /// <summary>A second context on the same database (a different "request").</summary>
    public ApplicationDbContext NewContext()
        => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }

    public ApplicationUser AddUser(string name, bool isDeleted = false)
    {
        var n = ++_counter;
        var user = new ApplicationUser
        {
            UserName = $"{name}{n}@test.com",
            Email = $"{name}{n}@test.com",
            FullName = name,
            IsActive = true,
            IsDeleted = isDeleted
        };
        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    public Course AddCourse(ApplicationUser teacher, decimal price = 100m, bool published = true, string title = "Physics")
    {
        var course = new Course { TeacherId = teacher.Id, Title = title, Price = price, IsPublished = published };
        Context.Courses.Add(course);
        Context.SaveChanges();
        return course;
    }

    public Lesson AddLesson(Course course, int order, string title = "Lesson", string url = "https://example.com/v")
    {
        var lesson = new Lesson { CourseId = course.Id, Title = $"{title} {order}", OrderIndex = order, VideoUrl = url };
        Context.Lessons.Add(lesson);
        Context.SaveChanges();
        return lesson;
    }

    /// <summary>A free-style enrollment (no payment request).</summary>
    public Enrollment Enroll(ApplicationUser student, Course course)
    {
        var enrollment = new Enrollment { StudentId = student.Id, CourseId = course.Id, EnrolledAt = DateTime.UtcNow };
        Context.Enrollments.Add(enrollment);
        Context.SaveChanges();
        return enrollment;
    }

    public PaymentRequest AddPayment(
        ApplicationUser student, Course course, string transactionNumber,
        PaymentStatus status = PaymentStatus.Pending, PaymentMethod method = PaymentMethod.VodafoneCash)
    {
        var payment = new PaymentRequest
        {
            StudentId = student.Id,
            CourseId = course.Id,
            Amount = course.Price,
            PaymentMethod = method,
            ReceiptImagePath = $"{Guid.NewGuid():N}.jpg",
            TransactionNumber = transactionNumber,
            Status = status
        };
        Context.PaymentRequests.Add(payment);
        Context.SaveChanges();
        return payment;
    }

    public void Complete(ApplicationUser student, Lesson lesson)
    {
        Context.LessonProgress.Add(new LessonProgress
        {
            StudentId = student.Id,
            LessonId = lesson.Id,
            IsCompleted = true,
            CompletedAt = DateTime.UtcNow
        });
        Context.SaveChanges();
    }

    public void Link(ApplicationUser parent, ApplicationUser student)
    {
        Context.ParentStudents.Add(new ParentStudent { ParentId = parent.Id, StudentId = student.Id });
        Context.SaveChanges();
    }
}
