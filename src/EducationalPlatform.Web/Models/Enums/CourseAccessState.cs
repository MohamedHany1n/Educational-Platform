namespace EducationalPlatform.Web.Models.Enums;

/// <summary>Where a student stands with a course (used to choose the right button/badge in the UI).</summary>
public enum CourseAccessState
{
    /// <summary>Not enrolled and no open payment request.</summary>
    None,

    /// <summary>Enrolled: the admin approved the payment.</summary>
    Enrolled,

    /// <summary>A payment request is waiting for admin review.</summary>
    Pending,

    /// <summary>The last payment request was rejected, so the student may try again.</summary>
    Rejected
}
