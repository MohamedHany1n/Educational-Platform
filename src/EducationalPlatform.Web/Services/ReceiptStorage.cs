using System.Text.RegularExpressions;

namespace EducationalPlatform.Web.Services;

public class ReceiptStorage : IReceiptStorage
{
    public const long MaxReceiptBytes = 5 * 1024 * 1024;
    public const string InvalidImageMessage = "صورة الإيصال لازم تكون JPG أو PNG أو WEBP وبحد أقصى 5 ميجا.";

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    // Only names this class generates are ever opened or deleted: 32 hex characters + a known extension.
    // Anything else (path separators, "..", other names) is refused before the disk is touched.
    private static readonly Regex StoredName = new(@"^[0-9a-f]{32}\.(jpg|png|webp)$", RegexOptions.Compiled);

    private readonly string _root;

    public ReceiptStorage(IWebHostEnvironment env)
    {
        _root = Path.GetFullPath(Path.Combine(env.ContentRootPath, "PrivateStorage", "payments"));
    }

    public async Task<(bool Ok, string? FileName, string? Error)> SaveAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length == 0 || file.Length > MaxReceiptBytes || !AllowedExtensions.Contains(extension))
            return (false, null, InvalidImageMessage);

        // The extension is not enough (an .exe can be renamed to .jpg), so the first bytes
        // must be a real JPEG, PNG or WEBP. The stored extension comes from those bytes.
        var header = new byte[12];
        await using (var input = file.OpenReadStream())
        {
            var read = await input.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
            if (read < header.Length) return (false, null, InvalidImageMessage);
        }

        var detected = DetectExtension(header);
        if (detected == null) return (false, null, InvalidImageMessage);

        Directory.CreateDirectory(_root);

        // A random name: the student's file name is never used and the name cannot be guessed.
        var fileName = $"{Guid.NewGuid():N}{detected}";
        await using (var stream = new FileStream(Path.Combine(_root, fileName), FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }

        return (true, fileName, null);
    }

    public void Delete(string? fileName)
    {
        if (fileName == null || !StoredName.IsMatch(fileName)) return;

        try
        {
            var fullPath = Path.Combine(_root, fileName);
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch (IOException)
        {
            // A leftover file is harmless; never fail the request because of it.
        }
    }

    public ReceiptFile? Open(string? fileName)
    {
        if (fileName == null || !StoredName.IsMatch(fileName)) return null;

        var fullPath = Path.GetFullPath(Path.Combine(_root, fileName));
        // Second guard on top of the name check: the resolved path must stay inside the receipts folder.
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return null;
        if (!File.Exists(fullPath)) return null;

        var contentType = Path.GetExtension(fileName) switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
        return new ReceiptFile(fullPath, contentType);
    }

    private static string? DetectExtension(byte[] h)
    {
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";

        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
            && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";

        if (h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
            && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";

        return null;
    }
}
