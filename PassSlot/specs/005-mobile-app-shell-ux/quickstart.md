# Quickstart & Validation Guide: Mobile App-Shell, Card & Bottom Sheet Upgrade

**Feature**: `005-mobile-app-shell-ux`  
**Date**: 2026-12-15

## Prerequisites
- .NET 10 SDK (`dotnet --version`)
- SQL Server 2019 (`PassSlotDB`) running — **0 migrations required**.

## Build & Run
```powershell
dotnet build
dotnet run
```
Test in browser DevTools at `375x812` (mobile `< 768px`) and `1280x800` (desktop `>= 768px`).

## End-to-End Validation Scenarios

### Scenario 1: Global Mobile App-Shell, Cards, Bottom Sheets & Toasts (US-1)
1. Open `/Booking/Index`, `/CourtOwner/Market`, `/CourtOwner/Venues`, `/CourtOwner/Revenue` at `375px`:
   - Confirm zero horizontal-scrolling `<table>` views; all lists render as `16px` rounded cards.
   - Confirm verbose intro paragraphs and redundant "Trang chủ" buttons are removed.
2. Perform a booking or counter booking:
   - Confirm floating Toast appears smoothly without pushing page layout down and auto-dismisses.

### Scenario 2: E-Ticket Booking History + QR + Maps (US-2)
1. Log in as `Player` and open `/Booking/Index` at `375px`:
   - Confirm 2 tabs: **Sắp tới** and **Lịch sử**.
   - Confirm each outer ticket card shows only 4 items (Venue Name, Court + Time + Date, Total Price, Status Badge).
   - Tap a ticket → confirm Bottom Sheet slides up with `#BK-...`, venue address, booker info, scannable QR code (`qrcodejs`), Google Maps directions button, and **Bận đột xuất? Pass sân** (only when upcoming & `>= 30` min before Giờ G).

### Scenario 3: PassSlot Market Countdown & Escrow Bottom Sheet (US-3)
1. Open `/` (`#pass-market`) and `/CourtOwner/Market`:
   - Confirm live countdown timers tick down and show original price struck through → stepped live price.
   - Tap **Mua ngay (Escrow)** on `/` → confirm Bottom Sheet opens (no browser `prompt()`), confirm lock succeeds with Toast notification (and concurrent/cutoff attempts show error Toast).

### Scenario 4: Court Owner 1h / 1.5h / 2h Bottom Sheet & Camera QR Scanner (US-4)
1. Log in as `CourtOwner` and open `/CourtOwner/Index` at `375px`:
   - Tap a green empty court tile → confirm Bottom Sheet slides up with `"Khách vãng lai"` default, chips **`1h` / `1.5h` / `2h`**, live auto-price update for `1.5h` (`+90 min`), and **Xả sân giờ chót lên PassSlot** option.
   - Submit a `1.5h` walk-in booking → verify saved booking has `EndTime = StartTime + 01:30:00` and Toast confirmation appears.
2. Open `/CourtOwner/CheckIn`:
   - Verify manual code input AND live camera scanner frame (`html5-qrcode`) work smoothly; test scanning/entering both a `PS-...` Pass token and a `BK-...` direct booking e-ticket code.

### Scenario 5: Court Owner Revenue 3 KPI Cards & 7-Day Bar Chart (US-5)
1. Open `/CourtOwner/Revenue` at `375px`:
   - Confirm 3 prominent KPI cards (**Hôm nay**, **Tháng này**, **Tổng lượt đặt/Pass**), 1 crisp 7-day vertical-friendly bar chart (`Chart.js`), and mobile card list below with zero horizontal overflow.
