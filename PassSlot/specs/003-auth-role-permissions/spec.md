# Feature Specification: Authentication & Role-Based Access Control (Xác thực & Phân quyền 3 Vai trò)

**Feature Branch**: `[003-auth-role-permissions]`

**Created**: 2026-11-24

**Status**: Draft

**Input**: User description: "Bổ sung hệ thống Xác thực & Phân quyền 3 vai trò (Admin, CourtOwner, Player) cho dự án PassSlot bằng Cookie Authentication (bảng Users + Claims Role và UserId): 1. Dữ liệu & Tài khoản mẫu (Seed): - Tạo bảng Users (UserId, Username, PasswordHash, FullName, Phone, Role: 'Admin' | 'CourtOwner' | 'Player') và thêm cột OwnerUserId (int? FK) vào bảng Venues. - Seed sẵn 4 tài khoản test: admin/123456 (Admin), chusan_tienbo/123456 (CourtOwner quản lý Sân Tiến Bộ - VenueId=1), chusan_hydrus/123456 (CourtOwner quản lý Sân Hydrus - VenueId=6), và nguoidung/123456 (Player). 2. Trang Đăng nhập / Đăng ký (/Account/Login, /Account/Register) & Thanh điều hướng động: - Hiển thị đúng menu theo Role đang đăng nhập trên _Layout.cshtml và hiển thị tên + vai trò ở góc phải. 3. Quy tắc phân quyền, Cách ly dữ liệu & Doanh thu riêng: - Admin ([Authorize(Roles = 'Admin')]): Toàn quyền xem/sửa/xóa mọi sân, gán Chủ sân cho sân bất kỳ, xử lý tranh chấp và xem báo cáo doanh thu + hoa hồng toàn hệ thống. - Chủ sân ([Authorize(Roles = 'Admin,CourtOwner')]): Chỉ thấy và thao tác trong phạm vi các sân có OwnerUserId == currentUserId (nếu đổi venueId trên URL sang sân người khác trả về Forbid() / HTTP 403): + Xem Ma trận Lịch sân của riêng sân mình, đặt sân tại quầy, đẩy suất bận sang PassSlot, quét QR Check-in. + Sửa thông tin sân và cấu hình bảng giá theo khung giờ (VenuePricingRules) của riêng sân mình. + Xem trang/tab 'Doanh thu sân của tôi': Thống kê doanh thu đặt sân tại quầy, doanh thu các suất Pass đã check-in/giải ngân theo ngày và tháng của riêng sân mình. - Người dùng (Player): Chỉ được xem danh sách sân, Đặt sân (/Booking), xem lịch sử đặt của bản thân, Đăng Pass suất (biên >= 30 phút) và Mua suất trên Sàn PassSlot; không thấy và không vào được các trang quản trị hay doanh thu của Chủ sân/Admin."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Authentication & Session Lifecycle with Dynamic Navigation (Priority: P1)

As a visitor or registered user of PassSlot, I want to securely log in with my username and password, register as a new player, log out, and have the navigation header dynamically display options matching my specific role (Admin, CourtOwner, or Player) along with my identity and role badge in the header, so that I can access features tailored to my responsibilities.

**Why this priority**: Foundational security requirement. All role-based data isolation, administrative operations, and user privacy depend on verified user identities and active authentication sessions.

**Independent Test**: Can be tested independently by logging in with each of the 4 seeded test accounts (`admin`, `chusan_tienbo`, `chusan_hydrus`, `nguoidung`) and an unauthenticated guest session, verifying that the top-right header renders the correct user name and role badge, the navigation bar presents role-appropriate menu items, and logging out clears the session.

**Acceptance Scenarios**:

1. **Given** an unauthenticated visitor, **When** they visit the website, **Then** the header MUST display "Đăng nhập" and "Đăng ký" buttons, and the navigation MUST only show public pages ("Trang chủ", "Sàn PassSlot").
2. **Given** valid credentials for a seeded account (e.g., `chusan_tienbo` / `123456`), **When** submitted at `/Account/Login`, **Then** the user MUST be authenticated via a persistent session cookie and redirected to their intended destination or home dashboard.
3. **Given** an active authenticated session, **When** viewing any page, **Then** the top-right corner of `_Layout.cshtml` MUST display the user's `FullName`, a distinct role badge ("Quản trị viên", "Chủ sân", or "Người chơi"), and a "Đăng xuất" (Logout) action.
4. **Given** a new visitor, **When** they submit valid registration information (Username, Password, FullName, Phone) at `/Account/Register`, **Then** a new account with the "Player" role MUST be created, and the user should be guided to log in.
5. **Given** invalid login credentials, **When** submitted, **Then** the system MUST display an explicit error message ("Tên đăng nhập hoặc mật khẩu không chính xác") and keep the user on the login page without creating a session.

---

### User Story 2 - Court Owner Data Isolation & Unauthorized Tampering Prevention (Priority: P1)

As a Court Owner (Chủ sân), I want to view and manage only the sports venues assigned to my account (`OwnerUserId == currentUserId`), so that I can configure my schedules, counter bookings, pricing rules, and QR check-ins without risk of exposing or altering another court owner's data.

**Why this priority**: Critical business privacy and data isolation requirement. Venues must not have their pricing, schedules, or revenue manipulated by rival facility operators.

**Independent Test**: Can be tested by logging in as `chusan_tienbo` (owner of Venue 1) and verifying that only Venue 1 appears in the venue selector and venue list; then manually altering the URL query parameter to `?venueId=6` (owned by `chusan_hydrus`) and verifying the server immediately returns HTTP 403 Forbidden (Access Denied).

**Acceptance Scenarios**:

1. **Given** `chusan_tienbo` is logged in, **When** accessing the Schedule Matrix (`/CourtOwner/Index`), Counter Booking, or Venues list, **Then** the venue dropdown and listings MUST only include venues where `OwnerUserId` matches `chusan_tienbo`'s `UserId`.
2. **Given** a Court Owner is logged in, **When** they attempt to access or modify a venue owned by another user via direct URL tampering (e.g., `/CourtOwner/Index?venueId=6` or `/CourtOwner/EditVenue?venueId=6`), **Then** the system MUST reject the request and return HTTP 403 Forbidden.
3. **Given** a Court Owner creates or updates pricing rules (`VenuePricingRules`), **When** saving, **Then** the system MUST verify that the target venue belongs to the logged-in owner before persisting changes.
4. **Given** a Court Owner processes QR Check-in for an escrow-locked slot, **When** validating the token, **Then** the slot MUST belong to one of their owned venues, ensuring disbursements route to the rightful owner.

---

### User Story 3 - Court Owner Revenue & Disbursement Analytics (Priority: P2)

As a Court Owner, I want a dedicated tab "Doanh thu sân của tôi" to inspect financial summaries of counter bookings and PassSlot resale disbursements broken down by day and month for my venues, so that I can track revenue performance and verify daily settlement.

**Why this priority**: High commercial value for venue operators. Consolidates both offline front-desk income and online secondary market payouts in one transparent accounting dashboard.

**Independent Test**: Can be tested by logging in as a Court Owner, navigating to the "Doanh thu sân của tôi" tab, and verifying that the summary statistics match the sum of offline bookings and verified PassSlot check-ins for the selected date range and owned venues.

**Acceptance Scenarios**:

1. **Given** an authenticated Court Owner, **When** navigating to `/CourtOwner/Revenue` (or the "Doanh thu sân của tôi" tab), **Then** the system MUST display financial summaries aggregated exclusively for venues owned by the current user.
2. **Given** the revenue dashboard, **When** filtering by specific Day or Month, **Then** the system MUST compute:
   - Total Counter Booking revenue (offline cash/transfers).
   - Total PassSlot resale payouts for slots successfully checked-in and disbursed.
   - Total combined revenue for the selected timeframe.
3. **Given** a Court Owner attempts to view another owner's revenue metrics by manipulating parameters, **Then** the system MUST deny access and return HTTP 403 Forbidden.

---

### User Story 4 - Administrator Global Governance & Venue Assignment (Priority: P2)

As an Administrator (Admin), I want full governance over all venues, the ability to assign or reassign any venue to any Court Owner, handle disputes, and inspect platform-wide revenue and transaction fees, so that I can maintain operational integrity across the platform.

**Why this priority**: Essential platform oversight and onboarding mechanism. Enables the platform operator to assign new court facilities to owners and oversee ecosystem health.

**Independent Test**: Can be tested by logging in as `admin/123456`, accessing the venue management panel, editing Venue 1 or Venue 6, reassigning `OwnerUserId` to another Court Owner, and viewing system-wide revenue statistics across all facilities.

**Acceptance Scenarios**:

1. **Given** an authenticated Admin user, **When** accessing venue management, **Then** all venues across all operators MUST be visible and editable.
2. **Given** an Admin is editing a venue, **When** viewing the owner assignment field, **Then** the Admin MUST be able to select any registered Court Owner from a dropdown and save the new ownership mapping (`OwnerUserId`).
3. **Given** an Admin accesses platform analytics, **When** reviewing financial reports, **Then** the report MUST show platform-wide gross booking volume, total PassSlot transactions, and total platform commission fees collected.
4. **Given** a non-Admin user (Player or CourtOwner) attempts to access Admin-only management endpoints (e.g., `/Admin/*` or owner reassignment actions), **Then** the system MUST return HTTP 403 Forbidden.

---

### User Story 5 - Player Self-Service & Boundary Protection (Priority: P3)

As a regular Player (Người chơi), I want to browse venues, book court slots, view my personal booking history, list my booked slots on PassSlot (with >= 30 minutes lead time), and purchase resale slots, while being strictly barred from accessing internal owner or admin screens.

**Why this priority**: Core consumer user experience while guaranteeing that court management, counter operations, and financial back-offices are completely inaccessible to public players.

**Independent Test**: Can be tested by logging in as `nguoidung/123456`, browsing the public venue catalog, making a booking, viewing "Lịch sử đặt sân", and attempting to navigate directly to `/CourtOwner/Index` or `/CourtOwner/Venues` to confirm access is blocked.

**Acceptance Scenarios**:

1. **Given** an authenticated Player, **When** viewing the navigation bar, **Then** they MUST see player-centric links ("Sân cầu lông", "Đặt sân", "Lịch sử đặt của tôi", "Sàn PassSlot") and MUST NOT see any Court Owner management tabs.
2. **Given** an authenticated Player attempts to access `/CourtOwner/*` or `/Admin/*`, **Then** the system MUST deny access with HTTP 403 Forbidden.
3. **Given** an authenticated Player has confirmed bookings, **When** visiting their booking history, **Then** only their own bookings MUST be displayed.
4. **Given** a Player's confirmed booking starting in >= 30 minutes, **When** the player requests to transfer the slot to PassSlot, **Then** the system MUST allow creating a resale listing on the marketplace.

---

### Edge Cases

- **Direct URL Parameter Manipulation (IDOR Attack)**: If an authenticated Court Owner changes the `venueId` parameter in the query string or POST payload to a venue owned by another user (or non-existent), the controller MUST verify `OwnerUserId == currentUserId` (or `User.IsInRole("Admin")`) and return `Forbid()` (HTTP 403) with a clear notification.
- **Unauthenticated Route Access**: When an anonymous user attempts to access any protected action decorated with `[Authorize]`, ASP.NET Core Cookie Authentication MUST redirect them to `/Account/Login?returnUrl={escapedPath}`. Upon successful login, the user MUST be redirected back to the `returnUrl` (validating local redirect to prevent open redirect vulnerabilities).
- **Public Registration Role Escalation**: The registration endpoint `/Account/Register` MUST strictly bind the created user to the "Player" role. It MUST NOT accept client-specified role overrides to prevent privilege escalation.
- **Venue Without Assigned Owner**: If a venue in the database has `OwnerUserId == null` (e.g. unassigned legacy record), it MUST only be visible to and manageable by an Admin until an owner is assigned. Court Owners cannot see or manage unassigned venues.
- **Court Owner With Zero Venues**: If a newly registered or unassigned Court Owner logs in, the Schedule Matrix and management tabs MUST display an informative empty state ("Bạn chưa được gán quản lý sân nào. Vui lòng liên hệ Quản trị viên để được cấp quyền sân.") without crashing or throwing null reference exceptions.
- **Session Expiration**: If a user's cookie expires while interacting with a page, subsequent POST or GET actions MUST redirect gracefully to the login page without losing critical state unexpectedly.

---

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST implement authentication using ASP.NET Core Cookie Authentication with claims storing `ClaimTypes.NameIdentifier` (UserId), `ClaimTypes.Name` (Username), `ClaimTypes.Role` (Role), and custom claim for `FullName`.
- **FR-002**: System MUST persist a `Users` entity in the database with fields:
  - `UserId` (Primary Key, int, identity)
  - `Username` (string, max 50, unique index, required)
  - `PasswordHash` (string, required)
  - `FullName` (string, max 100, required)
  - `Phone` (string, max 20, nullable)
  - `Role` (string: "Admin" | "CourtOwner" | "Player", required)
  - `CreatedAt` (DateTime, default current timestamp)
- **FR-003**: System MUST add an `OwnerUserId` column (`int?`, nullable foreign key referencing `Users.UserId`) to the `Venues` entity.
- **FR-004**: System MUST automatically seed the database on startup with 4 test accounts if not already present:
  - `admin` / `123456` with Role = `"Admin"`
  - `chusan_tienbo` / `123456` with Role = `"CourtOwner"`, linked to VenueId = 1 ("Sân Cầu Lông Tiến Bộ")
  - `chusan_hydrus` / `123456` with Role = `"CourtOwner"`, linked to VenueId = 6 ("Sân Cầu Lông Tân Lập" / Hydrus)
  - `nguoidung` / `123456` with Role = `"Player"`
- **FR-005**: System MUST provide an `/Account/Login` endpoint (GET/POST) supporting username/password authentication, validation error rendering, "Ghi nhớ đăng nhập" (persistent cookie), and returnUrl validation.
- **FR-006**: System MUST provide an `/Account/Register` endpoint (GET/POST) permitting visitors to register an account with Username, Password, FullName, and Phone, defaulting the role strictly to `"Player"`.
- **FR-007**: System MUST provide an `/Account/Logout` endpoint (POST/GET) that signs out the user, removes session cookies, and redirects to the public landing page.
- **FR-008**: System MUST provide an `/Account/AccessDenied` endpoint (HTTP 403) rendering a polite, modern warning explaining that the current account lacks authorization to access the requested resource.
- **FR-009**: The shared layout `_Layout.cshtml` MUST dynamically adapt navigation elements based on `User.Identity.IsAuthenticated` and `User.IsInRole(...)`:
  - **Guest**: Show "Trang chủ", "Sàn PassSlot", and "Đăng nhập" / "Đăng ký".
  - **Player**: Show "Sân cầu lông", "Đặt sân", "Lịch sử đặt của tôi", "Sàn PassSlot", User FullName with "Người chơi" badge, and "Đăng xuất".
  - **CourtOwner**: Show "1. Ma trận Lịch sân", "2. Đặt sân tại quầy", "3. Sàn PassSlot", "4. Quầy Check-in QR", "5. Quản lý Sân & Bảng giá", "6. Doanh thu sân của tôi", User FullName with "Chủ sân" badge, and "Đăng xuất".
  - **Admin**: Show all Court Owner tabs plus Admin management menu ("Quản lý toàn bộ sân", "Gán chủ sân", "Doanh thu & Hoa hồng hệ thống"), User FullName with "Quản trị viên" badge, and "Đăng xuất".
- **FR-010**: System MUST enforce data isolation on `CourtOwnerController` using `[Authorize(Roles = "Admin,CourtOwner")]`:
  - When a Court Owner accesses any action taking a `venueId`, the controller MUST verify `venue.OwnerUserId == currentUserId`.
  - If `venue.OwnerUserId != currentUserId` and the user is not an Admin, the system MUST return `Forbid()`.
  - Venue selection dropdowns in Schedule Matrix, Counter Booking, and Venues list MUST only populate venues belonging to the logged-in owner.
- **FR-011**: System MUST provide a "Doanh thu sân của tôi" dashboard (`/CourtOwner/Revenue`) for Court Owners displaying:
  - Total offline counter booking revenue for owned venues.
  - Total PassSlot resale disbursements from checked-in slots for owned venues.
  - Aggregated daily and monthly breakdown with date filtering.
- **FR-012**: Admin users (`[Authorize(Roles = "Admin")]`) MUST have unrestricted access to view, edit, and delete any venue, assign/reassign any venue's `OwnerUserId`, and inspect platform-wide gross turnover and fee revenue.
- **FR-013**: Player role MUST be forbidden from accessing any action in `CourtOwnerController` and any Admin management endpoints.

---

### Key Entities

- **User**: Represents platform users and credentials.
  - Attributes: `UserId` (PK), `Username` (unique), `PasswordHash`, `FullName`, `Phone`, `Role` ("Admin" | "CourtOwner" | "Player"), `CreatedAt`.
  - Relationships: One-to-Many with `Venue` (as Owner via `OwnerUserId`), One-to-Many with `Booking` (as Customer), One-to-Many with `SlotListing` (as Seller or Buyer).
- **Venue**: Represents badminton facilities.
  - Extended Attribute: `OwnerUserId` (int?, FK referencing `Users.UserId`).
  - Relationships: Belongs to `User` (Owner), One-to-Many with `VenuePricingRule`, One-to-Many with `Booking`, One-to-Many with `SlotListing`.
- **Booking**: Represents counter and customer court reservations.
  - Relationships: Belongs to `Venue`, optionally belongs to `User` (Player).
- **SlotListing**: Represents secondary market resale listings.
  - Attributes: `SellerUserId`, `BuyerUserId`, `CheckInQrToken`, `DisbursedAt`, `Status`.
  - Relationships: Belongs to `Venue`, linked to `Booking`.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of unauthorized attempts by a Court Owner to view, edit, or manipulate another owner's venue (via URL query tampering) are prevented with HTTP 403 Forbidden.
- **SC-002**: 100% of access attempts by unauthenticated users or Player-role accounts to Court Owner or Admin endpoints are intercepted and blocked.
- **SC-003**: System startup with an empty database or updated schema seeds all 4 specified test accounts and correct venue ownership linkages within 3 seconds.
- **SC-004**: Authentication flow (login, credential check, cookie issuance) completes in under 500ms under standard operational conditions.
- **SC-005**: Dynamic navigation bar renders the exact matching role-based menu items and identity badges with 0% layout distortion across desktop and mobile viewports.
- **SC-006**: "Doanh thu sân của tôi" queries execute and render aggregated daily/monthly figures in under 1 second for any owned venue.

---

## Assumptions

- **Cryptographic Password Hashing**: Passwords for test and registered accounts are securely hashed using standard ASP.NET Core cryptographic standards (e.g., `IPasswordHasher<User>` or PBKDF2 with HMAC-SHA256 and unique salt) rather than plaintext storage.
- **Cookie Authentication Configuration**: Authentication uses the standard cookie scheme (`CookieAuthenticationDefaults.AuthenticationScheme`) with default cookie expiration of 14 days and sliding expiration enabled.
- **Venue Seeding Alignment**: In the test dataset, VenueId 1 ("Sân Cầu Lông Tiến Bộ") is assigned to `chusan_tienbo`, and VenueId 6 ("Sân Cầu Lông Tân Lập" / Hydrus) is assigned to `chusan_hydrus`. Any remaining venues default to unassigned (`OwnerUserId = null`) or are manageable by Admin.
- **Registration Role Safety**: Public registration through `/Account/Register` strictly provisions the account with Role `"Player"`. Creation of Court Owner or Admin accounts must be performed by Admin or pre-seeded.
- **Client Architecture Compatibility**: The authentication and role guards seamlessly integrate with existing Razor Views and Bootstrap 5 navigation styles without breaking existing Schedule Matrix or Pricing Rules workflows.
