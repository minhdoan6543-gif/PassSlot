using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Models.ViewModels;
using PassSlot.Services;

namespace PassSlot.Controllers
{
    public class HomeController : Controller
    {
        private readonly PassSlotDbContext _db;
        private readonly DynamicPricingAndBoundaryService _pricingService;
        private readonly CourtScheduleService _scheduleService;

        public HomeController(
            PassSlotDbContext db,
            DynamicPricingAndBoundaryService pricingService,
            CourtScheduleService scheduleService)
        {
            _db = db;
            _pricingService = pricingService;
            _scheduleService = scheduleService;
        }

        public async Task<IActionResult> Index(string? q, int? category, string? filter)
        {
            PassSlotDbContext.SeedThaiNguyenVenues(_db);

            DateTime now = DateTime.Now;
            var allVenues = await _db.Venues
                .Include(v => v.PricingRules)
                .OrderBy(v => v.VenueId)
                .ToListAsync();

            var venueNameMap = allVenues.ToDictionary(v => v.VenueId, v => v.VenueName);

            var allSlots = await _db.SlotListings
                .OrderBy(s => s.SlotStartTime)
                .ToListAsync();

            var activeListedSlots = allSlots
                .Where(s => s.Status == SlotStatus.LISTED && s.SlotStartTime > now)
                .ToList();

            var (targetHour, slotLabel, availMap) = await _scheduleService.GetLiveCurrentHourAvailabilityMapAsync(allVenues, now);

            // Build Venue Cards with live availability, reference pricing, Pass banner & social flag
            var cards = new List<VenueCardViewModel>();
            foreach (var v in allVenues)
            {
                var venuePassSlots = activeListedSlots.Where(s => s.VenueId == v.VenueId).ToList();
                decimal? lowestPassPrice = venuePassSlots.Any()
                    ? venuePassSlots.Min(s => _pricingService.CalculateLivePrice(s, now))
                    : null;

                var activeRules = v.PricingRules.Where(r => r.IsActive).ToList();
                string refPrice;
                if (activeRules.Any())
                {
                    decimal minP = activeRules.Min(r => r.PricePerHour);
                    decimal maxP = activeRules.Max(r => r.PricePerHour);
                    refPrice = minP == maxP
                        ? $"{minP:N0}đ/giờ"
                        : $"{minP:N0}đ - {maxP:N0}đ/giờ";
                }
                else
                {
                    refPrice = !string.IsNullOrWhiteSpace(v.PricingSummary) ? v.PricingSummary : "80.000đ/giờ";
                }

                bool supportsSocial = activeRules.Any(r => r.SlotType == CourtSlotType.Social)
                    || (!string.IsNullOrWhiteSpace(v.PromoNotes) &&
                        (v.PromoNotes.Contains("ghép", StringComparison.OrdinalIgnoreCase) ||
                         v.PromoNotes.Contains("giao lưu", StringComparison.OrdinalIgnoreCase)));

                cards.Add(new VenueCardViewModel
                {
                    VenueId = v.VenueId,
                    CategoryId = v.CategoryId,
                    VenueName = v.VenueName,
                    Address = v.Address,
                    ContactPhone = v.ContactPhone,
                    TotalUnits = v.TotalUnits,
                    AvailableCourtsNow = availMap.GetValueOrDefault(v.VenueId, v.TotalUnits),
                    CurrentSlotLabel = slotLabel,
                    ReferencePriceText = refPrice,
                    HasActivePassSlots = venuePassSlots.Any(),
                    ActivePassCount = venuePassSlots.Count,
                    LowestPassPrice = lowestPassPrice,
                    SupportsSocialPlay = supportsSocial
                });
            }

            // Apply Search Query (q)
            if (!string.IsNullOrWhiteSpace(q))
            {
                string kw = q.Trim();
                cards = cards.Where(c =>
                    c.VenueName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    c.Address.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            // Apply Sport Category (1: Cầu lông, 2: Pickleball, 3: Bóng đá, 4: Gym, 5: Spa)
            if (category.HasValue && category.Value >= 1 && category.Value <= 5)
            {
                int cat = category.Value;
                cards = cards.Where(c => MatchesSportCategory(c, cat)).ToList();
            }

            // Apply Quick Filter Chips ("pass", "available", "social")
            if (!string.IsNullOrWhiteSpace(filter))
            {
                switch (filter.Trim().ToLowerInvariant())
                {
                    case "pass":
                        cards = cards.Where(c => c.HasActivePassSlots).ToList();
                        break;
                    case "available":
                        cards = cards.Where(c => c.AvailableCourtsNow > 0).ToList();
                        break;
                    case "social":
                        cards = cards.Where(c => c.SupportsSocialPlay).ToList();
                        break;
                }
            }

            // Build public Pass Market items
            var passItems = allSlots
                .Where(s => s.Status == SlotStatus.LISTED || s.Status == SlotStatus.LOCKED)
                .OrderBy(s => s.SlotStartTime)
                .Select(s => new MarketListingItemViewModel
                {
                    ListingId = s.ListingId,
                    VenueId = s.VenueId,
                    VenueName = venueNameMap.GetValueOrDefault(s.VenueId, $"Sân #{s.VenueId}"),
                    CourtNumber = s.CourtNumber,
                    SellerUserId = s.SellerUserId,
                    BuyerUserId = s.BuyerUserId,
                    SlotStartTime = s.SlotStartTime,
                    SlotEndTime = s.SlotEndTime,
                    OriginalPrice = s.OriginalPrice,
                    FloorPrice = s.FloorPrice,
                    CurrentAskedPrice = s.CurrentAskedPrice,
                    LiveCalculatedPrice = _pricingService.CalculateLivePrice(s, now),
                    IsDynamicPricingEnabled = s.IsDynamicPricingEnabled,
                    Status = s.Status,
                    CheckInQrToken = s.CheckInQrToken,
                    MinutesRemaining = (s.SlotStartTime - now).TotalMinutes,
                    RowVersion = s.RowVersion
                })
                .ToList();

            // Resolve User Profile & Pinned "Trận sắp tới" Card
            bool isAuthenticated = User.Identity?.IsAuthenticated == true;
            string username = User.Identity?.Name ?? "";
            string displayName = isAuthenticated
                ? (User.FindFirst("FullName")?.Value ?? username)
                : "Khách";
            string avatarInitial = !string.IsNullOrWhiteSpace(displayName)
                ? displayName.Trim().Substring(0, 1).ToUpperInvariant()
                : "K";

            UpcomingMatchCardViewModel? upcomingMatch = null;
            if (isAuthenticated)
            {
                upcomingMatch = await FindNextUpcomingMatchAsync(username, displayName, venueNameMap, now);
            }

            var vm = new PlayerHomeViewModel
            {
                IsAuthenticated = isAuthenticated,
                DisplayName = displayName,
                AvatarInitial = avatarInitial,
                CurrentDateFormatted = FormatVietnameseDate(now),
                CurrentHour = targetHour,
                CurrentSlotLabel = slotLabel,
                SearchQuery = q,
                SelectedCategory = category,
                SelectedQuickFilter = filter,
                UpcomingMatch = upcomingMatch,
                VenueCards = cards,
                ActivePassSlots = passItems
            };

            return View(vm);
        }

        private static bool MatchesSportCategory(VenueCardViewModel card, int categoryId)
        {
            if (card.CategoryId == categoryId) return true;

            string text = card.VenueName;
            return categoryId switch
            {
                1 => text.Contains("cầu lông", StringComparison.OrdinalIgnoreCase),
                2 => text.Contains("pickleball", StringComparison.OrdinalIgnoreCase),
                3 => text.Contains("bóng đá", StringComparison.OrdinalIgnoreCase) || text.Contains("sân cỏ", StringComparison.OrdinalIgnoreCase),
                4 => text.Contains("gym", StringComparison.OrdinalIgnoreCase) || text.Contains("fitness", StringComparison.OrdinalIgnoreCase),
                5 => text.Contains("spa", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }

        private static string FormatVietnameseDate(DateTime dt)
        {
            string dayOfWeek = dt.DayOfWeek switch
            {
                DayOfWeek.Monday => "Thứ 2",
                DayOfWeek.Tuesday => "Thứ 3",
                DayOfWeek.Wednesday => "Thứ 4",
                DayOfWeek.Thursday => "Thứ 5",
                DayOfWeek.Friday => "Thứ 6",
                DayOfWeek.Saturday => "Thứ 7",
                _ => "Chủ Nhật"
            };
            return $"{dayOfWeek}, {dt:dd/MM/yyyy}";
        }

        private async Task<UpcomingMatchCardViewModel?> FindNextUpcomingMatchAsync(
            string username,
            string fullName,
            Dictionary<int, string> venueNameMap,
            DateTime now)
        {
            // 1. Direct confirmed bookings
            var candidateBookings = await _db.Bookings
                .Include(b => b.Venue)
                .Where(b => b.BookingStatus == "CONFIRMED" &&
                            b.BookingDate >= now.Date &&
                            (b.CustomerName == fullName || b.CustomerName == username))
                .ToListAsync();

            var nextBooking = candidateBookings
                .Select(b => new { Booking = b, Start = b.BookingDate.Date + b.StartTime, End = b.BookingDate.Date + b.EndTime })
                .Where(x => x.End > now)
                .OrderBy(x => x.Start)
                .FirstOrDefault();

            // 2. Purchased Pass slots
            var nextPass = await _db.SlotListings
                .Where(s => (s.Status == SlotStatus.ESCROW_PAID || s.Status == SlotStatus.LOCKED) &&
                            s.SlotEndTime > now &&
                            (s.BuyerUserId == fullName || s.BuyerUserId == username))
                .OrderBy(s => s.SlotStartTime)
                .FirstOrDefaultAsync();

            if (nextBooking == null && nextPass == null) return null;

            bool pickPass = nextPass != null && (nextBooking == null || nextPass.SlotStartTime < nextBooking.Start);

            if (pickPass && nextPass != null)
            {
                return new UpcomingMatchCardViewModel
                {
                    IsPassSlot = true,
                    ListingId = nextPass.ListingId,
                    VenueName = venueNameMap.GetValueOrDefault(nextPass.VenueId, $"Cụm sân #{nextPass.VenueId}"),
                    CourtNumber = nextPass.CourtNumber,
                    MatchDate = nextPass.SlotStartTime.Date,
                    StartDateTime = nextPass.SlotStartTime,
                    TimeRangeFormatted = $"{nextPass.SlotStartTime:HH:mm} - {nextPass.SlotEndTime:HH:mm}",
                    QrCodeValue = !string.IsNullOrWhiteSpace(nextPass.CheckInQrToken) ? nextPass.CheckInQrToken : $"PS-{nextPass.ListingId:D6}",
                    CanPassNow = false,
                    StatusBadgeText = nextPass.Status == SlotStatus.ESCROW_PAID ? "Suất Pass • Đã ký quỹ" : "Suất Pass • Đang giữ chỗ"
                };
            }

            var bItem = nextBooking!.Booking;
            bool canPass = _pricingService.ValidateCutoffBoundary(nextBooking.Start, now).IsValid;
            return new UpcomingMatchCardViewModel
            {
                IsPassSlot = false,
                BookingId = bItem.BookingId,
                VenueName = bItem.Venue?.VenueName ?? venueNameMap.GetValueOrDefault(bItem.VenueId, $"Cụm sân #{bItem.VenueId}"),
                CourtNumber = bItem.CourtNumber,
                MatchDate = bItem.BookingDate.Date,
                StartDateTime = nextBooking.Start,
                TimeRangeFormatted = $"{bItem.StartTime:hh\\:mm} - {bItem.EndTime:hh\\:mm}",
                QrCodeValue = $"BK-{bItem.BookingId:D6}",
                CanPassNow = canPass,
                StatusBadgeText = "Lịch đặt trực tiếp"
            };
        }

        // 1. Mở trang form Đăng Pass (tự động điền sẵn nếu chuyển từ Lịch đã đặt)
        [HttpGet]
        public async Task<IActionResult> CreateSlot(int? bookingId)
        {
            PassSlotDbContext.SeedThaiNguyenVenues(_db);
            var venues = await _db.Venues.OrderBy(v => v.VenueId).ToListAsync();

            if (bookingId.HasValue)
            {
                var booking = await _db.Bookings.FindAsync(bookingId.Value);
                if (booking != null)
                {
                    DateTime start = booking.BookingDate.Date + booking.StartTime;
                    DateTime end = booking.BookingDate.Date + booking.EndTime;

                    ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", booking.VenueId);
                    ViewBag.BookingId = bookingId.Value;

                    var fromBooking = new SlotListing
                    {
                        VenueId = booking.VenueId,
                        SellerUserId = booking.CustomerName,
                        CourtNumber = booking.CourtNumber,
                        SlotStartTime = start,
                        SlotEndTime = end,
                        OriginalPrice = booking.TotalPrice,
                        CurrentAskedPrice = Math.Round((booking.TotalPrice * 0.85m) / 1000m) * 1000m,
                        FloorPrice = Math.Round((booking.TotalPrice * 0.55m) / 1000m) * 1000m,
                        IsDynamicPricingEnabled = true
                    };
                    return View(fromBooking);
                }
            }

            ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName");
            var defaultSeller = User.FindFirst("FullName")?.Value ?? User.Identity?.Name ?? "Người chơi";
            var defaultModel = new SlotListing
            {
                SellerUserId = defaultSeller,
                CourtNumber = "Sân số 1",
                SlotStartTime = DateTime.Now.AddHours(2),
                SlotEndTime = DateTime.Now.AddHours(3),
                OriginalPrice = 100000,
                CurrentAskedPrice = 80000,
                FloorPrice = 50000,
                IsDynamicPricingEnabled = true
            };
            return View(defaultModel);
        }

        // 2. Xử lý lưu suất Pass mới vào SQL Server (và cập nhật Booking -> PASSED nếu chuyển từ đơn đặt)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSlot(SlotListing model, int durationHours = 1, int? bookingId = null)
        {
            var boundary = _pricingService.ValidateCutoffBoundary(model.SlotStartTime, DateTime.Now);
            if (!boundary.IsValid)
            {
                ModelState.AddModelError(nameof(model.SlotStartTime), boundary.Message);
            }

            if (model.FloorPrice > model.CurrentAskedPrice)
            {
                ModelState.AddModelError(nameof(model.FloorPrice), "Giá sàn không được lớn hơn giá đang rao.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Venues = new SelectList(await _db.Venues.OrderBy(v => v.VenueId).ToListAsync(), "VenueId", "VenueName", model.VenueId);
                ViewBag.BookingId = bookingId;
                return View(model);
            }

            model.SlotEndTime = model.SlotStartTime.AddHours(durationHours);
            model.Status = SlotStatus.LISTED;
            model.CheckInQrToken = "PS-" + Guid.NewGuid().ToString("N")[..8].ToUpper();

            _db.SlotListings.Add(model);

            if (bookingId.HasValue)
            {
                var booking = await _db.Bookings.FindAsync(bookingId.Value);
                if (booking != null)
                {
                    booking.BookingStatus = "PASSED";
                    booking.SlotListingId = model.ListingId;
                }
            }

            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã đăng bán suất Pass thành công! Mã check-in QR: {model.CheckInQrToken}.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy() => View();
    }
}
