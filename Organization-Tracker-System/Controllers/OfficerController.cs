using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Controllers;

// Handles the officer pages only: the work is done by the services.
[Authorize(Roles = "Officer,Developer")]
public class OfficerController(
    IEventService events,
    IAttendanceService attendance,
    IMemberService members,
    IAccountApprovalService accounts,
    IIdScanService idScan) : Controller
{
    private string? CurrentUserId => User.Identity?.Name;

    // ---------- Events ----------

    public IActionResult Events() => View(events.GetEvents());

    public IActionResult EventForm(string? id)
    {
        if (id == null) return View(new EventItem());

        var item = events.GetEvent(id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EventForm(EventItem model)
    {
        var result = events.SaveEvent(model, CurrentUserId ?? "");

        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        if (result.Status == ResultStatus.Conflict) TempData["MsgType"] = "warning";

        // if something is wrong we go back to the form (on a conflict it shows the latest details)
        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(EventForm),
                new { id = string.IsNullOrEmpty(model.eventID) ? null : model.eventID });
        }

        return RedirectToAction(nameof(Events));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteEvent(string id)
    {
        var result = events.DeleteEvent(id);
        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        return RedirectToAction(nameof(Events));
    }

    // ---------- Attendance ----------

    public IActionResult Attendance()
    {
        ViewBag.Scanned = attendance.GetRecentScans();
        return View(events.GetEvents(newestFirst: true));
    }

    public IActionResult AttendanceRecord(string id)
    {
        var ev = events.GetEvent(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;
        ViewBag.EventDate = ev.eventDate.ToString("MMM dd, yyyy");

        return View(attendance.GetAttendanceRows(id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RecordAttendance(string eventId, string userId, AttendanceStatus status, string? notes, Guid version)
    {
        var result = attendance.RecordAttendance(eventId, userId, status, notes, version, CurrentUserId);
        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        if (result.Status == ResultStatus.Conflict) TempData["MsgType"] = "warning";
        return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddContribution(string eventId, string userId, string contribution)
    {
        var result = attendance.AddContribution(eventId, userId, contribution);
        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveContribution(string eventId, string userId, string contribution)
    {
        var result = attendance.RemoveContribution(eventId, userId, contribution);
        if (result.Succeeded) TempData["Msg"] = result.Message;

        return RedirectToAction(nameof(AttendanceRecord), new { id = eventId });
    }

    // ---------- ID scan (OCR) ----------

    public IActionResult Scan(string id)
    {
        var ev = events.GetEvent(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Scan(string id, IFormFile? idImage)
    {
        var ev = events.GetEvent(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;

        if (idImage == null)
        {
            ViewBag.ResultMessage = "Please choose an image.";
            return View();
        }

        using var memory = new MemoryStream();
        await idImage.CopyToAsync(memory);

        var result = await idScan.ScanAsync(id, memory.ToArray(), idImage.FileName, CurrentUserId);

        if (result.DetectedText != null) ViewBag.DetectedText = result.DetectedText;
        if (result.Success) ViewBag.ResultOk = true;
        ViewBag.ResultMessage = result.Message;

        return View();
    }

    // ---------- Members and accounts ----------

    public IActionResult Members() => View(members.GetMembers());

    public IActionResult MemberDetails(string id)
    {
        var member = members.GetMember(id);
        return member == null ? NotFound() : View(member);
    }

    public IActionResult Pending() => View(accounts.GetPendingAccounts());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Accept(string id)
    {
        var result = accounts.AcceptAccount(id, CurrentUserId);
        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        return RedirectToAction(nameof(Pending));
    }

    public IActionResult Roles()
    {
        ViewBag.IsDev = false;
        ViewBag.CurrentUserId = CurrentUserId;
        return View("~/Views/Shared/Roles.cshtml", accounts.GetAcceptedAccounts());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangeRole(string id, AccountRoles role)
    {
        var result = accounts.ChangeMemberRole(id, role);
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (result.Status == ResultStatus.Forbidden) return Forbid();

        TempData["Msg"] = result.Message;
        return RedirectToAction(nameof(Roles));
    }
}
