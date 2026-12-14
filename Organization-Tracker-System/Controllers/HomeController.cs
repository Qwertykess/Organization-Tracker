using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Organization_Tracker_System.Models;

namespace Organization_Tracker_System.Controllers;

public class HomeController(SystemDbContext db) : Controller
{
    public IActionResult Index() => View();

    public IActionResult Privacy() => View();

  
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
