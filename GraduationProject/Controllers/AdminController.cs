using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GraduationProject.Models;
using System.Linq;

namespace GraduationProject.Controllers
{
    public class AdminController : Controller
    {
        private readonly MyDbContext _context;

        public AdminController(MyDbContext context)
        {
            _context = context;
        }

        // 1. عرض لوحة تحكم الأدمن والاشتراكات المعلقة التي تنتظر التفعيل
        [HttpGet]
        public IActionResult Dashboard()
        {
            // 🔒 فحص الـ Session: إذا لم يكن المستخدم أدمن، يتم طرده فوراً لصفحة تسجيل الدخول
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Login", "Account");
            }

            var pendingSubscriptions = _context.Subscriptions
                .Include(s => s.Photographer).ThenInclude(p => p.User)
                .Where(s => s.IsApproved == false).ToList();

            return View(pendingSubscriptions);
        }

        // 2. كود تفعيل الحساب والموافقة على الوصل المالي [POST]
        [HttpPost]
        public IActionResult ApproveSubscription(int subscriptionId)
        {
            // جلب سجل الاشتراك المطلوب
            var subscription = _context.Subscriptions
                .Include(s => s.Photographer)
                .FirstOrDefault(s => s.SubscriptionId == subscriptionId);

            if (subscription != null)
            {
                // أ) تحويل حالة الاشتراك إلى مقبول (مؤكد)
                subscription.IsApproved = true;

                // ب) تحويل حالة المصور التابع له إلىApproved ليصبح حسابه نشطاً بالمنصة
                subscription.Photographer.Status = "Approved";

                // ج) حفظ التعديلات في قاعدة البيانات
                _context.SaveChanges();
            }

            // إعادة توجيه الأدمن لنفس الصفحة لتحديث القائمة واختفاء الحساب المفعل
            return RedirectToAction("Dashboard");
        }
    }
}