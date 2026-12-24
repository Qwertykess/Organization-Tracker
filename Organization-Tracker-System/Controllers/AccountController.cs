using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Controllers;

// Handles the login and register pages only: the checks are done by IAccountService.
public class AccountController(IAccountService accounts) : Controller
{
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuestLogin()
    {
        // a guest session has no user ID yet; the name and email are asked when joining an event
        await LoginHelper.SignInUser(HttpContext, null, "Guest", "Guest");
        return RedirectToAction("Index", "Events");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = accounts.Login(model.Email, model.Password);

        if (result.Outcome == LoginOutcome.EmailNotVerified)
        {
            TempData["Msg"] = result.Message;
            return RedirectToAction(nameof(VerifyOtp), new { email = model.Email?.Trim() });
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        var user = result.User!;
        await LoginHelper.SignInUser(HttpContext, user.userID, user.fullName, user.accountRole.ToString());

        return user.accountRole switch
        {
            AccountRoles.Officer => RedirectToAction("Events", "Officer"),
            AccountRoles.Developer => RedirectToAction("Roles", "Developer"),
            _ => RedirectToAction("Index", "Events")
        };
    }

    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = accounts.Register(model.FullName, model.Email, model.Password, model.ConfirmPassword);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        return RedirectToAction(nameof(VerifyOtp), new { email = model.Email?.Trim() });
    }

    public IActionResult VerifyOtp(string? email)
    {
        return View(new VerifyOtpViewModel { Email = email ?? "" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult VerifyOtp(VerifyOtpViewModel model)
    {
        model.Email = (model.Email ?? "").Trim();

        if (!ModelState.IsValid) return View(model);

        var result = accounts.VerifyOtp(model.Email, model.Otp);

        if (result.Outcome == OtpOutcome.Failed)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // verified now, or already verified before: either way, go log in
        TempData["Msg"] = result.Message;
        return RedirectToAction(nameof(Login));
    }

    public IActionResult ResendOtp(string email)
    {
        var result = accounts.ResendOtp(email);
        TempData["Msg"] = result.Message;

        if (result.Status == ResultStatus.NotFound) return RedirectToAction(nameof(Login));

        return RedirectToAction(nameof(VerifyOtp), new { email = email?.Trim() });
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
