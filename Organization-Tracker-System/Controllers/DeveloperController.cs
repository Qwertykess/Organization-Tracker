using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace Organization_Tracker_System.Controllers;

[Authorize(Roles = "Developer")]
public class DeveloperController(SystemDbContext db) : Controller
{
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

        ViewBag.IsDev = true;
        ViewBag.CurrentUserId = User.Identity?.Name;
        return View("~/Views/Shared/Roles.cshtml", accountList);
    }

    [HttpPost]
    public IActionResult ChangeRole(string id, AccountRoles role)
    {
        if (id == User.Identity?.Name)
        {
            TempData["Msg"] = "You cannot change your own role.";
            return RedirectToAction(nameof(Roles));
        }

        if (role == AccountRoles.Guest) return BadRequest();

        var user = db.Users.Find(id);
        if (user == null) return NotFound();

        user.accountRole = role;
        db.SaveChanges();

        TempData["Msg"] = $"Role changed to {role}.";
        return RedirectToAction(nameof(Roles));
    }

    public IActionResult Database(string? table)
    {
        if (table == null || !DBProperties.Tables.ContainsKey(table))
        {
            table = DBProperties.Tables.Keys.First();
        }

        ViewBag.Table = table;
        return View(DBProperties.Tables);
    }
}