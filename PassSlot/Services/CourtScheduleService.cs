using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Models.ViewModels;

namespace PassSlot.Services
{
    public class CourtScheduleService
    {
        private readonly PassSlotDbContext _db;
        private readonly DynamicPricingAndBoundaryService _pricingService;

        public CourtScheduleService(PassSlotDbContext db, DynamicPricingAndBoundaryService pricingService)
        {
            _db = db;
            _pricingService = pricingService;
        }

        public async Task<CourtScheduleMatrixViewModel> GetScheduleMatrixAsync(
            int? venueId, 
            DateTime? date, 
            int? ownerUserId = null, 
            bool isAdmin = false)
        {
            // Tự động seed 10 sân Thái Nguyên và bảng giá mẫu nếu DB chưa có
            PassSlotDbContext.SeedThaiNguyenVenues(_db);

            var venuesQuery = _db.Venues.AsQueryable();
            if (!isAdmin && ownerUserId.HasValue)
            {
                venuesQuery = venuesQuery.Where(v => v.OwnerUserId == ownerUserId.Value);
            }

            var venues = await venuesQuery.OrderBy(v => v.VenueId).ToListAsync();
            var targetVenue = venues.FirstOrDefault(v => v.VenueId == venueId) ?? venues.FirstOrDefault();
            var targetDate = (date ?? DateTime.Today).Date;

            var model = new CourtScheduleMatrixViewModel
            {
                SelectedVenueId = targetVenue?.VenueId ?? 1,
                SelectedVenue = targetVenue,
                SelectedDate = targetDate,
                AvailableVenues = venues,
                OperatingHours = Enumerable.Range(5, 17).ToList() // 5h đến 21h (17 khung giờ)
            };

            if (targetVenue == null)
            {
                return model;
            }

            // Tự động co giãn số hàng sân theo TotalUnits được cấu hình của sân
            int courtCount = targetVenue.TotalUnits > 0 ? targetVenue.TotalUnits : 4;
            var courts = Enumerable.Range(1, courtCount).Select(i => $"Sân số {i}").ToList();

            // Nếu có đơn đặt trên sân số lớn hơn TotalUnits (trường hợp hạ bớt TotalUnits), vẫn hiển thị để không mất dữ liệu
            var existingCourtNames = await _db.Bookings
                .Where(b => b.VenueId == targetVenue.VenueId && b.BookingDate.Date == targetDate && b.BookingStatus == "CONFIRMED")
                .Select(b => b.CourtNumber)
                .Distinct()
                .ToListAsync();

            foreach (var c in existingCourtNames)
            {
                if (!courts.Contains(c))
                {
                    courts.Add(c);
                }
            }

            model.Courts = courts;

            // Lấy toàn bộ Bookings trong ngày
            var bookings = await _db.Bookings
                .Where(b => b.VenueId == targetVenue.VenueId &&
                            b.BookingDate.Date == targetDate &&
                            b.BookingStatus == "CONFIRMED")
                .ToListAsync();

            // Lấy toàn bộ SlotListings trong ngày
            var listings = await _db.SlotListings
                .Where(s => s.VenueId == targetVenue.VenueId &&
                            s.SlotStartTime.Date == targetDate &&
                            s.Status != SlotStatus.CANCELLED)
                .ToListAsync();

            DateTime now = DateTime.Now;

            foreach (var court in courts)
            {
                foreach (var hour in model.OperatingHours)
                {
                    string key = $"{court}_{hour}";
                    TimeSpan slotStart = new TimeSpan(hour, 0, 0);
                    TimeSpan slotEnd = new TimeSpan(hour + 1, 0, 0);
                    DateTime slotStartFull = targetDate.Add(slotStart);

                    // 1. Kiểm tra SlotListing trước (ưu tiên hiển thị Sàn PassSlot / Ký quỹ)
                    var listing = listings.FirstOrDefault(s =>
                        s.CourtNumber == court &&
                        s.SlotStartTime.Hour == hour);

                    if (listing != null)
                    {
                        var cell = new SlotCellViewModel
                        {
                            CourtNumber = court,
                            Date = targetDate,
                            Hour = hour,
                            ListingId = listing.ListingId,
                            CheckInQrToken = listing.CheckInQrToken,
                            RowVersion = listing.RowVersion,
                            MinutesToStart = (slotStartFull - now).TotalMinutes
                        };

                        if (listing.Status == SlotStatus.ESCROW_PAID)
                        {
                            cell.Status = MatrixCellStatus.EscrowPaid;
                            cell.CustomerName = listing.BuyerUserId ?? "Khách mua Pass";
                            cell.DisplayPrice = listing.CurrentAskedPrice;
                        }
                        else if (listing.Status == SlotStatus.CHECKED_IN || listing.Status == SlotStatus.COMPLETED)
                        {
                            cell.Status = MatrixCellStatus.CheckedIn;
                            cell.CustomerName = listing.BuyerUserId ?? "Khách đã vào sân";
                            cell.DisplayPrice = listing.CurrentAskedPrice;
                        }
                        else // LISTED hoặc LOCKED
                        {
                            cell.Status = MatrixCellStatus.Listed;
                            cell.CustomerName = listing.SellerUserId;
                            cell.DisplayPrice = _pricingService.CalculateLivePrice(listing, now);
                        }

                        model.Cells[key] = cell;
                        continue;
                    }

                    // 2. Kiểm tra Bookings đặt tại quầy / hotline
                    var booking = bookings.FirstOrDefault(b =>
                        b.CourtNumber == court &&
                        b.StartTime <= slotStart &&
                        b.EndTime > slotStart);

                    if (booking != null)
                    {
                        double minsLeft = (slotStartFull - now).TotalMinutes;
                        bool canTransfer = minsLeft >= DynamicPricingAndBoundaryService.MIN_LEAD_TIME_MINUTES;

                        model.Cells[key] = new SlotCellViewModel
                        {
                            CourtNumber = court,
                            Date = targetDate,
                            Hour = hour,
                            Status = MatrixCellStatus.Booked,
                            BookingId = booking.BookingId,
                            CustomerName = booking.CustomerName,
                            CustomerPhone = booking.CustomerPhone,
                            DisplayPrice = booking.TotalPrice,
                            CanTransferToPassSlot = canTransfer,
                            MinutesToStart = minsLeft,
                            RowVersion = booking.RowVersion
                        };
                        continue;
                    }

                    // 3. Ô trống (Empty)
                    model.Cells[key] = new SlotCellViewModel
                    {
                        CourtNumber = court,
                        Date = targetDate,
                        Hour = hour,
                        Status = MatrixCellStatus.Empty,
                        MinutesToStart = (slotStartFull - now).TotalMinutes
                    };
                }
            }

            return model;
        }

        /// <summary>
        /// Tra cứu bảng giá VenuePricingRules theo Cụm sân, Ngày trong tuần và Khung giờ
        /// </summary>
        public async Task<(decimal ResolvedPrice, string RuleDescription)> ResolveSlotPriceAsync(
            int venueId,
            DateTime date,
            TimeSpan startTime,
            TimeSpan endTime,
            CourtSlotType slotType = CourtSlotType.Casual)
        {
            var dayType = (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
                ? ApplicableDayType.Weekends
                : ApplicableDayType.Weekdays;

            var rules = await _db.VenuePricingRules
                .Where(r => r.VenueId == venueId && r.IsActive)
                .ToListAsync();

            double duration = Math.Max(1.0, (endTime - startTime).TotalHours);

            // Tìm quy tắc khớp ngày và giờ:
            // Khớp Ngày thường / Cuối tuần được ưu tiên hơn Tất cả các ngày
            var matchedRule = rules
                .Where(r => (r.DayType == dayType || r.DayType == ApplicableDayType.All) &&
                            r.SlotType == slotType &&
                            startTime >= r.StartTime &&
                            startTime < r.EndTime)
                .OrderByDescending(r => r.DayType)
                .ThenByDescending(r => r.RuleId)
                .FirstOrDefault();

            if (matchedRule != null)
            {
                decimal total = Math.Round(matchedRule.PricePerHour * (decimal)duration);
                string dayLabel = matchedRule.DayType == ApplicableDayType.Weekends ? "Cuối tuần" : (matchedRule.DayType == ApplicableDayType.Weekdays ? "Ngày thường" : "Tất cả các ngày");
                string desc = $"Áp dụng khung giờ {matchedRule.TimeWindowFormatted} ({dayLabel}): {matchedRule.PricePerHour:N0} đ/giờ";
                return (total, desc);
            }

            // Fallback mặc định nếu chưa khớp khung giờ riêng nào: 80,000đ/giờ
            decimal fallback = Math.Round(80000m * (decimal)duration);
            return (fallback, "Áp dụng giá tiêu chuẩn mặc định: 80,000 đ/giờ");
        }

        /// <summary>
        /// Tổng hợp doanh thu đặt tại quầy và doanh thu nhượng suất PassSlot cho Chủ sân theo ngày và tháng
        /// </summary>
        public async Task<CourtOwnerRevenueViewModel> GetCourtOwnerRevenueAsync(
            int? venueId,
            DateTime? date,
            int? month,
            int? year,
            int? ownerUserId = null,
            bool isAdmin = false)
        {
            var targetDate = (date ?? DateTime.Today).Date;
            int targetMonth = month ?? targetDate.Month;
            int targetYear = year ?? targetDate.Year;

            var venuesQuery = _db.Venues.AsQueryable();
            if (!isAdmin && ownerUserId.HasValue)
            {
                venuesQuery = venuesQuery.Where(v => v.OwnerUserId == ownerUserId.Value);
            }

            var ownedVenues = await venuesQuery.OrderBy(v => v.VenueId).ToListAsync();
            var selectedVenue = venueId.HasValue
                ? ownedVenues.FirstOrDefault(v => v.VenueId == venueId.Value)
                : ownedVenues.FirstOrDefault();

            var vm = new CourtOwnerRevenueViewModel
            {
                SelectedVenue = selectedVenue,
                OwnedVenues = ownedVenues,
                SelectedDate = targetDate,
                SelectedMonth = targetMonth,
                SelectedYear = targetYear
            };

            if (selectedVenue == null)
            {
                return vm;
            }

            int vId = selectedVenue.VenueId;

            // 1. Đặt sân tại quầy theo ngày
            var dailyBookings = await _db.Bookings
                .Where(b => b.VenueId == vId && b.BookingDate.Date == targetDate && b.BookingStatus == "CONFIRMED")
                .OrderBy(b => b.StartTime)
                .ToListAsync();

            vm.DailyBookings = dailyBookings;
            vm.DailyBookingCount = dailyBookings.Count;
            vm.DailyCounterRevenue = dailyBookings.Sum(b => b.TotalPrice);

            // 2. Suất PassSlot đã check-in / hoàn tất theo ngày
            var dailyPassSlots = await _db.SlotListings
                .Where(s => s.VenueId == vId &&
                            (s.Status == SlotStatus.CHECKED_IN || s.Status == SlotStatus.COMPLETED) &&
                            s.SlotStartTime.Date == targetDate)
                .OrderBy(s => s.SlotStartTime)
                .ToListAsync();

            vm.DailyPassSlots = dailyPassSlots;
            vm.DailyPassCount = dailyPassSlots.Count;
            vm.DailyPassSlotRevenue = dailyPassSlots.Sum(s => s.CurrentAskedPrice);

            // 3. Đặt sân tại quầy theo tháng
            var monthlyBookingsQuery = _db.Bookings
                .Where(b => b.VenueId == vId && b.BookingDate.Year == targetYear && b.BookingDate.Month == targetMonth && b.BookingStatus == "CONFIRMED");

            vm.MonthlyBookingCount = await monthlyBookingsQuery.CountAsync();
            vm.MonthlyCounterRevenue = await monthlyBookingsQuery.SumAsync(b => b.TotalPrice);

            // 4. Suất PassSlot đã check-in / hoàn tất theo tháng
            var monthlyPassSlotsQuery = _db.SlotListings
                .Where(s => s.VenueId == vId &&
                            (s.Status == SlotStatus.CHECKED_IN || s.Status == SlotStatus.COMPLETED) &&
                            s.SlotStartTime.Year == targetYear &&
                            s.SlotStartTime.Month == targetMonth);

            vm.MonthlyPassCount = await monthlyPassSlotsQuery.CountAsync();
            vm.MonthlyPassSlotRevenue = await monthlyPassSlotsQuery.SumAsync(s => s.CurrentAskedPrice);

            // 5. Chuỗi doanh thu 7 ngày gần nhất kết thúc tại targetDate (phục vụ Chart.js)
            DateTime start7 = targetDate.AddDays(-6);
            DateTime end7Exclusive = targetDate.AddDays(1);

            var last7Bookings = await _db.Bookings
                .Where(b => b.VenueId == vId &&
                            b.BookingStatus == "CONFIRMED" &&
                            b.BookingDate >= start7 &&
                            b.BookingDate < end7Exclusive)
                .Select(b => new { b.BookingDate, b.TotalPrice })
                .ToListAsync();

            var last7Pass = await _db.SlotListings
                .Where(s => s.VenueId == vId &&
                            (s.Status == SlotStatus.CHECKED_IN || s.Status == SlotStatus.COMPLETED) &&
                            s.SlotStartTime >= start7 &&
                            s.SlotStartTime < end7Exclusive)
                .Select(s => new { s.SlotStartTime, s.CurrentAskedPrice })
                .ToListAsync();

            for (int i = 0; i < 7; i++)
            {
                DateTime day = start7.AddDays(i);
                decimal counterSum = last7Bookings
                    .Where(b => b.BookingDate.Date == day)
                    .Sum(b => b.TotalPrice);
                decimal passSum = last7Pass
                    .Where(s => s.SlotStartTime.Date == day)
                    .Sum(s => s.CurrentAskedPrice);

                vm.Last7Days.Add(new DailyRevenuePoint
                {
                    Date = day,
                    Label = day.ToString("dd/MM"),
                    CounterRevenue = counterSum,
                    PassRevenue = passSum
                });
            }

            return vm;
        }

        /// <summary>
        /// Tính số sân còn trống ở khung giờ hiện tại (hoặc khung giờ hoạt động kế tiếp) cho danh sách cơ sở sân
        /// </summary>
        public async Task<(int TargetHour, string SlotLabel, Dictionary<int, int> AvailableMap)> GetLiveCurrentHourAvailabilityMapAsync(
            IEnumerable<Venue> venues,
            DateTime now)
        {
            var venueList = venues.ToList();
            var result = new Dictionary<int, int>();

            int targetHour = Math.Clamp(now.Hour, 5, 21);
            DateTime targetDate = now.Date;
            if (now.Hour > 21)
            {
                targetDate = now.Date.AddDays(1);
                targetHour = 5;
            }

            string slotLabel = $"{targetHour:D2}:00 - {(targetHour + 1):D2}:00";
            if (!venueList.Any())
            {
                return (targetHour, slotLabel, result);
            }

            var venueIds = venueList.Select(v => v.VenueId).ToList();
            var slotStart = new TimeSpan(targetHour, 0, 0);

            var bookings = await _db.Bookings
                .Where(b => venueIds.Contains(b.VenueId) &&
                            b.BookingDate.Date == targetDate &&
                            b.BookingStatus == "CONFIRMED" &&
                            b.StartTime <= slotStart &&
                            b.EndTime > slotStart)
                .Select(b => new { b.VenueId, b.CourtNumber })
                .ToListAsync();

            var listings = await _db.SlotListings
                .Where(s => venueIds.Contains(s.VenueId) &&
                            s.SlotStartTime.Date == targetDate &&
                            s.SlotStartTime.Hour <= targetHour &&
                            s.SlotEndTime.Hour > targetHour &&
                            s.Status != SlotStatus.CANCELLED)
                .Select(s => new { s.VenueId, s.CourtNumber })
                .ToListAsync();

            foreach (var v in venueList)
            {
                int totalCourts = v.TotalUnits > 0 ? v.TotalUnits : 4;
                var occupied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var b in bookings.Where(x => x.VenueId == v.VenueId))
                    occupied.Add(b.CourtNumber);

                foreach (var s in listings.Where(x => x.VenueId == v.VenueId))
                    occupied.Add(s.CourtNumber);

                result[v.VenueId] = Math.Max(0, totalCourts - occupied.Count);
            }

            return (targetHour, slotLabel, result);
        }

        /// <summary>
        /// Lấy danh sách khung giờ còn trống kèm danh sách sân con và giá theo VenuePricingRules cho luồng Đặt sân 3 chạm
        /// </summary>
        public async Task<List<HourSlotAvailabilityDto>> GetVenueAvailabilityByDateAsync(int venueId, DateTime date)
        {
            var venue = await _db.Venues
                .Include(v => v.PricingRules)
                .FirstOrDefaultAsync(v => v.VenueId == venueId);

            if (venue == null)
            {
                return new List<HourSlotAvailabilityDto>();
            }

            var targetDate = date.Date;
            int totalCourts = venue.TotalUnits > 0 ? venue.TotalUnits : 4;
            var allCourts = Enumerable.Range(1, totalCourts).Select(i => $"Sân số {i}").ToList();

            var bookings = await _db.Bookings
                .Where(b => b.VenueId == venueId &&
                            b.BookingDate.Date == targetDate &&
                            b.BookingStatus == "CONFIRMED")
                .ToListAsync();

            var listings = await _db.SlotListings
                .Where(s => s.VenueId == venueId &&
                            s.SlotStartTime.Date == targetDate &&
                            s.Status != SlotStatus.CANCELLED)
                .ToListAsync();

            var dayType = (targetDate.DayOfWeek == DayOfWeek.Saturday || targetDate.DayOfWeek == DayOfWeek.Sunday)
                ? ApplicableDayType.Weekends
                : ApplicableDayType.Weekdays;

            var activeRules = venue.PricingRules
                .Where(r => r.IsActive)
                .ToList();

            DateTime now = DateTime.Now;
            var hours = new List<HourSlotAvailabilityDto>();

            foreach (var hour in Enumerable.Range(5, 17))
            {
                var startTime = new TimeSpan(hour, 0, 0);
                var slotStartFull = targetDate.Add(startTime);
                var boundary = _pricingService.ValidateCutoffBoundary(slotStartFull, now);

                var occupied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var b in bookings.Where(b => b.StartTime <= startTime && b.EndTime > startTime))
                    occupied.Add(b.CourtNumber);

                foreach (var s in listings.Where(s => s.SlotStartTime.Hour <= hour && s.SlotEndTime.Hour > hour))
                    occupied.Add(s.CourtNumber);

                var availableCourts = allCourts.Where(c => !occupied.Contains(c)).ToList();

                var matchedRule = activeRules
                    .Where(r => (r.DayType == dayType || r.DayType == ApplicableDayType.All) &&
                                r.SlotType == CourtSlotType.Casual &&
                                startTime >= r.StartTime &&
                                startTime < r.EndTime)
                    .OrderByDescending(r => r.DayType)
                    .ThenByDescending(r => r.RuleId)
                    .FirstOrDefault();

                decimal pricePerHour = matchedRule?.PricePerHour ?? 80000m;
                string ruleDesc = matchedRule != null
                    ? $"Khung {matchedRule.TimeWindowFormatted}: {pricePerHour:N0}đ/giờ"
                    : "Giá tiêu chuẩn: 80.000đ/giờ";

                bool isBlocked = !boundary.IsValid || !availableCourts.Any();
                string? disabledReason = !boundary.IsValid
                    ? "Đã qua hoặc sát giờ G (< 30p)"
                    : (!availableCourts.Any() ? "Hết sân trống" : null);

                hours.Add(new HourSlotAvailabilityDto
                {
                    Hour = hour,
                    Label = $"{hour:D2}:00 - {(hour + 1):D2}:00",
                    PricePerHour = pricePerHour,
                    PriceRuleDescription = ruleDesc,
                    IsPastOrCutoff = isBlocked,
                    DisabledReason = disabledReason,
                    AvailableCourts = availableCourts
                });
            }

            return hours;
        }
    }
}
