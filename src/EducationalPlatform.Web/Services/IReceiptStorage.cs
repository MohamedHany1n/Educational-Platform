namespace EducationalPlatform.Web.Services;

/// <summary>A stored receipt on disk, ready to be sent to an authorized admin.</summary>
public record ReceiptFile(string PhysicalPath, string ContentType);

/// <summary>
/// Private storage for payment receipts. Files live in PrivateStorage/payments under the
/// application folder, OUTSIDE wwwroot, so the static-files middleware can never serve them.
/// The only way to read one is Open(), which the authorized Admin/Receipt action calls.
/// </summary>
public interface IReceiptStorage
{
    /// <summary>Validates the image (size, extension, real file signature) and stores it under a random name.</summary>
    Task<(bool Ok, string? FileName, string? Error)> SaveAsync(IFormFile file);

    /// <summary>Removes a stored receipt. Never throws for a missing or invalid name.</summary>
    void Delete(string? fileName);

    /// <summary>Null when the name is not one this storage generated or the file is missing.</summary>
    ReceiptFile? Open(string? fileName);
}
