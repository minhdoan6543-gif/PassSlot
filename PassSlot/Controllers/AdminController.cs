using System.Collections.Generic;
using System.Linq;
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
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly PassSlotDbContext _db;

        public AdminController(PassSlotDbContext db)
        {
            _db = db;
        }

        // ==========================================
        // 1. QUẢN TRỊ DANH SÁCH SÂN & GÁN CHỦ SÂN
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Venues(string? q)
        {
            var venues = await _db.Venues
                .Include(v => v.Owner)
                .Include(v => v.PricingRules)
                .OrderBy(v => v.VenueId)
                .ToListAsync();

            var filteredVenues = string.IsNullOrWhiteSpace(q)
                ? venues
                : venues.Where(v => VietnameseTextHelper.MatchesSearch(
                    q,
                    v.VenueName,
                    v.Address,
                    v.Owner?.FullName,
                    v.Owner?.Username,
                    VietnameseTextHelper.GetSportKeywords(v.CategoryId))).ToList();

            var courtOwners = await _db.Users
                .Where(u => u.Role == "CourtOwner" || u.Role == "Admin")
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var bookingCounts = await _db.Bookings
                .GroupBy(b => b.VenueId)
                .Select(g => new { VenueId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.VenueId, x => x.Count);

            var venueItems = filteredVenues.Select(v => new AdminVenueItemViewModel
            {
                VenueId = v.VenueId,
                VenueName = v.VenueName,
                Address = v.Address,
                ContactPhone = v.ContactPhone,
                TotalUnits = v.TotalUnits,
                OwnerUserId = v.OwnerUserId,
                OwnerName = v.Owner?.FullName ?? "Chưa phân công",
                OwnerUsername = v.Owner?.Username,
                PricingRulesCount = v.PricingRules?.Count ?? 0,
                BookingsCount = bookingCounts.GetValueOrDefault(v.VenueId, 0)
            }).ToList();

            decimal totalCounterRev = await _db.Bookings.Where(b => b.BookingStatus == "CONFIRMED").SumAsync(b => b.TotalPrice);
            decimal totalPassRev = await _db.SlotListings
                .Where(s => s.Status == SlotStatus.CHECKED_IN || s.Status == SlotStatus.COMPLETED)
                .SumAsync(s => s.CurrentAskedPrice);

            var vm = new AdminVenueManageViewModel
            {
                SearchQuery = q,
                Venues = venueItems,
                AvailableCourtOwners = courtOwners,
                TotalSystemBookings = await _db.Bookings.CountAsync(),
                TotalSystemResaleSlots = await _db.SlotListings.CountAsync(),
                TotalSystemRevenue = totalCounterRev + totalPassRev,
                TotalCommissionRevenue = totalPassRev * 0.05m
            };

            return View(vm);
        }

        // ==========================================
        // 2. GÁN / ĐỔI CHỦ SÂN CHO SÂN BẤT KỲ
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignOwner(int venueId, int? ownerUserId)
        {
            var venue = await _db.Venues.FindAsync(venueId);
            if (venue == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy cơ sở sân yêu cầu.";
                return RedirectToAction(nameof(Venues));
            }

            if (ownerUserId.HasValue)
            {
                var owner = await _db.Users.FindAsync(ownerUserId.Value);
                if (owner == null)
                {
                    TempData["ErrorMessage"] = "Tài khoản chủ sân không tồn tại.";
                    return RedirectToAction(nameof(Venues));
                }

                venue.OwnerUserId = owner.UserId;
                TempData["SuccessMessage"] = $"Đã gán sân '{venue.VenueName}' cho chủ sân {owner.FullName}.";
            }
            else
            {
                venue.OwnerUserId = null;
                TempData["SuccessMessage"] = $"Đã gỡ chủ sân khỏi '{venue.VenueName}'.";
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Venues));
        }
    }
}
