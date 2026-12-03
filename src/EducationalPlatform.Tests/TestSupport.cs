using System.Security.Claims;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.FileProviders;

namespace EducationalPlatform.Tests;

/// <summary>Receipt storage that keeps nothing on disk and records what was saved and deleted.</summary>
public sealed class FakeReceiptStorage : IReceiptStorage
{
    public List<string> Saved { get; } = new();
    public List<string> Deleted { get; } = new();

    /// <summary>When set, SaveAsync refuses the image with this message.</summary>
    public string? RejectWith { get; set; }

    public Task<(bool Ok, string? FileName, string? Error)> SaveAsync(IFormFile file)
    {
        if (RejectWith != null) return Task.FromResult<(bool, string?, string?)>((false, null, RejectWith));

        var name = $"{Guid.NewGuid():N}.jpg";
        Saved.Add(name);
        return Task.FromResult<(bool, string?, string?)>((true, name, null));
    }

    public void Delete(string? fileName)
    {
        if (fileName != null) Deleted.Add(fileName);
    }

    public ReceiptFile? Open(string? fileName) => null;
}

public sealed class FakeEnv : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "Tests";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string ContentRootPath { get; set; } = string.Empty;
    public string EnvironmentName { get; set; } = "Development";
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string WebRootPath { get; set; } = string.Empty;
}

public sealed class NoopTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}

public static class TestControllers
{
    /// <summary>Gives a controller a logged-in user (with the given id and role) and TempData.</summary>
    public static T WithUser<T>(this T controller, int userId, string role) where T : Controller
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        }, "Test");

        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider());
        return controller;
    }
}

public static class TestFiles
{
    public static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 2, 3 };
    public static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 1, 2 };
    public static readonly byte[] Webp = { (byte)'R', (byte)'I', (byte)'F', (byte)'F', 1, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P', 1, 2 };
    public static readonly byte[] Exe = { (byte)'M', (byte)'Z', 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF };

    public static IFormFile Form(byte[] content, string fileName, long? declaredLength = null)
        => new FormFile(new MemoryStream(content), 0, declaredLength ?? content.Length, "Receipt", fileName);
}
