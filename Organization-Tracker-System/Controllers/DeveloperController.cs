using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;

namespace Organization_Tracker_System.Controllers;

// Only handles the web part (pages, redirects). The role rules are in AccountApprovalService.
[Authorize(Roles = "Developer")]
public class DeveloperController(IAccountApprovalService accounts) : Controller
{
    public IActionResult Roles()
    {
        ViewBag.IsDev = true;
        ViewBag.CurrentUserId = User.Identity?.Name;
        return View("~/Views/Shared/Roles.cshtml", accounts.GetAcceptedAccounts());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangeRole(string id, AccountRoles role)
    {
        var result = accounts.ChangeAnyRole(id, role, User.Identity?.Name);

        if (result.Status == ResultStatus.Forbidden) return BadRequest();
        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        return RedirectToAction(nameof(Roles));
    }

    // shows the table layout from Data/DBProperties.cs (fixed data, no database query)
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
