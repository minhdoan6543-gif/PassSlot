# Implementation Plan: Court Owner Module

**Branch**: `001-court-owner-module` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

**Input**: User request and feature specification from `specs/001-court-owner-module/spec.md`:
"Sử dụng ASP.NET Core MVC (.NET 10), Entity Framework Core với PassSlotDbContext và SQL Server PassSlotDB hiện có. Giao diện dùng Bootstrap 5 theme sáng hiện đại, dễ nhìn, có thanh điều hướng rõ ràng giữa Ma trận Lịch sân, Đặt sân tại quầy, Sàn PassSlot và Quầy Check-in QR."

## Summary

This plan outlines the architecture, data models, contracts, and implementation strategy for the Court Owner (Chủ Sân) module on PassSlot. The module delivers a unified management portal for court owners across 10 Thái Nguyên badminton venues:
1. **Ma trận Lịch sân (Court Schedule Matrix)**: Visual daily timeline grid across courts with 4 clear color statuses (Ô trống, Đã đặt, Đang rao Pass, Đã ký quỹ).
2. **Đặt sân tại quầy (Instant Counter Booking)**: 1-click booking directly from empty cells with overlap detection and optimistic concurrency.
3. **Sàn PassSlot & Chuyển nhượng Khẩn cấp (Resale Market)**: 1-click transfer of canceled bookings to the resale market with strict 30-minute lead time boundary check ("Giờ G") and step-down dynamic pricing.
4. **Quầy Check-in QR (QR Verification & Disbursement)**: Counter QR token scanning/entry to verify buyers and release escrow funds.

The implementation strictly adheres to the PassSlot Constitution: layered architecture, `RowVersion` optimistic concurrency, centralized boundary validation in `DynamicPricingAndBoundaryService`, and a light modern Bootstrap 5 UI.

## Technical Context

**Language/Version**: C# 13 / .NET 10.0 (Web SDK)

**Primary Dependencies**:
- ASP.NET Core MVC (.NET 10)
- Microsoft.EntityFrameworkCore.SqlServer (10.0.15)
- Microsoft.EntityFrameworkCore.Tools (10.0.15)
- Bootstrap 5.3+ (CSS & JS bundle) & Bootstrap Icons

**Storage**: Microsoft SQL Server 2019 / Express (`PassSlotDB`) accessed via `PassSlotDbContext`

**Testing**: Unit tests and boundary integration tests via xUnit; manual end-to-end validation via [quickstart.md](./quickstart.md)

**Target Platform**: Web (Responsive for Desktop & 10-inch Tablet at reception counters)

**Project Type**: Monolithic Web Application (ASP.NET Core MVC with API controllers)

**Performance Goals**:
- Daily schedule matrix load < 1 second for 10 courts (17 hourly slots)
- Counter booking flow completed in under 15 seconds
- Concurrency collision resolution < 50ms

**Constraints**:
- Strict minimum 30-minute lead time for PassSlot transfers and locks ("Giờ G" rule)
- Mandatory `RowVersion` optimistic concurrency on all state-changing operations
- Light modern UI aesthetic with high contrast for venue lighting

**Scale/Scope**:
- 10 Badminton Venues in Thái Nguyên (`Venues` table)
- 17 operating hours daily (05:00 - 22:00)
- 4 primary navigation tabs

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / Gate | Requirement | Architecture Strategy | Status |
|------------------|-------------|-----------------------|--------|
| **I. Clean Architecture & Layering** | Strict layering: Models, Data, Services, Controllers, Views. | Dedicated `CourtScheduleService` for matrix aggregation and `DynamicPricingAndBoundaryService` for pricing/boundary. Controllers remain thin. | **PASSED** |
| **II. Race Condition Prevention** | Mandatory `RowVersion` on all booking/slot mutations; user-friendly HTTP 409 Conflict. | `SlotListing` has `RowVersion`; `Booking` will be updated with `[Timestamp] byte[] RowVersion`. EF Core `IsRowVersion()` configured. Handled via `DbUpdateConcurrencyException`. | **PASSED** |
| **III. Boundary Value Integrity** | All transactions validated >= 30 mins before "Giờ G" centralized in service. | Centralized in `DynamicPricingAndBoundaryService.ValidateCutoffBoundary()`. Enforced at Transfer and Lock stages. | **PASSED** |
| **IV. Modern Venue-Centric UI** | Light modern theme with Bootstrap 5.3+ and custom CSS, clear navigation. | Light modern palette (`#f8f9fa`, `#fff3cd`, `#cfe2ff`, `#d1e7dd`), 4-tab top navbar with active badges. | **PASSED** |
| **V. Modern .NET Stack Standards** | Target .NET 10, EF Core, SQL Server 2019, modern C# conventions. | `TargetFramework` net10.0, EF Core 10.0.15, file-scoped namespaces, nullable reference types enabled. | **PASSED** |

## Project Structure

### Documentation (this feature)

```text
specs/001-court-owner-module/
├── plan.md              # This implementation plan
├── research.md          # Phase 0 research & resolved unknowns
├── data-model.md        # Phase 1 data entities, state machines & viewmodels
├── quickstart.md        # Phase 1 runnable validation scenarios
├── contracts/           # Phase 1 interface contracts
│   ├── ui-contracts.md  # UI routes, view models, form actions & layouts
│   └── api-contracts.md # REST endpoints, schemas, 409 conflict format
└── checklists/
    └── requirements.md  # Requirement checklist
```

### Source Code (repository layout)

```text
PassSlot/
├── Controllers/
│   ├── CourtOwnerController.cs         # NEW: Main controller for the 4 Court Owner tabs
│   ├── BookingController.cs            # UPDATED: Counter booking management
│   ├── SlotBookingController.cs        # UPDATED: Lock & QR check-in API with RowVersion
│   └── HomeController.cs               # Home & public resale market view
├── Data/
│   └── PassSlotDbContext.cs            # UPDATED: Configures RowVersion on Booking & SlotListing
├── Models/
│   ├── Booking.cs                      # UPDATED: Add RowVersion and SlotListingId
│   ├── SlotListing.cs                  # Concurrency token and status lifecycle
│   ├── Venue.cs                        # Thái Nguyên venues
│   └── ViewModels/
│       ├── CourtScheduleMatrixViewModel.cs # NEW: Matrix grid viewmodel
│       ├── SlotCellViewModel.cs           # NEW: Single matrix cell representation
│       ├── CounterBookingViewModel.cs     # NEW: Walk-in booking form viewmodel
│       ├── PassSlotMarketViewModel.cs     # NEW: Market resale viewmodel
│       └── QrCheckInViewModel.cs          # NEW: QR scanning and disbursement viewmodel
├── Services/
│   ├── CourtScheduleService.cs         # NEW: Assembles matrix, resolves court availability
│   └── DynamicPricingAndBoundaryService.cs # Existing: Boundary check & step-down pricing
├── Views/
│   ├── CourtOwner/
│   │   ├── Index.cshtml                # NEW: Tab 1 - Ma trận Lịch sân
│   │   ├── CounterBooking.cshtml       # NEW: Tab 2 - Đặt sân tại quầy
│   │   ├── Market.cshtml               # NEW: Tab 3 - Sàn PassSlot
│   │   └── CheckIn.cshtml              # NEW: Tab 4 - Quầy Check-in QR
│   ├── Shared/
│   │   ├── _Layout.cshtml              # UPDATED: 4-tab light modern navigation bar
│   │   └── _ValidationScriptsPartial.cshtml
│   └── _ViewImports.cshtml
├── wwwroot/
│   ├── css/
│   │   └── site.css                    # UPDATED: Custom styling for matrix cells & badges
│   └── js/
│       └── site.js                     # UPDATED: Interactive matrix triggers & QR helpers
└── Program.cs                          # Scoped registration for CourtScheduleService
```

**Structure Decision**: Standard ASP.NET Core MVC architecture with cleanly separated services and strongly-typed viewmodels. All UI requirements map directly to `Views/CourtOwner/` with a unified layout navbar.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| *None* | Architecture strictly satisfies Constitution without unnecessary layers. | Direct DbContext queries in controllers were rejected to preserve separation of concerns and testability. |
