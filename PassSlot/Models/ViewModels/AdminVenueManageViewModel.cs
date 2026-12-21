using System.Collections.Generic;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class AdminVenueItemViewModel
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public int TotalUnits { get; set; }
        public int? OwnerUserId { get; set; }
        public string? OwnerName { get; set; }
        public string? OwnerUsername { get; set; }
        public int PricingRulesCount { get; set; }
        public int BookingsCount { get; set; }
    }

    public class AdminVenueManageViewModel
    {
        public string? SearchQuery { get; set; }
        public List<AdminVenueItemViewModel> Venues { get; set; } = new();
        public List<User> AvailableCourtOwners { get; set; } = new();
        public decimal TotalSystemRevenue { get; set; }
        public decimal TotalCommissionRevenue { get; set; }
        public int TotalSystemBookings { get; set; }
        public int TotalSystemResaleSlots { get; set; }
    }
}
