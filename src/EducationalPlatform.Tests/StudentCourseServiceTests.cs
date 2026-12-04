using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Repositories;
using EducationalPlatform.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EducationalPlatform.Tests;

public class StudentCourseServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly FakeReceiptStorage _receipts = new();
    private readonly StudentCourseService _service;

    public StudentCourseServiceTests()
    {
        _service = new StudentCourseService(new StudentCourseRepository(_db.Context), _receipts);
    }

    public void Dispose() => _db.Dispose();

    private SubscribeViewModel Form(Course course, string txn = "abc123", PaymentMethod? method = PaymentMethod.VodafoneCash)
        => new()
        {
            CourseId = course.Id,
            PaymentMethod = method,
            TransactionNumber = txn,
            SenderPhoneNumber = "01012345678",
            Receipt = TestFiles.Form(TestFiles.Jpeg, "receipt.jpg")
        };

    private (ApplicationUser Student, Course Course) PaidCourse(decimal price = 150m)
    {
        var student = _db.AddUser("student");
        var course = _db.AddCourse(_db.AddUser("teacher"), price);
        return (student, course);
    }

    [Fact]
    public async Task Submit_Valid_SavesPendingRequestWithTheCoursePriceFromTheDatabase()
    {
        var (student, course) = PaidCourse(150m);
        var form = Form(course);
        form.Price = 1m; // a tampered price in the posted model must be ignored

        var (success, _) = await _service.SubmitPaymentAsync(form, student.Id);

        Assert.True(success);
        var payment = await _db.Context.PaymentRequests.SingleAsync();
        Assert.Equal(150m, payment.Amount);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(student.Id, payment.StudentId);
        Assert.Equal(_receipts.Saved.Single(), payment.ReceiptImagePath);
    }

    [Fact]
    public async Task Submit_StoresTheTransactionNumberTrimmedAndUpperCase()
    {
        var (student, course) = PaidCourse();

        await _service.SubmitPaymentAsync(Form(course, "  ab-12c  "), student.Id);

        Assert.Equal("AB-12C", await _db.Context.PaymentRequests.Select(p => p.TransactionNumber).SingleAsync());
    }

    [Fact]
    public async Task Submit_StoresTheSenderPhone()
    {
        var (student, course) = PaidCourse();
        var form = Form(course);
        form.SenderPhoneNumber = " 01112345678 ";

        await _service.SubmitPaymentAsync(form, student.Id);

        Assert.Equal("01112345678", await _db.Context.PaymentRequests.Select(p => p.SenderPhoneNumber).SingleAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123")]
    [InlineData("0101234567")]      // too short
    [InlineData("010123456789")]    // too long
    [InlineData("01312345678")]     // not an Egyptian mobile prefix
    [InlineData("+201012345678")]
    [InlineData("0101234abcd")]
    public async Task Submit_MissingOrInvalidSenderPhone_IsRefused_ForEveryPaymentMethod(string phone)
    {
        var (student, course) = PaidCourse();

        foreach (var method in new[] { PaymentMethod.InstaPay, PaymentMethod.VodafoneCash })
        {
            var form = Form(course, method: method);
            form.SenderPhoneNumber = phone;

            var (success, _) = await _service.SubmitPaymentAsync(form, student.Id);

            Assert.False(success);
        }

        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
        Assert.Empty(_receipts.Saved); // refused before any file is stored
    }

    [Fact]
    public async Task Submit_UnpublishedOrMissingCourse_Fails()
    {
        var student = _db.AddUser("student");
        var draft = _db.AddCourse(_db.AddUser("teacher"), published: false);

        var forDraft = await _service.SubmitPaymentAsync(Form(draft), student.Id);
        var missing = await _service.SubmitPaymentAsync(new SubscribeViewModel { CourseId = 9999 }, student.Id);

        Assert.False(forDraft.Success);
        Assert.False(missing.Success);
        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
        Assert.Empty(_receipts.Saved);
    }

    [Fact]
    public async Task Submit_FreeCourse_IsRefused_BecauseItIsJoinedDirectly()
    {
        var student = _db.AddUser("student");
        var free = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        var (success, _) = await _service.SubmitPaymentAsync(Form(free), student.Id);

        Assert.False(success);
        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
        Assert.Empty(_receipts.Saved);
    }

    [Fact]
    public async Task Submit_WhenAlreadyEnrolled_IsRefused()
    {
        var (student, course) = PaidCourse();
        _db.Enroll(student, course);

        var (success, _) = await _service.SubmitPaymentAsync(Form(course), student.Id);

        Assert.False(success);
        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
    }

    [Fact]
    public async Task Submit_WhenAPendingRequestExists_IsRefusedBeforeAnythingIsSaved()
    {
        var (student, course) = PaidCourse();
        _db.AddPayment(student, course, "OLD1");

        var (success, _) = await _service.SubmitPaymentAsync(Form(course, "NEW2"), student.Id);

        Assert.False(success);
        Assert.Equal(1, await _db.Context.PaymentRequests.CountAsync());
        Assert.Empty(_receipts.Saved);
    }

    [Fact]
    public async Task Submit_AfterARejection_IsAccepted()
    {
        var (student, course) = PaidCourse();
        _db.AddPayment(student, course, "OLD1", PaymentStatus.Rejected);

        var (success, _) = await _service.SubmitPaymentAsync(Form(course, "NEW2"), student.Id);

        Assert.True(success);
    }

    [Fact]
    public async Task Submit_DuplicateTransactionNumber_IsRefusedBeforeTheReceiptIsSaved()
    {
        var (student, course) = PaidCourse();
        var other = _db.AddUser("other");
        _db.AddPayment(other, course, "ABC123");

        // lower case on purpose: the number is normalized before it is compared
        var (success, _) = await _service.SubmitPaymentAsync(Form(course, "abc123"), student.Id);

        Assert.False(success);
        Assert.Empty(_receipts.Saved);
    }

    [Fact]
    public async Task Submit_InvalidPaymentMethod_Fails()
    {
        var (student, course) = PaidCourse();

        var none = await _service.SubmitPaymentAsync(Form(course, method: null), student.Id);
        var bogus = await _service.SubmitPaymentAsync(Form(course, method: (PaymentMethod)99), student.Id);

        Assert.False(none.Success);
        Assert.False(bogus.Success);
        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
    }

    [Fact]
    public async Task Submit_MissingReceipt_Fails()
    {
        var (student, course) = PaidCourse();
        var form = Form(course);
        form.Receipt = null;

        var (success, _) = await _service.SubmitPaymentAsync(form, student.Id);

        Assert.False(success);
    }

    [Fact]
    public async Task Submit_WhenTheStorageRefusesTheImage_NothingIsSaved()
    {
        var (student, course) = PaidCourse();
        _receipts.RejectWith = ReceiptStorage.InvalidImageMessage;

        var (success, message) = await _service.SubmitPaymentAsync(Form(course), student.Id);

        Assert.False(success);
        Assert.Equal(ReceiptStorage.InvalidImageMessage, message);
        Assert.Empty(await _db.Context.PaymentRequests.ToListAsync());
    }

    [Fact]
    public async Task Submit_WhenTheDatabaseStopsASimultaneousDuplicate_TheSavedReceiptIsDeleted()
    {
        var (student, course) = PaidCourse();
        _db.AddPayment(student, course, "OLD1");

        // Simulates the race window: both pre-checks say "nothing pending, transaction unused",
        // exactly what a second request sees when the first one has not committed yet.
        var racing = new BlindRepository(new StudentCourseRepository(_db.NewContext()));
        var service = new StudentCourseService(racing, _receipts);

        var (success, _) = await service.SubmitPaymentAsync(Form(course, "NEW2"), student.Id);

        Assert.False(success);
        Assert.Equal(1, await _db.Context.PaymentRequests.CountAsync());
        Assert.Equal(_receipts.Saved, _receipts.Deleted);
    }

    [Fact]
    public async Task EnrollFree_FreeCourse_EnrollsImmediately()
    {
        var student = _db.AddUser("student");
        var free = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        var (success, _) = await _service.EnrollFreeAsync(free.Id, student.Id);

        Assert.True(success);
        Assert.Single(await _db.Context.Enrollments.Where(e => e.PaymentRequestId == null).ToListAsync());
    }

    [Fact]
    public async Task EnrollFree_PaidCourse_IsRefused()
    {
        var (student, course) = PaidCourse();

        var (success, _) = await _service.EnrollFreeAsync(course.Id, student.Id);

        Assert.False(success);
        Assert.Empty(await _db.Context.Enrollments.ToListAsync());
    }

    [Fact]
    public async Task EnrollFree_UnpublishedOrMissingCourse_IsRefused()
    {
        var student = _db.AddUser("student");
        var draft = _db.AddCourse(_db.AddUser("teacher"), price: 0m, published: false);

        Assert.False((await _service.EnrollFreeAsync(draft.Id, student.Id)).Success);
        Assert.False((await _service.EnrollFreeAsync(9999, student.Id)).Success);
        Assert.Empty(await _db.Context.Enrollments.ToListAsync());
    }

    [Fact]
    public async Task EnrollFree_Twice_SecondIsRefused()
    {
        var student = _db.AddUser("student");
        var free = _db.AddCourse(_db.AddUser("teacher"), price: 0m);

        await _service.EnrollFreeAsync(free.Id, student.Id);
        var second = await _service.EnrollFreeAsync(free.Id, student.Id);

        Assert.False(second.Success);
        Assert.Equal(1, await _db.Context.Enrollments.CountAsync());
    }

    [Fact]
    public async Task SubscribeForm_FlagsFreeCoursesAndBlockedStates()
    {
        var student = _db.AddUser("student");
        var teacher = _db.AddUser("teacher");
        var free = _db.AddCourse(teacher, price: 0m);
        var paid = _db.AddCourse(teacher, price: 80m);
        var enrolled = _db.AddCourse(teacher, price: 80m);
        _db.Enroll(student, enrolled);

        var freeForm = await _service.GetSubscribeFormAsync(free.Id, student.Id);
        var paidForm = await _service.GetSubscribeFormAsync(paid.Id, student.Id);
        var enrolledForm = await _service.GetSubscribeFormAsync(enrolled.Id, student.Id);

        Assert.True(freeForm!.IsFree);
        Assert.NotNull(freeForm.BlockedReason);
        Assert.False(paidForm!.IsFree);
        Assert.Null(paidForm.BlockedReason);
        Assert.NotNull(enrolledForm!.BlockedReason);
        Assert.Null(await _service.GetSubscribeFormAsync(9999, student.Id));
    }

    /// <summary>Hides existing pending requests and transaction numbers from the service's pre-checks.</summary>
    private sealed class BlindRepository : IStudentCourseRepository
    {
        private readonly IStudentCourseRepository _inner;
        public BlindRepository(IStudentCourseRepository inner) => _inner = inner;

        public Task<bool> HasPendingRequestAsync(int studentId, int courseId) => Task.FromResult(false);
        public Task<bool> TransactionExistsAsync(PaymentMethod method, string transactionNumber) => Task.FromResult(false);

        public Task<List<CatalogCourseViewModel>> GetCatalogAsync(int studentId) => _inner.GetCatalogAsync(studentId);
        public Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId) => _inner.GetCourseDetailsAsync(courseId, studentId);
        public Task<Course?> GetPublishedCourseAsync(int courseId) => _inner.GetPublishedCourseAsync(courseId);
        public Task<bool> IsEnrolledAsync(int studentId, int courseId) => _inner.IsEnrolledAsync(studentId, courseId);
        public Task<PaymentSaveResult> AddPaymentRequestAsync(PaymentRequest request) => _inner.AddPaymentRequestAsync(request);
        public Task<FreeEnrollResult> EnrollFreeAsync(int studentId, int courseId) => _inner.EnrollFreeAsync(studentId, courseId);
        public Task<List<MyPaymentViewModel>> GetMyPaymentsAsync(int studentId) => _inner.GetMyPaymentsAsync(studentId);
    }
}
