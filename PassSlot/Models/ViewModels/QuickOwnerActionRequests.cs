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

        [Range(typeof(decimal), "0.5", "4.0", ParseLimitsInInvariantCulture = true, ErrorMessage = "Thời lượng đặt từ 0,5 đến 4 giờ.")]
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

        [Required(ErrorMessage = "Vui lòng nhập giá pass ưu đãi.")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá pass phải từ 1.000đ đến 10.000.000đ.")]
        public decimal DiscountedPrice { get; set; }

        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá sàn phải từ 1.000đ đến 10.000.000đ.")]
        public decimal? FloorPrice { get; set; }
    }
}
