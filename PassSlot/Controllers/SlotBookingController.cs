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
        /// API Giữ chỗ (Lock) có chống Race Condition bằng RowVersion (Optimistic Concurrency)
        /// </summary>
        [HttpPost("{listingId}/lock")]
        public async Task<IActionResult> LockSlotForPurchase(int listingId, [FromQuery] string buyerId)
        {
            var slot = await _db.SlotListings.FirstOrDefaultAsync(x => x.ListingId == listingId);
            if (slot == null) return NotFound(new { message = "Không tìm thấy suất nhượng." });

            // 1. Kiểm tra State Transition hợp lệ: Chỉ được chuyển từ LISTED -> LOCKED
            if (slot.Status != SlotStatus.LISTED)
            {
                return Conflict(new { message = $"Slot đang ở trạng thái {slot.Status}, không thể giữ chỗ." });
            }

            // 2. Kiểm tra Boundary Value (>= 30 phút trước giờ G)
            var boundaryCheck = _pricingService.ValidateCutoffBoundary(slot.SlotStartTime, DateTime.Now);
            if (!boundaryCheck.IsValid)
            {
                return BadRequest(new { error = "BOUNDARY_VIOLATION", message = boundaryCheck.Message });
            }

            // 3. Cập nhật trạng thái sang LOCKED
            slot.Status = SlotStatus.LOCKED;
            slot.BuyerUserId = buyerId;
            slot.LockExpiresAt = DateTime.Now.AddMinutes(5);
            slot.CurrentAskedPrice = _pricingService.CalculateLivePrice(slot, DateTime.Now);

            try
            {
                await _db.SaveChangesAsync();
                return Ok(new
                {
                    success = true,
                    message = "Giữ chỗ thành công trong 5 phút. Vui lòng thanh toán vào ví Escrow.",
                    listingId = slot.ListingId,
                    lockedPrice = slot.CurrentAskedPrice,
                    lockExpiresAt = slot.LockExpiresAt
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    error = "CONCURRENCY_CONFLICT",
                    message = "Rất tiếc! Một người chơi khác vừa bấm mua nhanh hơn bạn vài mili-giây."
                });
            }
        }

        /// <summary>
        /// API Check-in QR & Giải ngân Escrow (Quầy Chủ Sân)
        /// </summary>
        [HttpPost("checkin-qr")]
        public async Task<IActionResult> CheckInQr([FromBody] QrTokenRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.QrToken))
            {
                return BadRequest(new { success = false, message = "Vui lòng truyền mã QR token." });
            }

            string cleanToken = request.QrToken.Trim().ToUpper();
            var slot = await _db.SlotListings.FirstOrDefaultAsync(s => s.CheckInQrToken == cleanToken);

            if (slot == null)
            {
                return NotFound(new { success = false, error = "TOKEN_NOT_FOUND", message = "Không tìm thấy mã QR này trên hệ thống PassSlot." });
            }

            if (slot.Status == SlotStatus.CHECKED_IN || slot.Status == SlotStatus.COMPLETED)
            {
                return BadRequest(new { success = false, error = "ALREADY_CHECKED_IN", message = "Mã QR này đã được check-in trước đó." });
            }

            if (slot.Status != SlotStatus.ESCROW_PAID)
            {
                return BadRequest(new { success = false, error = "INVALID_STATUS", message = $"Suất nhượng đang ở trạng thái {slot.Status}, chưa được thanh toán ký quỹ Escrow." });
            }

            var venue = await _db.Venues.FindAsync(slot.VenueId);
            slot.Status = SlotStatus.CHECKED_IN;

            try
            {
                await _db.SaveChangesAsync();
                return Ok(new
                {
                    success = true,
                    message = "Xác nhận check-in thành công. Tiền ký quỹ đã được giải ngân về ví chủ sân.",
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
                return Conflict(new { error = "CONCURRENCY_CONFLICT", message = "Xung đột đồng thời: Mã QR này vừa được xử lý ở một quầy khác." });
            }
        }
    }

    public class QrTokenRequest
    {
        public string? QrToken { get; set; }
    }
}
