# Tasks: Venue & Pricing Rules Management

**Input**: Design documents from `/specs/002-manage-venues-pricing/`
**Prerequisites**: [plan.md](./plan.md) (required), [spec.md](./spec.md) (required), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/ui-contracts.md](./contracts/ui-contracts.md), [quickstart.md](./quickstart.md), [.specify/memory/constitution.md](../../.specify/memory/constitution.md)

**Tests**: Tests are optional and omitted from implementation tasks per spec; validation is executed using the end-to-end scenarios defined in [quickstart.md](./quickstart.md).

**Organization**: Tasks are grouped by user story (US1 through US4) in priority order to enable independent implementation, testing, and MVP delivery.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., [US1], [US2], [US3], [US4])
- Descriptions include exact file paths and explicit citations to `data-model.md` for constrained fields.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project verification and navigation layout extension.

- [x] T001 Inspect and verify database context and models setup for feature 002 in `PassSlot.csproj` and `Data/PassSlotDbContext.cs`
- [x] T002 [P] Update top navigation bar in `Views/Shared/_Layout.cshtml` to add tab "5. Quản lý Sân & Bảng giá" with active state highlights per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core data models, DbContext configuration, and shared ViewModels that MUST be completed before ANY user story can function.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [x] T003 Create `Models/VenuePricingRule.cs` entity with `ApplicableDayType` and `CourtSlotType` enums citing constraints for `VenuePricingRule.StartTime`, `VenuePricingRule.EndTime`, `VenuePricingRule.DayType`, `VenuePricingRule.SlotType`, and `VenuePricingRule.PricePerHour` from `specs/002-manage-venues-pricing/data-model.md`
- [x] T004 [P] Update `Models/Venue.cs` to add navigation property `PricingRules` and enforce validation on `Venue.VenueName`, `Venue.ContactPhone`, and `Venue.TotalUnits` per `specs/002-manage-venues-pricing/data-model.md`
- [x] T005 [P] Update `Data/PassSlotDbContext.cs` to register `DbSet<VenuePricingRule>` and configure table relationships and initial sample pricing rules
- [x] T006 [P] Create ViewModels in `Models/ViewModels/VenueItemViewModel.cs`, `Models/ViewModels/VenueEditViewModel.cs`, and `Models/ViewModels/PricingRuleFormViewModel.cs` per `specs/002-manage-venues-pricing/data-model.md`

**Checkpoint**: Foundation ready - user story implementation can now begin.

---

## Phase 3: User Story 1 - Venue Creation & Profile Management (Priority: P1) 🎯 MVP

**Goal**: Court owners can view the list of venues, create new venues, and edit existing venue details, with `TotalUnits` driving dynamic court rows in the schedule matrix.

**Independent Test**: Create/edit venue with specified `TotalUnits`, then open `/CourtOwner/Index` to verify the matrix displays the exact number of courts per Scenario 1 in [quickstart.md](./quickstart.md#scenario-1-create--edit-venue-profile-user-story-1---p1).

### Implementation for User Story 1

- [x] T007 [P] [US1] Update `Services/CourtScheduleService.cs` to dynamically generate court rows based strictly on `Venue.TotalUnits` citing `Venue.TotalUnits` from `specs/002-manage-venues-pricing/data-model.md`
- [x] T008 [US1] Implement `Venues`, `CreateVenue` (GET & POST), and `EditVenue` (GET & POST for venue info) actions in `Controllers/CourtOwnerController.cs` per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`
- [x] T009 [US1] Create `Views/CourtOwner/Venues.cshtml` to render the list of venues with unit counts, pricing rule counters, and action links per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`
- [x] T010 [US1] Create `Views/CourtOwner/CreateVenue.cshtml` providing a modern form to add a new venue facility per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`

**Checkpoint**: User Story 1 is fully functional and independently testable as the core MVP.

---

## Phase 4: User Story 2 - Flexible Time-Based Pricing Rules Configuration (Priority: P1)

**Goal**: Court owners can add, edit, and delete flexible time-window pricing rules per venue for morning/peak/weekend demand.

**Independent Test**: Add rules for morning off-peak, evening peak, and weekend on a venue; edit a price; delete a rule; verify list updates per Scenario 2 in [quickstart.md](./quickstart.md#scenario-2-configure-time-based-pricing-rules-user-story-2---p1).

### Implementation for User Story 2

- [x] T011 [US2] Implement `AddPricingRule` and `DeletePricingRule` actions in `Controllers/CourtOwnerController.cs` validating `EndTime > StartTime` and positive prices per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`
- [x] T012 [US2] Create `Views/CourtOwner/EditVenue.cshtml` displaying venue profile editing alongside a dynamic table and quick-add form for `VenuePricingRules` per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`

**Checkpoint**: User Stories 1 and 2 are functional, enabling complete venue profile and pricing schedule administration.

---

## Phase 5: User Story 3 - Automatic Pricing Resolution for Counter Booking (Priority: P2)

**Goal**: Clicking an empty slot on the matrix resolves matching pricing rules by venue, day-of-week, and hour, prefilling the total price on counter booking.

**Independent Test**: Set weekday peak rule (17:00-20:00 = 110,000 VND) and off-peak (05:00-11:00 = 60,000 VND); click empty slots at 08:00 and 18:00 to verify prefilled prices per Scenario 3 in [quickstart.md](./quickstart.md#scenario-3-auto-pricing-on-counter-booking-user-story-3---p2).

### Implementation for User Story 3

- [x] T013 [US3] Implement `ResolveSlotPrice` method in `Services/CourtScheduleService.cs` evaluating day category (Weekdays vs Weekends) and active time ranges in `VenuePricingRules` per `specs/002-manage-venues-pricing/research.md`
- [x] T014 [US3] Update `CounterBooking` GET action in `Controllers/CourtOwnerController.cs` to invoke `ResolveSlotPrice` and prefill `TotalPrice` in `CounterBookingViewModel` per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`
- [x] T015 [US3] Update `Views/CourtOwner/CounterBooking.cshtml` to show price source badge and inform staff of the active pricing rule applied.

**Checkpoint**: User Stories 1, 2, and 3 are functional, closing the loop from pricing definition to automatic counter application.

---

## Phase 6: User Story 4 - Seamless 5-Tab Navigation Experience (Priority: P3)

**Goal**: Polished 5-tab navigation bar with active state highlights across all screens.

**Independent Test**: Click each tab and verify active highlighting per Scenario 4 in [quickstart.md](./quickstart.md#scenario-4-5-tab-navigation-bar-user-story-4---p3).

### Implementation for User Story 4

- [x] T016 [US4] Refine active tab detection in `Views/Shared/_Layout.cshtml` to highlight Tab 5 for `Venues`, `CreateVenue`, and `EditVenue` actions per `specs/002-manage-venues-pricing/contracts/ui-contracts.md`

---

## Phase 7: Polish & Verification

**Purpose**: Cleanup, seed rule verification, and end-to-end quickstart validation.

- [x] T017 Run `dotnet build` and execute all 4 end-to-end verification scenarios defined in `specs/002-manage-venues-pricing/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

```mermaid
flowchart TD
    P1[Phase 1: Setup] --> P2[Phase 2: Foundational]
    P2 --> P3[Phase 3: US1 - Venue Management 🎯 MVP]
    P2 --> P4[Phase 4: US2 - Pricing Rules Setup]
    P3 --> P5[Phase 5: US3 - Auto Pricing in Booking]
    P4 --> P5
    P5 --> P6[Phase 6: US4 - Navigation Polish]
    P6 --> P7[Phase 7: Verification]
```

### User Story Dependencies

- **US1 (Venue Management)**: Depends only on Foundational (Phase 2). Core MVP.
- **US2 (Pricing Rules Setup)**: Depends on Foundational (Phase 2).
- **US3 (Auto Pricing in Booking)**: Depends on US1 (Venues) and US2 (Pricing Rules).
- **US4 (5-Tab Navigation)**: Can be verified alongside US1 & US2.

---

## Implementation Strategy

### 1. MVP First (User Story 1 Only)
1. Complete Phase 1: Setup (T001 - T002).
2. Complete Phase 2: Foundational (T003 - T006).
3. Complete Phase 3: User Story 1 (T007 - T010).
4. **VALIDATE MVP**: Open `/CourtOwner/Venues`, edit `TotalUnits`, and verify matrix adjusts.

### 2. Incremental Delivery
1. Add User Story 2 (T011 - T012) → Add, edit, delete time-based pricing rules.
2. Add User Story 3 (T013 - T015) → Auto-pricing prefill during counter booking.
3. Add User Story 4 & Polish (T016 - T017) → Full build and quickstart verification.
