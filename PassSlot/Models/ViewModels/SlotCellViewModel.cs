using System;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public enum MatrixCellStatus
    {
        Empty,       // Ô trống (chưa có ai đặt)
        Booked,      // Đã đặt tại quầy/hotline
        Listed,      // Đang rao Pass (LISTED / LOCKED)
        EscrowPaid,  // Đã ký quỹ, chờ khách quét QR vào sân
        CheckedIn    // Đã check-in thành công
    }

    public class SlotCellViewModel
    {
        public string CourtNumber { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public int Hour { get; set; } // 5 to 21
        public MatrixCellStatus Status { get; set; } = MatrixCellStatus.Empty;
        public int? BookingId { get; set; }
        public int? ListingId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public decimal DisplayPrice { get; set; }
        public string? CheckInQrToken { get; set; }
        public bool CanTransferToPassSlot { get; set; }
        public double MinutesToStart { get; set; }
        public byte[]? RowVersion { get; set; }

        public string TimeRangeFormatted => $"{Hour:D2}:00 - {(Hour + 1):D2}:00";
    }
}
