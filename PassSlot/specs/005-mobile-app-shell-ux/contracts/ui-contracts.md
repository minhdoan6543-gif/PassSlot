# UI Contracts: Mobile App-Shell, Card & Bottom Sheet Upgrade

**Feature**: `005-mobile-app-shell-ux`  
**Date**: 2026-12-15

## 1. Global Mobile App-Shell Standards

1. **Card Replacement on Mobile (`< 768px`)**:
   - Zero `<table>` rendered visibly on `< 768px` across:
     - `Views/Booking/Index.cshtml` (E-ticket cards on all viewports)
     - `Views/CourtOwner/Market.cshtml` (Card list on `< 768px`, clean table on `>= 768px`)
     - `Views/CourtOwner/Venues.cshtml` (Card list on `< 768px`, clean table on `>= 768px`)
     - `Views/CourtOwner/Revenue.cshtml` (Card list on `< 768px`, clean table on `>= 768px`)
   - All cards use `border-radius: 16px`, subtle shadow (`var(--ps-shadow-sm)`), generous `14px–16px` padding.
2. **Copy & Button Declutter**:
   - Remove verbose top explanatory `<p>` paragraphs from `Booking/Index`, `CourtOwner/Market`, `CourtOwner/Venues`, `CourtOwner/CheckIn`, and `CourtOwner/Revenue`.
   - Remove duplicate "Trang chủ" / "Về Ma trận Lịch" buttons on pages already reachable via the fixed bottom navigation bar.
3. **Floating Toast Notification System**:
   - Fixed-position Toast stack (`#psToastContainer`) in `_Layout.cshtml` handles `TempData["SuccessMessage"]`, `TempData["ErrorMessage"]`, `TempData["WarningMessage"]` with zero layout shift.
   - Global JS function `window.showPassSlotToast(message, type)` (`"success" | "danger" | "warning"`) replaces `alert()` and layout-pushing alert boxes.
4. **Bottom Sheet Pattern (`.modal.ps-bottom-sheet`)**:
   - On `< 768px`: slides up from bottom edge, `border-radius: 24px 24px 0 0`, drag-handle bar at top, `max-height: 90vh`, scrollable body.
   - Applied to:
     - E-Ticket Detail & QR Sheet (`Booking/Index`)
     - Escrow Buy Confirmation Sheet (`Home/Index`)
     - Quick Counter Booking & Flash-Pass Sheet (`CourtOwner/Index`)
     - Booked Slot Detail Sheet (`CourtOwner/Index`)
     - Upcoming Match QR Sheet (`Home/Index`)
     - Mobile Account Sheet (`_Layout.cshtml`)

## 2. E-Ticket Booking History (`Views/Booking/Index.cshtml`)

- **2 Tabs**: `Sắp tới ({count})` (default active) and `Lịch sử ({count})`.
- **Outer Card (Strictly 4 items)**:
  1. Venue Name (`VenueName`)
  2. Sub-court + Time Slot + Date (`{CourtNumber} • {TimeRangeFormatted} • {Date}`)
  3. Total Price (`{TotalPrice:N0}đ`)
  4. Status Badge (`Đã xác nhận` / `Đã Pass` / `Đã qua`)
- **Bottom Sheet on Tap**:
  - Order Code (`#BK-{BookingId}`), Venue Address, Customer Name & Phone
  - Large high-contrast scannable QR code rendered via `qrcodejs` CDN (`QrCodeValue`) + monospace text code
  - Google Maps button (`Chỉ đường Google Maps`) opening `GoogleMapsUrl` in a new tab
  - Action button `Bận đột xuất? Pass sân` (links to `Home/CreateSlot?bookingId={BookingId}` when `CanPassNow == true`, otherwise hidden/disabled with 30-min Giờ G note)

## 3. PassSlot Market (`Views/Home/Index.cshtml` & `Views/CourtOwner/Market.cshtml`)

- Each Pass card displays:
  - Live countdown badge (`data-start-iso="..."`, updating every second)
  - Struck-through original price (`OriginalPrice`) → bold stepped live price (`LiveCalculatedPrice`)
  - On `Home/Index`: 1-tap `Mua ngay (Escrow)` opens `.ps-bottom-sheet` Escrow Confirmation Sheet (pre-filled buyer name, locked price preview, confirm button → `POST /api/slots/{id}/lock` → `showPassSlotToast`).

## 4. Court Owner Upgrades (`CourtOwner/Index`, `CourtOwner/CheckIn`, `CourtOwner/Revenue`)

- **Empty-Slot Bottom Sheet (`CourtOwner/Index`)**:
  - Uses `.modal.ps-bottom-sheet`.
  - Quick duration chips: **`1h`**, **`1.5h`**, **`2h`** (live price lookup via `/CourtOwner/QuickPrice`).
  - Default customer name: **`Khách vãng lai`**.
  - Integrated **`Xả sân giờ chót lên PassSlot`** tab/button enforcing `>= 30` min Giờ G boundary.
- **Check-in QR Desk (`CourtOwner/CheckIn`)**:
  - Manual input + prominent live camera scanner viewport powered by `html5-qrcode` CDN (`facingMode: "environment"`), with Toast error reporting on camera denial.
  - Displays clean confirmation card for both `PS-...` Pass slots (Escrow disbursement) and `BK-...` direct booking e-tickets.
- **Revenue Dashboard (`CourtOwner/Revenue`)**:
  - 3 prominent KPI cards:
    1. **Hôm nay** (`DailyTotalRevenue`)
    2. **Tháng này** (`MonthlyTotalRevenue`)
    3. **Tổng lượt đặt/Pass** (`MonthlyTotalTransactions` + daily breakdown)
  - 1 responsive portrait-friendly 7-day bar chart rendered via `Chart.js` CDN (`canvas#revenue7DayChart`).
  - Mobile `< 768px` transaction list rendered as clean rounded cards instead of tables.
