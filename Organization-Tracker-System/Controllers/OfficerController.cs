using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Controllers;

public class OfficerController(SystemDbContext db) : Controller
{
    public IActionResult Events() => View(MockData.Events);

    public IActionResult EventForm(string? id)
    {
        if (id == null) return View(new EventItem());
        var e = MockData.Events.FirstOrDefault(x => x.eventID == id);
        return e == null ? NotFound() : View(e);
    }

    [HttpPost]
    public IActionResult EventForm(EventItem model)
    {
        TempData["Msg"] = "Event saved (mock).";
        return RedirectToAction(nameof(Events));
    }

    [HttpPost]
    public IActionResult DeleteEvent(string id) { TempData["Msg"] = "Event deleted (mock)."; return RedirectToAction(nameof(Events)); }

    public IActionResult Attendance() => View(MockData.Events);

    public IActionResult Members() => View(MockData.Members);

    public IActionResult MemberDetails(string id)
    {
        var m = MockData.Members.FirstOrDefault(x => x.userID == id);
        return m == null ? NotFound() : View(m);
    }

    public IActionResult Pending() => View(MockData.Pending);

    [HttpPost]
    public IActionResult Accept(string id) { TempData["Msg"] = "Account accepted. Notification email sent (mock)."; return RedirectToAction(nameof(Pending)); }

    public IActionResult Roles()
    {
        ViewBag.IsDev = false;
        return View("~/Views/Shared/Roles.cshtml", MockData.Accounts);
    }

    [HttpPost]
    public IActionResult ChangeRole(string id, AccountRoles role) { TempData["Msg"] = $"Role changed to {role} (mock)."; return RedirectToAction(nameof(Roles)); }
}
