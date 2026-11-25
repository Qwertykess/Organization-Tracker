using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Controllers;

public class EventsController : Controller
{
    public IActionResult Index() => View(MockData.Events);

    public IActionResult Details(string id)
    {
        var e = MockData.Events.FirstOrDefault(x => x.eventID == id);
        return e == null ? NotFound() : View(e);
    }

    [HttpPost]
    public IActionResult Join(string id, JoinType joinAs)
    {
        
        TempData["Msg"] = $"You joined as a {joinAs}.";
        return RedirectToAction(nameof(Index));
    }
}
