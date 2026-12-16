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

    public IActionResult Details(string id){
        var checkEventIfNull = dbContext.Events.AsNoTracking().FirstOrDefault(x => x.eventID == id);

        if (checkEventIfNull == null) return NotFound();
        else return View(checkEventIfNull);
    }

    [HttpPost]
    public IActionResult Join(string id, JoinType joinAs)
    {
        var eventInfo = dbContext.Events.FirstOrDefault(x => x.eventID == id);
        if (eventInfo == null)
        {
            return NotFound();
        }

        // Replace with the logged-in user's ID once auth/session is wired
        var currentUserId = User?.Identity?.Name;
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            TempData["Error"] = "Please log in before joining an event.";
            return RedirectToAction("Login", "Account");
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
