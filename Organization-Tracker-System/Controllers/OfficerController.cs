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

    public IActionResult Pending()
    {
        var pendingList = new List<AccountRow>();

        // accounts that verified their email but are not accepted yet
        var accounts = db.UserAccount
            .Where(a => a.accountStatus == AccountStatus.Pending_Verification)
            .ToList();

        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;

            pendingList.Add(new AccountRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                accountRole = user.accountRole,
                accountStatus = account.accountStatus
            });
        }

        return View(pendingList);
    }

    [HttpPost]
    public IActionResult Accept(string id)
    {
        var account = db.UserAccount.Find(id);
        if (account == null) return NotFound();

        account.accountStatus = AccountStatus.Accepted;
        account.dateAccepted = DateOnly.FromDateTime(DateTime.Today);
        account.acceptedBy = "U010";   // TEMPORARY: officer's User_ID until login is added (step 7)

        db.SaveChanges();

        TempData["Msg"] = "Account accepted.";
        return RedirectToAction(nameof(Pending));
    }

    public IActionResult Roles()
    {
        var accountList = new List<AccountRow>();

        var accounts = db.UserAccount
            .Where(a => a.accountStatus == AccountStatus.Accepted)
            .ToList();

        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;

            accountList.Add(new AccountRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                accountRole = user.accountRole,
                accountStatus = account.accountStatus
            });
        }

        ViewBag.IsDev = false;
        ViewBag.CurrentUserId = "U020";   // TEMPORARY until login is added (step 7)
        return View("~/Views/Shared/Roles.cshtml", accountList);
    }

    [HttpPost]
    public IActionResult ChangeRole(string id, AccountRoles role)
    {
        var user = db.Users.Find(id);
        if (user == null) return NotFound();

        user.accountRole = role;
        db.SaveChanges();

        TempData["Msg"] = $"Role changed to {role}.";
        return RedirectToAction(nameof(Roles));
    }
}
