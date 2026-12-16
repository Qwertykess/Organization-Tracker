using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;

namespace Organization_Tracker_System.Controllers;

public class MemberController(SystemDbContext db) : Controller
{
    
    public IActionResult History() => View(MockData.Members[0].History);
}
