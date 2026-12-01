using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.ViewModels;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly INotificationService _notificationService;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        INotificationService notificationService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _notificationService = notificationService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            return View(model);
        }

        // Check the password first (this also counts failed attempts), then check the account status.
        var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "تم قفل الحساب مؤقتاً بسبب محاولات دخول خاطئة كثيرة. حاول مرة أخرى بعد قليل.");
            return View(model);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            return View(model);
        }

        if (!user.IsActive || user.IsDeleted)
        {
            ModelState.AddModelError(string.Empty, "حسابك في انتظار موافقة الإدارة أو تم إيقافه.");
            return View(model);
        }

        await _signInManager.SignInAsync(user, model.RememberMe);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var phone = model.PhoneNumber.Trim();
        var parentPhone = model.ParentPhoneNumber.Trim();

        if (phone == parentPhone)
        {
            ModelState.AddModelError(nameof(model.ParentPhoneNumber), "رقم ولي الأمر يجب أن يختلف عن رقم الطالب.");
            return View(model);
        }

        if (await _userManager.Users.AnyAsync(u => u.PhoneNumber == phone))
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), "رقم الهاتف مسجل بالفعل.");
            return View(model);
        }

        // Only students register themselves. Parent accounts are created and linked by the admin.
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            PhoneNumber = phone,
            ParentPhoneNumber = parentPhone,
            IsActive = false
        };

        IdentityResult result;
        try
        {
            result = await _userManager.CreateAsync(user, model.Password);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The unique phone index caught a race: another account took this number
            // between the check above and the insert.
            ModelState.AddModelError(nameof(model.PhoneNumber), "رقم الهاتف مسجل بالفعل.");
            return View(model);
        }

        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, "Student");

            // The account waits for the admin's approval, so tell the admins.
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins.Where(a => a.IsActive && !a.IsDeleted))
            {
                await _notificationService.CreateAsync(
                    admin.Id,
                    "طلب تسجيل جديد",
                    $"سجّل الطالب {user.FullName} حساباً جديداً وينتظر موافقتك.",
                    "NewRegistration",
                    "/Admin/PendingUsers");
            }

            TempData["SuccessMessage"] = "تم تسجيل بياناتك بنجاح، حسابك الآن في انتظار موافقة الإدارة.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
