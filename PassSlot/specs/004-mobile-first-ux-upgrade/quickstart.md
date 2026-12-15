# Quickstart & Validation Guide: Mobile-First UX/UI Upgrade

**Feature**: `004-mobile-first-ux-upgrade`  
**Date**: 2026-12-12

## Prerequisites
- .NET 10 SDK installed (`dotnet --version`)
- SQL Server 2019 (`PassSlotDB`) running and reachable per `appsettings.json`
- **No EF Core migrations required** — schema of `Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users` is unchanged.

## Build & Run Commands
```powershell
dotnet build
dotnet run
```
Open the local URL (e.g., `http://localhost:5xxx` or `https://localhost:7xxx`) and use browser DevTools device emulation at `375x812` (mobile `< 768px`) and `1280x800` (desktop `>= 768px`).

## End-to-End Validation Scenarios

### Scenario 1: Mobile-First Shell & Role-Adaptive Bottom Nav (US-1)
1. Open `/` at `375px` width while logged out (Guest) and logged in as a `Player`:
   - Verify no text overlaps in the top header and the legacy hamburger button is hidden.
   - Verify fixed-bottom bar shows 5 items: `Trang chủ` | `Lịch của tôi` | `[Center Circle: Săn Pass]` | `Đánh ghép` | `Tài khoản`.
   - Tap `Săn Pass` and verify no `403 AccessDenied` occurs.
2. Log in as a `CourtOwner` (or `Admin`) at `375px` width:
   - Verify fixed-bottom bar switches to: `Sân trống` | `Sàn Pass` | `[Center Circle: Quét QR]` | `Doanh thu` | `Quản lý sân`.
3. Resize to `1280px` width:
   - Verify bottom nav hides and desktop top nav renders cleanly with the `#0f766e` / `#15803d` theme.

### Scenario 2: Player Home & 3-Tap Booking (US-2)
1. As `Player` on `/` (`375px`):
   - Verify deep green header with initial avatar, current date, greeting, and white search bar with QR icon.
   - Verify pinned **Trận sắp tới** card appears when the player has a future booking or purchased Pass; click **Mở mã QR Check-in** to confirm large scannable QR popup; click **Bận đột xuất? Pass ngay** to confirm redirect to `Home/CreateSlot?bookingId=...`.
   - Test all 5 sport icons and 3 Vietnamese chips (`Có suất Pass rẻ`, `Trống giờ này`, `Đánh ghép`).
   - Verify Venue Cards show live `Trống X sân (khung giờ hiện tại)`, reference price, orange Pass banner (when applicable), and yellow `ĐẶT LỊCH` CTA.
2. Click `ĐẶT LỊCH` → complete booking in 3 taps (`Hôm nay/Ngày mai` → available time slot & court → `Xác nhận` with auto-filled name/phone). Confirm booking persists and appears in `Booking/Index` and on Home's **Trận sắp tới** card.

### Scenario 3: Court Owner Decluttered Mobile Grid & Desktop Matrix (US-3)
1. Log in as a single-venue `CourtOwner` and open `/CourtOwner` at `375px`:
   - Verify venue dropdown is hidden (only venue name shown), "Làm mới dữ liệu" button is removed, and the 5-line legend block is removed.
   - Verify current hour is selected by default, past hours are hidden (toggle `"Xem giờ đã qua"` reveals them), 1-line summary `Khung HH:00: Còn X/Y sân trống` + `Chỉ xem sân trống` filter work, and 3-column square tiles render in 4 colors (Green/Yellow/Orange/Blue).
2. Switch to `1280px`:
   - Verify streamlined full schedule matrix renders with the same 4 colors.

### Scenario 4: Express Counter Booking & Flash-Pass Empty Slot (US-4)
1. On `/CourtOwner`, tap a Green (`Trống`) tile at a future hour (`>= 30` min from now):
   - In the modal, verify `"Khách vãng lai"` is pre-filled and changing hours (`1h` → `2h`) dynamically updates the total price from `VenuePricingRules` (see `contracts/api-contracts.md`). Submit and verify the tile turns Yellow (`Đã đặt`).
2. Tap another Green tile (`>= 30` min from now), switch to **Xả sân trống giờ chót**, enter discounted price, and submit:
   - Verify tile turns Orange (`Đang Pass`) and appears on `CourtOwner/Market` and `Home/Index` Pass section.
3. Tap a Green tile `< 30` min before start time:
   - Verify **Xả sân trống giờ chót** is blocked with a clear 30-minute Giờ G boundary message.
