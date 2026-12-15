using System;
using System.ComponentModel.DataAnnotations;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class QrCheckInViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập hoặc quét mã QR Check-in.")]
        public string? QrToken { get; set; }

        public bool HasResult { get; set; }
        public bool IsSuccess { get; set; }
        public string? AlertType { get; set; } // "success", "danger", "warning"
        public string? Message { get; set; }

        public int? ListingId { get; set; }
        public int? BookingId { get; set; }
        public bool IsDirectBooking { get; set; }
        public string? CustomerPhone { get; set; }

        public string? VenueName { get; set; }
        public string? CourtNumber { get; set; }
        public DateTime? SlotStartTime { get; set; }
        public DateTime? SlotEndTime { get; set; }
        public string? SellerName { get; set; }
        public string? BuyerName { get; set; }
        public decimal DisbursedAmount { get; set; }
        public SlotStatus? PreviousStatus { get; set; }
        public SlotStatus? CurrentStatus { get; set; }
        public DateTime? CheckedInAt { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
