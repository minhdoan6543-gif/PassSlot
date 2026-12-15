# Quickstart Validation Guide: Authentication & Role-Based Access Control

**Feature**: Authentication & Role-Based Access Control (3 Roles: Admin, CourtOwner, Player)  
**Date**: 2026-11-24  
**Branch**: `003-auth-role-permissions`  

## 1. Prerequisites & Environment Setup

1. **Database Persistence**: Ensure local SQL Server instance is reachable:
   ```powershell
   # Connection target specified in appsettings.json or Program.cs:
   # Server=LAPTOP-1ADCQU9B\SQLEXPRESS;Database=PassSlotDB;Trusted_Connection=True;TrustServerCertificate=True;
   ```
2. **Build and Run Application**:
   ```powershell
   dotnet build
   dotnet run
   ```
3. **Automatic Seed Verification**: On startup, `PassSlotDbContext.SeedUsersAndOwnership(db)` initializes 4 test accounts and ownership linkages:
   - `admin` / `123456` (Admin)
   - `chusan_tienbo` / `123456` (CourtOwner - Sân Tiến Bộ, VenueId=1)
   - `chusan_hydrus` / `123456` (CourtOwner - Sân Hydrus, VenueId=6)
   - `nguoidung` / `123456` (Player)

---

## 2. End-to-End Validation Scenarios

### Scenario 1: Guest Access & Login Flow
- **Goal**: Verify unauthenticated view and successful login.
1. Open browser to `http://localhost:5000/`.
2. Verify top navigation displays public links ("Trang chủ", "Sàn PassSlot") and buttons **"Đăng nhập"**, **"Đăng ký"**.
3. Click **"Đăng nhập"** (or navigate to `/Account/Login`).
4. Enter `chusan_tienbo` and password `123456`. Click "Đăng nhập".
5. **Expected Outcome**:
   - Redirects to `/CourtOwner/Index`.
   - Top-right header shows `Nguyễn Tiến Bộ (Chủ Sân Tiến Bộ)` with badge `<span class="badge bg-primary">Chủ sân</span>`.
   - Navigation bar displays the 6 Court Owner tabs.

---

### Scenario 2: Court Owner Data Isolation & IDOR Protection (HTTP 403)
- **Goal**: Verify that a Court Owner cannot view or modify another owner's venue.
1. While logged in as `chusan_tienbo`:
   - Inspect the venue dropdown on `/CourtOwner/Index`: Verify only "Sân Cầu Lông Tiến Bộ" is listed.
   - Navigate to `/CourtOwner/Venues`: Verify only "Sân Cầu Lông Tiến Bộ" is displayed.
2. In the browser address bar, deliberately alter the query string to access Venue 6 (owned by `chusan_hydrus`):
   ```text
   http://localhost:5000/CourtOwner/Index?venueId=6
   http://localhost:5000/CourtOwner/EditVenue?venueId=6
   ```
3. **Expected Outcome**:
   - Server returns **HTTP 403 Forbidden**.
   - Browser displays polite Access Denied page (`/Account/AccessDenied`), warning that this venue belongs to another owner.

---

### Scenario 3: "Doanh thu sân của tôi" Financial Aggregation
- **Goal**: Verify that venue revenue summaries calculate accurately.
1. While logged in as `chusan_tienbo`, click tab **"6. Doanh thu sân của tôi"** (`/CourtOwner/Revenue`).
2. Verify:
   - Daily Counter Revenue card shows sum of today's counter bookings.
   - Daily PassSlot Resale Revenue card shows sum of checked-in pass slots.
   - Monthly Revenue card shows sum of all transactions for the current month.
   - Table displays detailed itemized transactions.
3. Change date filter and verify totals recompute dynamically.

---

### Scenario 4: Admin Governance & Venue Assignment
- **Goal**: Verify Admin superuser access and owner reassignment.
1. Click user profile dropdown and select **"Đăng xuất"**.
2. Log in with `admin` / `123456`.
3. Verify top-right header shows `Quản Trị Viên Hệ Thống` with badge `<span class="badge bg-danger">Quản trị viên</span>`.
4. Navigate to `/Admin/Venues`:
   - Verify all 10 venues are listed with their respective owner names.
5. Edit an unassigned venue (e.g. Venue 2 or 3) and assign `chusan_tienbo` as Owner.
6. Log out and log back in as `chusan_tienbo`:
   - Verify `chusan_tienbo` now sees both Venue 1 and the newly assigned venue in their venue dropdown.

---

### Scenario 5: Player Registration & Boundary Defense
- **Goal**: Verify player registration defaults to Player role and blocks access to management areas.
1. Log out, then click **"Đăng ký"** (`/Account/Register`).
2. Register a new user:
   - Username: `testplayer`
   - Password: `Password123`
   - Full Name: `Test Player One`
   - Phone: `0981112233`
3. Log in with `testplayer` / `Password123`.
4. Verify top-right header displays `Test Player One` with badge `<span class="badge bg-success">Người chơi</span>`.
5. Verify navbar only shows Player links: "Trang chủ", "Đặt sân", "Lịch sử đặt", "Sàn PassSlot".
6. In the URL bar, attempt to navigate directly to `/CourtOwner/Index` or `/Admin/Venues`.
7. **Expected Outcome**:
   - Server intercepts request and returns **HTTP 403 Forbidden** (Access Denied).
