using System.ComponentModel.DataAnnotations;

namespace GraduationProject.Models
{
    public class EditCustomerProfileViewModel
    {
        [Required(ErrorMessage = "الرجاء إدخال الاسم الكامل")]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "الرجاء إدخال البريد الإلكتروني")]
        [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }

        [Required(ErrorMessage = "الرجاء إدخال رقم الهاتف")]
        [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
        [Display(Name = "رقم الهاتف")]
        public string PhoneNumber { get; set; }

        // الحقل الجديد الخاص برفع الصورة
        [Display(Name = "الصورة الشخصية")]
        public IFormFile? ProfileImage { get; set; }

        public string? ProfilePicture { get; set; }
    }
}