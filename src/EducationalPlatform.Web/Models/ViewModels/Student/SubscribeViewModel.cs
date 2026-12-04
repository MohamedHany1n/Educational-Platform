using System.ComponentModel.DataAnnotations;
using EducationalPlatform.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EducationalPlatform.Web.Models.ViewModels.Student;

public class SubscribeViewModel
{
    public int CourseId { get; set; }

    // Display only. BindNever: nothing here can be set from the posted form, and the price
    // is always re-read from the database on the server.
    [BindNever]
    public string CourseTitle { get; set; } = string.Empty;

    [BindNever]
    public decimal Price { get; set; }

    /// <summary>A free course is joined directly (no receipt, no admin approval).</summary>
    [BindNever]
    public bool IsFree { get; set; }

    /// <summary>When set, the student cannot subscribe right now and the page shows this message instead of the form.</summary>
    [BindNever]
    public string? BlockedReason { get; set; }

    [Required(ErrorMessage = "اختار وسيلة الدفع")]
    [Display(Name = "وسيلة الدفع")]
    public PaymentMethod? PaymentMethod { get; set; }

    [Required(ErrorMessage = "رقم العملية مطلوب")]
    [StringLength(50, ErrorMessage = "رقم العملية لا يزيد عن 50 حرف")]
    [RegularExpression(@"^[A-Za-z0-9\-]+$", ErrorMessage = "رقم العملية يحتوي على أرقام وحروف إنجليزية فقط")]
    [Display(Name = "رقم العملية")]
    public string TransactionNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "الرقم اللي حولت منه مطلوب")]
    [RegularExpression(@"^01[0125][0-9]{8}$", ErrorMessage = "رقم الهاتف غير صحيح (مثال: 01012345678)")]
    [Display(Name = "الرقم اللي حولت منه")]
    public string SenderPhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "صورة الإيصال مطلوبة")]
    [Display(Name = "صورة الإيصال")]
    public IFormFile? Receipt { get; set; }
}

public class MyPaymentViewModel
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
}
