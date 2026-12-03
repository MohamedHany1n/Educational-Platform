using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Repositories;
using EducationalPlatform.Web.Services;
using Xunit;

namespace EducationalPlatform.Tests;

/// <summary>FR-34: in-app notifications.</summary>
public class NotificationTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly NotificationService _service;

    public NotificationTests()
    {
        _service = new NotificationService(_db.Context);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Notify_CreatesUnreadNotification_ForThatUserOnly()
    {
        var a = _db.AddUser("A");
        var b = _db.AddUser("B");

        await _service.NotifyAsync(a.Id, "hello", "/x");

        Assert.Equal(1, await _service.CountUnreadAsync(a.Id));
        Assert.Equal(0, await _service.CountUnreadAsync(b.Id));
        var list = await _service.GetLatestAsync(a.Id);
        Assert.Equal("hello", list.Single().Message);
        Assert.False(list.Single().IsRead);
    }

    [Fact]
    public async Task GetLatest_ReturnsNewestFirst()
    {
        var a = _db.AddUser("A");
        await _service.NotifyAsync(a.Id, "first");
        await _service.NotifyAsync(a.Id, "second");

        var list = await _service.GetLatestAsync(a.Id);

        Assert.Equal(new[] { "second", "first" }, list.Select(n => n.Message).ToArray());
    }

    [Fact]
    public async Task MarkRead_OwnNotification_MarksItRead()
    {
        var a = _db.AddUser("A");
        await _service.NotifyAsync(a.Id, "hello");
        var id = (await _service.GetLatestAsync(a.Id)).Single().Id;

        var result = await _service.MarkReadAsync(a.Id, id);

        Assert.NotNull(result);
        Assert.Equal(0, await _service.CountUnreadAsync(a.Id));
    }

    [Fact]
    public async Task MarkRead_AnotherUsersNotification_IsRefused()
    {
        var a = _db.AddUser("A");
        var b = _db.AddUser("B");
        await _service.NotifyAsync(a.Id, "private");
        var id = (await _service.GetLatestAsync(a.Id)).Single().Id;

        var result = await _service.MarkReadAsync(b.Id, id);

        Assert.Null(result);
        Assert.Equal(1, await _service.CountUnreadAsync(a.Id));
    }

    [Fact]
    public async Task MarkAllRead_OnlyAffectsThatUser()
    {
        var a = _db.AddUser("A");
        var b = _db.AddUser("B");
        await _service.NotifyAsync(a.Id, "one");
        await _service.NotifyAsync(a.Id, "two");
        await _service.NotifyAsync(b.Id, "other");

        await _service.MarkAllReadAsync(a.Id);

        Assert.Equal(0, await _service.CountUnreadAsync(a.Id));
        Assert.Equal(1, await _service.CountUnreadAsync(b.Id));
    }

    [Fact]
    public async Task ApprovePayment_NotifiesTheStudent()
    {
        var admin = _db.AddUser("Admin");
        var teacher = _db.AddUser("Teacher");
        var student = _db.AddUser("Student");
        var course = _db.AddCourse(teacher, title: "Physics");
        var payment = _db.AddPayment(student, course, "TXN-1");
        var admins = new AdminService(new AdminRepository(_db.Context), null!, null!, _service);

        var result = await admins.ApprovePaymentAsync(payment.Id, admin.Id);

        Assert.True(result.Success);
        var note = (await _service.GetLatestAsync(student.Id)).Single();
        Assert.Contains("Physics", note.Message);
        Assert.Equal("/StudentLearning/MyCourses", note.Link);
    }

    [Fact]
    public async Task RejectPayment_NotifiesTheStudent_WithTheReason()
    {
        var admin = _db.AddUser("Admin");
        var teacher = _db.AddUser("Teacher");
        var student = _db.AddUser("Student");
        var course = _db.AddCourse(teacher, title: "Physics");
        var payment = _db.AddPayment(student, course, "TXN-2");
        var admins = new AdminService(new AdminRepository(_db.Context), null!, null!, _service);

        var result = await admins.RejectPaymentAsync(payment.Id, admin.Id, "الإيصال غير واضح");

        Assert.True(result.Success);
        var note = (await _service.GetLatestAsync(student.Id)).Single();
        Assert.Contains("الإيصال غير واضح", note.Message);
    }

    [Fact]
    public async Task FailedApproval_SendsNoNotification()
    {
        var admin = _db.AddUser("Admin");
        var teacher = _db.AddUser("Teacher");
        var student = _db.AddUser("Student");
        var course = _db.AddCourse(teacher);
        var payment = _db.AddPayment(student, course, "TXN-3", PaymentStatus.Approved);
        var admins = new AdminService(new AdminRepository(_db.Context), null!, null!, _service);

        var result = await admins.ApprovePaymentAsync(payment.Id, admin.Id);

        Assert.False(result.Success);
        Assert.Empty(await _service.GetLatestAsync(student.Id));
    }
}
