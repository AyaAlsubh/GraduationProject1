using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using GraduationProject.Models;
using System;
using System.Linq;

namespace GraduationProject.Controllers
{
    public class BookingController : Controller
    {
        private readonly MyDbContext _context;

        public BookingController(MyDbContext context)
        {
            _context = context;
        }

        // 1. شاشة اختيار التاريخ وتأكيد الحجز من قبل الزبون [GET]
        [HttpGet]
        public IActionResult Create(int packageId)
        {
            // التأكد من أن المستخدم مسجل دخول كزبون
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var package = _context.Packages
                .Include(p => p.Photographer)
                .ThenInclude(p => p.User)
                .FirstOrDefault(p => p.PackageId == packageId);

            if (package == null) return NotFound();

            return View(package);
        }

        // 2. استقبال الحجز من الزبون وحفظه في الـ Database [POST]
        [HttpPost]
        public IActionResult Create(int packageId, DateTime bookingDate, string notes)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var package = _context.Packages.FirstOrDefault(p => p.PackageId == packageId);
            if (package == null) return NotFound();

            // إنشاء سجل الحجز الجديد
            var newBooking = new Booking
            {
                CustomerId = userId.Value,
                PhotographerId = package.PhotographerId,
                PackageId = packageId,
                BookingDate = DateOnly.FromDateTime(bookingDate),
                TotalPrice = package.Price,
                Status = "Pending", // الحالة الافتراضية معلقة لحين موافقة المصور
                CreatedAt = DateTime.Now
                // إذا كان عندك حقل ملاحظات بالداتا بيز تقدري تضيفيه هنا
            };

            _context.Bookings.Add(newBooking);
            _context.SaveChanges();

            return RedirectToAction("MyBookings");
        }

        // 3. شاشة استعراض الحجوزات الخاصة بالزبون الحالي [GET]
        [HttpGet]
        public IActionResult MyBookings()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var customerBookings = _context.Bookings
                .Include(b => b.Package)
                .Include(b => b.Photographer)
                .ThenInclude(p => p.User)
                .Where(b => b.CustomerId == userId.Value)
                .OrderByDescending(b => b.CreatedAt)
                .ToList();

            return View(customerBookings);
        }

        // 4. إجراء للمصور: قبول أو رفض الحجز [POST]
        [HttpPost]
        public IActionResult UpdateStatus(int bookingId, string status)
        {
            var booking = _context.Bookings.FirstOrDefault(b => b.BookingId == bookingId);
            if (booking != null)
            {
                booking.Status = status; // 'Confirmed' أو 'Rejected'
                _context.SaveChanges();
            }

            // العودة لداشبورد المصور لتحديث القائمة
            return RedirectToAction("Dashboard", "Photographer");
        }
    }
}