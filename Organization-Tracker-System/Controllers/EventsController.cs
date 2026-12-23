using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;

namespace Organization_Tracker_System.Controllers;

// Only handles the web part (pages, cookies, redirects). The rules are in EventRegistrationService.
public class EventsController(IEventRegistrationService events) : Controller
{
    public IActionResult Index()
    {
        ViewBag.HostsByEventId = events.GetHostsByEventId();
        return View(events.GetEventsWithRegistrations());
    }

    public IActionResult Details(string id)
    {
        var ev = events.GetEvent(id);
        if (ev == null) return NotFound();

        return View(ev);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Join(string id, JoinType joinAs)
    {
        if (events.GetEvent(id) == null) return NotFound();

        bool isGuest = User.IsInRole("Guest");
        bool isMember = User.IsInRole("Member");

        if (!isGuest && !isMember)
        {
            TempData["Msg"] = "Please log in as a member or continue as a guest before joining an event.";
            return RedirectToAction("Login", "Account");
        }

        var currentUserId = User.Identity?.Name;
        if (string.IsNullOrEmpty(currentUserId))
        {
            // a guest who has not given a name and email yet
            return RedirectToAction(nameof(GuestJoin), new { id });
        }

        return JoinAndRedirect(id, currentUserId, joinAs, isGuest);
    }

    public IActionResult GuestJoin(string id)
    {
        var ev = events.GetEvent(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuestJoin(string id, string fullName, string email)
    {
        var ev = events.GetEvent(id);
        if (ev == null) return NotFound();

        ViewBag.EventID = ev.eventID;
        ViewBag.EventName = ev.eventName;

        var result = events.FindOrCreateGuest(fullName, email);
        if (!result.Succeeded)
        {
            ViewBag.Error = result.Message;
            return View();
        }

        var guest = result.Guest!;
        await LoginHelper.SignInUser(HttpContext, guest.userID, guest.fullName, "Guest");

        return JoinAndRedirect(id, guest.userID, JoinType.Participant, isGuest: true);
    }

    // success goes back to the list, a problem goes back to the event page
    private IActionResult JoinAndRedirect(string id, string userId, JoinType joinAs, bool isGuest)
    {
        var result = events.Join(id, userId, joinAs, isGuest);
        if (result.Status == ResultStatus.NotFound) return NotFound();

        TempData["Msg"] = result.Message;
        return result.Succeeded
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Details), new { id });
    }
}
