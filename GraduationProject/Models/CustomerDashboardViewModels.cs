using System;
using System.Collections.Generic;

namespace GraduationProject.Models
{
    public class CustomerDashboardViewModel
    {
        public User? Customer { get; set; }
        public List<CustomerBookingViewModel> Bookings { get; set; } = new List<CustomerBookingViewModel>();
        public List<CustomerMessageViewModel> Messages { get; set; } = new List<CustomerMessageViewModel>();
    }

    public class CustomerBookingViewModel
    {
        public int BookingId { get; set; }
        public string? PhotographerName { get; set; }
        public string? PackageName { get; set; }
        public decimal Price { get; set; }
        public DateOnly BookingDate { get; set; } // تم حل مشكلة نوع التاريخ هنا
        public TimeOnly? BookingTime { get; set; } // تم حل مشكلة نوع الوقت هنا
        public string? Status { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    public class CustomerMessageViewModel
    {
        public int MessageId { get; set; }
        public string? SenderName { get; set; }
        public string? ReceiverName { get; set; }
        public string? MessageBody { get; set; }
        public DateTime? SentAt { get; set; }
        public bool IsRead { get; set; }
    }
}