# Interface Contracts: Authentication, RBAC & Endpoints

**Feature**: Authentication & Role-Based Access Control (3 Roles: Admin, CourtOwner, Player)  
**Date**: 2026-11-24  
**Branch**: `003-auth-role-permissions`  

## 1. Account Controller Endpoints (`Controllers/AccountController.cs`)

### 1.1. Login Endpoint
- **URL**: `/Account/Login`
- **Method**: `GET`
  - **Query Params**: `returnUrl` (optional string)
  - **Response**: `200 OK` (renders `Views/Account/Login.cshtml`)
- **Method**: `POST`
  - **Request Body**: Form URL Encoded (`LoginViewModel`)
    ```text
    Username: string (required)
    Password: string (required)
    RememberMe: bool (default: true)
    ReturnUrl: string (optional)
    __RequestVerificationToken: string (CSRF token)
    ```
  - **Success Response**: `302 Found`
    - Sets cookie `PassSlot.Auth` (`HttpOnly`, `SameSite=Lax`, Encrypted).
    - Claims included:
      - `ClaimTypes.NameIdentifier`: `user.UserId.ToString()`
      - `ClaimTypes.Name`: `user.Username`
      - `ClaimTypes.Role`: `user.Role` ("Admin", "CourtOwner", "Player")
      - `"FullName"`: `user.FullName`
    - Redirects to sanitized local `returnUrl` (or `/CourtOwner` if CourtOwner/Admin, `/` if Player).
  - **Failure Response**: `200 OK` with model state error `"Tên đăng nhập hoặc mật khẩu không chính xác."`.

---

### 1.2. Registration Endpoint
- **URL**: `/Account/Register`
- **Method**: `GET`
  - **Response**: `200 OK` (renders `Views/Account/Register.cshtml`)
- **Method**: `POST`
  - **Request Body**: Form URL Encoded (`RegisterViewModel`)
    ```text
    Username: string (3-50 chars, required)
    Password: string (>= 6 chars, required)
    ConfirmPassword: string (matching Password)
    FullName: string (required)
    Phone: string (optional, 10-11 digits)
    __RequestVerificationToken: string
    ```
  - **Processing**:
    - Validates username uniqueness against `Users` table.
    - Hashes password using PBKDF2 (`PasswordHasher<User>`).
    - Sets `Role = "Player"` (server-enforced; cannot be overridden).
  - **Success Response**: `302 Found` to `/Account/Login` with `TempData["SuccessMessage"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập."`.
  - **Failure Response**: `200 OK` with field-level validation errors.

---

### 1.3. Logout Endpoint
- **URL**: `/Account/Logout`
- **Method**: `POST` (or `GET` fallback)
  - **Processing**: Calls `HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme)`.
  - **Response**: `302 Found` to `/` (Home/Index) with `TempData["SuccessMessage"] = "Bạn đã đăng xuất thành công."`.

---

### 1.4. Access Denied Endpoint
- **URL**: `/Account/AccessDenied`
- **Method**: `GET`
  - **HTTP Status Code**: `403 Forbidden`
  - **Response**: `Views/Account/AccessDenied.cshtml` with light Bootstrap 5 warning explaining that the current role lacks permission and providing buttons to return home or switch accounts.

---

## 2. Court Owner Controller Endpoints (`Controllers/CourtOwnerController.cs`)

All actions protected by `[Authorize(Roles = "Admin,CourtOwner")]`.

### 2.1. Venue Ownership Validation Rule
For any action accepting `int? venueId` or modifying a venue:
1. If `User.IsInRole("Admin")`, permission is always granted.
2. If `User.IsInRole("CourtOwner")`:
   - Retrieve `currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier))`.
   - If `venueId` is not provided, default to the first venue where `OwnerUserId == currentUserId`.
   - If `venueId` is provided, query `_db.Venues.Any(v => v.VenueId == venueId && v.OwnerUserId == currentUserId)`.
   - If check returns `false`, action returns `Forbid()` (triggering HTTP 403).

---

### 2.2. "Doanh thu sân của tôi" Endpoint
- **URL**: `/CourtOwner/Revenue`
- **Method**: `GET`
  - **Query Params**:
    - `venueId` (optional int)
    - `date` (optional DateTime, default: Today)
    - `month` (optional int, default: Current Month)
    - `year` (optional int, default: Current Year)
  - **Authorization**: Validates `venueId` ownership.
  - **Calculations**:
    - `DailyCounterRevenue`: Sum of `TotalPrice` from `Bookings` on `date` for `venueId`.
    - `DailyPassSlotRevenue`: Sum of `FinalSoldPrice` from `SlotListings` checked in on `date` for `venueId`.
    - `MonthlyCounterRevenue`: Sum of `TotalPrice` from `Bookings` in `month/year` for `venueId`.
    - `MonthlyPassSlotRevenue`: Sum of `FinalSoldPrice` from `SlotListings` checked in in `month/year` for `venueId`.
  - **Response**: `200 OK` (renders `Views/CourtOwner/Revenue.cshtml`).

---

## 3. Administrator Governance Endpoints (`Controllers/AdminController.cs`)

All actions protected by `[Authorize(Roles = "Admin")]`.

### 3.1. All Venues & Owner Assignment
- **URL**: `/Admin/Venues`
- **Method**: `GET`
  - **Response**: Displays all venues, current owner name/phone, total units, and pricing rule count.
- **URL**: `/Admin/AssignOwner`
- **Method**: `POST`
  - **Request Body**:
    ```text
    VenueId: int (required)
    OwnerUserId: int? (nullable, new owner's UserId)
    __RequestVerificationToken: string
    ```
  - **Response**: `302 Found` to `/Admin/Venues` with confirmation message.

### 3.2. Platform-Wide Analytics
- **URL**: `/Admin/Analytics`
- **Method**: `GET`
  - **Response**: Displays system gross booking volume, total PassSlot secondary trades, and collected platform fee revenue across all venues.

---

## 4. UI Layout Dynamic Rendering Contract (`Views/Shared/_Layout.cshtml`)

| Component | Unauthenticated (Guest) | Player | CourtOwner | Admin |
|---|---|---|---|---|
| **Logo / Brand** | PassSlot | PassSlot | PassSlot [Chủ Sân] | PassSlot [Quản Trị] |
| **Tab 1** | Trang chủ (`/`) | Trang chủ (`/`) | 1. Ma trận Lịch sân | 1. Ma trận Lịch sân |
| **Tab 2** | Sàn PassSlot | Đặt sân (`/Booking`) | 2. Đặt sân tại quầy | 2. Đặt sân tại quầy |
| **Tab 3** | - | Lịch sử đặt | 3. Sàn PassSlot | 3. Sàn PassSlot |
| **Tab 4** | - | Sàn PassSlot | 4. Quầy Check-in QR | 4. Quầy Check-in QR |
| **Tab 5** | - | - | 5. Quản lý Sân & Bảng giá | 5. Quản lý Sân & Bảng giá |
| **Tab 6** | - | - | 6. Doanh thu sân của tôi | 6. Doanh thu sân của tôi |
| **Admin Dropdown** | Hidden | Hidden | Hidden | Quản trị toàn bộ sân, Gán chủ sân, Doanh thu hệ thống |
| **User Identity** | "Đăng nhập", "Đăng ký" buttons | FullName + `<span class="badge bg-success">Người chơi</span>` | FullName + `<span class="badge bg-primary">Chủ sân</span>` | FullName + `<span class="badge bg-danger">Quản trị viên</span>` |
| **User Action** | Click to Login | Dropdown with "Đăng xuất" | Dropdown with "Đăng xuất" | Dropdown with "Đăng xuất" |
