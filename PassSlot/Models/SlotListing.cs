using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PassSlot.Models
{
    public enum SlotStatus
    {
        CREATED,      // Khởi tạo
        LISTED,       // Đang rao trên sàn
        LOCKED,       // Đang giữ chỗ chờ thanh toán (5 phút)
        ESCROW_PAID,  // Đã thanh toán vào ví ký quỹ PassSlot
        CHECKED_IN,   // Người mua đã quét QR check-in tại sân
        COMPLETED,    // Hoàn tất & giải ngân cho người bán
        CANCELLED,    // Đã hủy (trước giờ G hoặc hết hạn)
        DISPUTED      // Tranh chấp (Khiếu nại sân không hợp lệ)
    }

    public class SlotListing
    {
        [Key]
        public int ListingId { get; set; }
        public int VenueId { get; set; }
        public int? BookingId { get; set; }
        public required string SellerUserId { get; set; }
        public string? BuyerUserId { get; set; }
        public required string CourtNumber { get; set; }
        public DateTime SlotStartTime { get; set; }
        public DateTime SlotEndTime { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá gốc phải từ 1.000đ đến 10.000.000đ.")]
        public decimal OriginalPrice { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá sàn phải từ 1.000đ đến 10.000.000đ.")]
        public decimal FloorPrice { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Range(typeof(decimal), "1000", "10000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Giá pass phải từ 1.000đ đến 10.000.000đ.")]
        public decimal CurrentAskedPrice { get; set; }

        public bool IsDynamicPricingEnabled { get; set; } = true;
        public SlotStatus Status { get; set; } = SlotStatus.LISTED;
        public DateTime? LockExpiresAt { get; set; }
        public string? CheckInQrToken { get; set; }

        // Quan trọng cho Concurrency & Load Test: Chống 2 người mua cùng 1 mili-giây
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
