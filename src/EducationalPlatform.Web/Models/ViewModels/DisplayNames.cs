using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Models.ViewModels;

/// <summary>Arabic labels and badge colors for enums, shared by the student and parent pages.</summary>
public static class DisplayNames
{
    public static string ForMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.InstaPay => "إنستاباي",
        PaymentMethod.VodafoneCash => "فودافون كاش",
        _ => method.ToString()
    };

    public static (string Text, string Css) ForPayment(PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => ("قيد المراجعة", "bg-warning text-dark"),
        PaymentStatus.Approved => ("مقبول", "bg-success"),
        PaymentStatus.Rejected => ("مرفوض", "bg-danger"),
        _ => (status.ToString(), "bg-secondary")
    };

    public static (string Text, string Css) ForAttempt(AttemptStatus status) => status switch
    {
        AttemptStatus.InProgress => ("جاري الحل", "bg-primary"),
        AttemptStatus.Submitted => ("بانتظار التصحيح", "bg-warning text-dark"),
        AttemptStatus.Graded => ("تم التصحيح", "bg-success"),
        _ => (status.ToString(), "bg-secondary")
    };
}
