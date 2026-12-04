using EducationalPlatform.Web.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Repositories;

/// <summary>Recognizes a unique-index violation raised by the database, and which index it was.</summary>
public static class UniqueViolation
{
    /// <summary>SQL Server error 2601/2627, or SQLite constraint error 19 (used by the tests).</summary>
    public static bool Is(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException { Number: 2601 or 2627 })
            return true;

        // SQLite is detected by name so the web project does not reference the SQLite provider.
        var inner = ex.InnerException;
        return inner != null
            && inner.GetType().Name == "SqliteException"
            && Equals(inner.GetType().GetProperty("SqliteErrorCode")?.GetValue(inner), 19);
    }

    /// <summary>True when the violated index is the one-pending-request-per-student-and-course index.</summary>
    public static bool IsPendingRequestIndex(DbUpdateException ex)
    {
        var message = ex.InnerException?.Message ?? string.Empty;

        // SQL Server names the index in its message.
        if (message.Contains(ApplicationDbContext.PendingRequestIndexName, StringComparison.Ordinal))
            return true;

        // SQLite lists the columns of the index instead of its name.
        return message.Contains("PaymentRequests.StudentId", StringComparison.Ordinal)
            && message.Contains("PaymentRequests.CourseId", StringComparison.Ordinal);
    }
}
