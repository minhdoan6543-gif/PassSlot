using System;
using PassSlot.Models;

namespace PassSlot.Services
{
    public class DynamicPricingAndBoundaryService
    {
        public const int MIN_LEAD_TIME_MINUTES = 30; // Boundary Value: Tối thiểu 30 phút trước giờ G

        /// <summary>
        /// Kiểm tra điều kiện biên (Boundary Value Test): Chỉ cho phép đăng hoặc giữ chỗ trước giờ G >= 30 phút
        /// </summary>
        public (bool IsValid, string Message) ValidateCutoffBoundary(DateTime slotStartTime, DateTime currentTime)
        {
            double minutesRemaining = (slotStartTime - currentTime).TotalMinutes;
            if (minutesRemaining <= 0)
            {
                return (false, "Khung giờ này đã bắt đầu hoặc đã qua, không thể thao tác.");
            }

            if (minutesRemaining < MIN_LEAD_TIME_MINUTES)
            {
                return (false, $"Chỉ có thể thao tác trước giờ chơi ít nhất {MIN_LEAD_TIME_MINUTES} phút (hiện còn {(int)Math.Floor(minutesRemaining)} phút).");
            }

            return (true, "Hợp lệ để tiếp tục.");
        }

        /// <summary>
        /// Tính giá tự động giảm theo bậc thang khi còn dưới 2 tiếng (120 phút)
        /// - Trên 120 phút: Giữ nguyên giá rao ban đầu (CurrentAskedPrice)
        /// - Từ 60 đến 120 phút: Giảm 35% khoảng cách xuống giá sàn (FloorPrice)
        /// - Từ 45 đến 59 phút: Giảm 70% khoảng cách xuống giá sàn
        /// - Từ 30 đến 44 phút: Chạm mốc giá sàn (FloorPrice) để đẩy nhanh thanh khoản
        /// </summary>
        public decimal CalculateLivePrice(SlotListing slot, DateTime currentTime)
        {
            if (!slot.IsDynamicPricingEnabled)
                return slot.CurrentAskedPrice;

            double minsLeft = (slot.SlotStartTime - currentTime).TotalMinutes;
            decimal spread = Math.Max(0, slot.CurrentAskedPrice - slot.FloorPrice);

            if (minsLeft > 120) return slot.CurrentAskedPrice;
            if (minsLeft >= 60) return Math.Round((slot.CurrentAskedPrice - spread * 0.35m) / 1000m) * 1000m;
            if (minsLeft >= 45) return Math.Round((slot.CurrentAskedPrice - spread * 0.70m) / 1000m) * 1000m;
            return slot.FloorPrice;
        }
    }
}
