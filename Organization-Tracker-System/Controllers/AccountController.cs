using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;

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
    public async Task<IActionResult> Login(string email, string password)
    {
        var result = accounts.Login(email, password);

        if (result.Outcome == LoginOutcome.EmailNotVerified)
        {
            TempData["Msg"] = result.Message;
            return RedirectToAction(nameof(VerifyOtp), new { email = email?.Trim() });
        }

        if (!result.Succeeded)
        {
            ViewBag.Error = result.Message;
            return View();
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
    public IActionResult Register(string fullName, string email, string password, string confirmPassword)
    {
        var result = accounts.Register(fullName, email, password, confirmPassword);

        if (!result.Succeeded)
        {
            ViewBag.Error = result.Message;
            return View();
        }

        return RedirectToAction(nameof(VerifyOtp), new { email = email?.Trim() });
    }

    public IActionResult VerifyOtp(string? email)
    {
        ViewBag.Email = email ?? "";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult VerifyOtp(string email, string otp)
    {
        ViewBag.Email = (email ?? "").Trim();

        var result = accounts.VerifyOtp(email, otp);

        if (result.Outcome == OtpOutcome.Failed)
        {
            ViewBag.Error = result.Message;
            return View();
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
