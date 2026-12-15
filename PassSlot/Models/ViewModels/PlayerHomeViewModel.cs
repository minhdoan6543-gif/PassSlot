using System;
using System.Collections.Generic;

namespace PassSlot.Models.ViewModels
{
    public class UpcomingMatchCardViewModel
    {
        public bool IsPassSlot { get; set; }
        public int? BookingId { get; set; }
        public int? ListingId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string CourtNumber { get; set; } = string.Empty;
        public DateTime MatchDate { get; set; }
        public DateTime StartDateTime { get; set; }
        public string TimeRangeFormatted { get; set; } = string.Empty;
        public string QrCodeValue { get; set; } = string.Empty;
        public bool CanPassNow { get; set; }
        public string StatusBadgeText { get; set; } = "Đã xác nhận";
    }

    public class VenueCardViewModel
    {
        public int VenueId { get; set; }
        public int CategoryId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public int TotalUnits { get; set; }
        public int AvailableCourtsNow { get; set; }
        public string CurrentSlotLabel { get; set; } = string.Empty;
        public string ReferencePriceText { get; set; } = string.Empty;
        public bool HasActivePassSlots { get; set; }
        public int ActivePassCount { get; set; }
        public decimal? LowestPassPrice { get; set; }
        public bool SupportsSocialPlay { get; set; }
    }

    public class PlayerHomeViewModel
    {
        public bool IsAuthenticated { get; set; }
        public string DisplayName { get; set; } = "Khách";
        public string AvatarInitial { get; set; } = "K";
        public string CurrentDateFormatted { get; set; } = string.Empty;
        public int CurrentHour { get; set; }
        public string CurrentSlotLabel { get; set; } = string.Empty;

        public string? SearchQuery { get; set; }
        public int? SelectedCategory { get; set; }
        public string? SelectedQuickFilter { get; set; }

        public UpcomingMatchCardViewModel? UpcomingMatch { get; set; }
        public List<VenueCardViewModel> VenueCards { get; set; } = new();
        public List<MarketListingItemViewModel> ActivePassSlots { get; set; } = new();
    }
}
