using System.ComponentModel.DataAnnotations;
using EducationalPlatform.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace EducationalPlatform.Web.Models.ViewModels.Student;

/// <summary>The payment form a student fills in to request enrollment in a course.</summary>
public class EnrollCourseViewModel
{
    public int CourseId { get; set; }

    // Display only. They are filled by the server, never trusted from the form.
    [ValidateNever]
    public string CourseTitle { get; set; } = string.Empty;

    [ValidateNever]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "اختر وسيلة الدفع")]
    [Display(Name = "وسيلة الدفع")]
    public PaymentMethod? PaymentMethod { get; set; }

    [Required(ErrorMessage = "رقم العملية مطلوب")]
    [StringLength(50, MinimumLength = 4, ErrorMessage = "رقم العملية يجب أن يكون من 4 إلى 50 حرفاً")]
    [Display(Name = "رقم العملية")]
    public string TransactionNumber { get; set; } = string.Empty;

    [RegularExpression(@"^[0-9]{6,15}$", ErrorMessage = "الرقم يجب أن يكون أرقاماً فقط (من 6 إلى 15 رقماً)")]
    [Display(Name = "الرقم الذي حوّلت منه (اختياري)")]
    public string? SenderPhoneNumber { get; set; }

    [Required(ErrorMessage = "صورة الإيصال مطلوبة")]
    [Display(Name = "صورة الإيصال")]
    public IFormFile? Receipt { get; set; }
}
