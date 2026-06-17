using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GraduationProject.Models;
using Microsoft.AspNetCore.Http; // ضرورية للتعامل مع رفع الملفات IFormFile
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System;

namespace GraduationProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly MyDbContext _context;

        public HomeController(MyDbContext context)
        {
            _context = context;
        }

        // 1. الأكشن الرئيسي للصفحة الرئيسية (Index) - يعرض المصورين النشطين فقط في السلايدر
        public async Task<IActionResult> Index()
        {
            var photographers = await _context.Photographers
                .Include(p => p.User)
                // .Where(p => p.IsActive == true) // يمكنك تفعيلها لكي لا يظهر في الصفحة الرئيسية إلا المصور المفعّل
                .ToListAsync();

            return View(photographers);
        }

        // 2. الأكشن المستقل والخاص بصفحة البحث (Search)
        public async Task<IActionResult> Search(string name, string location)
        {
            ViewBag.SearchName = name;
            ViewBag.SearchLocation = location;

            var photographersQuery = _context.Photographers
                .Include(p => p.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(name))
            {
                photographersQuery = photographersQuery.Where(p =>
                    (p.User != null && p.User.FullName.Contains(name)) ||
                    p.Specialty.Contains(name));
            }

            if (!string.IsNullOrEmpty(location))
            {
                photographersQuery = photographersQuery.Where(p => p.Location == location);
            }

            var results = await photographersQuery.ToListAsync();
            return View(results);
        }

        // 3. أكشن عرض تفاصيل المصور للعامة والزبائن (PhotographerProfile)
        public async Task<IActionResult> PhotographerProfile(int id)
        {
            var photographer = await _context.Photographers
                .Include(p => p.User)
                .Include(p => p.Portfolios)
                .FirstOrDefaultAsync(p => p.PhotographerId == id);

            if (photographer == null)
            {
                return NotFound();
            }

            return View(photographer);
        }

        // 🛠️ 4. أكشن جلب بيانات التعديل للمصور (GET: Home/EditProfile/5)
        public async Task<IActionResult> EditProfile(int id)
        {
            var photographer = await _context.Photographers
                .Include(p => p.User)
                .Include(p => p.Portfolios)
                .FirstOrDefaultAsync(p => p.PhotographerId == id);

            if (photographer == null)
            {
                return NotFound();
            }

            // حماية اختيارية: إذا كان حساب المصور غير مفعّل من الأدمن، يمكنك منعه من دخول صفحة التعديل
            // if (photographer.SubscriptionStatus != "Active") 
            // {
            //     return RedirectToAction("WaitingForApproval"); 
            // }

            return View(photographer);
        }

        // 🛠️ 5. أكشن استقبال البيانات المعدلة وحفظ الصور الجديدة (POST: Home/EditProfile/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(int id, Photographer updatedPhotographer, List<IFormFile> newPhotos)
        {
            if (id != updatedPhotographer.PhotographerId)
            {
                return NotFound();
            }

            // جلب الكائن الأصلي من قاعدة البيانات مع الجداول المرتبطة لتحديثه
            var photographerInDb = await _context.Photographers
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PhotographerId == id);

            if (photographerInDb == null)
            {
                return NotFound();
            }

            // تحديث البيانات الأساسية للمصور
            photographerInDb.Specialty = updatedPhotographer.Specialty;
            photographerInDb.Location = updatedPhotographer.Location;
            photographerInDb.YearsOfExperience = updatedPhotographer.YearsOfExperience;
            photographerInDb.Bio = updatedPhotographer.Bio;

            // تحديث الاسم في جدول الـ User المرتبط
            if (photographerInDb.User != null && updatedPhotographer.User != null)
            {
                photographerInDb.User.FullName = updatedPhotographer.User.FullName;

                // في حال واجهت عدم حفظ لبيانات جدول المستخدم، قم بإلغاء التعليق عن السطر التالي لـتأكيد التعديل:
                // _context.Entry(photographerInDb.User).State = EntityState.Modified;
            }

            // 📸 معالجة رفع الصور الجديدة إلى الـ Portfolio (معرض الأعمال)
            if (newPhotos != null && newPhotos.Count > 0)
            {
                // التأكد من أن مجلد الـ images موجود داخل wwwroot لمنع أخطاء النظام أثناء الرفع
                var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
                if (!Directory.Exists(imagesFolder))
                {
                    Directory.CreateDirectory(imagesFolder);
                }

                foreach (var file in newPhotos)
                {
                    if (file.Length > 0)
                    {
                        // توليد اسم فريد (GUID) لكل صورة لمنع تكرار أو تداخل الأسماء في السيرفر
                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                        var filePath = Path.Combine(imagesFolder, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        // إنشاء كائن جديد في جدول معرض الأعمال (Portfolio) وربطه بالمصور الحالي
                        var portfolioItem = new Portfolio
                        {
                            PhotographerId = id,
                            ImageUrl = "/images/" + fileName // المسار النسبي الذي سيخزن بالـ DB ويقرأه الـ HTML
                        };

                        _context.Portfolios.Add(portfolioItem);
                    }
                }
            }

            // حفظ كل التعديلات (تعديل بيانات المصور + اسم المستخدم + الصور المرفوعة الجديدة) في قاعدة البيانات بـ Transaction واحدة
            await _context.SaveChangesAsync();

            // إعادة توجيه المصور لصفحة بروفايله الشخصية ليرى النتيجة مباشرة بعد الحفظ
            return RedirectToAction("PhotographerProfile", new { id = id });
        }
    }
}