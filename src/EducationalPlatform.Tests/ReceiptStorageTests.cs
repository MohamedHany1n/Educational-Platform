using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Repositories;
using EducationalPlatform.Web.Services;
using Xunit;

namespace EducationalPlatform.Tests;

/// <summary>Receipts live outside wwwroot and can only be read through ReceiptStorage.Open.</summary>
public class ReceiptStorageTests : IDisposable
{
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), $"receipts-{Guid.NewGuid():N}");
    private readonly ReceiptStorage _storage;

    public ReceiptStorageTests()
    {
        Directory.CreateDirectory(_contentRoot);
        _storage = new ReceiptStorage(new FakeEnv
        {
            ContentRootPath = _contentRoot,
            WebRootPath = Path.Combine(_contentRoot, "wwwroot")
        });
    }

    public void Dispose()
    {
        try { Directory.Delete(_contentRoot, recursive: true); }
        catch (IOException) { /* best effort cleanup */ }
    }

    private string PrivateFolder => Path.Combine(_contentRoot, "PrivateStorage", "payments");

    [Theory]
    [InlineData("jpg")]
    [InlineData("png")]
    [InlineData("webp")]
    public async Task Save_RealImage_IsStoredInPrivateStorage_NotInWwwroot(string kind)
    {
        var bytes = kind switch { "png" => TestFiles.Png, "webp" => TestFiles.Webp, _ => TestFiles.Jpeg };

        var (ok, fileName, error) = await _storage.SaveAsync(TestFiles.Form(bytes, $"my receipt.{kind}"));

        Assert.True(ok, error);
        Assert.True(File.Exists(Path.Combine(PrivateFolder, fileName!)));
        Assert.False(Directory.Exists(Path.Combine(_contentRoot, "wwwroot")));
        Assert.Matches(@"^[0-9a-f]{32}\.(jpg|png|webp)$", fileName!);
        Assert.DoesNotContain("receipt", fileName!); // the student's file name is never used
    }

    [Fact]
    public async Task Save_TheStoredExtensionFollowsTheRealFileContent_NotTheNameTheStudentChose()
    {
        var (ok, fileName, _) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Png, "photo.jpg"));

        Assert.True(ok);
        Assert.EndsWith(".png", fileName);
    }

    [Fact]
    public async Task Save_AnExecutableRenamedToJpg_IsRefused()
    {
        var (ok, _, error) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Exe, "virus.jpg"));

        Assert.False(ok);
        Assert.Equal(ReceiptStorage.InvalidImageMessage, error);
        Assert.False(Directory.Exists(PrivateFolder) && Directory.GetFiles(PrivateFolder).Length > 0);
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("page.html")]
    [InlineData("image.gif")]
    [InlineData("noextension")]
    public async Task Save_DisallowedExtension_IsRefused(string name)
    {
        var (ok, _, _) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Jpeg, name));

        Assert.False(ok);
    }

    [Fact]
    public async Task Save_TooLargeOrEmptyFile_IsRefused()
    {
        var tooLarge = await _storage.SaveAsync(TestFiles.Form(TestFiles.Jpeg, "a.jpg", ReceiptStorage.MaxReceiptBytes + 1));
        var empty = await _storage.SaveAsync(TestFiles.Form(Array.Empty<byte>(), "a.jpg"));
        var truncated = await _storage.SaveAsync(TestFiles.Form(new byte[] { 0xFF, 0xD8 }, "a.jpg"));

        Assert.False(tooLarge.Ok);
        Assert.False(empty.Ok);
        Assert.False(truncated.Ok);
    }

    [Fact]
    public async Task Open_StoredReceipt_ReturnsItsPathAndContentType()
    {
        var (_, fileName, _) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Png, "a.png"));

        var file = _storage.Open(fileName);

        Assert.NotNull(file);
        Assert.Equal("image/png", file!.ContentType);
        Assert.True(File.Exists(file.PhysicalPath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("../secret.jpg")]
    [InlineData("..\\secret.jpg")]
    [InlineData("../../appsettings.json")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("/uploads/payments/old.jpg")]
    [InlineData("0123456789abcdef0123456789abcdef.exe")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF.jpg")]
    [InlineData("0123456789abcdef0123456789abcdef.jpg.exe")]
    [InlineData("0123456789abcdef0123456789abcdef.jpg")] // well formed but does not exist
    public void Open_AnythingThatIsNotAStoredReceipt_ReturnsNull(string? name)
    {
        Assert.Null(_storage.Open(name));
    }

    [Fact]
    public void Delete_InvalidName_NeverTouchesFilesOutsideTheReceiptsFolder()
    {
        var outside = Path.Combine(_contentRoot, "PrivateStorage", "keep.jpg");
        Directory.CreateDirectory(Path.GetDirectoryName(outside)!);
        File.WriteAllBytes(outside, TestFiles.Jpeg);

        _storage.Delete("../keep.jpg");
        _storage.Delete(null);

        Assert.True(File.Exists(outside));
    }

    [Fact]
    public async Task Delete_StoredReceipt_RemovesIt()
    {
        var (_, fileName, _) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Jpeg, "a.jpg"));

        _storage.Delete(fileName);

        Assert.Null(_storage.Open(fileName));
    }

    // ----- the admin side: the only reader of receipts -----

    [Fact]
    public async Task AdminService_GetReceiptFile_ReturnsTheFileOfTheRequest()
    {
        using var db = new TestDb();
        var student = db.AddUser("student");
        var course = db.AddCourse(db.AddUser("teacher"));
        var (_, fileName, _) = await _storage.SaveAsync(TestFiles.Form(TestFiles.Jpeg, "a.jpg"));
        var payment = db.AddPayment(student, course, "T1");
        payment.ReceiptImagePath = fileName!;
        db.Context.SaveChanges();
        var service = new AdminService(new AdminRepository(db.Context), null!, _storage);

        var receipt = await service.GetReceiptFileAsync(payment.Id);

        Assert.NotNull(receipt);
        Assert.Equal("image/jpeg", receipt!.ContentType);
    }

    [Theory]
    [InlineData("/uploads/payments/old.jpg")]
    [InlineData("../../appsettings.json")]
    [InlineData("")]
    public async Task AdminService_GetReceiptFile_NeverFollowsAnOddStoredValue(string stored)
    {
        using var db = new TestDb();
        var student = db.AddUser("student");
        var course = db.AddCourse(db.AddUser("teacher"));
        var payment = db.AddPayment(student, course, "T1");
        payment.ReceiptImagePath = stored;
        db.Context.SaveChanges();
        var service = new AdminService(new AdminRepository(db.Context), null!, _storage);

        Assert.Null(await service.GetReceiptFileAsync(payment.Id));
        Assert.Null(await service.GetReceiptFileAsync(424242));
    }
}
