using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Models.ViewModels;
using PassSlot.Services;

namespace PassSlot.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly PassSlotDbContext _db;
        private readonly CourtScheduleService _scheduleService;
        private readonly DynamicPricingAndBoundaryService _pricingService;

        public BookingController(
            PassSlotDbContext db,
            CourtScheduleService scheduleService,
            DynamicPricingAndBoundaryService pricingService)
        {
            _db = db;
            _scheduleService = scheduleService;
            _pricingService = pricingService;
        }

        // ==========================================
        // 1. XEM DANH SÁCH LỊCH ĐÃ ĐẶT DẠNG VÉ ĐIỆN TỬ (2 TAB: SẮP TỚI & LỊCH SỬ)
        // ==========================================
        public async Task<IActionResult> Index()
        {
            var query = _db.Bookings.Include(b => b.Venue).AsQueryable();

            if (User.IsInRole("Player"))
            {
                var username = User.Identity?.Name ?? "";
                var fullName = User.FindFirst("FullName")?.Value ?? username;

                query = query.Where(b => b.CustomerName == fullName || b.CustomerName == username);
            }
            else if (User.IsInRole("CourtOwner"))
            {
                var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(idClaim, out int ownerId))
                {
                    var ownedVenueIds = await _db.Venues
                        .Where(v => v.OwnerUserId == ownerId)
                        .Select(v => v.VenueId)
                        .ToListAsync();

                    query = query.Where(b => ownedVenueIds.Contains(b.VenueId));
                }
            }

            var bookings = await query
                .OrderByDescending(b => b.BookingDate)
                .ThenByDescending(b => b.StartTime)
                .ToListAsync();

            var linkedListingIds = bookings
                .Where(b => b.SlotListingId.HasValue)
                .Select(b => b.SlotListingId!.Value)
                .Distinct()
                .ToList();

            var listingQrMap = linkedListingIds.Any()
                ? await _db.SlotListings
                    .Where(s => linkedListingIds.Contains(s.ListingId))
                    .ToDictionaryAsync(s => s.ListingId, s => s.CheckInQrToken ?? "")
                : new System.Collections.Generic.Dictionary<int, string>();

            var now = DateTime.Now;
            var vm = new PlayerBookingHistoryViewModel();

            foreach (var b in bookings)
            {
                DateTime startFull = b.BookingDate.Date + b.StartTime;
                DateTime endFull = b.BookingDate.Date + b.EndTime;
                bool isConfirmed = string.Equals(b.BookingStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase);
                bool isPassed = string.Equals(b.BookingStatus, "PASSED", StringComparison.OrdinalIgnoreCase);
                bool isUpcoming = isConfirmed && endFull > now;
                bool canPass = isUpcoming && _pricingService.ValidateCutoffBoundary(startFull, now).IsValid;

                string venueName = b.Venue?.VenueName ?? $"Cụm sân #{b.VenueId}";
                string venueAddress = b.Venue?.Address ?? "Thái Nguyên";
                string mapsQuery = Uri.EscapeDataString($"{venueName}, {venueAddress}");
                string mapsUrl = $"https://www.google.com/maps/search/?api=1&query={mapsQuery}";

                string qrValue = (b.SlotListingId.HasValue &&
                                  listingQrMap.TryGetValue(b.SlotListingId.Value, out var token) &&
                                  !string.IsNullOrWhiteSpace(token))
                    ? token
                    : $"BK-{b.BookingId:D6}";

                string statusLabel;
                string statusCss;
                if (isPassed)
                {
                    statusLabel = "Đã Pass";
                    statusCss = "bg-warning-subtle text-dark border border-warning-subtle";
                }
                else if (isUpcoming)
                {
                    statusLabel = "Sắp tới";
                    statusCss = "bg-success-subtle text-success border border-success-subtle";
                }
                else if (isConfirmed)
                {
                    statusLabel = "Hoàn thành";
                    statusCss = "bg-secondary-subtle text-secondary";
                }
                else
                {
                    statusLabel = b.BookingStatus;
                    statusCss = "bg-secondary-subtle text-secondary";
                }

                var ticket = new PlayerBookingTicketViewModel
                {
                    BookingId = b.BookingId,
                    QrCodeValue = qrValue,
                    VenueId = b.VenueId,
                    VenueName = venueName,
                    VenueAddress = venueAddress,
                    GoogleMapsUrl = mapsUrl,
                    CourtNumber = b.CourtNumber,
                    BookingDate = b.BookingDate,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    CustomerName = b.CustomerName,
                    CustomerPhone = b.CustomerPhone,
                    TotalPrice = b.TotalPrice,
                    BookingStatus = b.BookingStatus,
                    IsUpcoming = isUpcoming,
                    CanPassNow = canPass,
                    StatusBadgeLabel = statusLabel,
                    StatusBadgeCss = statusCss
                };

                if (isUpcoming)
                    vm.UpcomingTickets.Add(ticket);
                else
                    vm.HistoryTickets.Add(ticket);
            }

            vm.UpcomingTickets = vm.UpcomingTickets
                .OrderBy(t => t.BookingDate)
                .ThenBy(t => t.StartTime)
                .ToList();

            return View(vm);
        }

        // ==========================================
        // 2. API TRA CỨU KHUNG GIỜ & SÂN CON TRỐNG (ĐẶT SÂN 3 CHẠM)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> GetAvailability(int venueId, DateTime date)
        {
            var hours = await _scheduleService.GetVenueAvailabilityByDateAsync(venueId, date);
            return Json(new
            {
                venueId,
                date = date.ToString("yyyy-MM-dd"),
                hours = hours.Select(h => new
                {
                    hour = h.Hour,
                    label = h.Label,
                    pricePerHour = h.PricePerHour,
                    priceRuleDescription = h.PriceRuleDescription,
                    isPastOrCutoff = h.IsPastOrCutoff,
                    disabledReason = h.DisabledReason,
                    availableCourts = h.AvailableCourts
                })
            });
        }
    
        // ==========================================
        // 3. FORM ĐẶT SÂN 3 CHẠM
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Create(int? venueId, DateTime? date)
        {
            PassSlotDbContext.SeedThaiNguyenVenues(_db);
            var venues = await _db.Venues.OrderBy(v => v.VenueId).ToListAsync();
            var selectedVenue = venues.FirstOrDefault(v => v.VenueId == venueId) ?? venues.FirstOrDefault();
            int targetVenueId = selectedVenue?.VenueId ?? 1;
            var targetDate = (date ?? DateTime.Today).Date;
            if (targetDate < DateTime.Today) targetDate = DateTime.Today;

            var username = User.Identity?.Name;
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

            var initialHours = await _scheduleService.GetVenueAvailabilityByDateAsync(targetVenueId, targetDate);
            var firstAvailableHour = initialHours.FirstOrDefault(h => !h.IsPastOrCutoff && h.AvailableCourts.Any());

            var vm = new QuickBookingViewModel
            {
                VenueId = targetVenueId,
                VenueName = selectedVenue?.VenueName ?? "Cụm sân thể thao",
                VenueAddress = selectedVenue?.Address ?? "",
                SelectedDate = targetDate,
                SelectedHour = firstAvailableHour?.Hour,
                DurationHours = 1,
                SelectedCourtNumber = firstAvailableHour?.AvailableCourts.FirstOrDefault() ?? "",
                CustomerName = user?.FullName ?? User.FindFirst("FullName")?.Value ?? "Người chơi",
                CustomerPhone = !string.IsNullOrWhiteSpace(user?.Phone) ? user.Phone : "0988123456",
                TotalPrice = firstAvailableHour?.PricePerHour ?? 80000m,
                AvailableVenues = venues,
                InitialHours = initialHours
            };

            return View(vm);
        }

        // ==========================================
        // 4. LƯU ĐƠN ĐẶT SÂN (KIỂM TRA BIÊN 30P & TÍNH GIÁ TỰ ĐỘNG)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(QuickBookingViewModel model)
        {
            var venues = await _db.Venues.OrderBy(v => v.VenueId).ToListAsync();
            var selectedVenue = venues.FirstOrDefault(v => v.VenueId == model.VenueId);

            if (selectedVenue == null)
            {
                ModelState.AddModelError(nameof(model.VenueId), "Không tìm thấy cơ sở sân được chọn.");
            }

            if (!model.SelectedHour.HasValue || model.SelectedHour.Value < 5 || model.SelectedHour.Value > 21)
            {
                ModelState.AddModelError(nameof(model.SelectedHour), "Vui lòng chạm chọn một khung giờ còn trống.");
            }

            if (string.IsNullOrWhiteSpace(model.SelectedCourtNumber))
            {
                ModelState.AddModelError(nameof(model.SelectedCourtNumber), "Vui lòng chọn một sân con còn trống.");
            }

            int duration = Math.Clamp(model.DurationHours, 1, 4);
            TimeSpan startTime = TimeSpan.FromHours(model.SelectedHour ?? 18);
            TimeSpan endTime = startTime.Add(TimeSpan.FromHours(duration));
            DateTime slotStartFull = model.SelectedDate.Date + startTime;

            // Boundary Value Check (>= 30 phút trước giờ G)
            var boundary = _pricingService.ValidateCutoffBoundary(slotStartFull, DateTime.Now);
            if (!boundary.IsValid)
            {
                ModelState.AddModelError("", boundary.Message);
            }

            // Overlap check against CONFIRMED bookings
            bool isBookingOverlap = await _db.Bookings.AnyAsync(b =>
                b.VenueId == model.VenueId &&
                b.CourtNumber == model.SelectedCourtNumber &&
                b.BookingDate.Date == model.SelectedDate.Date &&
                b.BookingStatus == "CONFIRMED" &&
                startTime < b.EndTime &&
                endTime > b.StartTime);

            // Overlap check against active SlotListings
            DateTime slotEndFull = model.SelectedDate.Date + endTime;
            bool isListingOverlap = await _db.SlotListings.AnyAsync(s =>
                s.VenueId == model.VenueId &&
                s.CourtNumber == model.SelectedCourtNumber &&
                s.Status != SlotStatus.CANCELLED &&
                slotStartFull < s.SlotEndTime &&
                slotEndFull > s.SlotStartTime);

            if (isBookingOverlap || isListingOverlap)
            {
                ModelState.AddModelError("", $"{model.SelectedCourtNumber} khung {startTime:hh\\:mm} - {endTime:hh\\:mm} vừa có người khác đặt. Vui lòng chọn sân hoặc khung giờ khác.");
            }

            if (!ModelState.IsValid)
            {
                model.AvailableVenues = venues;
                model.VenueName = selectedVenue?.VenueName ?? "";
                model.VenueAddress = selectedVenue?.Address ?? "";
                model.InitialHours = await _scheduleService.GetVenueAvailabilityByDateAsync(model.VenueId, model.SelectedDate);
                return View(model);
            }

            // Server-side authoritative pricing from VenuePricingRules
            var (resolvedPrice, _) = await _scheduleService.ResolveSlotPriceAsync(
                model.VenueId,
                model.SelectedDate.Date,
                startTime,
                endTime,
                CourtSlotType.Casual);

            string customerName = model.CustomerName.Trim();
            if (User.IsInRole("Player"))
            {
                var fullNameClaim = User.FindFirst("FullName")?.Value;
                if (!string.IsNullOrWhiteSpace(fullNameClaim))
                {
                    customerName = fullNameClaim;
                }
            }

            var booking = new Booking
            {
                VenueId = model.VenueId,
                CustomerName = customerName,
                CustomerPhone = model.CustomerPhone.Trim(),
                CourtNumber = model.SelectedCourtNumber.Trim(),
                BookingDate = model.SelectedDate.Date,
                StartTime = startTime,
                EndTime = endTime,
                TotalPrice = resolvedPrice,
                BookingStatus = "CONFIRMED",
                CreatedAt = DateTime.Now
            };

            try
            {
                _db.Bookings.Add(booking);
                await _db.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đặt sân thành công! {selectedVenue!.VenueName} • {booking.CourtNumber} ({booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}) • {booking.TotalPrice:N0}đ.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError("", "Xung đột dữ liệu đồng thời: Sân này vừa được đặt bởi người chơi khác. Vui lòng chọn lại.");
                model.AvailableVenues = venues;
                model.VenueName = selectedVenue?.VenueName ?? "";
                model.VenueAddress = selectedVenue?.Address ?? "";
                model.InitialHours = await _scheduleService.GetVenueAvailabilityByDateAsync(model.VenueId, model.SelectedDate);
                return View(model);
            }
        }
    }
}
