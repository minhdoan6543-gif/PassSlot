using System;
using System.Collections.Generic;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class DailyRevenuePoint
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty;
        public decimal CounterRevenue { get; set; }
        public decimal PassRevenue { get; set; }
        public decimal TotalRevenue => CounterRevenue + PassRevenue;
    }

    public class CourtOwnerRevenueViewModel
    {
        public Venue? SelectedVenue { get; set; }
        public List<Venue> OwnedVenues { get; set; } = new();
        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public int SelectedMonth { get; set; } = DateTime.Today.Month;
        public int SelectedYear { get; set; } = DateTime.Today.Year;

        public bool IsSingleVenueOwner => OwnedVenues.Count == 1;

        // Thống kê theo ngày
        public decimal DailyCounterRevenue { get; set; }
        public decimal DailyPassSlotRevenue { get; set; }
        public decimal DailyTotalRevenue => DailyCounterRevenue + DailyPassSlotRevenue;
        public int DailyBookingCount { get; set; }
        public int DailyPassCount { get; set; }
        public int DailyTotalTransactions => DailyBookingCount + DailyPassCount;

        // Thống kê theo tháng
        public decimal MonthlyCounterRevenue { get; set; }
        public decimal MonthlyPassSlotRevenue { get; set; }
        public decimal MonthlyTotalRevenue => MonthlyCounterRevenue + MonthlyPassSlotRevenue;
        public int MonthlyBookingCount { get; set; }
        public int MonthlyPassCount { get; set; }
        public int MonthlyTotalTransactions => MonthlyBookingCount + MonthlyPassCount;

        // Chuỗi doanh thu 7 ngày gần nhất (Chart.js)
        public List<DailyRevenuePoint> Last7Days { get; set; } = new();

        // Danh sách giao dịch chi tiết trong ngày
        public List<Booking> DailyBookings { get; set; } = new();
        public List<SlotListing> DailyPassSlots { get; set; } = new();
    }
}
