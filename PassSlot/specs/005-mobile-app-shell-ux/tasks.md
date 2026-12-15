# Tasks: Nâng cấp giao diện chuẩn Mobile App (App-Shell, Card & Bottom Sheet)

**Input**: Design documents from `/specs/005-mobile-app-shell-ux/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/ui-contracts.md`, `contracts/api-contracts.md`, `quickstart.md`

**Tests**: Not explicitly requested as automated unit tests; verified via `dotnet build --no-restore` and the end-to-end validation scenarios in `quickstart.md`.

**Organization**: Tasks are grouped by user story (US1–US5) to enable independent implementation and testing of each increment.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (`[US1]`, `[US2]`, `[US3]`, `[US4]`, `[US5]`)
- Exact repository-relative file paths and explicit `data-model.md` field citations included.

---

## Phase 1: Setup (Shared App-Shell Primitives)

**Purpose**: Establish shared CSS & JS primitives for Bottom Sheets, floating Toast notifications, and live countdown timers while preserving zero DB schema changes.

- [X] T001 Verify clean baseline build (`dotnet build --no-restore`) and confirm zero modifications to existing entity schemas (`Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`) in `Models/` and `Data/PassSlotDbContext.cs`
- [X] T002 Add reusable `.modal.ps-bottom-sheet` slide-up mobile modal styles (with drag handle, `24px` top radius, scrollable body), `.ps-toast-container` floating toast styles, E-Ticket card styles, and mobile KPI/chart styles in `wwwroot/css/site.css`
- [X] T003 Implement global `window.showPassSlotToast(message, type)` helper and live per-second countdown ticker (`[data-countdown-iso]`) in `wwwroot/js/site.js`

---

## Phase 2: User Story 1 - Chuẩn hóa trải nghiệm Mobile App toàn hệ thống (Card, Bottom Sheet & Toast) (Priority: P1) 🎯 MVP

**Goal**: Replace layout-shifting inline TempData alerts with floating Bootstrap 5 Toasts globally, apply `.ps-bottom-sheet` to shared mobile sheets, and replace mobile `< 768px` tables and verbose intro paragraphs/duplicate Home buttons on `CourtOwner/Venues` (with `Booking/Index`, `CourtOwner/Market`, and `CourtOwner/Revenue` completed in their dedicated story phases).

**Independent Test**: Trigger a success/error notification to verify floating Toast appears without shifting page layout; open `/CourtOwner/Venues` at `375px` to verify rounded `16px` Venue Cards replace the table with zero verbose intro text or duplicate Home buttons.

### Implementation for User Story 1

- [X] T004 [US1] Replace layout-shifting inline `TempData` `<div class="alert">` blocks with a fixed floating Bootstrap 5 Toast container (`#psToastContainer`) auto-triggered on page load, and add `.ps-bottom-sheet` to `#mobileAccountModal` in `Views/Shared/_Layout.cshtml`
- [X] T005 [P] [US1] Redesign `Views/CourtOwner/Venues.cshtml` to remove the verbose intro paragraph and duplicate navigation button, keep a streamlined desktop table (`>= 768px`), and render clean `16px`-rounded Venue Management Cards on mobile (`< 768px`) (citing `data-model.md`: `Venue.VenueName`, `Venue.Address`, `Venue.ContactPhone`, `Venue.TotalUnits`)

**Checkpoint**: Global floating Toast stack, Bottom Sheet primitive, and Venue Management mobile cards are live.

---

## Phase 3: User Story 2 - Trang "Lịch sử Đặt sân của tôi" dạng Vé Điện Tử kèm mã QR & Chỉ đường (Priority: P1)

**Goal**: Upgrade `Booking/Index` into a 2-tab (**Sắp tới** / **Lịch sử**) E-Ticket card list showing strictly 4 compact fields outside, opening a Bottom Sheet on tap with `#BK-...`, venue address, booker details, large scannable QR (`qrcodejs` CDN), Google Maps directions link, and 30-minute-guarded "Bận đột xuất? Pass sân" action.

**Independent Test**: Sign in as `Player` with upcoming (`>= 30m` and `< 30m`) and historical bookings; open `/Booking/Index` at `375px`, confirm 2 tabs, 4-field outer cards, and tap to inspect Bottom Sheet QR, Google Maps URL, and Pass button visibility.

### Implementation for User Story 2

- [X] T006 [P] [US2] Create `PlayerBookingTicketViewModel` and `PlayerBookingHistoryViewModel` in `Models/ViewModels/PlayerBookingHistoryViewModel.cs` per `data-model.md` (citing `data-model.md`: `Booking.BookingId`, `Booking.BookingStatus`, `Booking.SlotListingId`, `Booking.StartTime`, `Booking.EndTime`, `Booking.TotalPrice`, `Venue.VenueName`, `Venue.Address`, `SlotListing.CheckInQrToken`)
- [X] T007 [US2] Upgrade `BookingController.Index` in `Controllers/BookingController.cs` to build `PlayerBookingHistoryViewModel`, split bookings into `UpcomingTickets` and `HistoryTickets`, link `SlotListing.CheckInQrToken` when `Booking.SlotListingId` exists (else `BK-{BookingId:D6}`), generate `GoogleMapsUrl`, and evaluate `CanPassNow` via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary`
- [X] T008 [US2] Redesign `Views/Booking/Index.cshtml` removing the legacy `<table>`, verbose intro `<p>`, and duplicate "Trang chủ" button; implement 2 tabs (**Sắp tới** / **Lịch sử**), compact 4-item E-Ticket cards, and a `.ps-bottom-sheet` E-Ticket modal rendering `#BK-...`, address, booker info, large `qrcodejs` QR code, Google Maps link, and **Bận đột xuất? Pass sân** button

**Checkpoint**: Players can view E-Tickets in 2 tabs, open scannable QR codes, launch Google Maps directions, and pass slots in 2 taps.

---

## Phase 4: User Story 3 - Sàn PassSlot với Đồng hồ đếm ngược, Giá giảm bậc thang & Bottom Sheet Mua ngay Escrow (Priority: P2)

**Goal**: Upgrade both Player-facing `#pass-market` (`Home/Index`) and Owner-facing `CourtOwner/Market` so Pass cards show live countdown timers, struck-through original price → stepped live price, and (for Players) a 1-tap "Mua ngay (Escrow)" Bottom Sheet confirmation replacing browser `prompt()` with Toast notifications.

**Independent Test**: Open `/` (`#pass-market`) and `/CourtOwner/Market` at `375px`; verify ticking countdowns, struck-through original → live price, mobile Pass cards (zero table on `< 768px`), and 1-tap Escrow Bottom Sheet purchase with Toast feedback.

### Implementation for User Story 3

- [X] T009 [P] [US3] Upgrade `Views/Home/Index.cshtml` `#pass-market` Pass Cards to display live countdown timers (`data-countdown-iso`), struck-through `SlotListing.OriginalPrice` → stepped `LiveCalculatedPrice`, add `.ps-bottom-sheet` to `#upcomingQrModal`, and replace `prompt()` with a new `.ps-bottom-sheet` Escrow Confirmation modal calling `POST /api/slots/{id}/lock` and reporting via `showPassSlotToast` (citing `data-model.md`: `SlotListing.OriginalPrice`, `SlotListing.CurrentAskedPrice`, `SlotListing.Status`, `SlotListing.RowVersion`, `User.FullName`)
- [X] T010 [P] [US3] Redesign `Views/CourtOwner/Market.cshtml` to remove the verbose intro paragraph, bulky 4-box pricing explanation card, and duplicate navigation button; render mobile `< 768px` Pass Cards (`16px` radius) with live countdown timers and struck-through original → live stepped price while keeping a streamlined desktop table (`>= 768px`)

**Checkpoint**: PassSlot Market is clean, live-counting, and native-feeling for both Players and Court Owners.

---

## Phase 5: User Story 4 - Chủ sân: Bottom Sheet đặt quầy siêu tốc (1h / 1.5h / 2h) & Quét QR trực tiếp bằng Camera (Priority: P1)

**Goal**: Convert the Court Owner empty-slot modal into a `.ps-bottom-sheet` supporting quick `1h` / `1.5h` / `2h` duration chips (with proportional `VenuePricingRules` auto-pricing, `"Khách vãng lai"` default, fractional interval overlap checks, and integrated Flash-Pass), and upgrade `CourtOwner/CheckIn` with decluttered UI, prominent `html5-qrcode` camera scanning (Toast errors, no `alert()`), and dual `PS-...` / `BK-...` QR verification.

**Independent Test**: On `/CourtOwner/Index` at `375px`, tap a green empty tile, test `1h`, `1.5h`, `2h` chips & verify auto-price and saved `1.5h` booking (`EndTime = StartTime + 01:30:00`) plus Flash-Pass boundary guard; on `/CourtOwner/CheckIn`, verify manual input + camera scanner and test verifying both `PS-...` and `BK-...` codes.

### Implementation for User Story 4

- [X] T011 [P] [US4] Update `QuickCounterBookingRequest.DurationHours` to `decimal` (`[Range(0.5, 4.0)]`, supporting `1`, `1.5`, `2`) in `Models/ViewModels/QuickOwnerActionRequests.cs` (citing `data-model.md`: `QuickCounterBookingRequest.DurationHours`, `QuickCounterBookingRequest.CustomerName`, `QuickCounterBookingRequest.CustomerPhone`)
- [X] T012 [P] [US4] Extend `QrCheckInViewModel` with `BookingId`, `IsDirectBooking`, and `CustomerPhone` in `Models/ViewModels/QrCheckInViewModel.cs` per `data-model.md` (citing `data-model.md`: `QrCheckInViewModel.BookingId`, `QrCheckInViewModel.IsDirectBooking`, `QrCheckInViewModel.CustomerPhone`)
- [X] T013 [US4] Update `CourtOwnerController.QuickPrice`, `CourtOwnerController.QuickCounterBooking` (fractional `1h`/`1.5h`/`2h` `EndTime` calculation + interval overlap check against `Bookings` and `SlotListings` + `RowVersion` concurrency catch), and `CourtOwnerController.ProcessCheckInAsync` (support both `PS-...` Pass tokens and `BK-...` / `#BK-...` direct booking QR codes with venue ownership check) in `Controllers/CourtOwnerController.cs` (citing `data-model.md`: `Booking.StartTime`, `Booking.EndTime`, `Booking.BookingStatus`, `Booking.RowVersion`, `SlotListing.CheckInQrToken`, `SlotListing.Status`, `SlotListing.RowVersion`)
- [X] T014 [US4] Upgrade `Views/CourtOwner/Index.cshtml` modals (`#emptySlotActionModal` and `#bookedSlotDetailModal`) to `.ps-bottom-sheet`, replace duration selector with quick chips **`1h` / `1.5h` / `2h`**, preserve `"Khách vãng lai"` default, live proportional price display + end-time preview, and keep integrated **Xả sân giờ chót lên PassSlot**
- [X] T015 [US4] Upgrade `Views/CourtOwner/CheckIn.cshtml` to remove verbose intro text and duplicate navigation button, polish the integrated `html5-qrcode` camera scanner frame alongside manual code input, replace `alert()` with `showPassSlotToast`, and render clean verification cards for both PassSlot Escrow disbursement (`PS-...`) and direct e-ticket bookings (`BK-...`)

**Checkpoint**: Court Owners can book `1h/1.5h/2h` walk-ins or flash-pass via Bottom Sheet and scan player phone QR codes directly via camera.

---

## Phase 6: User Story 5 - Trang Doanh thu Chủ sân trực quan (3 Thẻ KPI & Biểu đồ cột 7 ngày) (Priority: P2)

**Goal**: Upgrade `CourtOwner/Revenue` to show 3 prominent KPI cards (**Hôm nay**, **Tháng này**, **Tổng lượt đặt/Pass**), 1 responsive portrait-friendly 7-day bar chart using `Chart.js` CDN, and clean mobile `< 768px` transaction cards replacing wide tables.

**Independent Test**: Open `/CourtOwner/Revenue` at `375px` and `1280px`; verify 3 KPI cards match data, 7-day `Chart.js` bar chart renders cleanly without overflow, and mobile transaction lists render as rounded cards.

### Implementation for User Story 5

- [X] T016 [P] [US5] Add `DailyRevenuePoint` and extend `CourtOwnerRevenueViewModel` with `Last7Days`, `DailyTotalTransactions`, and `MonthlyTotalTransactions` in `Models/ViewModels/CourtOwnerRevenueViewModel.cs` per `data-model.md` (citing `data-model.md`: `DailyRevenuePoint.Date`, `DailyRevenuePoint.Label`, `DailyRevenuePoint.CounterRevenue`, `DailyRevenuePoint.PassRevenue`, `DailyRevenuePoint.TotalRevenue`, `CourtOwnerRevenueViewModel.Last7Days`)
- [X] T017 [US5] Update `CourtScheduleService.GetCourtOwnerRevenueAsync` in `Services/CourtScheduleService.cs` to compute the 7-day revenue series ending on `SelectedDate` (`Bookings` with `BookingStatus == "CONFIRMED"` and `SlotListings` with `Status == CHECKED_IN || COMPLETED`) (citing `data-model.md`: `Booking.TotalPrice`, `Booking.BookingStatus`, `SlotListing.CurrentAskedPrice`, `SlotListing.Status`)
- [X] T018 [US5] Redesign `Views/CourtOwner/Revenue.cshtml` to remove verbose intro text and duplicate buttons, display 3 prominent KPI cards (**Hôm nay**, **Tháng này**, **Tổng lượt đặt/Pass**), render a portrait-friendly 7-day bar chart via `Chart.js` CDN (`canvas#revenue7DayChart`), and replace mobile `< 768px` transaction tables with clean `16px`-rounded cards

**Checkpoint**: All 5 user stories are complete and independently functional.

---

## Phase 7: Polish & Cross-Cutting Verification

**Purpose**: Final clean compilation check and validation against all `quickstart.md` scenarios.

- [X] T019 Verify zero compiler warnings/errors via `dotnet build --no-restore` and confirm 0 modifications to SQL Server entity schemas (`Models/*.cs`, `Data/PassSlotDbContext.cs`)
- [X] T020 Review all upgraded views against `specs/005-mobile-app-shell-ux/quickstart.md` (no visible `<table>` on `< 768px` across the 4 target screens, no `alert()`/`prompt()`, all Bottom Sheets & Toasts wired)

---

## Dependencies & Execution Order

### Phase Dependencies
- **Phase 1 (Setup — `T001`–`T003`)**: Starts immediately; provides `.ps-bottom-sheet`, floating Toast JS helper, and live countdown helper.
- **Phase 2 (US1 — `T004`–`T005`)**: Depends on Phase 1. Enables Toast stack globally for US2–US5.
- **Phase 3 (US2 — `T006`–`T008`)**: Depends on Phase 1 & `T004`.
- **Phase 4 (US3 — `T009`–`T010`)**: Depends on Phase 1 & `T004`.
- **Phase 5 (US4 — `T011`–`T015`)**: Depends on Phase 1 & `T004`.
- **Phase 6 (US5 — `T016`–`T018`)**: Depends on Phase 1 & `T004`.
- **Phase 7 (Polish — `T019`–`T020`)**: Depends on Phases 2–6.

### Parallel Opportunities
- ViewModels `T006` (`PlayerBookingHistoryViewModel.cs`), `T011` (`QuickOwnerActionRequests.cs`), `T012` (`QrCheckInViewModel.cs`), and `T016` (`CourtOwnerRevenueViewModel.cs`) touch separate files and can be created in parallel.
- After Phase 1–2, US2 (`BookingController` + `Booking/Index`), US3 (`Home/Index` + `CourtOwner/Market`), US4 (`CourtOwnerController` + `CourtOwner/Index` + `CourtOwner/CheckIn`), and US5 (`CourtScheduleService` + `CourtOwner/Revenue`) operate on largely disjoint files and can proceed smoothly in sequence or parallel.

### Implementation Strategy
- **MVP First**: Complete Phase 1 + Phase 2 (US1) → Global App-Shell Toast & Bottom Sheet system live.
- **Incremental Delivery**: Deliver US2 (E-Ticket + QR + Maps) → US4 (Owner `1h/1.5h/2h` Bottom Sheet + Camera QR) → US3 (Pass Market countdown + Escrow Bottom Sheet) → US5 (Revenue 3 KPIs + 7-Day Chart).
