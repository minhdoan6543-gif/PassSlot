using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PassSlot.Models
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        public int VenueId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên khách hàng.")]
        public required string CustomerName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ (10-11 chữ số bắt đầu bằng 0).")]
        public required string CustomerPhone { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn sân.")]
        public required string CourtNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime BookingDate { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Tổng tiền phải từ 1.000đ đến 10.000.000đ.")]
        public decimal TotalPrice { get; set; }

        public string BookingStatus { get; set; } = "CONFIRMED";

        public int? SlotListingId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation property (nullable để không vướng validation khi submit form)
        public Venue? Venue { get; set; }

        // Chống Race Condition: Optimistic Concurrency Token
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
