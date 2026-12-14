using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Controllers;

public class DeveloperController(SystemDbContext db) : Controller
{
    public IActionResult Roles()
    {
        ViewBag.IsDev = true;
        return View("~/Views/Shared/Roles.cshtml", MockData.Accounts);
    }

    [HttpPost]
    public IActionResult ChangeRole(string id, AccountRoles role) { TempData["Msg"] = $"Role changed to {role} (mock)."; return RedirectToAction(nameof(Roles)); }

    public IActionResult Database(string? table)
    {
        table = table != null && MockData.Schema.ContainsKey(table) ? table : MockData.Schema.Keys.First();
        ViewBag.Table = table;
        return View(MockData.Schema);
    }
}
