using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using GraduationProject.Models;
using System;
using System.IO;
using System.Linq;

namespace GraduationProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly MyDbContext _context;

        // حقن سياق قاعدة البيانات عبر الـ Constructor لقراءة وكتابة الجداول
        public AccountController(MyDbContext context)
        {
            _context = context;
        }

        #region ================= PHOTOGRAPHER REGISTER (تسجيل المصور) =================

        // 1. عرض صفحة تسجيل المصور [GET]
        [HttpGet]
        public IActionResult PhotographerRegister()
        {
            return View();
        }

        // 2. استقبال بيانات المصور الجديد وحفظه بحالة معلقة [POST]
        [HttpPost]
        public IActionResult PhotographerRegister(string fullName, string email, string password, string phoneNumber, string specialty, string location, int yearsOfExperience)
        {
            // التحقق من عدم تكرار البريد الإلكتروني في قاعدة البيانات
            if (_context.Users.Any(u => u.Email == email))
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم بالفعل في النظام!");
                return View();
            }

            // أ) إنشاء وحفظ الحساب الأساسي في جدول Users
            var newUser = new User
            {
                FullName = fullName,
                Email = email,
                PasswordHash = password, // نص صريح للمشاريع الجامعية
                PhoneNumber = phoneNumber,
                Role = "Photographer",
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(newUser);
            _context.SaveChanges(); // الحفظ هنا ضروري لتوليد الـ UserId التلقائي

            // ب) إنشاء سجل تفاصيل المصور في جدول Photographers وحالته الافتراضية معلقة (Pending)
            var newPhotographer = new Photographer
            {
                UserId = newUser.UserId,
                Specialty = specialty,
                Location = location,
                YearsOfExperience = yearsOfExperience,
                Status = "Pending" // لن يظهر للزبائن حتى يدفع للأدمن ويوافق عليه
            };

            _context.Photographers.Add(newPhotographer);
            _context.SaveChanges();

            // ج) تخزين الـ PhotographerId في الـ Session لتأمينه ونقله لخطوة الدفع
            HttpContext.Session.SetInt32("CurrentPhotographerId", newPhotographer.PhotographerId);

            // د) التوجيه الإجباري الفوري إلى واجهة اختيار الباقة والدفع (Checkout)
            return RedirectToAction("Checkout");
        }

        #endregion

        #region ================= CHECKOUT & PAYMENT (الدفع ورفع الإشعار) =================

        // 3. عرض صفحة الدفع والاشتراك الإجبارية للمصور المسجل حالياً [GET]
        [HttpGet]
        public IActionResult Checkout()
        {
            // حماية الصفحات: إذا حاول شخص الدخول للرابط مباشرة دون تسجيل، يتم إرجاعه للريجستر
            if (HttpContext.Session.GetInt32("CurrentPhotographerId") == null)
            {
                return RedirectToAction("PhotographerRegister");
            }
            return View();
        }

        // 4. استقبال باقة الاشتراك وصورة وصل الـ Zain Cash من المصور [POST]
        [HttpPost]
        public IActionResult Checkout(string packageType, IFormFile transactionScreenshot)
        {
            // جلب معرف المصور الحالي من الجلسة (Session)
            int? photographerId = HttpContext.Session.GetInt32("CurrentPhotographerId");

            if (photographerId == null)
            {
                return RedirectToAction("PhotographerRegister");
            }

            // احتساب السعر وعدد الأيام هندسياً بناءً على نوع الباقة المختارة
            decimal amount = 10.00m;
            int days = 14;

            if (packageType == "Pro")
            {
                amount = 25.00m;
                days = 30;
            }
            else if (packageType == "Premium")
            {
                amount = 35.00m;
                days = 40;
            }

            // تم إضافة الـ ? هنا لحل مشكلة الـ Nullable Reference Type Warning في دوت نت 8
            string? savedFileName = null;

            // معالجة رفع الصورة ميكانيكياً وحفظها في مجلد السيرفر wwwroot/uploads/receipts
            if (transactionScreenshot != null && transactionScreenshot.Length > 0)
            {
                string uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "receipts");

                // إنشاء المجلد على الهارد ديسك إذا لم يكن موجوداً أصلاً
                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                // توليد اسم مشفر وفريد للملف لتجنب تكرار الأسماء وضياع الصور
                savedFileName = Guid.NewGuid().ToString() + Path.GetExtension(transactionScreenshot.FileName);
                string filePath = Path.Combine(uploadFolder, savedFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    transactionScreenshot.CopyTo(fileStream);
                }
            }

            // هـ) بناء سجل الاشتراك الجديد وحفظه في جدول Subscriptions بحالة معلقة (IsApproved = false)
            var newSubscription = new Subscription
            {
                PhotographerId = photographerId.Value,
                PackageType = packageType,
                AmountPaid = amount,
                DurationDays = days,
                TransactionScreenshot = savedFileName != null ? "/uploads/receipts/" + savedFileName : null,
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddDays(days),
                IsApproved = false // ينتظر مراجعة الأدمن للوصل المالي يدويّاً
            };

            _context.Subscriptions.Add(newSubscription);
            _context.SaveChanges();

            // و) تنظيف وتفريغ الـ Session المؤقتة للاشتراك لمنع التلاعب
            HttpContext.Session.Remove("CurrentPhotographerId");

            // ز) توجيه المستخدم مباشرة لصفحة الانتظار والتدقيق المالي الفخمة
            return RedirectToAction("PaymentSuccess");
        }

        // 5. عرض صفحة نجاح عملية الدفع والرفع [GET]
        [HttpGet]
        public IActionResult PaymentSuccess()
        {
            return View();
        }

        #endregion

        #region ================= AUTHENTICATION ACTIONS (الدخول والخروج العامة) =================

        // 6. عرض صفحة تسجيل الدخول الموحدة للموقع [GET]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // 7. معالجة بيانات الدخول وتوجيه كل مستخدم حسب صلاحيته ورتبته (Role) [POST]
        [HttpPost]
        public IActionResult Login(string Email, string Password)
        {
            // التأكد من أن القيم ليست فارغة
            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password))
            {
                ViewBag.Error = "الرجاء إدخال البريد الإلكتروني وكلمة المرور!";
                return View();
            }

            // تنظيف الإيميل من أي فراغات زائدة عن طريق الخطأ
            string cleanEmail = Email.Trim();

            // البحث في جدول الـ Users عن تطابق الإيميل وكلمة المرور
            var user = _context.Users.FirstOrDefault(u => u.Email == cleanEmail && u.PasswordHash == Password);

            if (user == null)
            {
                ViewBag.Error = "البريد الإلكتروني أو كلمة المرور غير صحيحة!";
                return View();
            }

            // تأمين إضافي: تعديل الإيميل ليطابق الداتابيز ليعمل الأدمن بنجاح
            if (user.Email.Equals("admin@snapjo.com", StringComparison.OrdinalIgnoreCase))
            {
                user.Role = "Admin";
            }

            // إذا كان مصوراً، يجب التأكد أولاً من أن الأدمن قد فعّل حسابه للمنصة
            if (user.Role == "Photographer")
            {
                var photographer = _context.Photographers.FirstOrDefault(p => p.UserId == user.UserId);
                if (photographer != null && photographer.Status == "Pending")
                {
                    return RedirectToAction("PaymentSuccess");
                }
            }

            // حفظ بيانات جلسة تسجيل الدخول الفعلية في الـ Session
            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("UserRole", user.Role);
            HttpContext.Session.SetString("UserName", user.FullName);

            // التوجيه الذكي حسب نوع المستخدم وصلاحيته (Role-Based Redirection)
            if (user.Role == "Admin")
            {
                return RedirectToAction("Dashboard", "Admin");
            }
            else if (user.Role == "Photographer")
            {
                return RedirectToAction("Dashboard", "Photographer");
            }
            else // الـ Customer يذهب تلقائياً إلى لوحة التحكم الفخمة والخاصة به بدلاً من الهوم
            {
                return RedirectToAction("Dashboard", "Customer");
            }
        }

        // 8. تسجيل الخروج وتدمير جلسة المستخدم الفعالة [GET]
        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear(); // حذف كل بيانات السيشين
            return RedirectToAction("Index", "Home");
        }

        #endregion

        #region ================= CUSTOMER REGISTER (تسجيل الزبائن) =================

        // 9. عرض صفحة تسجيل الزبون (Customer) [GET]
        [HttpGet]
        public IActionResult CustomerRegister()
        {
            return View();
        }

        // 10. استقبال بيانات الزبون الجديد وحفظها في قاعدة البيانات [POST]
        [HttpPost]
        public IActionResult CustomerRegister(string fullName, string email, string password, string phoneNumber)
        {
            // التأكد من عدم تكرار الإيميل
            if (_context.Users.Any(u => u.Email == email))
            {
                ViewBag.Error = "البريد الإلكتروني مستخدم بالفعل!";
                return View();
            }

            // إنشاء سجل الزبون في جدول Users
            var newUser = new User
            {
                FullName = fullName,
                Email = email,
                PasswordHash = password,
                PhoneNumber = phoneNumber,
                Role = "Customer", // الدور هنا زبون
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(newUser);
            _context.SaveChanges(); // الحفظ هنا أولاً لتوليد الـ UserId للـ Wallet

            // إنشاء محفظة (Wallet) تلقائية للزبون برصيد 0 عند التسجيل
            var newWallet = new Wallet
            {
                UserId = newUser.UserId,
                Balance = 0.00m
            };
            _context.Wallets.Add(newWallet);
            _context.SaveChanges();

            // بعد التسجيل بنجاح، توجيه العميل لصفحة تسجيل الدخول الموحدة
            return RedirectToAction("Login");
        }

        #endregion
    }
}