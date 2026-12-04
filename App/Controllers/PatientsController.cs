using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
public class PatientsController : Controller
{
    // Class-level [Authorize]: every action in this controller requires login. Do not remove it.
    public IActionResult Index()
    {
        return View();
    }
}
