namespace EducationalPlatform.Web.Repositories;

public enum PaymentSaveResult
{
    Saved,
    /// <summary>The (payment method, transaction number) index rejected it.</summary>
    DuplicateTransaction,
    /// <summary>The one-pending-request-per-student-and-course index rejected it.</summary>
    DuplicatePendingRequest
}

public enum FreeEnrollResult
{
    Enrolled,
    AlreadyEnrolled
}
