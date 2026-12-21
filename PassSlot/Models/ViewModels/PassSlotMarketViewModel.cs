using System;
using System.Collections.Generic;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class MarketListingItemViewModel
    {
        public int ListingId { get; set; }
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string CourtNumber { get; set; } = string.Empty;
        public string SellerUserId { get; set; } = string.Empty;
        public string? BuyerUserId { get; set; }
        public DateTime SlotStartTime { get; set; }
        public DateTime SlotEndTime { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal FloorPrice { get; set; }
        public decimal CurrentAskedPrice { get; set; }
        public decimal LiveCalculatedPrice { get; set; }
        public bool IsDynamicPricingEnabled { get; set; }
        public SlotStatus Status { get; set; }
        public string? CheckInQrToken { get; set; }
        public double MinutesRemaining { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public string PriceStageBadge
        {
            get
            {
                if (MinutesRemaining > 120) return "Giai đoạn 1 (> 120p): Giá niêm yết (100%)";
                if (MinutesRemaining >= 60) return "Giai đoạn 2 (60-120p): Giảm 35% chênh lệch";
                if (MinutesRemaining >= 45) return "Giai đoạn 3 (45-59p): Giảm 70% chênh lệch";
                if (MinutesRemaining >= 30) return "Giai đoạn 4 (30-44p): Chạm Giá Sàn";
                return "Hết hạn giao dịch (< 30p)";
            }
        }
    }

    public class PassSlotMarketViewModel
    {
        public int? SelectedVenueId { get; set; }
        public string? SearchQuery { get; set; }
        public List<Venue> AvailableVenues { get; set; } = new();
        public List<MarketListingItemViewModel> ActiveListings { get; set; } = new();
        public int TotalActiveCount => ActiveListings.Count;
    }
}
