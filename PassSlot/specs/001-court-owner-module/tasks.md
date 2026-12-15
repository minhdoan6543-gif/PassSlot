# Tasks: Court Owner Module

**Input**: Design documents from `/specs/001-court-owner-module/`
**Prerequisites**: [plan.md](./plan.md) (required), [spec.md](./spec.md) (required), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md), [.specify/memory/constitution.md](../../.specify/memory/constitution.md)

**Tests**: Tests are optional and omitted from implementation tasks per spec; validation is executed using the end-to-end scenarios defined in [quickstart.md](./quickstart.md).

**Organization**: Tasks are grouped by user story (US1 through US4) in priority order to enable independent implementation, testing, and MVP delivery.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., [US1], [US2], [US3], [US4])
- Descriptions include exact file paths and explicit citations to `data-model.md` for constrained fields.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project verification, navigation layout, and global styling.

- [x] T001 Inspect and verify .NET 10 project configuration, NuGet packages (`Microsoft.EntityFrameworkCore.SqlServer`), and SQL Server connection string in `PassSlot.csproj` and `appsettings.json`
- [x] T002 [P] Update navigation bar and header in `Views/Shared/_Layout.cshtml` with light modern Bootstrap 5 theme and 4-tab links (Ma trận Lịch sân, Đặt sân tại quầy, Sàn PassSlot, Quầy Check-in QR) per `specs/001-court-owner-module/contracts/ui-contracts.md`
- [x] T003 [P] Add light modern theme styles, status badge colors, and responsive matrix grid layout classes in `wwwroot/css/site.css` per `specs/001-court-owner-module/research.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core data models, DbContext configuration, and shared services that MUST be completed before ANY user story can function.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [x] T004 Update `Models/Booking.cs` to add `Booking.RowVersion` and `Booking.SlotListingId`, citing constraints for `Booking.CustomerName`, `Booking.CustomerPhone`, `Booking.CourtNumber`, `Booking.BookingDate`, `Booking.StartTime`, `Booking.EndTime`, `Booking.TotalPrice`, `Booking.BookingStatus`, `Booking.SlotListingId`, and `Booking.RowVersion` from `specs/001-court-owner-module/data-model.md`
- [x] T005 [P] Update `Data/PassSlotDbContext.cs` to configure `Booking.RowVersion` with `.IsRowVersion()` for optimistic concurrency and setup navigation relationships between `Venue`, `Booking`, and `SlotListing` per `specs/001-court-owner-module/data-model.md`
- [x] T006 [P] Create ViewModels directory and shared matrix ViewModels in `Models/ViewModels/SlotCellViewModel.cs` and `Models/ViewModels/CourtScheduleMatrixViewModel.cs` citing `Venue.VenueName`, `Venue.TotalUnits`, `Booking.BookingStatus`, and `SlotListing.Status` from `specs/001-court-owner-module/data-model.md`
- [x] T007 Register `CourtScheduleService` in `Program.cs` via Dependency Injection (`builder.Services.AddScoped<CourtScheduleService>()`)

**Checkpoint**: Foundation ready - user story implementation can now begin.

---

## Phase 3: User Story 1 - Visual Schedule Management (Priority: P1) 🎯 MVP

**Goal**: Court Owners can view a visual matrix of all 10 Thái Nguyên courts and their availability status across hourly time slots (05:00 - 22:00) for any selected day in under 1 second.

**Independent Test**: Navigate to `/CourtOwner` and verify that the matrix renders 17 hourly columns for each court with accurate 4-color status badges (Empty, Booked, Listed, Escrow Paid) per Scenario 1 in [quickstart.md](./quickstart.md#scenario-1-visual-schedule-matrix-inspection-user-story-1---p1).

### Implementation for User Story 1

- [x] T008 [P] [US1] Create `Services/CourtScheduleService.cs` to aggregate bookings and listings into daily court cells (05:00 - 22:00) for the 10 Thái Nguyên venues, mapping cell statuses per `specs/001-court-owner-module/data-model.md`
- [x] T009 [US1] Implement `Controllers/CourtOwnerController.cs` with `Index` action accepting `venueId` and `date` query parameters and returning `CourtScheduleMatrixViewModel` per `specs/001-court-owner-module/contracts/ui-contracts.md`
- [x] T010 [US1] Create `Views/CourtOwner/Index.cshtml` rendering the interactive schedule matrix grid with venue dropdown, date selector, color-coded badges, and action triggers per `specs/001-court-owner-module/contracts/ui-contracts.md`

**Checkpoint**: User Story 1 is fully functional and independently testable as the core MVP.

---

## Phase 4: User Story 2 - Instant Counter Booking (Priority: P1)

**Goal**: Court Owners can click an empty slot in the matrix to book walk-in or hotline customers immediately, preventing double-bookings via overlap checks and `RowVersion` concurrency protection.

**Independent Test**: Click an empty cell in the matrix, fill customer name/phone, save the booking, and verify the cell updates to "Đã đặt" without race conditions or overlapping slots per Scenario 2 in [quickstart.md](./quickstart.md#scenario-2-instant-counter-booking-user-story-2---p1).

### Implementation for User Story 2

- [x] T011 [P] [US2] Create `Models/ViewModels/CounterBookingViewModel.cs` with validation rules citing `Booking.CustomerName`, `Booking.CustomerPhone`, `Booking.CourtNumber`, `Booking.BookingDate`, `Booking.StartTime`, `Booking.EndTime`, `Booking.TotalPrice`, and `Booking.RowVersion` from `specs/001-court-owner-module/data-model.md`
- [x] T012 [US2] Implement `CounterBooking` GET and POST actions in `Controllers/CourtOwnerController.cs` with slot overlap detection and `DbUpdateConcurrencyException` handling per `specs/001-court-owner-module/contracts/ui-contracts.md`
- [x] T013 [US2] Create `Views/CourtOwner/CounterBooking.cshtml` providing a fast walk-in booking form with pre-filled venue, court, date, and hour parameters from matrix cell clicks per `specs/001-court-owner-module/contracts/ui-contracts.md`

**Checkpoint**: User Stories 1 AND 2 are both functional, enabling visual scheduling and counter reservation.

---

## Phase 5: User Story 3 - Emergency PassSlot Transfer (Priority: P2)

**Goal**: When a customer cancels or reports an emergency, the court owner can transfer their booked slot to the PassSlot resale market with 1 click, strictly enforcing the 30-minute lead time boundary check ("Giờ G") and step-down dynamic pricing.

**Independent Test**: Click "Chuyển sang PassSlot" on a booked slot >= 30m before start time and verify it lists on the market; verify that any transfer attempt < 30m before start time is blocked with a boundary violation error per Scenario 3 in [quickstart.md](./quickstart.md#scenario-3-emergency-passslot-transfer--30-min-boundary-enforcement-user-story-3---p2).

### Implementation for User Story 3

- [x] T014 [P] [US3] Create `Models/ViewModels/PassSlotMarketViewModel.cs` citing constraints for `SlotListing.SellerUserId`, `SlotListing.CourtNumber`, `SlotListing.SlotStartTime`, `SlotListing.SlotEndTime`, `SlotListing.OriginalPrice`, `SlotListing.FloorPrice`, `SlotListing.CurrentAskedPrice`, `SlotListing.IsDynamicPricingEnabled`, `SlotListing.Status`, `SlotListing.CheckInQrToken`, and `SlotListing.RowVersion` from `specs/001-court-owner-module/data-model.md`
- [x] T015 [US3] Implement `TransferToPassSlot` POST action and `Market` GET action in `Controllers/CourtOwnerController.cs`, enforcing the 30-minute rule via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary()` and creating `SlotListing` per `specs/001-court-owner-module/contracts/ui-contracts.md`
- [x] T016 [US3] Create `Views/CourtOwner/Market.cshtml` rendering active PassSlot resale listings with live dynamic pricing step-down badges, countdown timers, and listing details per `specs/001-court-owner-module/contracts/ui-contracts.md`

**Checkpoint**: User Stories 1, 2, and 3 are functional, supporting scheduling, booking, and urgent liquidity transfer.

---

## Phase 6: User Story 4 - QR Check-in & Disbursement (Priority: P2)

**Goal**: Court Owners can scan or enter a buyer's QR token at the counter to verify their purchase, change slot status to checked-in, and trigger escrow fund disbursement.

**Independent Test**: Enter or scan a valid `CheckInQrToken` for an `ESCROW_PAID` slot at `/CourtOwner/CheckIn` and confirm status changes to `CHECKED_IN` with simulated disbursement details displayed per Scenario 4 in [quickstart.md](./quickstart.md#scenario-4-qr-check-in--escrow-disbursement-user-story-4---p2).

### Implementation for User Story 4

- [x] T017 [P] [US4] Create `Models/ViewModels/QrCheckInViewModel.cs` citing constraints for `SlotListing.CheckInQrToken`, `SlotListing.Status`, `SlotListing.BuyerUserId`, and `SlotListing.RowVersion` from `specs/001-court-owner-module/data-model.md`
- [x] T018 [US4] Implement `CheckIn` GET and POST actions in `Controllers/CourtOwnerController.cs` and API endpoint `POST /api/courtowner/checkin-qr` in `Controllers/SlotBookingController.cs` handling validation and status transitions per `specs/001-court-owner-module/contracts/api-contracts.md`
- [x] T019 [US4] Create `Views/CourtOwner/CheckIn.cshtml` featuring interactive camera QR scanning (`html5-qrcode`) and manual token entry with instant disbursement confirmation cards per `specs/001-court-owner-module/contracts/ui-contracts.md`

**Checkpoint**: All 4 User Stories are complete and testable end-to-end.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Cleanup, seed data verification, and full end-to-end quickstart validation.

- [x] T020 [P] Add seed/fallback data helper in `Data/PassSlotDbContext.cs` ensuring all 10 Thái Nguyên badminton venues exist in `Venues` table on startup per `specs/001-court-owner-module/data-model.md`
- [x] T021 Clean up duplicate `CreateSlot` method overload signature in `Controllers/HomeController.cs` to prevent ambiguity and ensure warning-free compilation
- [x] T022 Run complete `dotnet build` and execute all 4 verification scenarios in `specs/001-court-owner-module/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

```mermaid
flowchart TD
    P1[Phase 1: Setup] --> P2[Phase 2: Foundational]
    P2 --> P3[Phase 3: US1 - Schedule Matrix 🎯 MVP]
    P2 --> P4[Phase 4: US2 - Counter Booking]
    P2 --> P5[Phase 5: US3 - Emergency PassSlot Transfer]
    P2 --> P6[Phase 6: US4 - QR Check-in & Disbursement]
    P3 --> P7[Phase 7: Polish & Verification]
    P4 --> P7
    P5 --> P7
    P6 --> P7
```

### User Story Dependencies

- **US1 (Schedule Matrix)**: Depends only on Foundational (Phase 2). Core MVP.
- **US2 (Counter Booking)**: Depends on Foundational (Phase 2). Interacts with US1 via matrix cell clicks, but is independently testable.
- **US3 (Emergency Transfer)**: Depends on Foundational (Phase 2). Converts confirmed bookings to `SlotListing` with 30-min boundary check.
- **US4 (QR Check-In)**: Depends on Foundational (Phase 2). Validates and updates `SlotListing` status from `ESCROW_PAID` to `CHECKED_IN`.

---

## Parallel Execution Opportunities

- **Phase 1 (Setup)**: T002 and T003 can run in parallel.
- **Phase 2 (Foundational)**: T005 and T006 can run in parallel after T004.
- **Phase 3 (US1)**: T008 can be built in parallel with T009/T010 wireframes.
- **Phase 4 (US2)**: T011 can be built in parallel with T013 form layout.
- **Phase 5 (US3)**: T014 can be built in parallel with T016 market view layout.
- **Phase 6 (US4)**: T017 can be built in parallel with T019 QR view layout.
- **Cross-Story Parallelism**: After Phase 2 completes, US1, US2, US3, and US4 can be worked on concurrently by different team members.

---

## Implementation Strategy

### 1. MVP First (User Story 1 Only)
1. Complete Phase 1: Setup (T001 - T003).
2. Complete Phase 2: Foundational (T004 - T007).
3. Complete Phase 3: User Story 1 (T008 - T010).
4. **VALIDATE MVP**: Open `/CourtOwner` and verify the matrix shows all 10 courts and 17 hourly slots.

### 2. Incremental Delivery
1. Add User Story 2 (T011 - T013) → Validate walk-in booking and overlap protection.
2. Add User Story 3 (T014 - T016) → Validate 30-min cutoff rule and dynamic pricing.
3. Add User Story 4 (T017 - T019) → Validate QR check-in and escrow release.
4. Final Polish (T020 - T022) → Full build and quickstart verification.
