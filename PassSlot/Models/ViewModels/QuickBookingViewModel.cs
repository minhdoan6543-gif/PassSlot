using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class HourSlotAvailabilityDto
    {
        public int Hour { get; set; }
        public string Label { get; set; } = string.Empty;
        public decimal PricePerHour { get; set; }
        public string PriceRuleDescription { get; set; } = string.Empty;
        public bool IsPastOrCutoff { get; set; }
        public string? DisabledReason { get; set; }
        public List<string> AvailableCourts { get; set; } = new();
        public int AvailableCount => AvailableCourts.Count;
    }

    public class QuickBookingViewModel
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string VenueAddress { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime SelectedDate { get; set; } = DateTime.Today;

        public int? SelectedHour { get; set; }

        [Range(1, 4, ErrorMessage = "Thời lượng chơi từ 1 đến 4 giờ.")]
        public int DurationHours { get; set; } = 1;

        [Required(ErrorMessage = "Vui lòng chọn sân con còn trống.")]
        public string SelectedCourtNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập họ tên người đặt.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 chữ số bắt đầu bằng 0.")]
        public string CustomerPhone { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Tổng tiền không hợp lệ.")]
        public decimal TotalPrice { get; set; }

        public List<Venue> AvailableVenues { get; set; } = new();
        public List<HourSlotAvailabilityDto> InitialHours { get; set; } = new();
    }
}
