using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;


namespace Organization_Tracker_System.Controllers;

public class AccountController(SystemDbContext db, EmailSender emailSender) : Controller
{
    public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> GuestLogin()
    {
        // a guest session has no user ID yet; the name and email are asked when joining an event
        await LoginHelper.SignInUser(HttpContext, null, "Guest", "Guest");
        return RedirectToAction("Index", "Events");
    }

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        email = (email ?? "").Trim();

        var user = db.Users.FirstOrDefault(u => u.emailAddress == email);
        var account = user == null ? null : db.UserAccount.Find(user.userID);

        if (user == null || account == null || !PasswordIsCorrect(user, account, password))
        {
            ViewBag.Error = "Wrong email or password.";
            return View();
        }

        if (!account.isEmailVerified)
        {
            TempData["Msg"] = "Please verify your email first. Enter the code we sent you.";
            return RedirectToAction(nameof(VerifyOtp), new { email });
        }

        if (account.accountStatus != AccountStatus.Accepted)
        {
            ViewBag.Error = "Your account is waiting to be accepted by an officer.";
            return View();
        }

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
    public IActionResult Register(string fullName, string email, string password, string confirmPassword)
    {
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim();

        if (fullName == "" || fullName.Length > 100 || email == "" || email.Length > 100)
        {
            ViewBag.Error = "Please enter a name and an email (up to 100 characters each).";
            return View();
        }

        if (password != confirmPassword)
        {
            ViewBag.Error = "Passwords do not match.";
            return View();
        }

        if (password == null || password.Length < 8)
        {
            ViewBag.Error = "The password must be at least 8 characters.";
            return View();
        }

        var user = db.Users.FirstOrDefault(u => u.emailAddress == email);
        UserAccountModel? account = null;

        if (user != null)
        {
            account = db.UserAccount.Find(user.userID);

            // already registered and verified, or an officer/developer/member profile without an account
            if ((account != null && account.isEmailVerified) ||
                (account == null && user.accountRole != AccountRoles.Guest))
            {
                ViewBag.Error = "This email is already registered. Please log in.";
                return View();
            }
        }

        if (user == null)
        {
            user = new UserModel
            {
                userID = NextUserId(),
                fullName = fullName,
                emailAddress = email,
                accountRole = AccountRoles.Member
            };
            db.Users.Add(user);
        }
        else
        {
            // an old guest profile or an unverified account: reuse it
            user.fullName = fullName;
            user.accountRole = AccountRoles.Member;
        }

        if (account == null)
        {
            account = new UserAccountModel { userID = user.userID };
            db.UserAccount.Add(account);
        }

        string code = NewOtp();

        account.passwordHashed = new PasswordHasher<UserModel>().HashPassword(user, password);
        account.isEmailVerified = false;
        account.accountStatus = AccountStatus.Guest;
        account.otpCode = code;
        account.otpExpiry = DateTime.Now.AddMinutes(10);
        db.SaveChanges();

        try
        {
            emailSender.SendOtp(email, code);
        }
        catch (Exception)
        {
            ViewBag.Error = "Your account was saved but the email could not be sent. Check the email settings, then register again with the same email.";
            return View();
        }
        
        return RedirectToAction(nameof(VerifyOtp), new { email });
    }

    public IActionResult VerifyOtp(string? email)
    {
        ViewBag.Email = email ?? "";
        return View();
    }

    [HttpPost]
    public IActionResult VerifyOtp(string email, string otp)
    {
        email = (email ?? "").Trim();
        ViewBag.Email = email;

        var user = db.Users.FirstOrDefault(u => u.emailAddress == email);
        var account = user == null ? null : db.UserAccount.Find(user.userID);

        if (user == null)
        {
            ViewBag.Error = "No user found for the email: [" + email + "]";
            return View();
        }

        if (account == null)
        {
            ViewBag.Error = "The user " + user.userID + " has no account row.";
            return View();
        }

        if (account.isEmailVerified)
        {
            TempData["Msg"] = "This email is already verified. Please log in.";
            return RedirectToAction(nameof(Login));
        }

        if (account.otpCode == null || account.otpExpiry == null || account.otpExpiry < DateTime.Now)
        {
            ViewBag.Error = "The code has expired. Click Resend code.";
            return View();
        }

        if (account.otpCode != (otp ?? "").Trim())
        {
            ViewBag.Error = "Wrong code. Try again.";
            return View();
        }

        account.isEmailVerified = true;
        account.dateVerified = DateOnly.FromDateTime(DateTime.Today);
        account.accountStatus = AccountStatus.Pending_Verification;
        account.otpCode = null;
        account.otpExpiry = null;
        db.SaveChanges();

        TempData["Msg"] = "Email verified! An officer or developer will review and accept your account.";
        return RedirectToAction(nameof(Login));
    }

        public IActionResult ResendOtp(string email)
    {
        email = (email ?? "").Trim();

        var user = db.Users.FirstOrDefault(u => u.emailAddress == email);
        var account = user == null ? null : db.UserAccount.Find(user.userID);

        if (account == null || account.isEmailVerified)
        {
            TempData["Msg"] = "Nothing to resend for this email.";
            return RedirectToAction(nameof(Login));
        }

        string code = NewOtp();
        account.otpCode = code;
        account.otpExpiry = DateTime.Now.AddMinutes(10);
        db.SaveChanges();

        try
        {
            emailSender.SendOtp(email, code);
            TempData["Msg"] = "A new code was sent.";
        }
        catch (Exception)
        {
            TempData["Msg"] = "The email could not be sent. Check the email settings.";
        }

        return RedirectToAction(nameof(VerifyOtp), new { email });
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

        // ---------- helpers (private, so they are not pages) ----------

    private bool PasswordIsCorrect(UserModel user, UserAccountModel account, string? password)
    {
        if (string.IsNullOrEmpty(account.passwordHashed) || string.IsNullOrEmpty(password)) return false;

        try
        {
            var result = new PasswordHasher<UserModel>().VerifyHashedPassword(user, account.passwordHashed, password);
            return result != PasswordVerificationResult.Failed;
        }
        catch (Exception)
        {
            return false;   // the stored value is not a real hash
        }
    }

    private string NewOtp()
    {
        return System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1000000).ToString("000000");
    }

    private string NextUserId()
    {
        int highest = 0;

        foreach (var id in db.Users.Select(u => u.userID).ToList())
        {
            if (id.StartsWith("U") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "U" + (highest + 1).ToString("000");   // U021, U022, ...
    }
}
