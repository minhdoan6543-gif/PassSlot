using System;
using System.ComponentModel.DataAnnotations;

namespace PassSlot.Models.ViewModels
{
    public class QuickCounterBookingRequest
    {
        [Required]
        public int VenueId { get; set; }

        [Required]
        public string CourtNumber { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime BookingDate { get; set; } = DateTime.Today;

        [Range(5, 21)]
        public int StartHour { get; set; }

        [Range(0.5, 4.0, ErrorMessage = "Thời lượng đặt từ 0.5 đến 4 giờ.")]
        public decimal DurationHours { get; set; } = 1.0m;

        [StringLength(100)]
        public string? CustomerName { get; set; } = "Khách vãng lai";

        public string? CustomerPhone { get; set; }
    }

    public class FlashPassRequest
    {
        [Required]
        public int VenueId { get; set; }

        [Required]
        public string CourtNumber { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime BookingDate { get; set; } = DateTime.Today;

        [Range(5, 21)]
        public int StartHour { get; set; }

        [Range(1, 2)]
        public int DurationHours { get; set; } = 1;

        [Range(10000, 10000000, ErrorMessage = "Giá xả ưu đãi phải từ 10.000đ trở lên.")]
        public decimal DiscountedPrice { get; set; }

        public decimal? FloorPrice { get; set; }
    }
}
