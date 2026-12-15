# Tasks: Nâng cấp giao diện và trải nghiệm Mobile-First (Mobile-First UX/UI Upgrade)

**Input**: Design documents from `/specs/004-mobile-first-ux-upgrade/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/ui-contracts.md`, `contracts/api-contracts.md`, `quickstart.md`

**Tests**: Not explicitly requested as automated unit test suites in `spec.md`; verification is performed via `dotnet build` and the end-to-end responsive & boundary scenarios in `quickstart.md`.

**Organization**: Tasks are grouped by user story (US1–US4) to enable independent implementation and testing of each increment.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (`[US1]`, `[US2]`, `[US3]`, `[US4]`)
- Every task includes exact repository-relative file paths and cites constrained fields from `data-model.md`.

---

## Phase 1: Setup (Shared Design System & Baseline)

**Purpose**: Establish the emerald-green sports design tokens and verify clean baseline build with zero database schema modifications.

- [X] T001 Verify clean baseline build (`dotnet build`) and confirm zero modifications to existing entity schemas (`Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`) in `Models/` and `Data/PassSlotDbContext.cs`
- [X] T002 Define Mobile-First design tokens (`#0f766e`, `#15803d`, `#f4f6f8`, `#eab308`, soft rounded cards, 4-color unified court status variables for Green/Yellow/Orange/Blue) and mobile bottom-nav styles in `wwwroot/css/site.css`

---

## Phase 2: Foundational (Shared Service Helpers)

**Purpose**: Extend `Services/CourtScheduleService.cs` with reusable live-availability and hour-slot lookup methods required across Player Home (US2), 3-Tap Booking (US2), and Court Owner Quick Actions (US3/US4).

**⚠️ CRITICAL**: Complete before starting US2, US3, and US4 backend/view integration.

- [X] T003 Add `GetVenueAvailabilityByDateAsync(int venueId, DateTime date)` returning per-hour available court lists, calculated `VenuePricingRule.PricePerHour` (citing `data-model.md`: `Venue.TotalUnits`, `VenuePricingRule.DayType`, `VenuePricingRule.SlotType`, `VenuePricingRule.PricePerHour`, `Booking.BookingStatus`, `SlotListing.Status`), and 30-minute cutoff flags via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary` in `Services/CourtScheduleService.cs`
- [X] T004 Add `GetLiveCurrentHourAvailabilityMapAsync(IEnumerable<Venue> venues, DateTime now)` computing `AvailableCourtsNow` per venue for the current operating hour (citing `data-model.md`: `Venue.TotalUnits`, `Booking.BookingStatus`, `SlotListing.Status`) in `Services/CourtScheduleService.cs`

**Checkpoint**: Shared CSS tokens and live-availability service helpers are ready — user stories can now proceed.

---

## Phase 3: User Story 1 - Khung giao diện Mobile-First và Thanh điều hướng dưới đáy theo vai trò (Priority: P1) 🎯 MVP

**Goal**: Fix mobile header text overlap, hide the legacy mobile hamburger menu (`< 768px`), apply the emerald-green modern sports palette globally, and render the role-adaptive 5-item fixed bottom navigation bar with a raised circular center CTA button.

**Independent Test**: Open `/` and `/CourtOwner` at `375px` (`< 768px`) and `1280px` (`>= 768px`) as Guest, `Player`, and `CourtOwner`/`Admin`; verify zero header text overlap, hidden hamburger on mobile, exact 5 bottom-nav items per role with raised center circle, and no 403 error when Guest/Player taps **Săn Pass**.

### Implementation for User Story 1

- [X] T005 [US1] Refactor top navbar in `Views/Shared/_Layout.cshtml` to prevent mobile text overlap (`320px–767px`), hide `.navbar-toggler` on `< 768px`, apply emerald-green `#0f766e` / `#15803d` active states on desktop (`>= 768px`), and fix Player/Guest "Săn Pass" link to route to public `Home/Index?filter=pass#pass-market`
- [X] T006 [US1] Add fixed-bottom 5-item role-adaptive navigation bar (`d-flex d-md-none`) with raised circular center button in `Views/Shared/_Layout.cshtml` matching `contracts/ui-contracts.md` (citing `data-model.md`: `User.Role`, `User.FullName`): Player/Guest (`Trang chủ`, `Lịch của tôi`, `[Săn Pass]`, `Đánh ghép`, `Tài khoản`) and CourtOwner/Admin (`Sân trống`, `Sàn Pass`, `[Quét QR]`, `Doanh thu`, `Quản lý sân`), plus a lightweight Account bottom-sheet modal for mobile `Tài khoản`
- [X] T007 [US1] Add mobile bottom-padding clearance (`padding-bottom: 84px` under `< 768px`) and responsive header/bottom-nav active highlight rules in `wwwroot/css/site.css`

**Checkpoint**: User Story 1 is complete and independently testable across all roles and viewport widths.

---

## Phase 4: User Story 2 - Màn hình trang chủ Người chơi và Quy trình đặt sân 3 chạm (Priority: P1)

**Goal**: Deliver the personalized emerald-green Player Home with floating white search + QR icon, pinned "Trận sắp tới" card (QR Check-in popup + "Bận đột xuất? Pass ngay"), 5 sport icons, 3 Vietnamese quick-filter chips, live Venue Cards, and the 3-Tap Booking flow with auto-pricing and auto-filled user profile.

**Independent Test**: Sign in as `Player`, verify personalized header, pinned "Trận sắp tới" QR modal & Pass link, all 5 sport icons and 3 chips, live Venue Cards, and complete a new booking in 3 taps (`Hôm nay/Ngày mai` → available hour & court → `Xác nhận`) with auto-filled name/phone and server-side 30-min boundary validation.

### Implementation for User Story 2

- [X] T008 [P] [US2] Create `PlayerHomeViewModel`, `UpcomingMatchCardViewModel`, and `VenueCardViewModel` in `Models/ViewModels/PlayerHomeViewModel.cs` per `data-model.md` (citing `data-model.md`: `Venue.CategoryId`, `Venue.TotalUnits`, `VenuePricingRule.PricePerHour`, `VenuePricingRule.SlotType`, `Booking.BookingStatus`, `SlotListing.Status`, `SlotListing.CheckInQrToken`, `User.FullName`)
- [X] T009 [P] [US2] Create `QuickBookingViewModel` and `HourSlotAvailabilityDto` in `Models/ViewModels/QuickBookingViewModel.cs` per `data-model.md` (citing `data-model.md`: `Booking.CustomerName`, `Booking.CustomerPhone`, `Booking.TotalPrice`, `User.FullName`, `User.Phone`)
- [X] T010 [US2] Upgrade `HomeController.Index(string? q, int? category, string? filter)` in `Controllers/HomeController.cs` to build `PlayerHomeViewModel` using `CourtScheduleService`, resolve the player's earliest future `UpcomingMatch` (from `Bookings` or purchased `SlotListings`), apply search/category/chip filters (`pass`, `available`, `social`), and compute live `LowestPassPrice` via `DynamicPricingAndBoundaryService.CalculateLivePrice`
- [X] T011 [US2] Redesign `Views/Home/Index.cshtml` with emerald-green hero header (initial avatar, current date, greeting, floating white search bar with QR icon), conditional pinned **Trận sắp tới** card + scannable QR Check-in modal (`qrcodejs` with text fallback) + **Bận đột xuất? Pass ngay** button, 5 sport icons (`Cầu lông`, `Pickleball`, `Bóng đá`, `Gym`, `Spa`), 3 Vietnamese chips (`Có suất Pass rẻ`, `Trống giờ này`, `Đánh ghép`), live Venue Cards (live availability badge, reference price, orange Pass banner, yellow `ĐẶT LỊCH` CTA), and public `#pass-market` last-minute Pass section
- [X] T012 [US2] Add `GET /Booking/GetAvailability(int venueId, DateTime date)` JSON endpoint and upgrade `GET/POST /Booking/Create` in `Controllers/BookingController.cs` to pre-fill `CustomerName`/`CustomerPhone` from `Users`, validate 30-min boundary via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary`, check overlaps against both `Bookings` and active `SlotListings`, recalculate authoritative `TotalPrice` via `CourtScheduleService.ResolveSlotPriceAsync`, and handle `DbUpdateConcurrencyException` (citing `data-model.md`: `Booking.CustomerPhone`, `Booking.RowVersion`, `SlotListing.Status`)
- [X] T013 [US2] Redesign `Views/Booking/Create.cshtml` as the guided 3-Tap Booking UI (Step 1: `Hôm nay` / `Ngày mai` + date picker → Step 2: live available hour buttons with price + sub-court chips fetched from `/Booking/GetAvailability` → Step 3: auto-filled player info + yellow `Xác nhận` CTA)

**Checkpoint**: User Story 2 is complete — Players can discover venues, view QR check-in, and complete 3-tap bookings end-to-end.

---

## Phase 5: User Story 3 - Màn hình Chủ sân tối giản: Mở lên thấy ngay sân trống (Priority: P1)

**Goal**: Declutter the Court Owner dashboard (hide venue dropdown when owning 1 venue, remove wide Refresh button and 5-line legend), auto-jump to the current hour on mobile (`< 768px`) with hidden past hours + toggle switch, horizontal hour strip, 1-line summary + "Chỉ xem sân trống" filter, and thumb-friendly 3-column square court grid using 4 unified status colors, while preserving the streamlined desktop matrix (`>= 768px`).

**Independent Test**: Sign in as single-venue and multi-venue `CourtOwner`, test `/CourtOwner` at `375px` and `1280px`; verify header declutter, auto-jump to current hour, past-hour toggle, 1-line summary, "Chỉ xem sân trống" filter, 3-column square tiles in 4 colors on mobile, and clean matrix on desktop.

### Implementation for User Story 3

- [X] T014 [P] [US3] Extend `CourtScheduleMatrixViewModel` in `Models/ViewModels/CourtScheduleMatrixViewModel.cs` with `IsSingleVenueOwner`, `DefaultActiveHour`, `CurrentHourNow`, and `ActiveHour` (citing `data-model.md`: `CourtScheduleMatrixViewModel.IsSingleVenueOwner`, `CourtScheduleMatrixViewModel.DefaultActiveHour`, `CourtScheduleMatrixViewModel.CurrentHourNow`)
- [X] T015 [US3] Update `CourtOwnerController.Index(int? venueId, DateTime? date, int? activeHour)` in `Controllers/CourtOwnerController.cs` to pass optional `activeHour` into `CourtScheduleMatrixViewModel` so redirects preserve the owner's selected mobile hour
- [X] T016 [US3] Redesign `Views/CourtOwner/Index.cshtml` to hide venue `<select>` when `Model.IsSingleVenueOwner` is true, remove the wide "Làm mới dữ liệu" button and 5-line legend block, render the mobile (`< 768px`) horizontal hour strip (auto-selected to `DefaultActiveHour`, past hours hidden with `"Xem giờ đã qua"` toggle), 1-line summary `Khung HH:00: Còn X/Y sân trống` + `Chỉ xem sân trống` toggle, 3-column square court grid with 4 unified colors (Green/Yellow/Orange/Blue), and keep the streamlined desktop (`>= 768px`) matrix table with the same 4 colors
- [X] T017 [US3] Add mobile 3-column square tile grid styles, horizontal scrollable hour-pill styles, and unified 4-color cell classes (`.slot-empty`, `.slot-booked`, `.slot-listed`, `.slot-escrow`) in `wwwroot/css/site.css`

**Checkpoint**: User Story 3 is complete — Court Owners immediately see empty courts above the fold on mobile and have a clean matrix on desktop.

---

## Phase 6: User Story 4 - Đặt sân tại quầy siêu tốc và Xả sân trống giờ chót cho Chủ sân (Priority: P2)

**Goal**: Enable 1-tap actions from any Green (`Empty`) court tile on `CourtOwner/Index` via a single dual-action modal: (A) Express Walk-in Counter Booking (defaults to `"Khách vãng lai"`, hour selector, auto-price from `VenuePricingRules`) and (B) 1-click Last-Minute Flash-Pass directly onto PassSlot (`>= 30` min boundary + overlap/concurrency protection).

**Independent Test**: Tap a Green tile `>= 30` min from now and test both Quick Counter Booking (verify auto-price & Yellow tile update) and Flash-Pass Empty Slot (verify Orange tile & listing on PassSlot); tap a Green tile `< 30` min from now and verify Flash-Pass is blocked with a clear boundary message.

### Implementation for User Story 4

- [X] T018 [P] [US4] Create `QuickCounterBookingRequest` and `FlashPassRequest` in `Models/ViewModels/QuickOwnerActionRequests.cs` per `data-model.md` (citing `data-model.md`: `QuickCounterBookingRequest.CustomerName`, `QuickCounterBookingRequest.CustomerPhone`, `QuickCounterBookingRequest.DurationHours`, `FlashPassRequest.DurationHours`, `FlashPassRequest.DiscountedPrice`, `FlashPassRequest.FloorPrice`)
- [X] T019 [US4] Add `GET /CourtOwner/QuickPrice`, `POST /CourtOwner/QuickCounterBooking`, and `POST /CourtOwner/FlashPassEmptySlot` actions in `Controllers/CourtOwnerController.cs` per `contracts/api-contracts.md` with venue ownership validation, `CourtScheduleService.ResolveSlotPriceAsync` pricing, `DynamicPricingAndBoundaryService.ValidateCutoffBoundary` (`>= 30` min for Flash-Pass), overlap checks across `Bookings` and `SlotListings`, and `DbUpdateConcurrencyException` handling (citing `data-model.md`: `Booking.BookingStatus`, `Booking.RowVersion`, `SlotListing.Status`, `SlotListing.CheckInQrToken`, `SlotListing.RowVersion`)
- [X] T020 [US4] Wire the dual-action Empty-Slot Modal (Tab 1: **Đặt sân tại quầy siêu tốc** with `"Khách vãng lai"` default, duration picker, live `/CourtOwner/QuickPrice` calculation; Tab 2: **Xả sân trống giờ chót** with discounted price input and 30-min boundary guard) into every Green (`Empty`) tile on both mobile 3-column grid and desktop matrix in `Views/CourtOwner/Index.cshtml`

**Checkpoint**: All 4 user stories are complete and independently functional.

---

## Phase 7: Polish & Cross-Cutting Verification

**Purpose**: Final build verification, visual/responsive sanity checks across `320px–1280px`, and end-to-end validation per `quickstart.md`.

- [X] T021 [P] Verify clean compilation with zero warnings/errors via `dotnet build` and confirm no pending EF Core schema drift against `PassSlotDB`
- [X] T022 Run end-to-end validation scenarios in `specs/004-mobile-first-ux-upgrade/quickstart.md` across mobile (`375px`) and desktop (`1280px`) viewports for Guest, Player, and CourtOwner roles

---

## Dependencies & Execution Order

### Phase Dependencies
- **Phase 1 (Setup)**: Starts immediately (`T001` → `T002`).
- **Phase 2 (Foundational)**: Depends on Phase 1 (`T003`, `T004`). Blocks US2, US3, US4.
- **Phase 3 (US1 — Mobile-First Shell & Bottom Nav)**: Depends on `T002` (can run in parallel with Phase 2).
- **Phase 4 (US2 — Player Home & 3-Tap Booking)**: Depends on Phase 2 and Phase 3 (`_Layout.cshtml` + CSS tokens).
- **Phase 5 (US3 — Court Owner Mobile Grid & Desktop Matrix)**: Depends on Phase 2 and Phase 3.
- **Phase 6 (US4 — Quick Counter Booking & Flash-Pass Modal)**: Depends on Phase 5 (`Views/CourtOwner/Index.cshtml` tiles).
- **Phase 7 (Polish)**: Depends on Phases 3–6.

### Parallel Opportunities
- `T008` (`PlayerHomeViewModel.cs`), `T009` (`QuickBookingViewModel.cs`), `T014` (`CourtScheduleMatrixViewModel.cs`), and `T018` (`QuickOwnerActionRequests.cs`) touch separate files and can be created in parallel.
- US2 (`HomeController` / `BookingController` / `Home/Index` / `Booking/Create`) and US3 (`CourtOwnerController` / `CourtOwner/Index`) touch disjoint controllers and views, so they can be implemented in parallel after Phase 2 + Phase 3.

### Implementation Strategy
- **MVP First**: Complete Phase 1 → Phase 2 → Phase 3 (US1) → verify responsive shell and role-adaptive bottom nav.
- **Incremental Delivery**: Deliver US2 (Player Home + 3-Tap Booking), then US3 (Court Owner Mobile 3-Column Grid + Declutter), then US4 (Quick Counter Booking + Flash-Pass Modal), validating each checkpoint before moving on.
