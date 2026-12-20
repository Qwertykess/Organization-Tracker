using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;

namespace Organization_Tracker_System.Controllers;

public class EventsController(SystemDbContext dbContext) : Controller
{
    public IActionResult Index()
    {
        var events = dbContext.Events.AsNoTracking()
            .Include(e => e.registrations)
            .ToList();

        ViewBag.HostsByEventId = dbContext.HostedEvents.AsNoTracking()
            .GroupBy(h => h.eventID)
            .ToDictionary(g => g.Key, g => g.Select(h => h.hostName).ToList());

        return View(events);
    }

    public IActionResult Details(string id)
    {
        var ev = dbContext.Events.AsNoTracking()
            .Include(e => e.hosts)
            .Include(e => e.registrations)
            .FirstOrDefault(x => x.eventID == id);

        if (ev == null) return NotFound();

        return View(ev);
    }

    [HttpPost]
    public IActionResult Join(string id, JoinType joinAs)
    {
        var eventInfo = dbContext.Events.FirstOrDefault(x => x.eventID == id);
        if (eventInfo == null) return NotFound();

        bool isGuest = User.IsInRole("Guest");
        bool isMember = User.IsInRole("Member");

        if (!isGuest && !isMember)
        {
            TempData["Msg"] = "Please log in as a member or continue as a guest before joining an event.";
            return RedirectToAction("Login", "Account");
        }

        // guests can only join as participants
        if (isGuest) joinAs = JoinType.Participant;

        var currentUserId = User.Identity?.Name;
        if (string.IsNullOrEmpty(currentUserId))
        {
            // a guest who has not given a name and email yet
            return RedirectToAction(nameof(GuestJoin), new { id });
        }

        return TryJoin(eventInfo, currentUserId, joinAs);
    }

        public IActionResult GuestJoin(string id)
    {
        var eventInfo = dbContext.Events.AsNoTracking().FirstOrDefault(x => x.eventID == id);
        if (eventInfo == null) return NotFound();

        ViewBag.EventID = eventInfo.eventID;
        ViewBag.EventName = eventInfo.eventName;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> GuestJoin(string id, string fullName, string email)
    {
        var eventInfo = dbContext.Events.FirstOrDefault(x => x.eventID == id);
        if (eventInfo == null) return NotFound();

        ViewBag.EventID = eventInfo.eventID;
        ViewBag.EventName = eventInfo.eventName;

        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim();

        if (fullName == "" || fullName.Length > 100 || email == "" || email.Length > 100)
        {
            ViewBag.Error = "Please enter your full name and email (up to 100 characters each).";
            return View();
        }

        var user = dbContext.Users.FirstOrDefault(u => u.emailAddress == email);

        if (user != null && user.accountRole != AccountRoles.Guest)
        {
            ViewBag.Error = "This email belongs to a registered account. Please log in instead.";
            return View();
        }

        if (user == null)
        {
            user = new UserModel
            {
                userID = NextGuestId(),
                fullName = fullName,
                emailAddress = email,
                accountRole = AccountRoles.Guest
            };
            dbContext.Users.Add(user);
            dbContext.SaveChanges();
        }

        await LoginHelper.SignInUser(HttpContext, user.userID, user.fullName, "Guest");

        return TryJoin(eventInfo, user.userID, JoinType.Participant);
    }

    // the checks and the saving of a registration (private, so it is not a page)
    private IActionResult TryJoin(EventModel eventInfo, string userId, JoinType joinAs)
    {
        string id = eventInfo.eventID;

        if (eventInfo.eventStatus != EventStatus.Open)
        {
            TempData["Msg"] = "Registration for this event is not open.";
            return RedirectToAction(nameof(Details), new { id });
        }

        int taken = dbContext.Registration.Count(r => r.eventID == id && r.joinType == joinAs);
        int slots = joinAs == JoinType.Participant ? eventInfo.participantSlots : eventInfo.volunteerSlots;
        if (taken >= slots)
        {
            TempData["Msg"] = $"No {joinAs} slots left for this event.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var alreadyJoined = dbContext.Registration.Any(r => r.eventID == id && r.userID == userId);
        if (alreadyJoined)
        {
            TempData["Msg"] = "You have already registered for this event.";
            return RedirectToAction(nameof(Details), new { id });
        }

        dbContext.Registration.Add(new RegistrationModel { eventID = id, userID = userId, joinType = joinAs });
        dbContext.SaveChanges();

        TempData["Msg"] = $"You joined as a {joinAs}.";
        return RedirectToAction(nameof(Index));
    }

    private string NextGuestId()
    {
        int highest = 0;

        foreach (var id in dbContext.Users.Select(u => u.userID).ToList())
        {
            if (id.StartsWith("G") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "G" + (highest + 1).ToString("000");   // G002, G003, ...
    }
}
