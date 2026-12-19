using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Organization_Tracker_System.Controllers;

public class OfficerController(SystemDbContext db) : Controller
{
    public IActionResult Events()
    {
        var list = new List<EventItem>();

        var events = db.Events.OrderBy(e => e.eventDate).ToList();
        foreach (var e in events)
        {
            list.Add(ToItem(e));
        }

        return View(list);
    }

    public IActionResult EventForm(string? id)
    {
        if (id == null) return View(new EventItem());

        var e = db.Events.Find(id);
        if (e == null) return NotFound();

        return View(ToItem(e));
    }

    [HttpPost]
    public IActionResult EventForm(EventItem model)
    {
        // simple checks; if something is wrong we go back to a blank form
        if (string.IsNullOrWhiteSpace(model.eventName) || model.endTime <= model.startTime || model.participantSlots < 0 || model.volunteerSlots < 0)
        {
            TempData["Msg"] = "Event not saved: check the name, the times and the slots.";
            return RedirectToAction(nameof(EventForm),
                new { id = string.IsNullOrEmpty(model.eventID) ? null : model.eventID });
        }

        EventModel ev;

        if (string.IsNullOrEmpty(model.eventID))
        {
            // ADD
            ev = new EventModel();
            ev.eventID = NextEventId();
            ev.createdBy = "U010";   // TEMPORARY: officer's User_ID until login is added (step 7)
            db.Events.Add(ev);
        }
        else
        {
            // EDIT
            ev = db.Events.Find(model.eventID);
            if (ev == null) return NotFound();
        }

        ev.eventName = model.eventName.Trim();
        ev.eventDescription = model.eventDescription ?? "";
        ev.eventStatus = model.eventStatus;
        ev.eventDate = model.eventDate;
        ev.startTime = model.startTime;
        ev.endTime = model.endTime;
        ev.participantSlots = model.participantSlots;
        ev.volunteerSlots = model.volunteerSlots;

        // hosts: remove the old ones, save, then add the new list
        var oldHosts = db.HostedEvents.Where(h => h.eventID == ev.eventID).ToList();
        db.HostedEvents.RemoveRange(oldHosts);
        db.SaveChanges();

        foreach (var name in model.hosts.Distinct())
        {
            db.HostedEvents.Add(new EventHostModel { eventID = ev.eventID, hostName = name });
        }
        db.SaveChanges();

        TempData["Msg"] = "Event saved.";
        return RedirectToAction(nameof(Events));
    }

    [HttpPost]
    public IActionResult DeleteEvent(string id)
    {
        var ev = db.Events.Find(id);
        if (ev == null) return NotFound();

        db.Events.Remove(ev);
        db.SaveChanges();

        TempData["Msg"] = "Event deleted.";
        return RedirectToAction(nameof(Events));
    }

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

    private EventItem ToItem(EventModel e)
    {
        var item = new EventItem
        {
            eventID = e.eventID,
            eventName = e.eventName,
            eventDescription = e.eventDescription,
            eventStatus = e.eventStatus,
            eventDate = e.eventDate,
            startTime = e.startTime,
            endTime = e.endTime,
            participantSlots = e.participantSlots,
            volunteerSlots = e.volunteerSlots
        };

        item.hosts = db.HostedEvents
            .Where(h => h.eventID == e.eventID)
            .Select(h => h.hostName)
            .ToList();

        item.Participants = db.Registration.Count(r => r.eventID == e.eventID && r.joinType == JoinType.Participant);
        item.Volunteers = db.Registration.Count(r => r.eventID == e.eventID && r.joinType == JoinType.Volunteer);

        return item;
    }

    private string NextEventId()
    {
        int highest = 0;

        foreach (var id in db.Events.Select(e => e.eventID).ToList())
        {
            if (id.StartsWith("E") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "E" + (highest + 1).ToString("000");   // E001, E002, E003...
    }
}
