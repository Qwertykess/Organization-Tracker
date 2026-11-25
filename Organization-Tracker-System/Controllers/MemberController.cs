using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;

namespace Organization_Tracker_System.Controllers;

public class MemberController : Controller
{
    
    public IActionResult History() => View(MockData.Members[0].History);
}
