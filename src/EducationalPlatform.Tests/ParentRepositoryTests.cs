using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Repositories;
using Xunit;

namespace EducationalPlatform.Tests;

public class ParentRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly ParentRepository _repo;

    public ParentRepositoryTests()
    {
        _repo = new ParentRepository(_db.Context);
    }

    public void Dispose() => _db.Dispose();

    private ExamAttempt AddAttempt(ApplicationUser student, Exam exam, AttemptStatus status, decimal? score, int number = 1)
    {
        var attempt = new ExamAttempt
        {
            ExamId = exam.Id,
            StudentId = student.Id,
            Status = status,
            TotalScore = score,
            AttemptNumber = number,
            SubmittedAt = status == AttemptStatus.InProgress ? null : DateTime.UtcNow
        };
        _db.Context.ExamAttempts.Add(attempt);
        _db.Context.SaveChanges();
        return attempt;
    }

    private Exam AddExam(Course course, params decimal[] marks)
    {
        var exam = new Exam { CourseId = course.Id, Title = "Midterm", DurationMinutes = 30, IsPublished = true };
        _db.Context.Exams.Add(exam);
        _db.Context.SaveChanges();
        foreach (var m in marks)
            _db.Context.Questions.Add(new Question { ExamId = exam.Id, Text = "Q", Type = QuestionType.MCQ, Marks = m });
        _db.Context.SaveChanges();
        return exam;
    }

    [Fact]
    public async Task Children_ListsOnlyTheLinkedStudents()
    {
        var parent = _db.AddUser("parent");
        var otherParent = _db.AddUser("otherParent");
        var mine = _db.AddUser("mine");
        var notMine = _db.AddUser("notMine");
        _db.Link(parent, mine);
        _db.Link(otherParent, notMine);

        var children = await _repo.GetChildrenAsync(parent.Id);

        Assert.Equal(mine.Id, Assert.Single(children).Id);
    }

    [Fact]
    public async Task Children_HidesADeletedStudent_AndSupportsSeveralChildren()
    {
        var parent = _db.AddUser("parent");
        var c1 = _db.AddUser("c1");
        var c2 = _db.AddUser("c2");
        var gone = _db.AddUser("gone", isDeleted: true);
        _db.Link(parent, c1);
        _db.Link(parent, c2);
        _db.Link(parent, gone);

        var children = await _repo.GetChildrenAsync(parent.Id);

        Assert.Equal(2, children.Count);
        Assert.DoesNotContain(children, c => c.Id == gone.Id);
    }

    [Fact]
    public async Task Report_ForAStudentLinkedToAnotherParent_IsNull()
    {
        var parent = _db.AddUser("parent");
        var otherParent = _db.AddUser("otherParent");
        var child = _db.AddUser("child");
        _db.Link(otherParent, child);

        Assert.Null(await _repo.GetChildReportAsync(parent.Id, child.Id));
    }

    [Fact]
    public async Task Report_ForANonLinkedOrUnknownStudent_IsNull()
    {
        var parent = _db.AddUser("parent");
        var stranger = _db.AddUser("stranger");

        Assert.Null(await _repo.GetChildReportAsync(parent.Id, stranger.Id));
        Assert.Null(await _repo.GetChildReportAsync(parent.Id, 9999));
    }

    [Fact]
    public async Task Report_ForADeletedChild_IsNull()
    {
        var parent = _db.AddUser("parent");
        var child = _db.AddUser("child", isDeleted: true);
        _db.Link(parent, child);

        Assert.Null(await _repo.GetChildReportAsync(parent.Id, child.Id));
    }

    [Fact]
    public async Task Report_ShowsCoursesWithProgress_AndExamResults()
    {
        var teacher = _db.AddUser("teacher");
        var parent = _db.AddUser("parent");
        var child = _db.AddUser("child");
        _db.Link(parent, child);
        var course = _db.AddCourse(teacher, title: "Math");
        var l1 = _db.AddLesson(course, 1);
        _db.AddLesson(course, 2);
        _db.Enroll(child, course);
        _db.Complete(child, l1);
        var exam = AddExam(course, 4m, 6m);
        AddAttempt(child, exam, AttemptStatus.Graded, 7.5m, 1);
        AddAttempt(child, exam, AttemptStatus.Submitted, null, 2);
        AddAttempt(child, exam, AttemptStatus.InProgress, null, 3);

        var report = await _repo.GetChildReportAsync(parent.Id, child.Id);

        Assert.NotNull(report);
        var courseRow = Assert.Single(report!.Courses);
        Assert.Equal("Math", courseRow.CourseTitle);
        Assert.Equal(50, courseRow.Percent);

        Assert.Equal(2, report.Exams.Count); // the attempt still in progress is not a result
        var graded = report.Exams.Single(e => e.Status == AttemptStatus.Graded);
        Assert.Equal(7.5m, graded.TotalScore);
        Assert.Equal(10m, graded.MaxScore);
        Assert.Null(report.Exams.Single(e => e.Status == AttemptStatus.Submitted).TotalScore);
    }

    [Fact]
    public async Task Report_DoesNotIncludeAnotherStudentsData()
    {
        var teacher = _db.AddUser("teacher");
        var parent = _db.AddUser("parent");
        var child = _db.AddUser("child");
        var sibling = _db.AddUser("notMyChild");
        _db.Link(parent, child);
        var course = _db.AddCourse(teacher);
        _db.Enroll(sibling, course);
        var exam = AddExam(course, 5m);
        AddAttempt(sibling, exam, AttemptStatus.Graded, 5m);

        var report = await _repo.GetChildReportAsync(parent.Id, child.Id);

        Assert.Empty(report!.Courses);
        Assert.Empty(report.Exams);
    }
}
