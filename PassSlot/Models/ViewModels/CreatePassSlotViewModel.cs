using System;
using System.ComponentModel.DataAnnotations;

namespace PassSlot.Models.ViewModels
{
    public class CreatePassSlotViewModel
    {
        public int? BookingId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn cơ sở sân.")]
        public int VenueId { get; set; }

        public string? VenueName { get; set; }
        public string? VenueAddress { get; set; }
        public bool IsFromBooking => BookingId.HasValue && BookingId.Value > 0;

        [Required(ErrorMessage = "Vui lòng nhập tên người đăng pass.")]
        [StringLength(100, ErrorMessage = "Tên người đăng không được vượt quá 100 ký tự.")]
        public string SellerUserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số sân hoặc loại suất.")]
        [StringLength(50, ErrorMessage = "Số sân không được vượt quá 50 ký tự.")]
        public string CourtNumber { get; set; } = "Sân số 1";

        [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu.")]
        public DateTime SlotStartTime { get; set; } = DateTime.Now.AddHours(2);

        [Range(1, 4, ErrorMessage = "Thời lượng chơi phải từ 1 đến 4 giờ.")]
        public int DurationHours { get; set; } = 1;

        [Required(ErrorMessage = "Vui lòng nhập giá gốc của suất chơi.")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá gốc phải từ 1.000đ đến 10.000.000đ.")]
        public decimal? OriginalPrice { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá pass mong muốn.")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá pass phải từ 1.000đ đến 10.000.000đ.")]
        public decimal? CurrentAskedPrice { get; set; }

        public bool IsDynamicPricingEnabled { get; set; } = false;

        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá sàn phải từ 1.000đ đến 10.000.000đ.")]
        public decimal? FloorPrice { get; set; }
    }
}
