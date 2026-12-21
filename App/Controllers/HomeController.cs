using System.Diagnostics;
using App.Data;
using App.Models;
using App.Models.Entities;
using App.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    public IActionResult Index() => View(new ContactFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Index), model);
        }

        _db.Set<ContactInquiry>().Add(new ContactInquiry
        {
            SenderFname = model.FirstName.Trim(),
            SenderMname = model.MiddleName?.Trim() ?? string.Empty,
            SenderLname = model.LastName.Trim(),
            SenderEmail = model.Email.Trim(),
            SenderPhone = model.Phone.Trim(),
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your message was sent. The clinic will contact you.";
        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
