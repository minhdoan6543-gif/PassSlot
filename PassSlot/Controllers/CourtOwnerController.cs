using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Models.ViewModels;
using PassSlot.Services;

namespace PassSlot.Controllers
{
    [Authorize(Roles = "Admin,CourtOwner")]
    public class CourtOwnerController : Controller
    {
        private readonly PassSlotDbContext _db;
        private readonly CourtScheduleService _scheduleService;
        private readonly DynamicPricingAndBoundaryService _pricingService;

        public CourtOwnerController(
            PassSlotDbContext db,
            CourtScheduleService scheduleService,
            DynamicPricingAndBoundaryService pricingService)
        {
            _db = db;
            _scheduleService = scheduleService;
            _pricingService = pricingService;
        }

        // ==========================================
        // HELPER FUNCTIONS CHO PHÂN QUYỀN VÀ CÁCH LY DỮ LIỆU
        // ==========================================

        private int? GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out int id) ? id : null;
        }

        private async Task<bool> ValidateVenueOwnershipAsync(int venueId)
        {
            if (User.IsInRole("Admin")) return true;

            int? currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue) return false;

            return await _db.Venues.AnyAsync(v => v.VenueId == venueId && v.OwnerUserId == currentUserId.Value);
        }

        private async Task<List<Venue>> GetAllowedVenuesAsync()
        {
            if (User.IsInRole("Admin"))
            {
                return await _db.Venues
                    .Include(v => v.PricingRules)
                    .OrderBy(v => v.VenueId)
                    .ToListAsync();
            }

            int? currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue) return new List<Venue>();

            return await _db.Venues
                .Include(v => v.PricingRules)
                .Where(v => v.OwnerUserId == currentUserId.Value)
                .OrderBy(v => v.VenueId)
                .ToListAsync();
        }

        // ==========================================
        // TAB 1: MA TRẬN LỊCH SÂN (US-01 / P1 & MOBILE 3-CỘT)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Index(int? venueId, DateTime? date, int? activeHour)
        {
            if (venueId.HasValue && !await ValidateVenueOwnershipAsync(venueId.Value))
            {
                return Forbid();
            }

            var matrixModel = await _scheduleService.GetScheduleMatrixAsync(
                venueId,
                date,
                GetCurrentUserId(),
                User.IsInRole("Admin"));

            matrixModel.ActiveHour = activeHour;
            return View(matrixModel);
        }

        // ==========================================
        // API TÍNH GIÁ NHANH (1h / 1.5h / 2h) & KIỂM TRA BIÊN 30P CHO BOTTOM SHEET Ô SÂN TRỐNG
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> QuickPrice(int venueId, DateTime date, int startHour, decimal durationHours = 1m)
        {
            if (!await ValidateVenueOwnershipAsync(venueId))
            {
                return Forbid();
            }

            decimal duration = Math.Clamp(durationHours, 0.5m, 4.0m);
            int durationMinutes = (int)Math.Round(duration * 60m);
            int hour = Math.Clamp(startHour, 5, 21);
            var startTime = new TimeSpan(hour, 0, 0);
            var endTime = startTime.Add(TimeSpan.FromMinutes(durationMinutes));
            if (endTime > TimeSpan.FromHours(23))
            {
                endTime = TimeSpan.FromHours(23);
            }

            var (totalPrice, ruleDesc) = await _scheduleService.ResolveSlotPriceAsync(
                venueId,
                date.Date,
                startTime,
                endTime,
                CourtSlotType.Casual);

            DateTime slotStartFull = date.Date + startTime;
            var boundary = _pricingService.ValidateCutoffBoundary(slotStartFull, DateTime.Now);

            var (oneHourPrice, _) = await _scheduleService.ResolveSlotPriceAsync(
                venueId,
                date.Date,
                startTime,
                startTime.Add(TimeSpan.FromHours(1)),
                CourtSlotType.Casual);

            decimal suggestedPass = Math.Max(10000m, Math.Round((oneHourPrice * 0.75m) / 1000m) * 1000m);
            decimal suggestedFloor = Math.Max(10000m, Math.Round((oneHourPrice * 0.55m) / 1000m) * 1000m);

            return Json(new
            {
                totalPrice,
                oneHourOriginalPrice = oneHourPrice,
                ruleDescription = ruleDesc,
                endTimeFormatted = $"{endTime:hh\\:mm}",
                suggestedPassPrice = suggestedPass,
                suggestedFloorPrice = suggestedFloor,
                canFlashPass = boundary.IsValid,
                boundaryMessage = boundary.Message
            });
        }

        // ==========================================
        // ĐẶT SÂN TẠI QUẦY SIÊU TỐC (1h / 1.5h / 2h) TỪ BOTTOM SHEET Ô SÂN TRỐNG
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCounterBooking(QuickCounterBookingRequest req)
        {
            if (!await ValidateVenueOwnershipAsync(req.VenueId))
            {
                return Forbid();
            }

            decimal duration = Math.Clamp(req.DurationHours, 0.5m, 4.0m);
            int durationMinutes = (int)Math.Round(duration * 60m);
            int startHour = Math.Clamp(req.StartHour, 5, 21);
            var startTime = new TimeSpan(startHour, 0, 0);
            var endTime = startTime.Add(TimeSpan.FromMinutes(durationMinutes));

            if (endTime > TimeSpan.FromHours(23))
            {
                TempData["ErrorMessage"] = "Thời lượng vượt quá giờ hoạt động trong ngày (tối đa 23:00).";
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            var slotStartFull = req.BookingDate.Date + startTime;
            var slotEndFull = req.BookingDate.Date + endTime;

            bool bookingOverlap = await _db.Bookings.AnyAsync(b =>
                b.VenueId == req.VenueId &&
                b.CourtNumber == req.CourtNumber &&
                b.BookingDate.Date == req.BookingDate.Date &&
                b.BookingStatus == "CONFIRMED" &&
                startTime < b.EndTime &&
                endTime > b.StartTime);

            bool listingOverlap = await _db.SlotListings.AnyAsync(s =>
                s.VenueId == req.VenueId &&
                s.CourtNumber == req.CourtNumber &&
                s.Status != SlotStatus.CANCELLED &&
                slotStartFull < s.SlotEndTime &&
                slotEndFull > s.SlotStartTime);

            if (bookingOverlap || listingOverlap)
            {
                TempData["ErrorMessage"] = $"{req.CourtNumber} khung {startTime:hh\\:mm} - {endTime:hh\\:mm} đã có lịch đặt hoặc đang rao Pass.";
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            var (resolvedPrice, _) = await _scheduleService.ResolveSlotPriceAsync(
                req.VenueId,
                req.BookingDate.Date,
                startTime,
                endTime,
                CourtSlotType.Casual);

            string customerName = string.IsNullOrWhiteSpace(req.CustomerName) ? "Khách vãng lai" : req.CustomerName.Trim();
            string customerPhone = string.IsNullOrWhiteSpace(req.CustomerPhone) ? "0900000000" : req.CustomerPhone.Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(customerPhone, @"^0\d{9,10}$"))
            {
                customerPhone = "0900000000";
            }

            var booking = new Booking
            {
                VenueId = req.VenueId,
                CourtNumber = req.CourtNumber.Trim(),
                BookingDate = req.BookingDate.Date,
                StartTime = startTime,
                EndTime = endTime,
                CustomerName = customerName,
                CustomerPhone = customerPhone,
                TotalPrice = resolvedPrice,
                BookingStatus = "CONFIRMED",
                CreatedAt = DateTime.Now
            };

            try
            {
                _db.Bookings.Add(booking);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đặt nhanh tại quầy thành công: {booking.CourtNumber} ({startTime:hh\\:mm} - {endTime:hh\\:mm}) • {booking.CustomerName} • {booking.TotalPrice:N0}đ.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] = "Ô sân này vừa được người khác đặt trước. Vui lòng tải lại lịch.";
            }

            return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
        }

        // ==========================================
        // XẢ SÂN TRỐNG GIỜ CHÓT LÊN SÀN PASSSLOT TỪ MODAL Ô SÂN TRỐNG
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FlashPassEmptySlot(FlashPassRequest req)
        {
            if (!await ValidateVenueOwnershipAsync(req.VenueId))
            {
                return Forbid();
            }

            int startHour = Math.Clamp(req.StartHour, 5, 21);

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Giá pass nhập vào không hợp lệ (từ 1.000đ đến 10.000.000đ).";
                TempData["ErrorMessage"] = firstError;
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            int duration = Math.Clamp(req.DurationHours, 1, 2);
            var startTime = new TimeSpan(startHour, 0, 0);
            var endTime = new TimeSpan(Math.Min(23, startHour + duration), 0, 0);
            var slotStartFull = req.BookingDate.Date + startTime;
            var slotEndFull = req.BookingDate.Date + endTime;

            // Kiểm tra tối thiểu 30 phút trước giờ chơi
            var boundary = _pricingService.ValidateCutoffBoundary(slotStartFull, DateTime.Now);
            if (!boundary.IsValid)
            {
                TempData["ErrorMessage"] = boundary.Message;
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            bool bookingOverlap = await _db.Bookings.AnyAsync(b =>
                b.VenueId == req.VenueId &&
                b.CourtNumber == req.CourtNumber &&
                b.BookingDate.Date == req.BookingDate.Date &&
                b.BookingStatus == "CONFIRMED" &&
                startTime < b.EndTime &&
                endTime > b.StartTime);

            bool listingOverlap = await _db.SlotListings.AnyAsync(s =>
                s.VenueId == req.VenueId &&
                s.CourtNumber == req.CourtNumber &&
                s.Status != SlotStatus.CANCELLED &&
                slotStartFull < s.SlotEndTime &&
                slotEndFull > s.SlotStartTime);

            if (bookingOverlap || listingOverlap)
            {
                TempData["ErrorMessage"] = $"Ô sân {req.CourtNumber} khung {startHour:D2}:00 không còn trống để đăng pass.";
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            var venue = await _db.Venues.FindAsync(req.VenueId);
            var (originalPrice, _) = await _scheduleService.ResolveSlotPriceAsync(
                req.VenueId,
                req.BookingDate.Date,
                startTime,
                endTime,
                CourtSlotType.Casual);

            if (req.DiscountedPrice < 1000m || req.DiscountedPrice > 10000000m)
            {
                TempData["ErrorMessage"] = "Giá pass phải từ 1.000đ đến 10.000.000đ.";
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            if (req.DiscountedPrice > originalPrice)
            {
                TempData["ErrorMessage"] = $"Giá pass ({req.DiscountedPrice:N0}đ) không được cao hơn giá gốc ({originalPrice:N0}đ).";
                return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
            }

            decimal askedPrice = req.DiscountedPrice;
            decimal floorPrice;
            if (req.FloorPrice.HasValue)
            {
                if (req.FloorPrice.Value < 1000m || req.FloorPrice.Value > 10000000m)
                {
                    TempData["ErrorMessage"] = "Giá sàn phải từ 1.000đ đến 10.000.000đ.";
                    return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
                }
                if (req.FloorPrice.Value > askedPrice)
                {
                    TempData["ErrorMessage"] = "Giá sàn không được cao hơn giá pass.";
                    return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
                }
                floorPrice = req.FloorPrice.Value;
            }
            else
            {
                floorPrice = Math.Max(1000m, Math.Min(askedPrice, Math.Round((askedPrice * 0.75m) / 1000m) * 1000m));
            }

            string qrToken = "PS-" + Guid.NewGuid().ToString("N")[..8].ToUpper();

            var listing = new SlotListing
            {
                VenueId = req.VenueId,
                BookingId = null,
                SellerUserId = venue?.VenueName ?? (User.FindFirst("FullName")?.Value ?? "Chủ sân"),
                CourtNumber = req.CourtNumber.Trim(),
                SlotStartTime = slotStartFull,
                SlotEndTime = slotEndFull,
                OriginalPrice = originalPrice,
                CurrentAskedPrice = askedPrice,
                FloorPrice = floorPrice,
                IsDynamicPricingEnabled = true,
                Status = SlotStatus.LISTED,
                CheckInQrToken = qrToken
            };

            try
            {
                _db.SlotListings.Add(listing);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã đăng pass {listing.CourtNumber} ({startHour:D2}:00) với giá ưu đãi {askedPrice:N0}đ.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] = "Ô sân này vừa thay đổi trạng thái. Vui lòng tải lại lịch.";
            }

            return RedirectToAction(nameof(Index), new { venueId = req.VenueId, date = req.BookingDate.ToString("yyyy-MM-dd"), activeHour = startHour });
        }

        // ==========================================
        // TAB 2: ĐẶT SÂN TẠI QUẦY & TỰ ĐỘNG ÁP GIÁ (US-02 / P1 & US-03 / P2)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> CounterBooking(int? venueId, string? courtNumber, DateTime? date, int? startHour)
        {
            if (venueId.HasValue && !await ValidateVenueOwnershipAsync(venueId.Value))
            {
                return Forbid();
            }

            var venues = await GetAllowedVenuesAsync();
            if (!venues.Any())
            {
                TempData["WarningMessage"] = "Bạn chưa được gán quản lý sân nào. Vui lòng liên hệ Admin để được cấp quyền sân.";
            }

            int selectedVenueId = venueId ?? venues.FirstOrDefault()?.VenueId ?? 0;
            var currentVenue = venues.FirstOrDefault(v => v.VenueId == selectedVenueId);

            int hour = (startHour.HasValue && startHour.Value >= 5 && startHour.Value <= 21) ? startHour.Value : 18;
            var bookingDate = (date ?? DateTime.Today).Date;
            var startTime = new TimeSpan(hour, 0, 0);
            var endTime = new TimeSpan(hour + 1, 0, 0);

            (decimal ResolvedPrice, string RuleDescription) autoPriceResult = selectedVenueId > 0
                ? await _scheduleService.ResolveSlotPriceAsync(
                    selectedVenueId,
                    bookingDate,
                    startTime,
                    endTime,
                    CourtSlotType.Casual)
                : (0m, "Chưa chọn sân");

            var model = new CounterBookingViewModel
            {
                VenueId = selectedVenueId,
                VenueName = currentVenue?.VenueName,
                CourtNumber = !string.IsNullOrEmpty(courtNumber) ? courtNumber : "Sân số 1",
                BookingDate = bookingDate,
                StartTime = startTime,
                EndTime = endTime,
                CustomerName = "Khách đặt quầy",
                CustomerPhone = "0988123456",
                TotalPrice = autoPriceResult.ResolvedPrice,
                PriceSourceDescription = autoPriceResult.RuleDescription
            };

            ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", selectedVenueId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CounterBooking(CounterBookingViewModel model)
        {
            if (!await ValidateVenueOwnershipAsync(model.VenueId))
            {
                return Forbid();
            }

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(nameof(model.EndTime), "Giờ kết thúc phải lớn hơn giờ bắt đầu.");
            }

            if (model.TotalPrice < 1000m || model.TotalPrice > 10000000m)
            {
                ModelState.AddModelError(nameof(model.TotalPrice), "Tổng tiền phải từ 1.000đ đến 10.000.000đ.");
            }

            bool isOverlapping = await _db.Bookings.AnyAsync(b =>
                b.VenueId == model.VenueId &&
                b.CourtNumber == model.CourtNumber &&
                b.BookingDate.Date == model.BookingDate.Date &&
                b.BookingStatus == "CONFIRMED" &&
                model.StartTime < b.EndTime &&
                model.EndTime > b.StartTime);

            if (isOverlapping)
            {
                ModelState.AddModelError("", $"Sân '{model.CourtNumber}' đã có khách đặt trong khung giờ này. Vui lòng chọn sân hoặc khung giờ khác.");
            }

            if (!ModelState.IsValid)
            {
                var venues = await GetAllowedVenuesAsync();
                ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", model.VenueId);
                return View(model);
            }

            var booking = new Booking
            {
                VenueId = model.VenueId,
                CourtNumber = model.CourtNumber,
                BookingDate = model.BookingDate.Date,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                CustomerName = model.CustomerName.Trim(),
                CustomerPhone = model.CustomerPhone.Trim(),
                TotalPrice = model.TotalPrice,
                BookingStatus = "CONFIRMED",
                CreatedAt = DateTime.Now
            };

            try
            {
                _db.Bookings.Add(booking);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đặt sân thành công tại quầy cho khách {booking.CustomerName} ({booking.CourtNumber}, khung giờ {booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm})!";
                return RedirectToAction(nameof(Index), new { venueId = booking.VenueId, date = booking.BookingDate.ToString("yyyy-MM-dd") });
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError("", "Khung giờ này vừa có người khác đặt trước. Vui lòng chọn khung giờ khác.");
                var venues = await GetAllowedVenuesAsync();
                ViewBag.Venues = new SelectList(venues, "VenueId", "VenueName", model.VenueId);
                return View(model);
            }
        }

        // ==========================================
        // TAB 3: SÀN PASSSLOT (US-03 / P2)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Market(int? venueId, string? q)
        {
            if (venueId.HasValue && !await ValidateVenueOwnershipAsync(venueId.Value))
            {
                return Forbid();
            }

            var venues = await GetAllowedVenuesAsync();
            var allowedVenueIds = venues.Select(v => v.VenueId).ToList();

            var query = _db.SlotListings.Where(s => allowedVenueIds.Contains(s.VenueId));
            if (venueId.HasValue)
            {
                query = query.Where(s => s.VenueId == venueId.Value);
            }

            var activeSlots = await query
                .OrderBy(s => s.SlotStartTime)
                .ToListAsync();

            var venueById = venues.ToDictionary(v => v.VenueId);
            var venueMap = venues.ToDictionary(v => v.VenueId, v => v.VenueName);
            var now = DateTime.Now;

            if (!string.IsNullOrWhiteSpace(q))
            {
                activeSlots = activeSlots.Where(s =>
                {
                    venueById.TryGetValue(s.VenueId, out var venueEntity);
                    return VietnameseTextHelper.MatchesSearch(
                        q,
                        venueEntity?.VenueName,
                        venueEntity?.Address,
                        venueEntity != null ? VietnameseTextHelper.GetSportKeywords(venueEntity.CategoryId) : string.Empty,
                        s.CourtNumber,
                        s.SellerUserId,
                        s.BuyerUserId,
                        s.CheckInQrToken);
                }).ToList();
            }

            var items = activeSlots.Select(s => new MarketListingItemViewModel
            {
                ListingId = s.ListingId,
                VenueId = s.VenueId,
                VenueName = venueMap.GetValueOrDefault(s.VenueId, $"Sân #{s.VenueId}"),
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
            }).ToList();

            var model = new PassSlotMarketViewModel
            {
                ActiveListings = items,
                AvailableVenues = venues,
                SelectedVenueId = venueId,
                SearchQuery = q
            };

            return View(model);
        }

        // Chuyển lịch đặt sang Sàn PassSlot
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferToPassSlot(int bookingId)
        {
            var booking = await _db.Bookings.FindAsync(bookingId);
            if (booking == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin đơn đặt sân.";
                return RedirectToAction(nameof(Index));
            }

            if (!await ValidateVenueOwnershipAsync(booking.VenueId))
            {
                return Forbid();
            }

            DateTime slotStart = booking.BookingDate.Date + booking.StartTime;
            DateTime slotEnd = booking.BookingDate.Date + booking.EndTime;

            var boundary = _pricingService.ValidateCutoffBoundary(slotStart, DateTime.Now);
            if (!boundary.IsValid)
            {
                TempData["ErrorMessage"] = boundary.Message;
                return RedirectToAction(nameof(Index), new { venueId = booking.VenueId, date = booking.BookingDate.ToString("yyyy-MM-dd") });
            }

            string qrToken = "PS-" + Guid.NewGuid().ToString("N")[..8].ToUpper();
            decimal originalPrice = booking.TotalPrice > 0 ? booking.TotalPrice : 100000;
            decimal currentAsked = Math.Round((originalPrice * 0.85m) / 1000m) * 1000m;
            decimal floorPrice = Math.Round((originalPrice * 0.55m) / 1000m) * 1000m;

            var listing = new SlotListing
            {
                VenueId = booking.VenueId,
                BookingId = booking.BookingId,
                SellerUserId = booking.CustomerName,
                CourtNumber = booking.CourtNumber,
                SlotStartTime = slotStart,
                SlotEndTime = slotEnd,
                OriginalPrice = originalPrice,
                CurrentAskedPrice = currentAsked,
                FloorPrice = floorPrice,
                IsDynamicPricingEnabled = true,
                Status = SlotStatus.LISTED,
                CheckInQrToken = qrToken
            };

            booking.BookingStatus = "PASSED";

            try
            {
                _db.SlotListings.Add(listing);
                await _db.SaveChangesAsync();

                booking.SlotListingId = listing.ListingId;
                await _db.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã chuyển suất đặt lên sàn PassSlot thành công! Mã check-in: {qrToken}.";
                return RedirectToAction(nameof(Market), new { venueId = booking.VenueId });
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ErrorMessage"] = "Đơn đặt này vừa thay đổi trạng thái. Vui lòng tải lại trang và thử lại.";
                return RedirectToAction(nameof(Index));
            }
        }

        // ==========================================
        // TAB 4: QUẦY CHECK-IN QR (US-04 / P2)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> CheckIn(string? qrToken)
        {
            var model = new QrCheckInViewModel { QrToken = qrToken };
            if (!string.IsNullOrWhiteSpace(qrToken))
            {
                await ProcessCheckInAsync(model);
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(QrCheckInViewModel model)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(model.QrToken))
            {
                return View(model);
            }

            await ProcessCheckInAsync(model);
            return View(model);
        }

        private async Task ProcessCheckInAsync(QrCheckInViewModel model)
        {
            model.HasResult = true;
            string cleanToken = model.QrToken!.Trim().ToUpper();
            model.QrToken = cleanToken;

            // 1. Kiểm tra mã Vé đặt sân trực tiếp (#BK-123 hoặc BK-000123)
            var bkMatch = System.Text.RegularExpressions.Regex.Match(cleanToken, @"^#?BK-0*(\d+)$");
            if (bkMatch.Success && int.TryParse(bkMatch.Groups[1].Value, out int parsedBookingId))
            {
                var booking = await _db.Bookings
                    .Include(b => b.Venue)
                    .FirstOrDefaultAsync(b => b.BookingId == parsedBookingId);

                if (booking == null)
                {
                    model.IsSuccess = false;
                    model.AlertType = "danger";
                    model.Message = $"Không tìm thấy vé đặt sân '{cleanToken}' trên hệ thống!";
                    return;
                }

                if (!await ValidateVenueOwnershipAsync(booking.VenueId))
                {
                    model.IsSuccess = false;
                    model.AlertType = "danger";
                    model.Message = "Từ chối xử lý: Vé đặt sân này không thuộc cơ sở do bạn quản lý!";
                    return;
                }

                model.IsDirectBooking = true;
                model.BookingId = booking.BookingId;
                model.VenueName = booking.Venue?.VenueName ?? $"Cụm sân #{booking.VenueId}";
                model.CourtNumber = booking.CourtNumber;
                model.SlotStartTime = booking.BookingDate.Date + booking.StartTime;
                model.SlotEndTime = booking.BookingDate.Date + booking.EndTime;
                model.BuyerName = booking.CustomerName;
                model.CustomerPhone = booking.CustomerPhone;
                model.DisbursedAmount = booking.TotalPrice;
                model.CheckedInAt = DateTime.Now;

                if (!string.Equals(booking.BookingStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase))
                {
                    model.IsSuccess = false;
                    model.AlertType = "warning";
                    model.Message = $"Vé #BK-{booking.BookingId} không còn ở trạng thái đã xác nhận nên chưa thể check-in.";
                    return;
                }

                model.IsSuccess = true;
                model.AlertType = "success";
                model.Message = $"Xác thực thành công Vé Đặt Sân #BK-{booking.BookingId}! Mời khách {booking.CustomerName} vào {booking.CourtNumber}.";
                return;
            }

            // 2. Kiểm tra mã QR Suất PassSlot (PS-XXXXXXXX)
            var slot = await _db.SlotListings.FirstOrDefaultAsync(s => s.CheckInQrToken == cleanToken);

            if (slot == null)
            {
                model.IsSuccess = false;
                model.AlertType = "danger";
                model.Message = $"Mã QR '{cleanToken}' không tồn tại trên hệ thống.";
                return;
            }

            if (!await ValidateVenueOwnershipAsync(slot.VenueId))
            {
                model.IsSuccess = false;
                model.AlertType = "danger";
                model.Message = "Không thể xử lý: Vé này không thuộc cơ sở do bạn quản lý.";
                return;
            }

            var venue = await _db.Venues.FindAsync(slot.VenueId);
            model.ListingId = slot.ListingId;
            model.VenueName = venue?.VenueName ?? $"Cụm sân #{slot.VenueId}";
            model.CourtNumber = slot.CourtNumber;
            model.SlotStartTime = slot.SlotStartTime;
            model.SlotEndTime = slot.SlotEndTime;
            model.SellerName = slot.SellerUserId;
            model.BuyerName = slot.BuyerUserId;
            model.PreviousStatus = slot.Status;
            model.RowVersion = slot.RowVersion;

            if (slot.Status == SlotStatus.CHECKED_IN || slot.Status == SlotStatus.COMPLETED)
            {
                model.IsSuccess = false;
                model.AlertType = "warning";
                model.Message = "Mã QR này đã được check-in trước đó và không thể sử dụng lại.";
                model.CurrentStatus = slot.Status;
                return;
            }

            if (slot.Status != SlotStatus.ESCROW_PAID)
            {
                model.IsSuccess = false;
                model.AlertType = "danger";
                model.Message = "Suất chơi này chưa được thanh toán giữ chỗ nên chưa thể check-in.";
                model.CurrentStatus = slot.Status;
                return;
            }

            slot.Status = SlotStatus.CHECKED_IN;
            model.DisbursedAmount = slot.CurrentAskedPrice;

            try
            {
                await _db.SaveChangesAsync();

                model.IsSuccess = true;
                model.AlertType = "success";
                model.CurrentStatus = SlotStatus.CHECKED_IN;
                model.CheckedInAt = DateTime.Now;
                model.Message = $"Check-in thành công! Đã xác nhận khách vào sân và ghi nhận {model.DisbursedAmount:N0}đ vào doanh thu sân.";
            }
            catch (DbUpdateConcurrencyException)
            {
                model.IsSuccess = false;
                model.AlertType = "danger";
                model.Message = "Mã QR này vừa được xác nhận ở một quầy khác.";
            }
        }

        // ==========================================
        // TAB 5: QUẢN LÝ SÂN & BẢNG GIÁ (002-FEATURE & RBAC)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Venues(string? q)
        {
            var venues = await GetAllowedVenuesAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                venues = venues.Where(v => VietnameseTextHelper.MatchesSearch(
                    q,
                    v.VenueName,
                    v.Address,
                    v.ManagerName,
                    VietnameseTextHelper.GetSportKeywords(v.CategoryId))).ToList();
            }

            ViewBag.SearchQuery = q;

            var viewModels = venues.Select(v => new VenueItemViewModel
            {
                VenueId = v.VenueId,
                VenueName = v.VenueName,
                Address = v.Address,
                ContactPhone = v.ContactPhone,
                ManagerName = v.ManagerName,
                TotalUnits = v.TotalUnits,
                PricingSummary = v.PricingSummary,
                PromoNotes = v.PromoNotes,
                PricingRulesCount = v.PricingRules?.Count ?? 0
            }).ToList();

            return View(viewModels);
        }

        [HttpGet]
        public IActionResult CreateVenue()
        {
            var model = new VenueEditViewModel
            {
                TotalUnits = 4,
                IsVerifiedPartner = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVenue(VenueEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var venue = new Venue
            {
                VenueName = model.VenueName.Trim(),
                Address = model.Address.Trim(),
                ContactPhone = model.ContactPhone.Trim(),
                ManagerName = model.ManagerName?.Trim(),
                TotalUnits = model.TotalUnits,
                PromoNotes = model.PromoNotes?.Trim(),
                PricingSummary = model.PricingSummary?.Trim(),
                IsVerifiedPartner = true,
                OwnerUserId = GetCurrentUserId() // Gán sân mới cho tài khoản chủ sân đang đăng nhập
            };

            _db.Venues.Add(venue);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã tạo thành công cơ sở '{venue.VenueName}'! Vui lòng thiết lập bảng giá theo khung giờ.";
            return RedirectToAction(nameof(EditVenue), new { id = venue.VenueId });
        }

        [HttpGet]
        public async Task<IActionResult> EditVenue(int id)
        {
            if (!await ValidateVenueOwnershipAsync(id))
            {
                return Forbid();
            }

            var venue = await _db.Venues
                .Include(v => v.PricingRules)
                .FirstOrDefaultAsync(v => v.VenueId == id);

            if (venue == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy cơ sở sân yêu cầu.";
                return RedirectToAction(nameof(Venues));
            }

            var model = new VenueEditViewModel
            {
                VenueId = venue.VenueId,
                VenueName = venue.VenueName,
                Address = venue.Address,
                ContactPhone = venue.ContactPhone,
                ManagerName = venue.ManagerName,
                TotalUnits = venue.TotalUnits,
                PricingSummary = venue.PricingSummary,
                PromoNotes = venue.PromoNotes,
                IsVerifiedPartner = venue.IsVerifiedPartner,
                PricingRules = venue.PricingRules.OrderBy(r => r.StartTime).ToList(),
                NewRule = new PricingRuleFormViewModel
                {
                    VenueId = venue.VenueId,
                    StartTime = new TimeSpan(17, 0, 0),
                    EndTime = new TimeSpan(20, 0, 0),
                    PricePerHour = 100000
                }
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVenue(VenueEditViewModel model)
        {
            if (!await ValidateVenueOwnershipAsync(model.VenueId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                var venueDb = await _db.Venues
                    .Include(v => v.PricingRules)
                    .FirstOrDefaultAsync(v => v.VenueId == model.VenueId);
                model.PricingRules = venueDb?.PricingRules.OrderBy(r => r.StartTime).ToList() ?? new();
                return View(model);
            }

            var venue = await _db.Venues.FindAsync(model.VenueId);
            if (venue == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy cơ sở sân cần sửa.";
                return RedirectToAction(nameof(Venues));
            }

            venue.VenueName = model.VenueName.Trim();
            venue.Address = model.Address.Trim();
            venue.ContactPhone = model.ContactPhone.Trim();
            venue.ManagerName = model.ManagerName?.Trim();
            venue.TotalUnits = model.TotalUnits;
            venue.PromoNotes = model.PromoNotes?.Trim();
            venue.PricingSummary = model.PricingSummary?.Trim();

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Cập nhật thông tin cụm sân '{venue.VenueName}' thành công!";
            return RedirectToAction(nameof(EditVenue), new { id = venue.VenueId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPricingRule(PricingRuleFormViewModel newRule)
        {
            if (!await ValidateVenueOwnershipAsync(newRule.VenueId))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Giá thuê mỗi giờ không hợp lệ (từ 1.000đ đến 10.000.000đ).";
                TempData["ErrorMessage"] = firstError;
                return RedirectToAction(nameof(EditVenue), new { id = newRule.VenueId });
            }

            if (newRule.EndTime <= newRule.StartTime)
            {
                TempData["ErrorMessage"] = "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
                return RedirectToAction(nameof(EditVenue), new { id = newRule.VenueId });
            }

            if (newRule.PricePerHour < 1000m || newRule.PricePerHour > 10000000m)
            {
                TempData["ErrorMessage"] = "Giá thuê sân mỗi giờ phải từ 1.000đ đến 10.000.000đ.";
                return RedirectToAction(nameof(EditVenue), new { id = newRule.VenueId });
            }

            var rule = new VenuePricingRule
            {
                VenueId = newRule.VenueId,
                StartTime = newRule.StartTime,
                EndTime = newRule.EndTime,
                DayType = newRule.DayType,
                SlotType = newRule.SlotType,
                PricePerHour = newRule.PricePerHour,
                IsActive = true
            };

            _db.VenuePricingRules.Add(rule);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã thêm khung giờ định giá {rule.TimeWindowFormatted} ({rule.PricePerHour:N0}đ/giờ) thành công!";
            return RedirectToAction(nameof(EditVenue), new { id = newRule.VenueId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePricingRule(int ruleId, int venueId)
        {
            if (!await ValidateVenueOwnershipAsync(venueId))
            {
                return Forbid();
            }

            var rule = await _db.VenuePricingRules.FindAsync(ruleId);
            if (rule != null)
            {
                _db.VenuePricingRules.Remove(rule);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa khung giờ định giá thành công.";
            }
            return RedirectToAction(nameof(EditVenue), new { id = venueId });
        }

        // ==========================================
        // TAB 6: DOANH THU SÂN CỦA TÔI (US-03 / P2)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Revenue(int? venueId, DateTime? date, int? month, int? year)
        {
            if (venueId.HasValue && !await ValidateVenueOwnershipAsync(venueId.Value))
            {
                return Forbid();
            }

            var revenueModel = await _scheduleService.GetCourtOwnerRevenueAsync(
                venueId,
                date,
                month,
                year,
                GetCurrentUserId(),
                User.IsInRole("Admin"));

            return View(revenueModel);
        }
    }
}
