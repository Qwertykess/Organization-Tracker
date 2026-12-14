using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models;

namespace Organization_Tracker_System.Controllers;

public class AccountController(SystemDbContext db) : Controller
{
    
    private void SetRole(string role) =>
        Response.Cookies.Append("role", role, new CookieOptions { HttpOnly = true });

    public IActionResult Login() => View();

    [HttpPost]
    public IActionResult GuestLogin() { SetRole("guest"); return RedirectToAction("Index", "Events"); }

    [HttpPost]
    public IActionResult Login(string email, string password, string role)
    {
        
        SetRole(role);
        return role switch
        {
            "officer" => RedirectToAction("Events", "Officer"),
            "developer" => RedirectToAction("Roles", "Developer"),
            _ => RedirectToAction("Index", "Events")
        };
    }

    public IActionResult Register() => View();

    [HttpPost]
    public IActionResult Register(string fullName, string email, string password, string confirmPassword)
    {
        if (password != confirmPassword)
        {
            ViewBag.Error = "Passwords do not match.";
            return View();
        }

        TempData["Email"] = email;
        
        return RedirectToAction(nameof(VerifyOtp));
    }

    public IActionResult VerifyOtp() { ViewBag.Email = TempData["Email"] ?? ""; return View(); }

    [HttpPost]
    public IActionResult VerifyOtp(string email, string otp)
    {
        TempData["Msg"] = "Email verified! An officer or developer will review and accept your account.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Logout() { Response.Cookies.Delete("role"); return RedirectToAction("Index", "Home"); }
}
