# Phase 0 Research: Mobile App-Shell, Card & Bottom Sheet Upgrade

**Feature**: `005-mobile-app-shell-ux`  
**Date**: 2026-12-15

## Research Decisions

### 1. Native-Like Mobile Bottom Sheet Pattern over Bootstrap 5 Modal
- **Decision**: Define a reusable CSS modifier `.modal.ps-bottom-sheet` in `wwwroot/css/site.css` that transforms standard Bootstrap 5 modals into edge-to-edge bottom-anchored sheets (`align-items: flex-end`, `margin: 0`, top-only `border-radius: 24px 24px 0 0`, drag-handle pill bar, slide-up transition `translateY(100%) -> translateY(0)`, `max-height: 90vh` with scrollable `.modal-body`) on screens `< 768px`, while automatically remaining clean centered modals on desktop (`>= 768px`).
- **Rationale**: Reuses Bootstrap 5's built-in backdrop, focus trap, ESC-key handling, and accessibility attributes without adding any new JS library, while delivering authentic mobile app ergonomics across all detail, QR, Escrow confirmation, and Quick Counter Booking sheets.
- **Alternatives considered**:
  - Bootstrap Offcanvas bottom (`offcanvas-bottom`) — rejected because offcanvas defaults to fixed `30vh` height and does not adapt cleanly to centered desktop modals without duplicating markup.

### 2. Non-Shifting Floating Toast Notification System
- **Decision**: Replace inline layout-pushing `<div class="alert ...">` TempData blocks in `Views/Shared/_Layout.cshtml` with a fixed Bootstrap 5 Toast stack (`#psToastContainer`, `position-fixed`, `z-index: 1090`, auto-hide `4500ms`) rendered automatically from `TempData["SuccessMessage"]`, `TempData["ErrorMessage"]`, and `TempData["WarningMessage"]`, plus a global JavaScript helper `window.showPassSlotToast(message, type)` in `wwwroot/js/site.js` for AJAX calls (Escrow buy, Camera scanner errors, etc.).
- **Rationale**: Eliminates layout jump (CLS = 0) on both mobile and desktop while unifying server-rendered redirect feedback and client-side AJAX feedback into one sleek component.
- **Alternatives considered**:
  - SweetAlert2 or Toastify third-party libraries — unnecessary since Bootstrap 5.3+ already bundles an accessible, lightweight Toast component.

### 3. E-Ticket Booking History (`Booking/Index`) with `qrcodejs` & Google Maps Deep Link
- **Decision**: Upgrade `BookingController.Index` to pass a `PlayerBookingHistoryViewModel` splitting the user's bookings into `UpcomingBookings` (`BookingStatus == "CONFIRMED"` and `BookingDate + EndTime > DateTime.Now`) and `HistoryBookings` (past, `"PASSED"`, or cancelled), precomputing `CheckInQrCode` (linking `SlotListing.CheckInQrToken` if `SlotListingId` exists, otherwise `BK-{BookingId:D6}`) and `CanPassNow` via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary`.
  - Outer card shows strictly 4 compact items: Venue Name, Court + Time + Date, Total Price, Status Badge.
  - Tapping a card opens `.ps-bottom-sheet` displaying `#BK-{BookingId}`, full venue address, customer name & phone, high-contrast QR rendered via `qrcodejs` CDN (`https://cdn.jsdelivr.net/npm/qrcodejs@1.0.0/qrcode.min.js`) with monospace code fallback, Google Maps directions button (`https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(venueName + ", " + address)}`), and **Bận đột xuất? Pass sân** button when `CanPassNow == true`.
- **Rationale**: Zero database schema changes; reuses existing `Booking.BookingId`, `Booking.SlotListingId`, `Venue.Address`, and `DynamicPricingAndBoundaryService`.
- **Alternatives considered**:
  - Adding a `QrToken` column to `Bookings` — rejected because schema changes are explicitly forbidden.

### 4. Dual-Token Check-in Verification (Pass `PS-...` & Direct Booking `BK-...`) + `html5-qrcode` Camera Scanner
- **Decision**: Enhance `Views/CourtOwner/CheckIn.cshtml` to declutter verbose copy and integrate a clean, prominent live camera scanner using `html5-qrcode` CDN (`https://unpkg.com/html5-qrcode`) alongside manual input, surfacing camera/permission errors via `showPassSlotToast` (replacing `alert()`). Enhance `CourtOwnerController.ProcessCheckInAsync` to accept both:
  1. Pass Slot tokens (`PS-...`) — existing Escrow verification & `CHECKED_IN` disbursement flow (`RowVersion` protected).
  2. Direct Booking e-ticket codes (`BK-000123` or `#BK-123`) — parses `BookingId`, verifies `ValidateVenueOwnershipAsync(booking.VenueId)`, checks `booking.BookingStatus == "CONFIRMED"`, and displays a clear green check-in confirmation card with customer, court, time, and total price.
- **Rationale**: Makes the Player's e-ticket QR code from `Booking/Index` genuinely scannable by the Court Owner's camera at the check-in desk with zero DB schema changes.
- **Alternatives considered**:
  - Supporting only `PS-...` tokens — rejected because scanning a Player's direct `#BK-...` e-ticket QR would return "Mã QR không tồn tại", breaking the end-to-end Player → Owner QR experience.

### 5. Fractional `1.5h` Counter Booking Duration Support
- **Decision**: Support `1h` (`60` min), `1.5h` (`90` min), and `2h` (`120` min) quick chips in the Court Owner empty-slot Bottom Sheet (`Views/CourtOwner/Index.cshtml`). Change `QuickCounterBookingRequest.DurationHours` from `int` to `decimal` (allowed values `1.0m`, `1.5m`, `2.0m`, range `0.5..4.0`) and `CourtOwnerController.QuickPrice` parameter to `decimal durationHours = 1m`. Compute `endTime = startTime.Add(TimeSpan.FromMinutes((int)Math.Round(durationHours * 60m)))`. Existing `CourtScheduleService.ResolveSlotPriceAsync` already computes `duration = (endTime - startTime).TotalHours` (`1.5`), so fractional pricing works automatically from `VenuePricingRules` and persists cleanly in `Booking.EndTime` (`TimeSpan` SQL `time` column)!
- **Rationale**: Works natively with SQL Server `time` column (`StartTime`, `EndTime`) with zero schema changes and exact proportional pricing.
- **Alternatives considered**:
  - Integer-only hours — explicitly rejected because user requested `1h / 1.5h / 2h` quick chips.

### 6. Live Pass Market Countdown & Bottom Sheet Escrow Confirmation
- **Decision**: Add live per-second client-side countdown timers (`data-start-iso="..."`) on both `Views/Home/Index.cshtml` (`#pass-market`) and `Views/CourtOwner/Market.cshtml` Pass Cards showing remaining time (`01:24:15` or `42 phút`) and highlighting `< 45` min urgency. Replace `prompt()` on `Home/Index` Pass purchase with a dedicated `.ps-bottom-sheet` Escrow Confirmation modal pre-filling buyer name from signed-in `User.FullName`, displaying struck-through original price → live stepped price, calling `POST /api/slots/{id}/lock`, and surfacing results via `showPassSlotToast`.
- **Rationale**: Eliminates native browser `prompt()` dialogs, boosts mobile polish, and enforces 30-minute Giờ G + `RowVersion` concurrency seamlessly.

### 7. Court Owner Revenue 3-KPI Layout & 7-Day Bar Chart (`Chart.js` CDN)
- **Decision**: Extend `CourtOwnerRevenueViewModel` with `List<DailyRevenuePoint> Last7Days` (`DateLabel`, `CounterRevenue`, `PassRevenue`, `TotalRevenue`) and `TotalOrderAndPassCount` (for KPI #3), populated in `CourtScheduleService.GetCourtOwnerRevenueAsync` by querying the 7-day window ending on `SelectedDate` (`SelectedDate.AddDays(-6)` through `SelectedDate`) and counting both `SlotStatus.CHECKED_IN` and `SlotStatus.COMPLETED` for Pass revenue so checked-in Pass slots immediately reflect in owner KPIs and charts. Render a portrait-optimized stacked/single bar chart via `Chart.js` CDN (`https://cdn.jsdelivr.net/npm/chart.js@4.4.7/dist/chart.umd.min.js`) and replace the 2 mobile transaction `<table>` blocks with sleek Card lists on `< 768px`.
- **Rationale**: Delivers instant mobile business visibility with zero DB schema changes and clean separation of aggregation logic in `CourtScheduleService`.
