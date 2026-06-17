namespace GraduationProject.Models
{
    public class PhotographerCardViewModel
    {
        public int PhotographerId { get; set; }
        public string? FullName { get; set; } // أضفنا ? لمنع تحذيرات الـ Nullable في دوت نت 8
        public string? Specialty { get; set; }
        public string? Location { get; set; }
        public int YearsOfExperience { get; set; }
        public string? ProfilePicture { get; set; }
    }
}