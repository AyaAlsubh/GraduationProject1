using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using GraduationProject.Models;

namespace GraduationProject.Controllers
{
    public class PhotographerController : Controller
    {
        private readonly MyDbContext _context;

        public PhotographerController(MyDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var photographer = await _context.Photographers
                .Include(p => p.User)
                .Include(p => p.Portfolios)
                .Include(p => p.Bookings)
                    .ThenInclude(b => b.Customer)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (photographer == null) return RedirectToAction("Login", "Account");

            ViewBag.UserName = photographer.User?.FullName ?? HttpContext.Session.GetString("UserName");
            return View(photographer);
        }

        [HttpGet]
        public async Task<IActionResult> EditProfile(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var photographer = await _context.Photographers.FirstOrDefaultAsync(p => p.PhotographerId == id);
            if (photographer == null) return NotFound();
            if (photographer.UserId != userId) return Forbid();

            return View(photographer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(int id, Photographer updatedPhotographer, List<IFormFile> newPhotos, IFormFile profileImage)
        {
            if (id != updatedPhotographer.PhotographerId) return NotFound();

            var photographerInDb = await _context.Photographers
                .Include(p => p.Portfolios)
                .FirstOrDefaultAsync(p => p.PhotographerId == id);

            if (photographerInDb == null) return NotFound();

            // تحديث البيانات
            photographerInDb.YearsOfExperience = updatedPhotographer.YearsOfExperience;
            photographerInDb.Bio = updatedPhotographer.Bio;
            photographerInDb.Specialty = updatedPhotographer.Specialty;
            photographerInDb.Location = updatedPhotographer.Location;

            // تحديث الصورة الشخصية
            if (profileImage != null && profileImage.Length > 0)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "profiles");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(profileImage.FileName);
                using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
                {
                    await profileImage.CopyToAsync(stream);
                }
                photographerInDb.ProfileImageUrl = "/images/profiles/" + fileName;
            }

            // إضافة صور معرض الأعمال
            if (newPhotos != null && newPhotos.Any())
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                foreach (var file in newPhotos)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }
                    _context.Portfolios.Add(new Portfolio { PhotographerId = id, ImageUrl = "/images/" + fileName });
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptBooking(int bookingId)
        {
            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking != null) { booking.Status = "Confirmed"; await _context.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectBooking(int bookingId)
        {
            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking != null) { booking.Status = "Rejected"; await _context.SaveChangesAsync(); }
            return RedirectToAction(nameof(Dashboard));
        }
    }
}