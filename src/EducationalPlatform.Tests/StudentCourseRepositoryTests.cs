using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EducationalPlatform.Tests;

public class StudentCourseRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly StudentCourseRepository _repo;

    public StudentCourseRepositoryTests()
    {
        _repo = new StudentCourseRepository(_db.Context);
    }

    public void Dispose() => _db.Dispose();

    private PaymentRequest NewRequest(ApplicationUser student, Course course, string txn,
        PaymentMethod method = PaymentMethod.VodafoneCash)
        => new()
        {
            StudentId = student.Id,
            CourseId = course.Id,
            Amount = course.Price,
            PaymentMethod = method,
            ReceiptImagePath = $"{Guid.NewGuid():N}.jpg",
            TransactionNumber = txn,
            Status = PaymentStatus.Pending
        };

    [Fact]
    public async Task Catalog_ShowsPublishedCoursesOnly_WithTheStudentsState()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var enrolled = _db.AddCourse(teacher, title: "Enrolled");
        var pending = _db.AddCourse(teacher, title: "Pending");
        var rejected = _db.AddCourse(teacher, title: "Rejected");
        var none = _db.AddCourse(teacher, title: "None");
        _db.AddCourse(teacher, published: false, title: "Draft");
        _db.Enroll(student, enrolled);
        _db.AddPayment(student, pending, "T1");
        _db.AddPayment(student, rejected, "T2", PaymentStatus.Rejected);

        var catalog = await _repo.GetCatalogAsync(student.Id);

        Assert.Equal(4, catalog.Count);
        Assert.DoesNotContain(catalog, c => c.Title == "Draft");
        Assert.Equal(CourseAccessState.Enrolled, catalog.Single(c => c.Id == enrolled.Id).State);
        Assert.Equal(CourseAccessState.Pending, catalog.Single(c => c.Id == pending.Id).State);
        Assert.Equal(CourseAccessState.None, catalog.Single(c => c.Id == rejected.Id).State);
        Assert.Equal(CourseAccessState.None, catalog.Single(c => c.Id == none.Id).State);
    }

    [Fact]
    public async Task Catalog_StateOfOneStudentDoesNotLeakToAnother()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var other = _db.AddUser("other");
        var course = _db.AddCourse(teacher);
        _db.Enroll(student, course);

        var catalog = await _repo.GetCatalogAsync(other.Id);

        Assert.Equal(CourseAccessState.None, catalog.Single().State);
    }

    [Fact]
    public async Task CourseDetails_UnpublishedCourse_ReturnsNull()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var draft = _db.AddCourse(teacher, published: false);

        Assert.Null(await _repo.GetCourseDetailsAsync(draft.Id, student.Id));
    }

    [Fact]
    public async Task CourseDetails_ListsLessonTitlesInOrder_AndLastRejectionReason()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        _db.AddLesson(course, 2);
        _db.AddLesson(course, 1);
        var old = _db.AddPayment(student, course, "T1", PaymentStatus.Rejected);
        old.RejectionReason = "old";
        old.CreatedAt = DateTime.UtcNow.AddDays(-2);
        var recent = _db.AddPayment(student, course, "T2", PaymentStatus.Rejected);
        recent.RejectionReason = "blurry";
        recent.CreatedAt = DateTime.UtcNow;
        _db.Context.SaveChanges();

        var details = await _repo.GetCourseDetailsAsync(course.Id, student.Id);

        Assert.NotNull(details);
        Assert.Equal(new[] { 1, 2 }, details!.Lessons.Select(l => l.OrderIndex).ToArray());
        Assert.Equal("blurry", details.LastRejectionReason);
        Assert.Equal(CourseAccessState.None, details.State);
    }

    [Fact]
    public async Task AddPaymentRequest_Valid_IsSavedAsPending()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));

        var result = await _repo.AddPaymentRequestAsync(NewRequest(student, course, "T1"));

        Assert.Equal(PaymentSaveResult.Saved, result);
        Assert.Equal(PaymentStatus.Pending, await _db.Context.PaymentRequests.Select(p => p.Status).SingleAsync());
    }

    [Fact]
    public async Task AddPaymentRequest_SecondPendingForSameStudentAndCourse_IsStoppedByTheDatabase()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        await _repo.AddPaymentRequestAsync(NewRequest(student, course, "T1"));

        var result = await _repo.AddPaymentRequestAsync(NewRequest(student, course, "T2"));

        Assert.Equal(PaymentSaveResult.DuplicatePendingRequest, result);
        Assert.Equal(1, await _db.Context.PaymentRequests.CountAsync());
    }

    [Fact]
    public async Task AddPaymentRequest_AfterRejection_StudentCanTryAgain()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        _db.AddPayment(student, course, "T1", PaymentStatus.Rejected);

        var result = await _repo.AddPaymentRequestAsync(NewRequest(student, course, "T2"));

        Assert.Equal(PaymentSaveResult.Saved, result);
    }

    [Fact]
    public async Task AddPaymentRequest_PendingForDifferentCourseOrStudent_IsAllowed()
    {
        var teacher = _db.AddUser("teacher");
        var s1 = _db.AddUser("s1");
        var s2 = _db.AddUser("s2");
        var c1 = _db.AddCourse(teacher);
        var c2 = _db.AddCourse(teacher);

        Assert.Equal(PaymentSaveResult.Saved, await _repo.AddPaymentRequestAsync(NewRequest(s1, c1, "T1")));
        Assert.Equal(PaymentSaveResult.Saved, await _repo.AddPaymentRequestAsync(NewRequest(s1, c2, "T2")));
        Assert.Equal(PaymentSaveResult.Saved, await _repo.AddPaymentRequestAsync(NewRequest(s2, c1, "T3")));
    }

    [Fact]
    public async Task AddPaymentRequest_SameTransactionAndMethod_IsDuplicateTransaction()
    {
        var teacher = _db.AddUser("teacher");
        var s1 = _db.AddUser("s1");
        var s2 = _db.AddUser("s2");
        var course = _db.AddCourse(teacher);
        await _repo.AddPaymentRequestAsync(NewRequest(s1, course, "T1"));

        var result = await _repo.AddPaymentRequestAsync(NewRequest(s2, course, "T1"));

        Assert.Equal(PaymentSaveResult.DuplicateTransaction, result);
    }

    [Fact]
    public async Task AddPaymentRequest_SameTransactionOnAnotherMethod_IsAllowed()
    {
        var teacher = _db.AddUser("teacher");
        var s1 = _db.AddUser("s1");
        var s2 = _db.AddUser("s2");
        var course = _db.AddCourse(teacher);
        await _repo.AddPaymentRequestAsync(NewRequest(s1, course, "T1", PaymentMethod.VodafoneCash));

        var result = await _repo.AddPaymentRequestAsync(NewRequest(s2, course, "T1", PaymentMethod.InstaPay));

        Assert.Equal(PaymentSaveResult.Saved, result);
    }

    [Fact]
    public async Task EnrollFree_CreatesEnrollmentWithoutAPaymentRequest()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        var result = await _repo.EnrollFreeAsync(student.Id, course.Id);

        Assert.Equal(FreeEnrollResult.Enrolled, result);
        var enrollment = await _db.Context.Enrollments.SingleAsync();
        Assert.Null(enrollment.PaymentRequestId);
        Assert.Equal(student.Id, enrollment.StudentId);
        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
    }

    [Fact]
    public async Task EnrollFree_Twice_SecondIsAlreadyEnrolled_AndOnlyOneRowExists()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        await _repo.EnrollFreeAsync(student.Id, course.Id);
        var second = await _repo.EnrollFreeAsync(student.Id, course.Id);

        Assert.Equal(FreeEnrollResult.AlreadyEnrolled, second);
        Assert.Equal(1, await _db.Context.Enrollments.CountAsync());
    }

    [Fact]
    public async Task EnrollFree_TwoFreeEnrollmentsOfDifferentStudents_DoNotConflictOnTheNullPaymentRequest()
    {
        var teacher = _db.AddUser("teacher");
        var course = _db.AddCourse(teacher, price: 0m);

        Assert.Equal(FreeEnrollResult.Enrolled, await _repo.EnrollFreeAsync(_db.AddUser("s1").Id, course.Id));
        Assert.Equal(FreeEnrollResult.Enrolled, await _repo.EnrollFreeAsync(_db.AddUser("s2").Id, course.Id));
        Assert.Equal(2, await _db.Context.Enrollments.CountAsync());
    }

    [Fact]
    public async Task MyPayments_ReturnsOnlyTheStudentsOwnRequests()
    {
        var teacher = _db.AddUser("teacher");
        var mine = _db.AddUser("mine");
        var other = _db.AddUser("other");
        var course = _db.AddCourse(teacher);
        _db.AddPayment(mine, course, "T1");
        _db.AddPayment(other, course, "T2");

        var payments = await _repo.GetMyPaymentsAsync(mine.Id);

        Assert.Single(payments);
        Assert.Equal("T1", payments[0].TransactionNumber);
    }

    [Fact]
    public void Model_EnforcesTheRulesAtTheDatabaseLevel()
    {
        var payment = _db.Context.Model.FindEntityType(typeof(PaymentRequest))!;
        var pendingIndex = payment.GetIndexes()
            .Single(i => i.GetDatabaseName() == ApplicationDbContext.PendingRequestIndexName);

        Assert.True(pendingIndex.IsUnique);
        Assert.Equal(new[] { "StudentId", "CourseId" }, pendingIndex.Properties.Select(p => p.Name).ToArray());
        Assert.Equal("[Status] = 'Pending'", pendingIndex.GetFilter());

        var enrollment = _db.Context.Model.FindEntityType(typeof(Enrollment))!;
        Assert.True(enrollment.FindProperty(nameof(Enrollment.PaymentRequestId))!.IsNullable);
    }
}

/// <summary>
/// The pending-request index is the final arbiter when two requests really overlap in time.
/// Two threads, each with its own connection and context, submit at the same moment.
/// </summary>
public class StudentCoursePendingRaceTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"pending-race-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _path, _path + "-wal", _path + "-shm" })
        {
            try { if (File.Exists(file)) File.Delete(file); }
            catch (IOException) { /* best effort cleanup */ }
        }
    }

    private ApplicationDbContext NewContext()
    {
        var connection = new SqliteConnection($"Data Source={_path}");
        connection.Open();
        return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
    }

    private (int StudentId, int CourseId) Seed()
    {
        using var context = NewContext();
        context.Database.EnsureCreated();

        // Write-ahead logging: in SQLite's default journal mode, two writers that overlap can fail at
        // once with "database is locked" (a lock-upgrade deadlock) instead of waiting for each other.
        // That is a SQLite limitation of this test database, not something SQL Server does.
        // With WAL the second writer waits its turn, like it does on SQL Server, so the unique
        // index (not a lock error) decides who wins.
        context.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");

        var teacher = new ApplicationUser { UserName = "t@test.com", Email = "t@test.com", FullName = "T", IsActive = true };
        var student = new ApplicationUser { UserName = "s@test.com", Email = "s@test.com", FullName = "S", IsActive = true };
        context.Users.AddRange(teacher, student);
        context.SaveChanges();
        var course = new Course { TeacherId = teacher.Id, Title = "C", Price = 100m, IsPublished = true };
        context.Courses.Add(course);
        context.SaveChanges();
        return (student.Id, course.Id);
    }

    private static PaymentRequest Request(int studentId, int courseId, string txn) => new()
    {
        StudentId = studentId,
        CourseId = courseId,
        Amount = 100m,
        PaymentMethod = PaymentMethod.VodafoneCash,
        ReceiptImagePath = $"{Guid.NewGuid():N}.jpg",
        TransactionNumber = txn,
        Status = PaymentStatus.Pending
    };

    [Fact]
    public async Task TwoSimultaneousSubmissions_ExactlyOneIsSaved()
    {
        var (studentId, courseId) = Seed();
        var repo1 = new StudentCourseRepository(NewContext());
        var repo2 = new StudentCourseRepository(NewContext());

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var t1 = Task.Run(async () => { await start.Task; return await repo1.AddPaymentRequestAsync(Request(studentId, courseId, "A1")); });
        var t2 = Task.Run(async () => { await start.Task; return await repo2.AddPaymentRequestAsync(Request(studentId, courseId, "B2")); });
        start.SetResult();
        var results = new[] { await t1, await t2 };

        Assert.Single(results, r => r == PaymentSaveResult.Saved);
        Assert.Single(results, r => r == PaymentSaveResult.DuplicatePendingRequest);

        using var check = NewContext();
        Assert.Equal(1, await check.PaymentRequests.CountAsync());
    }

    [Fact]
    public async Task TwoSimultaneousFreeEnrollments_ExactlyOneEnrolls()
    {
        var (studentId, courseId) = Seed();
        var repo1 = new StudentCourseRepository(NewContext());
        var repo2 = new StudentCourseRepository(NewContext());

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var t1 = Task.Run(async () => { await start.Task; return await repo1.EnrollFreeAsync(studentId, courseId); });
        var t2 = Task.Run(async () => { await start.Task; return await repo2.EnrollFreeAsync(studentId, courseId); });
        start.SetResult();
        var results = new[] { await t1, await t2 };

        Assert.Single(results, r => r == FreeEnrollResult.Enrolled);
        Assert.Single(results, r => r == FreeEnrollResult.AlreadyEnrolled);
    }
}
