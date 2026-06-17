using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using GraduationProject.Models;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace GraduationProject.Controllers
{
    public class CustomerController : Controller
    {
        private readonly MyDbContext _context;

        // حقن سياق قاعدة البيانات لقراءة الجداول
        public CustomerController(MyDbContext context)
        {
            _context = context;
        }

        // الأكشن الرئيسي للوحة تحكم الزبون (حسابي)
        [HttpGet]
        public IActionResult Dashboard()
        {
            // 1. التحقق من أمن الصفحة: هل العميل مسجل دخول فعلياً كـ Customer؟
            int? userId = HttpContext.Session.GetInt32("UserId");
            string userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null || userRole != "Customer")
            {
                // إذا لم يكن مسجلاً أو ليس زبوناً، يتم إرجاعه لصفحة تسجيل الدخول الموحدة
                return RedirectToAction("Login", "Account");
            }

            // 2. جلب معلومات الحساب الشخصية للزبون الحالي
            var customerInfo = _context.Users.FirstOrDefault(u => u.UserId == userId.Value);
            if (customerInfo == null) return RedirectToAction("Login", "Account");

            // 3. جلب رصيد المحفظة الخاصة به (إذا لم يجد محفظة يضع الرصيد الافتراضي 0)
            var wallet = _context.Wallets.FirstOrDefault(w => w.UserId == userId.Value);
            ViewBag.WalletBalance = wallet != null ? wallet.Balance : 0.00m;

            // 4. جلب تاريخ الحجوزات الذكي مع عمل Join لجلب تفاصيل المصور والباقة
            var myBookings = _context.Bookings
                .Where(b => b.CustomerId == userId.Value)
                .Join(_context.Users,
                    booking => booking.PhotographerId,
                    user => user.UserId,
                    (booking, user) => new { booking, user })
                .Join(_context.Packages,
                    combined => combined.booking.PackageId,
                    package => package.PackageId,
                    (combined, package) => new CustomerBookingViewModel
                    {
                        BookingId = combined.booking.BookingId,
                        PhotographerName = combined.user.FullName,
                        PackageName = package.PackageName,
                        Price = combined.booking.TotalPrice ?? package.Price,
                        BookingDate = combined.booking.BookingDate,
                        BookingTime = combined.booking.BookingTime,
                        Status = combined.booking.Status,
                        CreatedAt = combined.booking.CreatedAt
                    })
                .OrderByDescending(b => b.BookingDate) // عرض الحجوزات الأحدث أولاً
                .ToList();

            // 5. جلب الرسائل الأخيرة (المحادثات) التي تواصل فيها الزبون
            var myMessages = _context.Messages
                .Where(m => m.SenderId == userId.Value || m.ReceiverId == userId.Value)
                .OrderByDescending(m => m.SentAt)
                .Select(m => new CustomerMessageViewModel
                {
                    MessageId = m.MessageId,
                    SenderName = _context.Users.Where(u => u.UserId == m.SenderId).Select(u => u.FullName).FirstOrDefault(),
                    ReceiverName = _context.Users.Where(u => u.UserId == m.ReceiverId).Select(u => u.FullName).FirstOrDefault(),
                    MessageBody = m.MessageBody,
                    SentAt = m.SentAt,
                    IsRead = m.IsRead ?? false
                })
                .Take(10) // جلب آخر 10 رسائل للتنظيم
                .ToList();

            // تجهيز الـ ViewModel الشامل لإرساله للواجهة
            var viewModel = new CustomerDashboardViewModel
            {
                Customer = customerInfo,
                Bookings = myBookings,
                Messages = myMessages
            };

            return View(viewModel);
        }
        // 1. عرض صفحة التعديل مع البيانات الحالية
        [HttpGet]
        public IActionResult EditProfile()
        {
            // جلب الـ UserId الخاص بالجلسة الحالية (Session أو Claims)
            var userId = HttpContext.Session.GetInt32("UserId"); // أو الطريقة التي تعتمدينها لجلب الـ ID
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user == null)
            {
                return NotFound();
            }

            // تعبئة البيانات في الـ ViewModel
            var model = new EditCustomerProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }

        // 2. استقبال البيانات المعدلة وحفظها
        [HttpPost]
        public IActionResult EditProfile(EditCustomerProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

            if (user == null)
            {
                return NotFound();
            }

            // منطق حفظ الصورة باستخدام الـ UserId كاسم للملف
            if (model.ProfileImage != null && model.ProfileImage.Length > 0)
            {
                // استخراج امتداد الملف المرفوع (.jpg أو .png)
                string fileExtension = Path.GetExtension(model.ProfileImage.FileName);

                // تسمية الصورة برقم الـ UserId الخاص بالزبون الحالي
                string fileName = user.UserId + fileExtension;

                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                string filePath = Path.Combine(uploadsFolder, fileName);

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // مسح أي صورة قديمة بنفس الرقم لتحديثها
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    model.ProfileImage.CopyTo(fileStream);
                }
            }

            // تحديث باقي البيانات الشخصية
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;

            _context.Users.Update(user);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "تم تحديث بياناتك وصورتك الشخصية بنجاح!";
            return RedirectToAction("Dashboard");
        }
    }
}