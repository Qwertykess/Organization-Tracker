using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Services;

namespace Organization_Tracker_System.Controllers;

// Only handles the web part. The history is built by MemberService (same as the officer's member page).
[Authorize(Roles = "Member")]
public class MemberController(IMemberService members) : Controller
{
    public IActionResult History()
    {
        var userId = User.Identity?.Name ?? "";
        return View(members.GetHistory(userId));
    }
}
