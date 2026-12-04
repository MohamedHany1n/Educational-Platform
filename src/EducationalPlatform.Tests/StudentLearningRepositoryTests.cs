using EducationalPlatform.Web.Models.ViewModels;
using EducationalPlatform.Web.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EducationalPlatform.Tests;

public class StudentLearningRepositoryTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly StudentLearningRepository _repo;

    public StudentLearningRepositoryTests()
    {
        _repo = new StudentLearningRepository(_db.Context);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task MyCourses_ListsOnlyEnrolledCourses_WithProgressOfThisStudent()
    {
        var teacher = _db.AddUser("teacher");
        var me = _db.AddUser("me");
        var other = _db.AddUser("other");
        var mine = _db.AddCourse(teacher, title: "Mine");
        _db.AddCourse(teacher, title: "NotMine");
        var l1 = _db.AddLesson(mine, 1);
        var l2 = _db.AddLesson(mine, 2);
        _db.AddLesson(mine, 3);
        _db.Enroll(me, mine);
        _db.Enroll(other, mine);
        _db.Complete(me, l1);
        _db.Complete(other, l1);
        _db.Complete(other, l2);

        var courses = await _repo.GetMyCoursesAsync(me.Id);

        var course = Assert.Single(courses);
        Assert.Equal("Mine", course.Title);
        Assert.Equal(3, course.TotalLessons);
        Assert.Equal(1, course.CompletedLessons);
        Assert.Equal(33, course.Percent);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 5, 0)]
    [InlineData(1, 3, 33)]
    [InlineData(2, 3, 67)]
    [InlineData(3, 3, 100)]
    public void ProgressCalculator_IsCompletedOverTotalTimes100(int completed, int total, int expected)
    {
        Assert.Equal(expected, ProgressCalculator.Percent(completed, total));
    }

    [Fact]
    public async Task Learn_NotEnrolled_ReturnsNull_EvenForAPublishedCourse()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        _db.AddLesson(course, 1);

        Assert.Null(await _repo.GetLearnAsync(student.Id, course.Id, null));
    }

    [Fact]
    public async Task Learn_PendingPaymentIsNotEnrollment()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        _db.AddLesson(course, 1);
        _db.AddPayment(student, course, "T1");

        Assert.Null(await _repo.GetLearnAsync(student.Id, course.Id, null));
    }

    [Fact]
    public async Task Learn_LessonOfAnotherCourse_ReturnsNull()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var mine = _db.AddCourse(teacher);
        var other = _db.AddCourse(teacher);
        _db.AddLesson(mine, 1);
        var foreign = _db.AddLesson(other, 1);
        _db.Enroll(student, mine);

        Assert.Null(await _repo.GetLearnAsync(student.Id, mine.Id, foreign.Id));
    }

    [Fact]
    public async Task Learn_OpensTheFirstUnfinishedLesson_WithPreviousAndNext()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var l1 = _db.AddLesson(course, 1);
        var l2 = _db.AddLesson(course, 2);
        var l3 = _db.AddLesson(course, 3);
        _db.Enroll(student, course);
        _db.Complete(student, l1);

        var model = await _repo.GetLearnAsync(student.Id, course.Id, null);

        Assert.NotNull(model);
        Assert.Equal(l2.Id, model!.CurrentLessonId);
        Assert.Equal(l1.Id, model.PreviousLessonId);
        Assert.Equal(l3.Id, model.NextLessonId);
        Assert.Equal(1, model.CompletedLessons);
        Assert.Equal(33, model.Percent);
    }

    [Fact]
    public async Task Learn_AllLessonsDone_OpensTheFirstOne()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var l1 = _db.AddLesson(course, 1);
        var l2 = _db.AddLesson(course, 2);
        _db.Enroll(student, course);
        _db.Complete(student, l1);
        _db.Complete(student, l2);

        var model = await _repo.GetLearnAsync(student.Id, course.Id, null);

        Assert.Equal(l1.Id, model!.CurrentLessonId);
        Assert.Null(model.PreviousLessonId);
        Assert.Equal(100, model.Percent);
    }

    [Fact]
    public async Task Learn_CourseWithoutLessons_ReturnsAnEmptyModel()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        _db.Enroll(student, course);

        var model = await _repo.GetLearnAsync(student.Id, course.Id, null);

        Assert.NotNull(model);
        Assert.Equal(0, model!.CurrentLessonId);
        Assert.Equal(0, model.Percent);
    }

    [Fact]
    public async Task Learn_AnEnrolledStudentKeepsAccessWhenTheCourseIsUnpublished()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher, published: false);
        _db.AddLesson(course, 1);
        _db.Enroll(student, course);

        Assert.NotNull(await _repo.GetLearnAsync(student.Id, course.Id, null));
    }

    [Fact]
    public async Task SetCompleted_Enrolled_CreatesTheProgressRowWithADate()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var lesson = _db.AddLesson(course, 1);
        _db.Enroll(student, course);

        var ok = await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, true);

        Assert.True(ok);
        var row = await _db.Context.LessonProgress.SingleAsync();
        Assert.True(row.IsCompleted);
        Assert.NotNull(row.CompletedAt);
    }

    [Fact]
    public async Task SetCompleted_Twice_StillOneRow()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var lesson = _db.AddLesson(course, 1);
        _db.Enroll(student, course);

        await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, true);
        await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, true);

        Assert.Equal(1, await _db.Context.LessonProgress.CountAsync());
    }

    [Fact]
    public async Task SetCompleted_Undo_ClearsTheFlagAndTheDate()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var lesson = _db.AddLesson(course, 1);
        _db.Enroll(student, course);
        await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, true);

        var ok = await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, false);

        Assert.True(ok);
        var row = await _db.Context.LessonProgress.AsNoTracking().SingleAsync();
        Assert.False(row.IsCompleted);
        Assert.Null(row.CompletedAt);
    }

    [Fact]
    public async Task SetCompleted_UndoWithoutAnyProgress_CreatesNothing()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var lesson = _db.AddLesson(course, 1);
        _db.Enroll(student, course);

        Assert.True(await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, false));

        Assert.Empty(await _db.Context.LessonProgress.ToListAsync());
    }

    [Fact]
    public async Task SetCompleted_NotEnrolled_IsRefused_AndWritesNothing()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var course = _db.AddCourse(teacher);
        var lesson = _db.AddLesson(course, 1);

        var ok = await _repo.SetLessonCompletedAsync(student.Id, course.Id, lesson.Id, true);

        Assert.False(ok);
        Assert.Empty(await _db.Context.LessonProgress.ToListAsync());
    }

    [Fact]
    public async Task SetCompleted_LessonOfAnotherCourse_IsRefused()
    {
        var teacher = _db.AddUser("teacher");
        var student = _db.AddUser("student");
        var mine = _db.AddCourse(teacher);
        var other = _db.AddCourse(teacher);
        var foreign = _db.AddLesson(other, 1);
        _db.Enroll(student, mine);

        // The lesson belongs to a course the student did not buy, even though the posted courseId is theirs.
        Assert.False(await _repo.SetLessonCompletedAsync(student.Id, mine.Id, foreign.Id, true));
        Assert.False(await _repo.SetLessonCompletedAsync(student.Id, other.Id, foreign.Id, true));
        Assert.Empty(await _db.Context.LessonProgress.ToListAsync());
    }

    [Fact]
    public async Task SetCompleted_ForOneStudent_DoesNotTouchAnotherStudentsProgress()
    {
        var teacher = _db.AddUser("teacher");
        var a = _db.AddUser("a");
        var b = _db.AddUser("b");
        var course = _db.AddCourse(teacher);
        var lesson = _db.AddLesson(course, 1);
        _db.Enroll(a, course);
        _db.Enroll(b, course);
        _db.Complete(b, lesson);

        await _repo.SetLessonCompletedAsync(a.Id, course.Id, lesson.Id, true);
        await _repo.SetLessonCompletedAsync(a.Id, course.Id, lesson.Id, false);

        var rowOfB = await _db.Context.LessonProgress.AsNoTracking().SingleAsync(p => p.StudentId == b.Id);
        Assert.True(rowOfB.IsCompleted);
    }
}
