using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Controllers;

public class EventsController(SystemDbContext dbContext) : Controller
{
    public IActionResult Index()
    {
        var events = dbContext.Events.AsNoTracking().ToList();

        ViewBag.HostsByEventId = dbContext.HostedEvents.AsNoTracking().GroupBy(h => h.eventID).ToDictionary(g => g.Key, g => g.Select(h => h.hostName).ToList());

        return View(events);
    }

    public IActionResult Details(string id)
    {
        var checkEventIfNull = dbContext.Events.AsNoTracking().FirstOrDefault(x => x.eventID == id);
        if (checkEventIfNull == null) return NotFound();

        ViewBag.Hosts = dbContext.HostedEvents
            .Where(h => h.eventID == id)
            .Select(h => h.hostName)
            .ToList();

        return View(checkEventIfNull);
    }

    [HttpPost]
    public IActionResult Join(string id, JoinType joinAs)
    {
        var eventInfo = dbContext.Events.FirstOrDefault(x => x.eventID == id);
        if (eventInfo == null) return NotFound();

        // only guests and members can join (reads the demo role cookie for now)
        var role = Request.Cookies["role"];
        if (role != "guest" && role != "member")
        {
            TempData["Msg"] = "Please log in as a member or guest before joining an event.";
            return RedirectToAction("Login", "Account");
        }

        // Temp until real login
        var currentUserId = User?.Identity?.Name;
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            currentUserId = role == "guest" ? "G001" : "U002";
        }

        if (eventInfo.eventStatus != EventStatus.Open)
        {
            TempData["Msg"] = "Registration for this event is not open.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // guests can only join as participants
        if (role == "guest") joinAs = JoinType.Participant;

        // are there still slots? count the current registrations of that type
        int taken = dbContext.Registration.Count(r => r.eventID == id && r.joinType == joinAs);
        int slots = joinAs == JoinType.Participant ? eventInfo.participantSlots : eventInfo.volunteerSlots;
        if (taken >= slots)
        {
            TempData["Msg"] = $"No {joinAs} slots left for this event.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var alreadyJoined = dbContext.Registration.Any(r => r.eventID == id && r.userID == currentUserId);
        if (alreadyJoined)
        {
            TempData["Msg"] = "You have already registered for this event.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var registration = new RegistrationModel
        {
            eventID = id,
            userID = currentUserId,
            joinType = joinAs
        };

        dbContext.Registration.Add(registration);
        dbContext.SaveChanges();

        TempData["Msg"] = $"You joined as a {joinAs}.";
        return RedirectToAction(nameof(Index));
    }
}
