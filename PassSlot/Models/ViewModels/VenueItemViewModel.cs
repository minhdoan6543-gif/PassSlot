namespace PassSlot.Models.ViewModels
{
    public class VenueItemViewModel
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public string? ManagerName { get; set; }
        public int TotalUnits { get; set; }
        public string? PricingSummary { get; set; }
        public string? PromoNotes { get; set; }
        public int PricingRulesCount { get; set; }
    }
}
