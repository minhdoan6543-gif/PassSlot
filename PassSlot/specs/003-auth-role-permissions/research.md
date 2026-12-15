# Phase 0: Technical Research & Architecture Decisions

**Feature**: Authentication & Role-Based Access Control (3 Roles: Admin, CourtOwner, Player)  
**Date**: 2026-11-24  
**Branch**: `003-auth-role-permissions`  

## 1. Authentication Architecture

### Decision
Use ASP.NET Core native Cookie Authentication (`Microsoft.AspNetCore.Authentication.Cookies`) configured in `Program.cs`.

### Rationale
- **Seamless MVC Integration**: Works natively with Razor Views, `[Authorize]`, `[Authorize(Roles = "...")]`, `User.Identity`, and `User.Claims`.
- **Security**: Utilizes encrypted, `HttpOnly`, `SameSite = SameSiteMode.Lax` cookies that protect session data from client-side script tampering (XSS prevention).
- **Lightweight**: Does not require heavy dependencies or complex database tables like ASP.NET Core Identity. All user identity claims (`ClaimTypes.NameIdentifier` for `UserId`, `ClaimTypes.Name` for `Username`, `ClaimTypes.Role` for `Role`, and `"FullName"`) are stored directly in the cookie ticket.
- **Configurable Redirects**:
  - `LoginPath = "/Account/Login"`: Automatically intercepts unauthorized requests.
  - `AccessDeniedPath = "/Account/AccessDenied"`: Gracefully routes forbidden requests (HTTP 403).
  - `ExpireTimeSpan = TimeSpan.FromDays(14)` with `SlidingExpiration = true`.

### Alternatives Considered
- **ASP.NET Core Identity**: Creates over 7-10 boilerplate database tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserClaims`, etc.) and extensive framework overhead not needed for PassSlot's streamlined 3-role model.
- **JWT in LocalStorage**: Susceptible to XSS, requires client-side bearer token management, and adds unnecessary complexity for server-rendered Razor applications.
- **Session-Based Auth (`ISession`)**: Lacks declarative `[Authorize]` attributes, role claim mapping, and persistence across server restarts.

---

## 2. Data Isolation & IDOR Protection Pattern

### Decision
Implement explicit venue ownership verification at the controller level:
- In `CourtOwnerController`, before any action that accesses or modifies a venue (`venueId`), verify that:
  ```csharp
  bool isAuthorized = User.IsInRole("Admin") || 
      (User.IsInRole("CourtOwner") && venue.OwnerUserId == currentUserId);
  ```
- If `!isAuthorized`, return `Forbid()` (which displays `/Account/AccessDenied` with HTTP 403 status code).
- In all dropdowns, venue selectors, and management lists, filter venues strictly by `OwnerUserId == currentUserId` (or `_db.Venues` if Admin).

### Rationale
- **Zero-Trust URL Boundary**: Prevents Insecure Direct Object Reference (IDOR) attacks where a malicious Court Owner tampers with `?venueId=X` in query strings or hidden POST inputs.
- **Auditable & Explicit**: Every endpoint clearly displays its security barrier, making automated unit/integration testing and security audits straightforward.
- **Admin Superuser Compatibility**: Administrators can seamlessly inspect and assist any venue without hitting isolation blocks.

### Alternatives Considered
- **Global EF Core Query Filters (`HasQueryFilter`)**: While automatic, global filters complicate scenarios where Admins need to query all venues, where background tasks run without an HTTP context, or where Players need to read public venue directories.
- **Custom Authorization Attributes / Action Filters**: Clean, but passing dynamic route/query parameters (`venueId`) into filters often requires reflection or brittle action argument lookups. A lightweight helper method or dedicated service check inside the controller provides greater clarity and type safety.

---

## 3. Cryptographic Password Hashing

### Decision
Use ASP.NET Core's built-in `PasswordHasher<User>` (`Microsoft.AspNetCore.Identity.PasswordHasher<TUser>`) or PBKDF2 with HMAC-SHA256 and unique 128-bit cryptographic salt.

### Rationale
- **Standard Compliance**: Implements RFC 2898 standard, recommended by OWASP for password storage.
- **No Extra Dependencies**: Shipped as part of `Microsoft.Extensions.Identity.Core` and standard ASP.NET Core assemblies.
- **Anti-Tampering**: Automatically embeds random salt and hash versioning, mitigating rainbow table, dictionary, and brute-force attacks.

### Alternatives Considered
- **Plaintext Storage**: Unacceptable security vulnerability.
- **SHA-256 without Salt**: Vulnerable to precomputed rainbow tables.
- **BCrypt.Net**: Requires adding external 3rd-party NuGet packages when the BCL/AspNetCore already provides standard PBKDF2 password hashing.

---

## 4. Revenue Aggregation Strategy ("Doanh thu sân của tôi")

### Decision
Aggregate revenue metrics dynamically via LINQ queries on `Bookings` and `SlotListings` in `CourtScheduleService`:
- **Counter Booking Revenue**: Sum of `TotalPrice` where `VenueId == venueId` and `BookingDate` falls within the selected period.
- **PassSlot Resale Revenue**: Sum of `FinalSoldPrice` (or `CurrentAskedPrice`) where `VenueId == venueId`, `Status == SlotStatus.COMPLETED`, and check-in date falls within the selected period.
- **Time Grouping**: Provide filters for specific Date (daily view) and Year-Month (monthly trend view).

### Rationale
- **Immediate Consistency**: Calculations always reflect live, up-to-the-minute bookings and check-in disbursements.
- **High Performance**: With indexed `VenueId`, `BookingDate`, and `Status` columns, SQL Server executes these SUM queries in under 5ms for any venue.
- **Clean Separation**: Keeps offline reception receipts cleanly distinguished from online escrow payouts.

### Alternatives Considered
- **Pre-aggregated Ledger Table**: Storing daily totals in a dedicated table requires transactional triggers or dual writes on every booking, cancellation, and check-in. The overhead is unwarranted given the modest transaction volume of individual badminton venues.

---

## 5. Dynamic Navigation Bar & Layout Design

### Decision
Conditional rendering in `_Layout.cshtml` using `User.Identity.IsAuthenticated` and `User.IsInRole(...)`:
- **Role Badges**:
  - `Admin`: `<span class="badge bg-danger">Quản trị viên</span>`
  - `CourtOwner`: `<span class="badge bg-primary">Chủ sân</span>`
  - `Player`: `<span class="badge bg-success">Người chơi</span>`
- **Dynamic Menu Groups**:
  - `Guest`: Public links ("Trang chủ", "Sàn PassSlot") + Login/Register buttons.
  - `Player`: "Sân cầu lông", "Đặt sân", "Lịch sử đặt", "Sàn PassSlot".
  - `CourtOwner`: 6 tabs ("1. Ma trận Lịch sân", "2. Đặt sân tại quầy", "3. Sàn PassSlot", "4. Quầy Check-in QR", "5. Quản lý Sân & Bảng giá", "6. Doanh thu sân của tôi").
  - `Admin`: All Court Owner features + Admin governance menu ("Quản trị toàn bộ sân", "Gán chủ sân", "Doanh thu toàn sàn").

### Rationale
- Zero client-side JavaScript delay or UI flickering during page navigation.
- Native Bootstrap 5 styling consistent with existing UI guidelines.
