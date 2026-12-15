using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Models.ViewModels;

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
        // 1. QUẢN TRỊ DANH SÁCH SÂN & GÁN CHỦ SÂN (US-04)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Venues()
        {
            var venues = await _db.Venues
                .Include(v => v.Owner)
                .Include(v => v.PricingRules)
                .OrderBy(v => v.VenueId)
                .ToListAsync();

            var courtOwners = await _db.Users
                .Where(u => u.Role == "CourtOwner" || u.Role == "Admin")
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var bookingCounts = await _db.Bookings
                .GroupBy(b => b.VenueId)
                .Select(g => new { VenueId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.VenueId, x => x.Count);

            var venueItems = venues.Select(v => new AdminVenueItemViewModel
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

            // Tổng hợp số liệu tài chính toàn hệ thống
            decimal totalCounterRev = await _db.Bookings.Where(b => b.BookingStatus == "CONFIRMED").SumAsync(b => b.TotalPrice);
            decimal totalPassRev = await _db.SlotListings.Where(s => s.Status == SlotStatus.COMPLETED).SumAsync(s => s.CurrentAskedPrice);

            var vm = new AdminVenueManageViewModel
            {
                Venues = venueItems,
                AvailableCourtOwners = courtOwners,
                TotalSystemBookings = await _db.Bookings.CountAsync(),
                TotalSystemResaleSlots = await _db.SlotListings.CountAsync(),
                TotalSystemRevenue = totalCounterRev + totalPassRev,
                TotalCommissionRevenue = totalPassRev * 0.05m // 5% phí nền tảng từ sàn PassSlot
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
                TempData["SuccessMessage"] = $"Đã gán thành công sân '{venue.VenueName}' cho Chủ sân: {owner.FullName} (@{owner.Username}).";
            }
            else
            {
                venue.OwnerUserId = null;
                TempData["SuccessMessage"] = $"Đã hủy gán chủ sân cho sân '{venue.VenueName}' (Trở về trạng thái chưa phân công).";
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Venues));
        }
    }
}
