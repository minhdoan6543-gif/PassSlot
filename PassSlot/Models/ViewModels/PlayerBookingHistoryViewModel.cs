using System;
using System.Collections.Generic;

namespace PassSlot.Models.ViewModels
{
    public class PlayerBookingTicketViewModel
    {
        public int BookingId { get; set; }
        public string OrderCode => $"#BK-{BookingId}";
        public string QrCodeValue { get; set; } = string.Empty;

        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string VenueAddress { get; set; } = string.Empty;
        public string GoogleMapsUrl { get; set; } = string.Empty;

        public string CourtNumber { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string TimeRangeFormatted => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
        public string DateFormatted => BookingDate.ToString("dd/MM/yyyy");

        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public decimal TotalPrice { get; set; }
        public string BookingStatus { get; set; } = "CONFIRMED";

        public bool IsUpcoming { get; set; }
        public bool CanPassNow { get; set; }
        public string StatusBadgeLabel { get; set; } = string.Empty;
        public string StatusBadgeCss { get; set; } = string.Empty;
    }

    public class PlayerBookingHistoryViewModel
    {
        public List<PlayerBookingTicketViewModel> UpcomingTickets { get; set; } = new();
        public List<PlayerBookingTicketViewModel> HistoryTickets { get; set; } = new();
    }
}
