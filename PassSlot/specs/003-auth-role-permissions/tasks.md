# Tasks: Authentication & Role-Based Access Control (Xác thực & Phân quyền 3 Vai trò)

**Input**: Design documents from `/specs/003-auth-role-permissions/`  
**Prerequisites**: [plan.md](./plan.md) (required), [spec.md](./spec.md) (required), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/auth-and-rbac.md](./contracts/auth-and-rbac.md), [quickstart.md](./quickstart.md), [.specify/memory/constitution.md](../../.specify/memory/constitution.md)

**Tests**: Tests are optional and omitted from implementation tasks per spec; verification is performed using the end-to-end scenarios defined in [quickstart.md](./quickstart.md).

**Organization**: Tasks are grouped by user story (US1 through US5) in priority order to enable independent implementation, testing, and MVP delivery.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., [US1], [US2], [US3], [US4], [US5])
- Descriptions include exact file paths and explicit citations to `data-model.md` for constrained fields.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Configure authentication and cryptographic services in the application entrypoint.

- [x] T001 Configure Cookie Authentication and Authorization middleware in `Program.cs` registering `CookieAuthenticationDefaults.AuthenticationScheme` with login path `/Account/Login` and access denied path `/Account/AccessDenied` per `specs/003-auth-role-permissions/research.md`
- [x] T002 [P] Register `PasswordHasher<User>` service in `Program.cs` for secure PBKDF2 credential hashing per `specs/003-auth-role-permissions/research.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core user models, venue entity extensions, database schema mappings, and seed data initialization that MUST be completed before ANY user story can function.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [x] T003 Create `Models/User.cs` entity citing constraints for `User.Username`, `User.PasswordHash`, `User.FullName`, `User.Phone`, `User.Role`, and `User.CreatedAt` from `specs/003-auth-role-permissions/data-model.md`
- [x] T004 [P] Update `Models/Venue.cs` to add `OwnerUserId` foreign key and `Owner` navigation property citing constraints for `Venue.OwnerUserId` from `specs/003-auth-role-permissions/data-model.md`
- [x] T005 Update `Data/PassSlotDbContext.cs` to register `DbSet<User>`, configure a unique index on `User.Username`, and configure the foreign key relationship for `Venue.OwnerUserId` with `DeleteBehavior.SetNull` per `specs/003-auth-role-permissions/data-model.md`
- [x] T006 Implement `SeedUsersAndOwnership` in `Data/PassSlotDbContext.cs` to seed the 4 required test accounts (`admin`, `chusan_tienbo`, `chusan_hydrus`, `nguoidung`) and link VenueId 1 to `chusan_tienbo` and VenueId 6 to `chusan_hydrus` per `specs/003-auth-role-permissions/data-model.md`
- [x] T007 [P] Create ViewModels in `Models/ViewModels/LoginViewModel.cs` and `Models/ViewModels/RegisterViewModel.cs` citing validation attributes from `specs/003-auth-role-permissions/data-model.md`

**Checkpoint**: Foundation ready - user story implementation can now begin.

---

## Phase 3: User Story 1 - Authentication & Session Lifecycle with Dynamic Navigation (Priority: P1) 🎯 MVP

**Goal**: Users can log in, register (as Player), log out, and see the navigation bar dynamically adapt to their role with their name and badge in the header.

**Independent Test**: Log in with each of the 4 test accounts and verify that header identity, role badges, and navigation menus match expected permissions per Scenario 1 in [quickstart.md](./quickstart.md#scenario-1-guest-access--login-flow).

### Implementation for User Story 1

- [x] T008 [US1] Implement `Controllers/AccountController.cs` with `Login` (GET & POST), `Register` (GET & POST), `Logout` (POST/GET), and `AccessDenied` (GET) actions per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T009 [P] [US1] Create `Views/Account/Login.cshtml` rendering a clean login card with remember-me checkbox and returnUrl support per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T010 [P] [US1] Create `Views/Account/Register.cshtml` enforcing default "Player" role, confirmation password validation, and phone validation per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T011 [P] [US1] Create `Views/Account/AccessDenied.cshtml` displaying a modern HTTP 403 warning card with role information and return links per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T012 [US1] Update `Views/Shared/_Layout.cshtml` to dynamically render user FullName, role badges (danger for Admin, primary for CourtOwner, success for Player), sign out dropdown, and role-based navigation menus per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`

**Checkpoint**: User Story 1 is fully functional and independently testable as the core MVP.

---

## Phase 4: User Story 2 - Court Owner Data Isolation & Unauthorized Tampering Prevention (Priority: P1)

**Goal**: Court Owners can only view and manage venues they own; any attempt to access or modify another owner's venue returns HTTP 403 Forbidden.

**Independent Test**: Log in as `chusan_tienbo`, verify only Venue 1 is accessible, then alter URL parameters to `?venueId=6` to verify HTTP 403 Access Denied per Scenario 2 in [quickstart.md](./quickstart.md#scenario-2-court-owner-data-isolation--idor-protection-http-403).

### Implementation for User Story 2

- [x] T013 [US2] Decorate `Controllers/CourtOwnerController.cs` with `[Authorize(Roles = "Admin,CourtOwner")]` and implement `ValidateVenueOwnershipAsync` helper returning `Forbid()` for unauthorized `venueId` access per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T014 [US2] Update `Index` (Schedule Matrix), `CounterBooking`, `Market`, and `CheckIn` actions in `Controllers/CourtOwnerController.cs` to filter venues strictly by `OwnerUserId == currentUserId` (or all for Admin) and enforce `ValidateVenueOwnershipAsync`
- [x] T015 [US2] Update `Venues`, `CreateVenue`, and `EditVenue` actions in `Controllers/CourtOwnerController.cs` to restrict listing and editing to owned venues only, setting `OwnerUserId` on new venues and rejecting IDOR tampering with `Forbid()`
- [x] T016 [P] [US2] Update `Views/CourtOwner/Index.cshtml`, `Views/CourtOwner/CounterBooking.cshtml`, and `Views/CourtOwner/Venues.cshtml` to gracefully handle court owners with zero venues by displaying an informative empty state card

**Checkpoint**: User Stories 1 and 2 are functional, ensuring complete operational privacy and isolation for court operators.

---

## Phase 5: User Story 3 - Court Owner Revenue & Disbursement Analytics (Priority: P2)

**Goal**: Court Owners have a dedicated tab "6. Doanh thu sân của tôi" displaying daily and monthly aggregated counter revenue and PassSlot resale disbursements.

**Independent Test**: Log in as a Court Owner, open tab 6, and verify daily/monthly revenue cards and itemized transaction tables match database records per Scenario 3 in [quickstart.md](./quickstart.md#scenario-3-doanh-thu-sn-ca-ti-financial-aggregation).

### Implementation for User Story 3

- [x] T017 [P] [US3] Create `Models/ViewModels/CourtOwnerRevenueViewModel.cs` citing metrics for daily and monthly counter revenue, PassSlot resale disbursements, and itemized transaction lists per `specs/003-auth-role-permissions/data-model.md`
- [x] T018 [US3] Implement revenue aggregation methods in `Services/CourtScheduleService.cs` calculating daily and monthly counter booking totals and completed PassSlot disbursements for a specified venue
- [x] T019 [US3] Implement `Revenue` GET action in `Controllers/CourtOwnerController.cs` enforcing `ValidateVenueOwnershipAsync`, filtering by date/month/year, and populating `CourtOwnerRevenueViewModel` per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T020 [P] [US3] Create `Views/CourtOwner/Revenue.cshtml` rendering KPI summary cards, date filter bar, and detailed tables for counter bookings and PassSlot resale disbursements per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`

**Checkpoint**: User Stories 1, 2, and 3 are functional, providing full financial transparency for facility owners.

---

## Phase 6: User Story 4 - Administrator Global Governance & Venue Assignment (Priority: P2)

**Goal**: Admins can view all venues across the platform, assign or reassign any venue to any Court Owner, and inspect system-wide analytics.

**Independent Test**: Log in as `admin`, reassign Venue 2 to `chusan_tienbo`, and verify `chusan_tienbo` gains access to Venue 2 upon login per Scenario 4 in [quickstart.md](./quickstart.md#scenario-4-admin-governance--venue-assignment).

### Implementation for User Story 4

- [x] T021 [P] [US4] Create `Models/ViewModels/AdminVenueManageViewModel.cs` containing venue details, owner selection lists, and platform revenue metrics per `specs/003-auth-role-permissions/data-model.md`
- [x] T022 [US4] Create `Controllers/AdminController.cs` decorated with `[Authorize(Roles = "Admin")]` implementing `Venues` (GET), `AssignOwner` (POST), and `Analytics` (GET) actions per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`
- [x] T023 [P] [US4] Create `Views/Admin/Venues.cshtml` rendering all system venues, quick owner assignment dropdowns, and platform-wide revenue KPIs per `specs/003-auth-role-permissions/contracts/auth-and-rbac.md`

**Checkpoint**: User Stories 1 through 4 are functional, establishing platform-wide administrative supervision.

---

## Phase 7: User Story 5 - Player Self-Service & Boundary Protection (Priority: P3)

**Goal**: Players can self-service court bookings, view their personal booking history, transfer slots to PassSlot, and are blocked from all management endpoints.

**Independent Test**: Register a new player account, make a booking, view personal booking history, and verify access to `/CourtOwner/*` and `/Admin/*` returns HTTP 403 per Scenario 5 in [quickstart.md](./quickstart.md#scenario-5-player-registration--boundary-defense).

### Implementation for User Story 5

- [x] T024 [US5] Update `Controllers/BookingController.cs` with `[Authorize]` to associate new bookings with the logged-in user's `UserId` and restrict personal booking history in `Index` to `currentUserId` for Players
- [x] T025 [P] [US5] Update `Views/Booking/Index.cshtml` and `Views/Booking/Create.cshtml` with Player-friendly layout, displaying user details automatically and hiding internal court owner controls
- [x] T026 [US5] Verify boundary enforcement across `Controllers/SlotBookingController.cs` and `Controllers/HomeController.cs` ensuring only authenticated players can lock/purchase slots and create resale listings with >= 30 minutes lead time

**Checkpoint**: All 5 user stories are functional and bounded.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Security auditing, anti-forgery validation, and responsive UI verification.

- [x] T027 Perform end-to-end security audit testing all 5 validation scenarios in `specs/003-auth-role-permissions/quickstart.md`
- [x] T028 [P] Verify anti-forgery token (`[ValidateAntiForgeryToken]`) validation on all POST actions across `AccountController`, `CourtOwnerController`, `AdminController`, and `BookingController`
- [x] T029 [P] Verify responsive layout, mobile navbar collapse, and active tab states across all roles in `Views/Shared/_Layout.cshtml`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately.
- **Foundational (Phase 2)**: Depends on Phase 1 - BLOCKS all user stories.
- **User Story 1 (Phase 3 - P1)**: Depends on Phase 2 - Delivers core MVP authentication.
- **User Story 2 (Phase 4 - P1)**: Depends on Phase 2 and US1 - Delivers court owner isolation.
- **User Story 3 (Phase 5 - P2)**: Depends on Phase 2, US1, and US2 - Delivers venue revenue analytics.
- **User Story 4 (Phase 6 - P2)**: Depends on Phase 2 and US1 - Delivers admin venue assignment.
- **User Story 5 (Phase 7 - P3)**: Depends on Phase 2 and US1 - Delivers player boundaries.
- **Polish (Phase 8)**: Depends on completion of all user stories.

### User Story Dependencies

```mermaid
flowchart TD
    P1[Phase 1: Setup] --> P2[Phase 2: Foundational]
    P2 --> US1[Phase 3: US1 - Auth & Dynamic Navbar (P1 - MVP)]
    US1 --> US2[Phase 4: US2 - Court Owner Isolation & IDOR Guard (P1)]
    US1 --> US4[Phase 6: US4 - Admin Governance & Assignment (P2)]
    US1 --> US5[Phase 7: US5 - Player Self-Service & Boundaries (P3)]
    US2 --> US3[Phase 5: US3 - Court Owner Revenue Analytics (P2)]
    US2 --> Polish[Phase 8: Polish & Cross-Cutting]
    US3 --> Polish
    US4 --> Polish
    US5 --> Polish
```

---

## Parallel Execution Examples

### Parallel Foundational Tasks (Phase 2)
```bash
# Can run concurrently in separate files:
Task: T004 "Update Models/Venue.cs to add OwnerUserId"
Task: T007 "Create ViewModels in Models/ViewModels/LoginViewModel.cs and RegisterViewModel.cs"
```

### Parallel User Story 1 Tasks (Phase 3)
```bash
# Can run concurrently after T008:
Task: T009 "Create Views/Account/Login.cshtml"
Task: T010 "Create Views/Account/Register.cshtml"
Task: T011 "Create Views/Account/AccessDenied.cshtml"
```

### Parallel Cross-Story Execution (After US1 Complete)
```bash
# Developer A: US2 (Court Owner Isolation)
Task: T013 "Decorate CourtOwnerController and implement ValidateVenueOwnershipAsync"
# Developer B: US4 (Admin Governance)
Task: T022 "Create Controllers/AdminController.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)
1. Complete **Phase 1: Setup** (Cookie Auth + PasswordHasher in `Program.cs`).
2. Complete **Phase 2: Foundational** (`User.cs`, `Venue.cs` extension, `DbContext`, seed data).
3. Complete **Phase 3: User Story 1** (`AccountController`, Login/Register/AccessDenied views, dynamic `_Layout.cshtml`).
4. **STOP and VALIDATE**: Verify login with all 4 seeded test accounts and observe correct dynamic header badges and menus.

### Incremental Delivery
1. **Increment 1**: Deliver MVP (US1) -> Core authentication and session management.
2. **Increment 2**: Deliver US2 -> Strict data isolation and IDOR protection (HTTP 403) for Court Owners.
3. **Increment 3**: Deliver US3 -> Dedicated "Doanh thu sân của tôi" revenue reporting.
4. **Increment 4**: Deliver US4 -> Admin venue assignment and supervisory analytics.
5. **Increment 5**: Deliver US5 -> Player self-service booking and boundary lockdown.
6. **Increment 6**: Polish -> Security audit and mobile responsive verification.
