using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Services;

namespace PassSlot.Controllers
{
    [ApiController]
    [Route("api/slots")]
    public class SlotBookingController : ControllerBase
    {
        private readonly PassSlotDbContext _db;
        private readonly DynamicPricingAndBoundaryService _pricingService;

        public SlotBookingController(PassSlotDbContext db, DynamicPricingAndBoundaryService pricingService)
        {
            _db = db;
            _pricingService = pricingService;
        }

        /// <summary>
        /// Giữ chỗ suất chơi đang pass
        /// </summary>
        [HttpPost("{listingId}/lock")]
        public async Task<IActionResult> LockSlotForPurchase(int listingId, [FromQuery] string buyerId)
        {
            if (string.IsNullOrWhiteSpace(buyerId))
            {
                return BadRequest(new { message = "Vui lòng nhập tên người nhận sân." });
            }

            var slot = await _db.SlotListings.FirstOrDefaultAsync(x => x.ListingId == listingId);
            if (slot == null) return NotFound(new { message = "Không tìm thấy suất chơi này." });

            if (slot.Status != SlotStatus.LISTED)
            {
                return Conflict(new { message = "Suất chơi này đã có người giữ chỗ hoặc không còn mở bán." });
            }

            var boundaryCheck = _pricingService.ValidateCutoffBoundary(slot.SlotStartTime, DateTime.Now);
            if (!boundaryCheck.IsValid)
            {
                return BadRequest(new { message = boundaryCheck.Message });
            }

            slot.Status = SlotStatus.LOCKED;
            slot.BuyerUserId = buyerId.Trim();
            slot.LockExpiresAt = DateTime.Now.AddMinutes(5);
            slot.CurrentAskedPrice = _pricingService.CalculateLivePrice(slot, DateTime.Now);

            try
            {
                await _db.SaveChangesAsync();
                return Ok(new
                {
                    success = true,
                    message = "Giữ chỗ thành công trong 5 phút. Vui lòng hoàn tất thanh toán giữ chỗ.",
                    listingId = slot.ListingId,
                    lockedPrice = slot.CurrentAskedPrice,
                    lockExpiresAt = slot.LockExpiresAt
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    message = "Rất tiếc! Suất này vừa được người chơi khác giữ chỗ trước."
                });
            }
        }

        /// <summary>
        /// Xác nhận check-in QR tại quầy chủ sân
        /// </summary>
        [HttpPost("checkin-qr")]
        public async Task<IActionResult> CheckInQr([FromBody] QrTokenRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.QrToken))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập hoặc quét mã QR check-in." });
            }

            string cleanCode = request.QrToken.Trim().ToUpper();
            var slot = await _db.SlotListings.FirstOrDefaultAsync(s => s.CheckInQrToken == cleanCode);

            if (slot == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy mã QR này trên hệ thống." });
            }

            if (slot.Status == SlotStatus.CHECKED_IN || slot.Status == SlotStatus.COMPLETED)
            {
                return BadRequest(new { success = false, message = "Mã QR này đã được check-in trước đó." });
            }

            if (slot.Status != SlotStatus.ESCROW_PAID)
            {
                return BadRequest(new { success = false, message = "Suất chơi này chưa được thanh toán giữ chỗ nên chưa thể check-in." });
            }

            var venue = await _db.Venues.FindAsync(slot.VenueId);
            slot.Status = SlotStatus.CHECKED_IN;

            try
            {
                await _db.SaveChangesAsync();
                return Ok(new
                {
                    success = true,
                    message = "Check-in thành công! Đã xác nhận khách vào sân và ghi nhận doanh thu cho chủ sân.",
                    data = new
                    {
                        listingId = slot.ListingId,
                        venueName = venue?.VenueName ?? $"Cụm sân #{slot.VenueId}",
                        courtNumber = slot.CourtNumber,
                        slotTime = $"{slot.SlotStartTime:HH:mm} - {slot.SlotEndTime:HH:mm} {slot.SlotStartTime:dd/MM/yyyy}",
                        buyerUserId = slot.BuyerUserId,
                        disbursedAmount = slot.CurrentAskedPrice,
                        status = slot.Status.ToString()
                    }
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { message = "Mã QR này vừa được xác nhận ở một quầy khác." });
            }
        }
    }

    public class QrTokenRequest
    {
        public string? QrToken { get; set; }
    }
}
