using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PassSlot.Models
{
    public class Venue
    {
        [Key]
        public int VenueId { get; set; }

        public int CategoryId { get; set; } = 1; // 1 = Badminton / Cầu lông

        [Required(ErrorMessage = "Vui lòng nhập tên cụm sân.")]
        [StringLength(200, ErrorMessage = "Tên sân không được vượt quá 200 ký tự.")]
        public required string VenueName { get; set; }

        public string? ManagerName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ.")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 chữ số bắt đầu bằng 0.")]
        public required string ContactPhone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụm sân.")]
        public required string Address { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng sân thi đấu.")]
        [Range(1, 50, ErrorMessage = "Số lượng sân phải từ 1 đến 50 sân.")]
        public int TotalUnits { get; set; } = 4;

        public string? PricingSummary { get; set; }

        public string? PromoNotes { get; set; }

        public bool IsVerifiedPartner { get; set; } = true;

        public int? OwnerUserId { get; set; }

        public User? Owner { get; set; }

        // Navigation property
        public ICollection<VenuePricingRule> PricingRules { get; set; } = new List<VenuePricingRule>();
    }
}
