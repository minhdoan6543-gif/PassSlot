using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class VenueEditViewModel
    {
        public int VenueId { get; set; }

        public int CategoryId { get; set; } = 1;

        [Required(ErrorMessage = "Vui lòng nhập tên cụm sân.")]
        [StringLength(200, ErrorMessage = "Tên sân không được quá 200 ký tự.")]
        public string VenueName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụm sân.")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ.")]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 chữ số bắt đầu bằng 0.")]
        public string ContactPhone { get; set; } = string.Empty;

        public string? ManagerName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng sân thi đấu.")]
        [Range(1, 50, ErrorMessage = "Số lượng sân thi đấu phải từ 1 đến 50 sân.")]
        public int TotalUnits { get; set; } = 4;

        public string? PricingSummary { get; set; }

        public string? PromoNotes { get; set; }

        public bool IsVerifiedPartner { get; set; } = true;

        public List<VenuePricingRule> PricingRules { get; set; } = new();

        public PricingRuleFormViewModel NewRule { get; set; } = new();
    }
}
