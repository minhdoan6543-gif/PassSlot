using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PassSlot.Models
{
    public enum ApplicableDayType
    {
        [Display(Name = "Tất cả các ngày")]
        All = 0,

        [Display(Name = "Ngày thường (Thứ 2 - Thứ 6)")]
        Weekdays = 1,

        [Display(Name = "Cuối tuần (Thứ 7 - Chủ Nhật)")]
        Weekends = 2
    }

    public enum CourtSlotType
    {
        [Display(Name = "Vãng lai / Khách lẻ")]
        Casual = 0,

        [Display(Name = "Cố định / Khách quen")]
        Fixed = 1,

        [Display(Name = "Đánh ghép / Giao lưu")]
        Social = 2
    }

    public class VenuePricingRule
    {
        [Key]
        public int RuleId { get; set; }

        public int VenueId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giờ bắt đầu.")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giờ kết thúc.")]
        public TimeSpan EndTime { get; set; }

        public ApplicableDayType DayType { get; set; } = ApplicableDayType.All;

        public CourtSlotType SlotType { get; set; } = CourtSlotType.Casual;

        [Column(TypeName = "decimal(18,0)")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá thuê sân phải từ 1.000đ đến 10.000.000đ.")]
        public decimal PricePerHour { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation property
        public Venue? Venue { get; set; }

        [NotMapped]
        public string TimeWindowFormatted => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    }
}
