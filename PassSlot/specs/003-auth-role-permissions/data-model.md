# Phase 1: Data Model Specification

**Feature**: Authentication & Role-Based Access Control (3 Roles: Admin, CourtOwner, Player)  
**Date**: 2026-11-24  
**Branch**: `003-auth-role-permissions`  

## 1. Entity Definitions

### 1.1. `User` Entity (New)

Represents authenticated actors in the PassSlot system.

| Field Name | Type | Nullable | Constraints & Annotations | Description |
|---|---|---|---|---|
| `UserId` | `int` | No | `[Key]`, Identity | Unique internal identifier for the user |
| `Username` | `string` | No | `[Required]`, `[StringLength(50)]`, Unique Index | Login username (case-insensitive in queries) |
| `PasswordHash` | `string` | No | `[Required]` | Cryptographic password hash (PBKDF2 with unique salt) |
| `FullName` | `string` | No | `[Required]`, `[StringLength(100)]` | Display name of the user |
| `Phone` | `string` | Yes | `[StringLength(20)]`, `[RegularExpression(@"^0\d{9,10}$")]` | Contact phone number |
| `Role` | `string` | No | `[Required]`, Values: `"Admin" \| "CourtOwner" \| "Player"` | User permission role |
| `CreatedAt` | `DateTime` | No | Default: `DateTime.UtcNow` | Account registration timestamp |

```csharp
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
```

---

### 1.2. `Venue` Entity (Updated)

Extended with `OwnerUserId` to establish court facility ownership and enable data isolation.

| Field Name | Type | Nullable | Description |
|---|---|---|---|
| *(Existing Fields)* | ... | ... | `VenueId`, `VenueName`, `TotalUnits`, `Address`, `ContactPhone`, `ManagerName`, `PricingRules` |
| `OwnerUserId` | `int?` | Yes | Foreign Key referencing `Users.UserId`. Nullable (unassigned venues manageable by Admin only). |
| `Owner` | `User?` | Yes | Navigation property to the owner user |

```csharp
// Added to Models/Venue.cs:
public int? OwnerUserId { get; set; }

[ForeignKey("OwnerUserId")]
public User? Owner { get; set; }
```

---

### 1.3. View Models

#### `LoginViewModel` (`Models/ViewModels/LoginViewModel.cs`)
```csharp
public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
}
```

#### `RegisterViewModel` (`Models/ViewModels/RegisterViewModel.cs`)
```csharp
public class RegisterViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập từ 3 đến 50 ký tự.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 ký tự trở lên.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    public string FullName { get; set; } = string.Empty;

    [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải từ 10-11 chữ số bắt đầu bằng 0.")]
    public string? Phone { get; set; }
}
```

#### `CourtOwnerRevenueViewModel` (`Models/ViewModels/CourtOwnerRevenueViewModel.cs`)
```csharp
public class CourtOwnerRevenueViewModel
{
    public Venue SelectedVenue { get; set; } = null!;
    public List<Venue> OwnedVenues { get; set; } = new();
    public DateTime SelectedDate { get; set; } = DateTime.Today;
    public int SelectedMonth { get; set; } = DateTime.Today.Month;
    public int SelectedYear { get; set; } = DateTime.Today.Year;

    // Daily breakdown
    public decimal DailyCounterRevenue { get; set; }
    public decimal DailyPassSlotRevenue { get; set; }
    public decimal DailyTotalRevenue => DailyCounterRevenue + DailyPassSlotRevenue;
    public int DailyBookingCount { get; set; }
    public int DailyPassCount { get; set; }

    // Monthly breakdown
    public decimal MonthlyCounterRevenue { get; set; }
    public decimal MonthlyPassSlotRevenue { get; set; }
    public decimal MonthlyTotalRevenue => MonthlyCounterRevenue + MonthlyPassSlotRevenue;
    public int MonthlyBookingCount { get; set; }
    public int MonthlyPassCount { get; set; }

    // Detailed line items
    public List<Booking> DailyBookings { get; set; } = new();
    public List<SlotListing> DailyPassSlots { get; set; } = new();
}
```

---

## 2. Seed Data Specifications

On application startup, `PassSlotDbContext.SeedUsersAndOwnership(db)` initializes:

### 2.1. Seed Users
1. **Admin Account**:
   - `Username`: `admin`
   - `Password`: `123456`
   - `FullName`: `Quản Trị Viên Hệ Thống`
   - `Role`: `Admin`
   - `Phone`: `0900000001`
2. **Court Owner - Sân Tiến Bộ**:
   - `Username`: `chusan_tienbo`
   - `Password`: `123456`
   - `FullName`: `Nguyễn Tiến Bộ (Chủ Sân Tiến Bộ)`
   - `Role`: `CourtOwner`
   - `Phone`: `0988776655`
3. **Court Owner - Sân Hydrus / Tân Lập**:
   - `Username`: `chusan_hydrus`
   - `Password`: `123456`
   - `FullName`: `Vũ Hydrus (Chủ Sân Hydrus)`
   - `Role`: `CourtOwner`
   - `Phone`: `0945678901`
4. **Player Account**:
   - `Username`: `nguoidung`
   - `Password`: `123456`
   - `FullName`: `Trần Văn Dũng (Người Chơi)`
   - `Role`: `Player`
   - `Phone`: `0912345678`

### 2.2. Venue Ownership Linkages
- `VenueId = 1` (Sân Cầu Lông Tiến Bộ / Sân CLB): `OwnerUserId` assigned to `chusan_tienbo.UserId`.
- `VenueId = 6` (Sân Cầu Lông Tân Lập / Hydrus): `OwnerUserId` assigned to `chusan_hydrus.UserId`.
- Other venues: `OwnerUserId = null` (Reserved for Admin management or assignment).

---

## 3. Role-Based Access Control (RBAC) Matrix

| Resource / Route | Guest (Anonymous) | Player | CourtOwner | Admin |
|---|---|---|---|---|
| `/` (Trang chủ) | Read | Read | Read | Read |
| `/Home/Market` (Sàn PassSlot) | Read | Read & Buy | Read | Read & Supervise |
| `/Account/Login`, `/Register` | Yes | Redirect if logged in | Redirect if logged in | Redirect if logged in |
| `/Account/Logout` | No | Yes | Yes | Yes |
| `/Booking/Index`, `/Create` (Đặt sân) | Redirect to Login | Full Access (Personal) | Full Access | Full Access |
| `/CourtOwner/Index` (Ma trận Lịch) | Redirect to Login | **HTTP 403 (Blocked)** | **Owned Venues Only** | All Venues |
| `/CourtOwner/CounterBooking` | Redirect to Login | **HTTP 403 (Blocked)** | **Owned Venues Only** | All Venues |
| `/CourtOwner/Venues` | Redirect to Login | **HTTP 403 (Blocked)** | **Owned Venues Only** | All Venues |
| `/CourtOwner/EditVenue` | Redirect to Login | **HTTP 403 (Blocked)** | **Owned Venues Only** | All Venues |
| `/CourtOwner/Revenue` (Doanh thu riêng) | Redirect to Login | **HTTP 403 (Blocked)** | **Owned Venues Only** | All Venues |
| `/CourtOwner/CheckIn` (QR Check-in) | Redirect to Login | **HTTP 403 (Blocked)** | **Owned Venues Only** | All Venues |
| `/Admin/*` (Quản trị toàn sàn, gán chủ) | Redirect to Login | **HTTP 403 (Blocked)** | **HTTP 403 (Blocked)** | **Full Access** |
