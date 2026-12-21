using System;
using System.ComponentModel.DataAnnotations;

namespace PassSlot.Models.ViewModels
{
    public class CounterBookingViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn cụm sân.")]
        public int VenueId { get; set; }

        public string? VenueName { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn sân.")]
        public string CourtNumber { get; set; } = "Sân số 1";

        [Required(ErrorMessage = "Vui lòng chọn ngày đặt.")]
        [DataType(DataType.Date)]
        public DateTime BookingDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu.")]
        public TimeSpan StartTime { get; set; } = new TimeSpan(18, 0, 0);

        [Required(ErrorMessage = "Vui lòng chọn giờ kết thúc.")]
        public TimeSpan EndTime { get; set; } = new TimeSpan(19, 0, 0);

        [Required(ErrorMessage = "Vui lòng nhập tên khách hàng.")]
        [StringLength(100, ErrorMessage = "Tên khách không được vượt quá 100 ký tự.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại khách hàng.")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 số bắt đầu bằng 0.")]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tổng tiền.")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Tổng tiền phải từ 1.000đ đến 10.000.000đ.")]
        public decimal TotalPrice { get; set; } = 80000;

        public string? Note { get; set; }

        public string? PriceSourceDescription { get; set; }

        public byte[]? RowVersion { get; set; }
    }
}
