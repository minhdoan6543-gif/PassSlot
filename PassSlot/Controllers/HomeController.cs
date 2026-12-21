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

            var venueById = allVenues.ToDictionary(v => v.VenueId);
            var venueNameMap = allVenues.ToDictionary(v => v.VenueId, v => v.VenueName);

            var allSlots = await _db.SlotListings
                .OrderBy(s => s.SlotStartTime)
                .ToListAsync();

            var activeListedSlots = allSlots
                .Where(s => s.Status == SlotStatus.LISTED && s.SlotStartTime > now)
                .ToList();

            var (targetHour, slotLabel, availMap) = await _scheduleService.GetLiveCurrentHourAvailabilityMapAsync(allVenues, now);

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
                        VietnameseTextHelper.MatchesSearch("ghep", v.PromoNotes) ||
                        VietnameseTextHelper.MatchesSearch("giao luu", v.PromoNotes));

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

            // Tìm kiếm tiếng Việt không dấu chuẩn xác theo Tên sân, Địa chỉ, Tên môn thể thao
            if (!string.IsNullOrWhiteSpace(q))
            {
                cards = cards.Where(c =>
                {
                    venueById.TryGetValue(c.VenueId, out var venueEntity);
                    return VietnameseTextHelper.MatchesSearch(
                        q,
                        c.VenueName,
                        c.Address,
                        VietnameseTextHelper.GetSportKeywords(c.CategoryId),
                        venueEntity?.PromoNotes);
                }).ToList();
            }

            // Lọc theo danh mục môn thể thao (1: Cầu lông, 2: Pickleball, 3: Bóng đá, 4: Gym, 5: Spa)
            if (category.HasValue && category.Value >= 1 && category.Value <= 5)
            {
                int cat = category.Value;
                cards = cards.Where(c => MatchesSportCategory(c, cat)).ToList();
            }

            // Lọc theo chip nhanh ("pass", "available", "social")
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

            // Danh sách suất Pass đang mở bán trên sàn (cũng hỗ trợ lọc theo từ khóa tìm kiếm q nếu người dùng đang tìm)
            var passItems = allSlots
                .Where(s => s.Status == SlotStatus.LISTED || s.Status == SlotStatus.LOCKED)
                .Where(s =>
                {
                    if (string.IsNullOrWhiteSpace(q)) return true;
                    venueById.TryGetValue(s.VenueId, out var venueEntity);
                    return VietnameseTextHelper.MatchesSearch(
                        q,
                        venueEntity?.VenueName,
                        venueEntity?.Address,
                        venueEntity != null ? VietnameseTextHelper.GetSportKeywords(venueEntity.CategoryId) : string.Empty,
                        s.CourtNumber);
                })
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

            string normalizedName = VietnameseTextHelper.RemoveDiacritics(card.VenueName);
            return categoryId switch
            {
                1 => normalizedName.Contains("cau long") || normalizedName.Contains("badminton"),
                2 => normalizedName.Contains("pickleball") || normalizedName.Contains("pickle ball"),
                3 => normalizedName.Contains("bong da") || normalizedName.Contains("da bong") || normalizedName.Contains("san co"),
                4 => normalizedName.Contains("gym") || normalizedName.Contains("fitness"),
                5 => normalizedName.Contains("spa"),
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
                    StatusBadgeText = nextPass.Status == SlotStatus.ESCROW_PAID ? "Suất Pass • Đã thanh toán giữ chỗ" : "Suất Pass • Đang giữ chỗ"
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

        // 1. Mở trang Đăng pass suất chơi (tự động điền sẵn nếu chuyển từ đơn đã đặt)
        [HttpGet]
        public async Task<IActionResult> CreateSlot(int? bookingId)
        {
            PassSlotDbContext.SeedThaiNguyenVenues(_db);
            var venues = await _db.Venues.OrderBy(v => v.VenueId).ToListAsync();

            if (bookingId.HasValue)
            {
                var booking = await _db.Bookings
                    .Include(b => b.Venue)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId.Value);

                if (booking != null)
                {
                    DateTime start = booking.BookingDate.Date + booking.StartTime;
                    DateTime end = booking.BookingDate.Date + booking.EndTime;
                    int duration = Math.Clamp((int)Math.Round((end - start).TotalHours), 1, 4);
                    decimal origPrice = Math.Clamp(booking.TotalPrice, 1000m, 10000000m);
                    decimal suggestedPass = Math.Max(1000m, Math.Round((origPrice * 0.80m) / 1000m) * 1000m);
                    decimal suggestedFloor = Math.Max(1000m, Math.Min(suggestedPass, Math.Round((origPrice * 0.60m) / 1000m) * 1000m));

                    ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", booking.VenueId);

                    var fromBooking = new CreatePassSlotViewModel
                    {
                        BookingId = booking.BookingId,
                        VenueId = booking.VenueId,
                        VenueName = booking.Venue?.VenueName ?? venues.FirstOrDefault(v => v.VenueId == booking.VenueId)?.VenueName,
                        VenueAddress = booking.Venue?.Address ?? venues.FirstOrDefault(v => v.VenueId == booking.VenueId)?.Address,
                        SellerUserId = booking.CustomerName,
                        CourtNumber = booking.CourtNumber,
                        SlotStartTime = start,
                        DurationHours = duration,
                        OriginalPrice = origPrice,
                        CurrentAskedPrice = suggestedPass,
                        FloorPrice = suggestedFloor,
                        IsDynamicPricingEnabled = false
                    };
                    return View(fromBooking);
                }
            }

            var firstVenue = venues.FirstOrDefault();
            ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", firstVenue?.VenueId);
            var defaultSeller = User.FindFirst("FullName")?.Value ?? User.Identity?.Name ?? "Người chơi";
            var defaultStart = DateTime.Now.AddHours(2);
            defaultStart = new DateTime(defaultStart.Year, defaultStart.Month, defaultStart.Day, defaultStart.Hour, 0, 0);

            var defaultModel = new CreatePassSlotViewModel
            {
                VenueId = firstVenue?.VenueId ?? 1,
                VenueName = firstVenue?.VenueName,
                VenueAddress = firstVenue?.Address,
                SellerUserId = defaultSeller,
                CourtNumber = "Sân số 1",
                SlotStartTime = defaultStart,
                DurationHours = 1,
                OriginalPrice = 100000m,
                CurrentAskedPrice = 80000m,
                FloorPrice = 60000m,
                IsDynamicPricingEnabled = false
            };
            return View(defaultModel);
        }

        // 2. Xử lý đăng pass suất chơi với kiểm tra giá tiền & nghiệp vụ toàn diện
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSlot(CreatePassSlotViewModel model)
        {
            var venues = await _db.Venues.OrderBy(v => v.VenueId).ToListAsync();
            var selectedVenue = venues.FirstOrDefault(v => v.VenueId == model.VenueId);

            if (selectedVenue == null)
            {
                ModelState.AddModelError(nameof(model.VenueId), "Vui lòng chọn cơ sở sân hợp lệ.");
            }
            else
            {
                model.VenueName = selectedVenue.VenueName;
                model.VenueAddress = selectedVenue.Address;
            }

            // Kiểm tra thời gian tối thiểu trước giờ chơi (>= 30 phút)
            var boundary = _pricingService.ValidateCutoffBoundary(model.SlotStartTime, DateTime.Now);
            if (!boundary.IsValid)
            {
                ModelState.AddModelError(nameof(model.SlotStartTime), boundary.Message);
            }

            // Kiểm tra giá gốc & giá pass (chống tràn số, chống số âm / 0 / vượt giới hạn / vượt giá gốc)
            if (model.OriginalPrice.HasValue)
            {
                if (model.OriginalPrice.Value < 1000m || model.OriginalPrice.Value > 10000000m)
                {
                    ModelState.AddModelError(nameof(model.OriginalPrice), "Giá gốc phải từ 1.000đ đến 10.000.000đ.");
                }
            }

            if (model.CurrentAskedPrice.HasValue)
            {
                if (model.CurrentAskedPrice.Value < 1000m || model.CurrentAskedPrice.Value > 10000000m)
                {
                    ModelState.AddModelError(nameof(model.CurrentAskedPrice), "Giá pass phải từ 1.000đ đến 10.000.000đ.");
                }
                else if (model.OriginalPrice.HasValue && model.CurrentAskedPrice.Value > model.OriginalPrice.Value)
                {
                    ModelState.AddModelError(nameof(model.CurrentAskedPrice), "Giá pass không được cao hơn giá gốc ban đầu.");
                }
            }

            // Kiểm tra giá sàn khi bật tự động giảm giá theo giờ (hoặc khi client chủ động gửi giá sàn)
            if (model.IsDynamicPricingEnabled)
            {
                if (!model.FloorPrice.HasValue)
                {
                    ModelState.AddModelError(nameof(model.FloorPrice), "Vui lòng nhập giá sàn khi bật tự động giảm giá theo giờ.");
                }
                else if (model.FloorPrice.Value < 1000m || model.FloorPrice.Value > 10000000m)
                {
                    ModelState.AddModelError(nameof(model.FloorPrice), "Giá sàn phải từ 1.000đ đến 10.000.000đ.");
                }
                else if (model.CurrentAskedPrice.HasValue && model.FloorPrice.Value > model.CurrentAskedPrice.Value)
                {
                    ModelState.AddModelError(nameof(model.FloorPrice), "Giá sàn không được cao hơn giá pass.");
                }
            }
            else if (model.FloorPrice.HasValue)
            {
                if (model.FloorPrice.Value < 1000m || model.FloorPrice.Value > 10000000m)
                {
                    ModelState.AddModelError(nameof(model.FloorPrice), "Giá sàn phải từ 1.000đ đến 10.000.000đ.");
                }
                else if (model.CurrentAskedPrice.HasValue && model.FloorPrice.Value > model.CurrentAskedPrice.Value)
                {
                    ModelState.AddModelError(nameof(model.FloorPrice), "Giá sàn không được cao hơn giá pass.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", model.VenueId);
                return View(model);
            }

            decimal originalPrice = model.OriginalPrice!.Value;
            decimal askedPrice = model.CurrentAskedPrice!.Value;
            decimal floorPrice = model.IsDynamicPricingEnabled
                ? model.FloorPrice!.Value
                : askedPrice;

            int durationHours = Math.Clamp(model.DurationHours, 1, 4);
            string qrCode = "PS-" + Guid.NewGuid().ToString("N")[..8].ToUpper();

            var listing = new SlotListing
            {
                VenueId = model.VenueId,
                BookingId = model.BookingId,
                SellerUserId = model.SellerUserId.Trim(),
                CourtNumber = model.CourtNumber.Trim(),
                SlotStartTime = model.SlotStartTime,
                SlotEndTime = model.SlotStartTime.AddHours(durationHours),
                OriginalPrice = originalPrice,
                CurrentAskedPrice = askedPrice,
                FloorPrice = floorPrice,
                IsDynamicPricingEnabled = model.IsDynamicPricingEnabled,
                Status = SlotStatus.LISTED,
                CheckInQrToken = qrCode
            };

            _db.SlotListings.Add(listing);
            await _db.SaveChangesAsync();

            if (model.BookingId.HasValue)
            {
                var booking = await _db.Bookings.FindAsync(model.BookingId.Value);
                if (booking != null)
                {
                    booking.BookingStatus = "PASSED";
                    booking.SlotListingId = listing.ListingId;
                    await _db.SaveChangesAsync();
                }
            }

            TempData["SuccessMessage"] = $"Đăng pass thành công! Suất chơi đã lên sàn với giá {askedPrice:N0}đ.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy() => View();
    }
}
