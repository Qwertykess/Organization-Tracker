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

    public IActionResult Members()
    {
        var memberList = new List<MemberRow>();

        // only accepted accounts whose role is Member
        var accounts = db.UserAccount
            .Where(a => a.accountStatus == AccountStatus.Accepted)
            .ToList();

        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;
            if (user.accountRole != AccountRoles.Member) continue;

            memberList.Add(new MemberRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                History = BuildHistory(user.userID)
            });
        }

        return View(memberList.OrderBy(m => m.fullName).ToList());
    }

    public IActionResult MemberDetails(string id)
    {
        var user = db.Users.Find(id);
        if (user == null) return NotFound();

        var member = new MemberRow
        {
            userID = user.userID,
            fullName = user.fullName,
            emailAddress = user.emailAddress,
            History = BuildHistory(user.userID)
        };

        return View(member);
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

    // builds the history rows of one user (private, so it is not a page)
    private List<HistoryRow> BuildHistory(string userId)
    {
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

            // attendance is empty until an officer records it
            var attendance = db.Attendance.Find(reg.userID, reg.eventID);
            if (attendance != null)
            {
                row.attendanceStatus = attendance.attendanceStatus;
            }

            var contributions = db.Contribution
                .Where(c => c.userID == reg.userID && c.eventID == reg.eventID)
                .ToList();

            foreach (var c in contributions)
            {
                if (c.contribution != "None") row.contributions.Add(c.contribution);
            }

            history.Add(row);
        }

        return history.OrderByDescending(h => h.eventDate).ToList();
    }
}
