using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Controllers;

[Authorize(Roles = "Member")]
public class MemberController(SystemDbContext db) : Controller
{
    public IActionResult History()
    {
        var userId = User.Identity?.Name ?? "";

        var history = new List<HistoryRow>();

        var registrations = db.Registration.Where(r => r.userID == userId).ToList();

        foreach (var reg in registrations)
        {
            var ev = db.Events.Find(reg.eventID);
            if (ev == null) continue;

            var row = new HistoryRow
            {
                eventName = ev.eventName,
                eventDate = ev.eventDate,
                joinType = reg.joinType
            };

            var attendance = db.Attendance.Find(reg.userID, reg.eventID);
            if (attendance != null)
            {
                row.attendanceStatus = attendance.attendanceStatus;
            }

            history.Add(row);
        }

        return View(history.OrderByDescending(h => h.eventDate).ToList());
    }
}