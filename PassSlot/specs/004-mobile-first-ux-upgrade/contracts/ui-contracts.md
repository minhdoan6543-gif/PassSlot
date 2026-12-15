# UI Contracts: Mobile-First UX/UI Upgrade

**Feature**: `004-mobile-first-ux-upgrade`  
**Date**: 2026-12-12

## 1. Visual Theme & Responsive Breakpoints

| Token | Value | Usage |
|---|---|---|
| Primary Brand Dark | `#0f766e` / `#15803d` | Top mobile hero header gradient, active nav accents, primary icons |
| Page Background | `#f4f6f8` | Global app canvas |
| Primary CTA Yellow | `#eab308` (hover `#ca8a04`, dark text `#1f2937`) | "ĐẶT LỊCH", "Xác nhận", prominent center actions |
| Surface Card | `#ffffff`, `border-radius: 16px`, soft shadow | Venue cards, Upcoming Match card, modals |
| Mobile Breakpoint | `< 768px` (Bootstrap `md` down) | Fixed bottom nav bar, Player mobile hero, CourtOwner 3-column square tile grid |
| Desktop Breakpoint | `>= 768px` (Bootstrap `md` up) | Top horizontal navbar, streamlined full CourtOwner schedule matrix |

### 4-Color Unified Court Status Palette
| Status | Vietnamese Label | Surface / Accent |
|---|---|---|
| `Empty` | Trống | Green (`#dcfce7` bg, `#15803d` border/text) |
| `Booked` | Đã đặt | Yellow (`#fef9c3` bg, `#a16207` border/text) |
| `Listed` | Đang Pass | Orange (`#ffedd5` bg, `#c2410c` border/text) |
| `EscrowPaid` | Đã ký quỹ chờ QR | Blue (`#dbeafe` bg, `#1d4ed8` border/text) |

## 2. Role-Adaptive Bottom Navigation Bar (`< 768px`)

- Legacy hamburger button (`navbar-toggler`) is hidden on `< 768px`.
- Top header never wraps or overlaps text from `320px` to `767px`.
- Fixed-bottom bar (`height: 64px`, `z-index: 1030`) with 5 equal columns; column 3 is a raised circular button (`54px x 54px`, `-16px` top offset, soft elevation shadow).

| Slot | Player / Guest | CourtOwner / Admin |
|---|---|---|
| 1 | **Trang chủ** (`Home/Index`) | **Sân trống** (`CourtOwner/Index`) |
| 2 | **Lịch của tôi** (`Booking/Index`) | **Sàn Pass** (`CourtOwner/Market`) |
| 3 (Center Circle) | **Săn Pass** (`Home/Index?filter=pass#pass-market`) | **Quét QR** (`CourtOwner/CheckIn`) |
| 4 | **Đánh ghép** (`Home/Index?filter=social#venue-list`) | **Doanh thu** (`CourtOwner/Revenue`) |
| 5 | **Tài khoản** (Account Sheet / `Account/Login`) | **Quản lý sân** (`CourtOwner/Venues`) |

## 3. Player Home (`Views/Home/Index.cshtml`) & 3-Tap Booking (`Views/Booking/Create.cshtml`)

1. **Green Hero Header**: Initial avatar circle + current date + `"Xin chào, {DisplayName}"` + floating white search bar with inline QR Scanner icon button (`CourtOwner/CheckIn` for owners, or QR modal/input for players).
2. **Pinned "Trận sắp tới" Card**: Rendered immediately below search bar only when `Model.UpcomingMatch != null`. Actions:
   - **Mở mã QR Check-in** → Opens Bootstrap modal with large scannable QR code + bold token string + match info.
   - **Bận đột xuất? Pass ngay** → Navigates to `Home/CreateSlot?bookingId={BookingId}` (shown when `CanPassNow == true`).
3. **Sport Row (5 icons)** + **3 Vietnamese Quick-Filter Chips**:
   - Icons: `Cầu lông`, `Pickleball`, `Bóng đá`, `Gym`, `Spa`.
   - Chips: `Có suất Pass rẻ`, `Trống giờ này`, `Đánh ghép`.
4. **Venue Cards**:
   - Live green badge: `Trống X sân (HH:00 - HH+1:00)`.
   - Venue name, address, reference price from `VenuePricingRules`.
   - Prominent orange strip when `HasActivePassSlots == true` showing count & lowest live Pass price.
   - Golden-yellow `ĐẶT LỊCH` button linking to `Booking/Create?venueId={VenueId}`.
5. **3-Tap Booking Flow**:
   - Step 1: Date selector (`Hôm nay` / `Ngày mai` / date input).
   - Step 2: Available hour grid (each button shows `HH:00` + calculated price in VNĐ) → Available sub-court pills (`Sân số 1..N`).
   - Step 3: Auto-filled `CustomerName` & `CustomerPhone` + golden-yellow `Xác nhận` button.

## 4. Court Owner Dashboard (`Views/CourtOwner/Index.cshtml`)

1. **Decluttered Header**:
   - If `Model.AvailableVenues.Count == 1`: hide venue `<select>`, show compact venue name title directly in header.
   - If `Model.AvailableVenues.Count > 1`: keep compact venue `<select>`.
   - Removed: wide "Làm mới dữ liệu" button and verbose 5-line status legend block.
2. **Mobile View (`< 768px`)**:
   - Auto-selects `Model.DefaultActiveHour` (current hour on Today).
   - Past hours (`hour < CurrentHourNow` on Today) hidden by default; toggle switch `"Xem giờ đã qua"` reveals them.
   - Horizontal scrollable hour-button strip.
   - 1-line summary: `Khung HH:00: Còn X/Y sân trống` + chip button `Chỉ xem sân trống`.
   - 3-column grid of large square court tiles (`repeat(3, 1fr)`) in the 4 unified colors.
3. **Desktop View (`>= 768px`)**:
   - Full schedule matrix table, clean spacing, same 4 unified colors.
4. **Empty Court Quick Action Modal** (triggered on tap/click of any Green `Empty` court tile):
   - Shows venue name, court number, date, start hour.
   - **Tab/Section A — Đặt sân tại quầy siêu tốc**: Customer name (default `"Khách vãng lai"`), duration (`1`, `2`, `3` giờ), live auto-calculated total price from `VenuePricingRules`, submit button.
   - **Tab/Section B — Xả sân trống giờ chót**: Original price from `VenuePricingRules`, editable discounted Pass price (default 75%), floor price, 30-min boundary indicator (disables submit with clear warning if `< 30` min before start), 1-click submit to PassSlot marketplace.
