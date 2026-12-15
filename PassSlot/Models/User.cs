using System;
using System.ComponentModel.DataAnnotations;

namespace PassSlot.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập từ 3 đến 50 ký tự.")]
        public required string Username { get; set; }

        [Required]
        public required string PasswordHash { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
        [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
        public required string FullName { get; set; }

        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 chữ số bắt đầu bằng 0.")]
        public string? Phone { get; set; }

        [Required]
        public string Role { get; set; } = "Player"; // Admin | CourtOwner | Player

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
