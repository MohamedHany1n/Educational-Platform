using System.Reflection;
using EducationalPlatform.Web.Controllers;
using EducationalPlatform.Web.Models.ViewModels.Parent;
using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Repositories;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EducationalPlatform.Tests;

/// <summary>Who may call what: role gates, anti-forgery, and the 404 behavior that hides other people's data.</summary>
public class ControllerSecurityTests
{
    [Theory]
    [InlineData(typeof(StudentCoursesController), "Student")]
    [InlineData(typeof(StudentLearningController), "Student")]
    [InlineData(typeof(ParentController), "Parent")]
    [InlineData(typeof(AdminController), "Admin")]
    public void Controller_IsLockedToItsRole_AndHasNoAnonymousAction(Type controller, string role)
    {
        var authorize = Assert.Single(controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true));
        Assert.Equal(role, authorize.Roles);

        Assert.Empty(controller.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
        foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            Assert.Empty(action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true));
    }

    [Theory]
    [InlineData(typeof(StudentCoursesController))]
    [InlineData(typeof(StudentLearningController))]
    [InlineData(typeof(ParentController))]
    public void EveryPostAction_ValidatesTheAntiForgeryToken(Type controller)
    {
        var posts = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<HttpPostAttribute>() != null)
            .ToList();

        foreach (var post in posts)
            Assert.NotNull(post.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    [Fact]
    public void StudentCourses_SubscribePost_HasARequestSizeLimit()
    {
        var post = typeof(StudentCoursesController).GetMethods()
            .Single(m => m.Name == "Subscribe" && m.GetCustomAttribute<HttpPostAttribute>() != null);

        Assert.NotNull(post.GetCustomAttribute<RequestSizeLimitAttribute>());
    }

    [Fact]
    public void AdminReceipt_IsAGetAction_OfTheAdminOnlyController()
    {
        var action = typeof(AdminController).GetMethod("Receipt");

        Assert.NotNull(action);
        Assert.NotNull(action!.GetCustomAttribute<HttpGetAttribute>());
    }
}

public class StudentCoursesControllerTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly FakeReceiptStorage _receipts = new();

    public void Dispose() => _db.Dispose();

    private StudentCoursesController Controller(int studentId)
        => new StudentCoursesController(
                new StudentCourseService(new StudentCourseRepository(_db.Context), _receipts))
            .WithUser(studentId, "Student");

    private SubscribeViewModel Form(int courseId, string txn = "TX1") => new()
    {
        CourseId = courseId,
        PaymentMethod = EducationalPlatform.Web.Models.Enums.PaymentMethod.InstaPay,
        TransactionNumber = txn,
        SenderPhoneNumber = "01012345678",
        Receipt = TestFiles.Form(TestFiles.Jpeg, "r.jpg")
    };

    [Fact]
    public async Task Details_OfAnUnpublishedCourse_IsNotFound()
    {
        var student = _db.AddUser("student");
        var draft = _db.AddCourse(_db.AddUser("teacher"), published: false);

        Assert.IsType<NotFoundResult>(await Controller(student.Id).Details(draft.Id));
    }

    [Fact]
    public async Task Subscribe_Get_ForAFreeCourse_RedirectsToTheCoursePage()
    {
        var student = _db.AddUser("student");
        var free = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        var result = await Controller(student.Id).Subscribe(free.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
    }

    [Fact]
    public async Task Subscribe_Get_ForAPaidCourse_ShowsTheForm()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"), 100m);

        var result = await Controller(student.Id).Subscribe(course.Id);

        var model = Assert.IsType<SubscribeViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Null(model.BlockedReason);
    }

    [Fact]
    public async Task Subscribe_Post_WithAnIdThatDoesNotMatchTheForm_IsBadRequest()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));

        var result = await Controller(student.Id).Subscribe(course.Id + 1, Form(course.Id));

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task Subscribe_Post_InvalidModel_RedisplaysTheFormAndSavesNothing()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        var controller = Controller(student.Id);
        controller.ModelState.AddModelError("TransactionNumber", "required");

        var result = await controller.Subscribe(course.Id, Form(course.Id, ""));

        Assert.IsType<ViewResult>(result);
        Assert.Empty(_db.Context.PaymentRequests);
    }

    [Fact]
    public async Task Subscribe_Post_Valid_RedirectsToMyPayments()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));

        var result = await Controller(student.Id).Subscribe(course.Id, Form(course.Id));

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("MyPayments", redirect.ActionName);
        Assert.Single(_db.Context.PaymentRequests);
    }

    [Fact]
    public async Task Subscribe_Post_WhenAPendingRequestExists_ShowsAnErrorAndSavesNothingMore()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        _db.AddPayment(student, course, "OLD");
        var controller = Controller(student.Id);

        var result = await controller.Subscribe(course.Id, Form(course.Id, "NEW"));

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Single(_db.Context.PaymentRequests);
    }

    [Fact]
    public async Task EnrollFree_FreeCourse_RedirectsToMyCourses()
    {
        var student = _db.AddUser("student");
        var free = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        var result = await Controller(student.Id).EnrollFree(free.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("MyCourses", redirect.ActionName);
        Assert.Equal("StudentLearning", redirect.ControllerName);
        Assert.Single(_db.Context.Enrollments);
    }

    [Fact]
    public async Task EnrollFree_PaidCourse_IsRefusedWithAMessage()
    {
        var student = _db.AddUser("student");
        var paid = _db.AddCourse(_db.AddUser("teacher"), 100m);
        var controller = Controller(student.Id);

        var result = await controller.EnrollFree(paid.Id);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirect.ActionName);
        Assert.NotNull(controller.TempData["ErrorMessage"]);
        Assert.Empty(_db.Context.Enrollments);
    }

    [Fact]
    public async Task MyPayments_ShowsOnlyTheLoggedInStudentsRequests()
    {
        var teacher = _db.AddUser("teacher");
        var me = _db.AddUser("me");
        var other = _db.AddUser("other");
        var course = _db.AddCourse(teacher);
        _db.AddPayment(me, course, "MINE");
        _db.AddPayment(other, course, "THEIRS");

        var result = await Controller(me.Id).MyPayments();

        var model = Assert.IsType<List<MyPaymentViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("MINE", Assert.Single(model).TransactionNumber);
    }
}

public class StudentLearningControllerTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private StudentLearningController Controller(int studentId)
        => new StudentLearningController(new StudentLearningService(new StudentLearningRepository(_db.Context)))
            .WithUser(studentId, "Student");

    [Fact]
    public async Task Learn_NotEnrolled_IsNotFound()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        _db.AddLesson(course, 1);

        Assert.IsType<NotFoundResult>(await Controller(student.Id).Learn(course.Id, null));
    }

    [Fact]
    public async Task Learn_Enrolled_YouTubeLessonGetsASafeEmbed()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        _db.AddLesson(course, 1, url: "https://www.youtube.com/watch?v=dQw4w9WgXcQ");
        _db.Enroll(student, course);

        var result = await Controller(student.Id).Learn(course.Id, null);

        var model = Assert.IsType<LearnViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", model.EmbedUrl);
    }

    [Fact]
    public async Task Learn_AScriptLinkStoredAsAVideoUrl_NeverReachesThePage()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        _db.AddLesson(course, 1, url: "javascript:alert(1)");
        _db.Enroll(student, course);

        var result = await Controller(student.Id).Learn(course.Id, null);

        var model = Assert.IsType<LearnViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(string.Empty, model.CurrentVideoUrl);
        Assert.Null(model.EmbedUrl);
    }

    [Fact]
    public async Task SetCompleted_ForALessonOfACourseTheStudentDidNotBuy_IsNotFound_AndWritesNothing()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        var lesson = _db.AddLesson(course, 1);

        var result = await Controller(student.Id).SetCompleted(course.Id, lesson.Id, true);

        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(_db.Context.LessonProgress);
    }

    [Fact]
    public async Task SetCompleted_Enrolled_RecordsProgress_AndStaysOnTheLesson()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        var lesson = _db.AddLesson(course, 1);
        _db.Enroll(student, course);

        var result = await Controller(student.Id).SetCompleted(course.Id, lesson.Id, true);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Learn", redirect.ActionName);
        Assert.Equal(lesson.Id, redirect.RouteValues!["lessonId"]);
        Assert.Single(_db.Context.LessonProgress);
    }

    [Fact]
    public async Task MyCourses_ShowsOnlyTheLoggedInStudentsCourses()
    {
        var teacher = _db.AddUser("teacher");
        var me = _db.AddUser("me");
        var other = _db.AddUser("other");
        var mine = _db.AddCourse(teacher, title: "Mine");
        var theirs = _db.AddCourse(teacher, title: "Theirs");
        _db.Enroll(me, mine);
        _db.Enroll(other, theirs);

        var result = await Controller(me.Id).MyCourses();

        var model = Assert.IsType<List<MyCourseViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Mine", Assert.Single(model).Title);
    }
}

public class ParentControllerTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private ParentController Controller(int parentId)
        => new ParentController(new ParentService(new ParentRepository(_db.Context)))
            .WithUser(parentId, "Parent");

    [Fact]
    public async Task Index_ShowsOnlyThisParentsChildren()
    {
        var parent = _db.AddUser("parent");
        var otherParent = _db.AddUser("otherParent");
        var mine = _db.AddUser("mine");
        var theirs = _db.AddUser("theirs");
        _db.Link(parent, mine);
        _db.Link(otherParent, theirs);

        var result = await Controller(parent.Id).Index();

        var model = Assert.IsType<List<ChildSummaryViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(mine.Id, Assert.Single(model).Id);
    }

    [Fact]
    public async Task Child_OfAnotherParent_IsNotFound_TheSameAsAMissingStudent()
    {
        var parent = _db.AddUser("parent");
        var otherParent = _db.AddUser("otherParent");
        var theirs = _db.AddUser("theirs");
        _db.Link(otherParent, theirs);

        Assert.IsType<NotFoundResult>(await Controller(parent.Id).Child(theirs.Id));
        Assert.IsType<NotFoundResult>(await Controller(parent.Id).Child(987654));
    }

    [Fact]
    public async Task Child_Linked_ShowsTheReport()
    {
        var parent = _db.AddUser("parent");
        var child = _db.AddUser("child");
        _db.Link(parent, child);

        var result = await Controller(parent.Id).Child(child.Id);

        var model = Assert.IsType<ChildReportViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(child.Id, model.Id);
    }
}

public class AdminReceiptActionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"admin-receipt-{Guid.NewGuid():N}");
    private readonly TestDb _db = new();
    private readonly ReceiptStorage _storage;

    public AdminReceiptActionTests()
    {
        Directory.CreateDirectory(_root);
        _storage = new ReceiptStorage(new FakeEnv { ContentRootPath = _root });
    }

    public void Dispose()
    {
        _db.Dispose();
        try { Directory.Delete(_root, recursive: true); }
        catch (IOException) { /* best effort cleanup */ }
    }

    private AdminController Admin()
        => new AdminController(new AdminService(new AdminRepository(_db.Context), null!, _storage))
            .WithUser(1, "Admin");

    [Fact]
    public async Task Receipt_ReturnsThePrivateFile_WithNoCacheAndNoSniffHeaders()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        var (_, fileName, _) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Png, "r.png"));
        var payment = _db.AddPayment(student, course, "T1");
        payment.ReceiptImagePath = fileName!;
        _db.Context.SaveChanges();
        var controller = Admin();

        var result = await controller.Receipt(payment.Id);

        var file = Assert.IsType<PhysicalFileResult>(result);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal("private, no-store", controller.Response.Headers["Cache-Control"].ToString());
        Assert.Equal("nosniff", controller.Response.Headers["X-Content-Type-Options"].ToString());
    }

    [Fact]
    public async Task Receipt_UnknownRequest_IsNotFound()
    {
        Assert.IsType<NotFoundResult>(await Admin().Receipt(31337));
    }

    [Fact]
    public async Task Receipt_LegacyWebPathValue_IsNotFound_AndNothingIsServedFromWwwroot()
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"));
        var payment = _db.AddPayment(student, course, "T1");
        payment.ReceiptImagePath = "/uploads/payments/old.jpg";
        _db.Context.SaveChanges();

        Assert.IsType<NotFoundResult>(await Admin().Receipt(payment.Id));
    }
}
