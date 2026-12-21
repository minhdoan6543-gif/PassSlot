using System;
using System.ComponentModel.DataAnnotations;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class PricingRuleFormViewModel
    {
        public int RuleId { get; set; }

        public int VenueId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu.")]
        public TimeSpan StartTime { get; set; } = new TimeSpan(17, 0, 0);

        [Required(ErrorMessage = "Vui lòng chọn giờ kết thúc.")]
        public TimeSpan EndTime { get; set; } = new TimeSpan(20, 0, 0);

        public ApplicableDayType DayType { get; set; } = ApplicableDayType.All;

        public CourtSlotType SlotType { get; set; } = CourtSlotType.Casual;

        [Required(ErrorMessage = "Vui lòng nhập giá thuê mỗi giờ.")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá thuê mỗi giờ phải từ 1.000đ đến 10.000.000đ.")]
        public decimal PricePerHour { get; set; } = 100000;
    }
}
