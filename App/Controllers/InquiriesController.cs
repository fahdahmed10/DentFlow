using App.Data;
using App.Models;
using App.Models.Entities;
using App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Receptionist)]
public class InquiriesController : Controller
{
    private static readonly string[] Statuses = ["New", "InReview", "Resolved"];
    private readonly ApplicationDbContext _db;

    public InquiriesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? status, int page = 1)
    {
        const int pageSize = 20;
        var query = _db.Set<ContactInquiry>().AsNoTracking();
        if (Statuses.Contains(status))
        {
            query = query.Where(i => i.Status == status);
        }

        var totalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewBag.Status = status;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;

        return View(await query.OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var inquiry = await _db.Set<ContactInquiry>().AsNoTracking()
            .Include(i => i.HandledBy)
            .SingleOrDefaultAsync(i => i.InquiryId == id);
        return inquiry is null ? NotFound() : View(inquiry);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status)
    {
        if (!Statuses.Contains(status))
        {
            return BadRequest();
        }

        var inquiry = await _db.Set<ContactInquiry>().FindAsync(id);
        if (inquiry is null)
        {
            return NotFound();
        }

        inquiry.Status = status;
        inquiry.HandledByUserId = status == "New" ? null : User.GetUserId();
        await _db.SaveChangesAsync();

        TempData["Success"] = "Status updated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
