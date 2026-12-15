# Phase 0 Research: Mobile-First UX/UI Upgrade

**Feature**: `004-mobile-first-ux-upgrade`  
**Date**: 2026-12-12

## Research Decisions

### 1. Mobile-First Design System & Color Tokens
- **Decision**: Define a cohesive CSS custom-property design token layer in `wwwroot/css/site.css` layered cleanly over Bootstrap 5.3+ (`--ps-brand-dark: #0f766e`, `--ps-brand-green: #15803d`, `--ps-bg: #f4f6f8`, `--ps-cta-yellow: #eab308`, `--ps-radius-card: 16px`, `--ps-radius-pill: 999px`) and standardize the 4 court-status colors across both mobile 3-column tiles and desktop matrix cells:
  - **Trống (Available)**: Green (`#15803d` / `#dcfce7`)
  - **Đã đặt (Booked)**: Yellow (`#a16207` / `#fef9c3`)
  - **Đang Pass (Listed)**: Orange (`#c2410c` / `#ffedd5`)
  - **Đã ký quỹ chờ QR (EscrowPaid)**: Blue (`#1d4ed8` / `#dbeafe`)
- **Rationale**: Keeps full alignment with Constitution Principle IV (Bootstrap 5 + custom CSS, light modern venue-centric UI) while achieving a modern native-like sports booking app aesthetic without introducing heavy frontend build toolchains or JS frameworks.
- **Alternatives considered**:
  - Tailwind CSS build pipeline — rejected because it adds Node/npm build complexity and conflicts with the project's Bootstrap 5.3+ standard.
  - Inline styles per Razor view — rejected because it creates inconsistent status colors between `CourtOwner/Index` mobile and desktop views.

### 2. Fixed Bottom Navigation Bar & Role-Adaptive Routing (`< 768px`)
- **Decision**: In `Views/Shared/_Layout.cshtml`, fix mobile header wrapping by making the top navbar compact (single-row, truncated brand/role badge) and hiding the Bootstrap hamburger toggler (`d-none d-md-inline-flex` or desktop-only top nav) on `< 768px`. Add a dedicated fixed-bottom navigation bar (`d-flex d-md-none`) with 5 equal-width slots and a raised circular center CTA button, adding `padding-bottom: 84px` to `<main>` on `< 768px`.
  - **Player / Guest (5 items)**:
    1. **Trang chủ** → `Home/Index`
    2. **Lịch của tôi** → `Booking/Index`
    3. **[Center Circular CTA: Săn Pass]** → `Home/Index?filter=pass#pass-market` (publicly accessible for both Guests and Players; fixes the existing bug where `_Layout.cshtml` pointed Players/Guests to `CourtOwner/Market` which requires `Admin,CourtOwner`)
    4. **Đánh ghép** → `Home/Index?filter=social#venue-list`
    5. **Tài khoản** → Account modal/sheet or `Account/Login` (for Guest) / quick account drawer with profile & logout (for Player)
  - **CourtOwner / Admin (5 items)**:
    1. **Sân trống** → `CourtOwner/Index`
    2. **Sàn Pass** → `CourtOwner/Market`
    3. **[Center Circular CTA: Quét QR]** → `CourtOwner/CheckIn`
    4. **Doanh thu** → `CourtOwner/Revenue`
    5. **Quản lý sân** → `CourtOwner/Venues`
- **Rationale**: Guarantees zero dead links or unauthorized redirects (`403 AccessDenied`) for any role while fulfilling the exact 5-item + raised center button UX.
- **Alternatives considered**:
  - Keeping Bootstrap offcanvas hamburger on mobile — explicitly rejected by feature requirements.
  - Opening `CourtOwner/Market` to `[AllowAnonymous]` — rejected because `CourtOwner/Market` contains owner-specific management actions and venue-ownership filters; routing Players/Guests to the public Pass marketplace section on `Home/Index` preserves strict RBAC isolation.

### 3. Zero-Migration Sport Category & Quick Filter Mapping
- **Decision**: Reuse existing columns in `Venues`, `VenuePricingRules`, `Bookings`, and `SlotListings` without adding any tables or columns:
  - **5 Sport Categories**: Map `Venue.CategoryId` (`1 = Cầu lông`, `2 = Pickleball`, `3 = Bóng đá`, `4 = Gym`, `5 = Spa`) with secondary keyword matching on `VenueName` / `PromoNotes` if `CategoryId` is default.
  - **Chip "Có suất Pass rẻ"**: Venues having at least one `SlotListing` where `Status == SlotStatus.LISTED` and `SlotStartTime > DateTime.Now`.
  - **Chip "Trống giờ này"**: Venues where live `AvailableCourtsCurrentHour > 0` (computed as `TotalUnits` minus active `CONFIRMED` bookings and non-cancelled `SlotListings` overlapping the current hour).
  - **Chip "Đánh ghép"**: Venues having an active `VenuePricingRule` with `SlotType == CourtSlotType.Social` (or matching "đánh ghép"/"giao lưu" in `PromoNotes`).
- **Rationale**: Strictly satisfies FR-005 (zero database schema changes) while making every sport icon and Vietnamese quick-filter chip functional on real SQL Server data.
- **Alternatives considered**:
  - Adding `SportType` or `AllowsSocialPlay` columns to `Venues` — rejected because schema changes are explicitly prohibited.

### 4. Client-Side QR Code Rendering for "Trận sắp tới" Popup
- **Decision**: Render a high-contrast scannable QR code in the Player's "Mở mã QR Check-in" Bootstrap modal using the lightweight `qrcodejs` library (loaded via CDN with an offline-safe SVG/text token fallback). For purchased Pass slots (`SlotListings` with `ESCROW_PAID` / `LOCKED` where `BuyerUserId` matches current user), encode `CheckInQrToken` (e.g., `PS-XXXXXXXX`). For direct `Bookings` (`CONFIRMED`), encode `BK-{BookingId}` alongside booking metadata (venue, court, time).
- **Rationale**: Produces an immediately scannable, large QR code without adding server-side NuGet image-generation dependencies or new DB columns.
- **Alternatives considered**:
  - Server-side `QRCoder` NuGet package — unnecessary extra dependency for a simple token string that renders cleanly client-side.

### 5. 3-Tap Booking Flow & Live Slot Availability Endpoint
- **Decision**: Upgrade `BookingController.Create` (`Views/Booking/Create.cshtml`) into a guided 3-tap flow backed by a lightweight JSON availability endpoint `GET /Booking/GetAvailability?venueId={id}&date={yyyy-MM-dd}` (delegating to `CourtScheduleService`):
  - **Tap 1**: Date quick-pills (`Hôm nay`, `Ngày mai`, + compact date picker).
  - **Tap 2**: Grid of available hour buttons showing live calculated price from `VenuePricingRules` (via `CourtScheduleService.ResolveSlotPriceAsync`) and disabling past/full/`< 30 min` hours; tapping an hour reveals available sub-court chips (`Sân số 1..N`) with the first available court auto-selected.
  - **Tap 3**: Auto-filled `CustomerName` and `CustomerPhone` from `Users` (logged-in account) + prominent golden-yellow **Xác nhận** CTA button.
  - Server-side `POST /Booking/Create` validates the 30-minute boundary via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary`, checks overlapping `Bookings` and active `SlotListings`, recalculates authoritative `TotalPrice` via `CourtScheduleService.ResolveSlotPriceAsync`, and handles `DbUpdateConcurrencyException`.
- **Rationale**: Eliminates manual typing of times, court numbers, and prices; guarantees server-side pricing integrity and Constitution Principles II & III.
- **Alternatives considered**:
  - Purely client-side static price list — rejected because prices vary by `ApplicableDayType` (Weekdays/Weekends/All) and time window in `VenuePricingRules`.

### 6. Court Owner Mobile 3-Column Grid & Dual-Action Empty-Slot Modal
- **Decision**: Enhance `Views/CourtOwner/Index.cshtml` with responsive dual layout sharing the same server-rendered `CourtScheduleMatrixViewModel`:
  - **Header declutter**: When `Model.AvailableVenues.Count == 1`, hide the `<select name="venueId">` dropdown and display only the venue name cleanly in the compact header; remove the wide "Làm mới dữ liệu" button and the verbose 5-line legend block.
  - **Mobile view (`d-block d-md-none`)**:
    - Default active hour = current hour clamped to operating hours (`5..21`); past hours (`hour < currentHour` when `SelectedDate == Today`) are hidden by default with a toggle switch ("Xem giờ đã qua").
    - Horizontal scrollable pill strip of hour buttons.
    - Single-line summary `Khung HH:00: Còn X/Y sân trống` + toggle chip `Chỉ xem sân trống`.
    - 3-column CSS grid (`grid-template-columns: repeat(3, 1fr)`) of large square thumb-friendly tiles (`aspect-ratio: 1 / 1` or `min-height: 92px`) with the 4 unified status colors.
  - **Desktop view (`d-none d-md-block`)**: Streamlined full schedule matrix table with the same 4 unified colors.
  - **Empty-Slot Quick Action Modal**: Clicking/tapping any Green (`Empty`) tile on mobile or desktop opens a single modal with two tabs/actions:
    1. **Đặt sân tại quầy siêu tốc** (`POST /CourtOwner/QuickCounterBooking`): CustomerName defaults to `"Khách vãng lai"`, duration selector (`1`, `2`, `3` giờ), live total price fetched via `GET /CourtOwner/QuickPrice?venueId=&date=&startHour=&durationHours=` from `VenuePricingRules`.
    2. **Xả sân trống giờ chót** (`POST /CourtOwner/FlashPassEmptySlot`): Pre-fills original price from `VenuePricingRules` and suggests a discounted Pass price (e.g., 75% of original, editable) + floor price, validates `>= 30` minutes before `SlotStartTime` via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary` (disabling the button with clear Vietnamese notice if `< 30` minutes), checks slot availability, and creates a `SlotListing` with `Status = LISTED` and `CheckInQrToken = "PS-..."`.
- **Rationale**: Consolidates walk-in counter booking and last-minute flash-pass into 1 tap from the live schedule without leaving `CourtOwner/Index`, while preserving existing `CourtOwner/CounterBooking` as a fallback route.
- **Alternatives considered**:
  - Navigating to separate pages for counter booking and flash-pass — rejected because it breaks the fast 15-second counter workflow on mobile.
