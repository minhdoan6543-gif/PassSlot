# Implementation Plan: Nâng cấp giao diện và trải nghiệm Mobile-First (Mobile-First UX/UI Upgrade)

**Branch**: `004-mobile-first-ux-upgrade` | **Date**: 2026-12-12 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/004-mobile-first-ux-upgrade/spec.md`

## Summary

Upgrade PassSlot's entire visual identity and user experience into a modern Mobile-First sports venue booking application (`#0f766e` / `#15803d` emerald-green brand palette, `#f4f6f8` light neutral canvas, `#eab308` golden-yellow primary CTA, soft rounded cards) while preserving 100% compatibility with the existing SQL Server `PassSlotDB` schema (`Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`). Key deliverables: (1) bug-free mobile header & role-adaptive 5-item fixed bottom navigation bar (`< 768px`) with raised center CTA, (2) personalized Player Home with pinned "Trận sắp tới" QR/Pass card, sport icons, Vietnamese quick-filter chips, live Venue Cards, and a 3-Tap Booking flow with auto-pricing and auto-filled user profile, and (3) decluttered Court Owner dashboard featuring an instant mobile 3-column square court grid (auto-jumped to current hour, 4 unified status colors) and a single empty-slot modal supporting both Express Counter Booking and 1-click Last-Minute Flash-Pass (`>= 30` min boundary + concurrency protection).

## Technical Context

**Language/Version**: C# / .NET 10.0 (`net10.0`, ASP.NET Core MVC, Razor Views)

**Primary Dependencies**: Entity Framework Core 10.0.15 (`Microsoft.EntityFrameworkCore.SqlServer`), Bootstrap 5.3+, Bootstrap Icons 1.11.3, jQuery (bundled), lightweight client-side `qrcodejs` (for Player QR Check-in popup)

**Storage**: SQL Server 2019 (`PassSlotDB`) — **ZERO schema migrations** (strictly reusing `Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`)

**Testing**: `dotnet build` verification + manual/automated responsive browser validation (`320px–767px` mobile, `>= 768px` desktop) + boundary/concurrency verification per `quickstart.md`

**Target Platform**: Web application (Mobile-First `< 768px` & Desktop `>= 768px`, modern iOS Safari / Android Chrome / Desktop Edge & Chrome)

**Project Type**: Single ASP.NET Core MVC Web Application

**Performance Goals**: Instant visual clarity on load (above-the-fold empty courts on mobile), `< 20s` 3-tap player booking flow, `< 15s` counter booking / flash-pass flow, lightweight JSON availability & price lookups

**Constraints**: Zero database schema modifications; strict 30-minute "Giờ G" boundary validation centralized in `DynamicPricingAndBoundaryService`; `RowVersion` optimistic concurrency on all `Booking` and `SlotListing` mutations; strict RBAC venue ownership isolation

**Scale/Scope**: 10+ sports venues (1–50 courts each), 4 core Razor views redesigned (`_Layout.cshtml`, `Home/Index.cshtml`, `Booking/Create.cshtml`, `CourtOwner/Index.cshtml`), 3 controllers enhanced (`HomeController`, `BookingController`, `CourtOwnerController`), 1 service extended (`CourtScheduleService`), 1 global stylesheet upgraded (`wwwroot/css/site.css`)

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Pre-Design Status | Post-Design Status | Notes |
|---|---|---|---|
| **I. Clean Architecture & Layering** | PASS | PASS | Presentation ViewModels in `Models/ViewModels/`, pricing & availability logic in `Services/CourtScheduleService.cs` & `Services/DynamicPricingAndBoundaryService.cs`, thin routing in `Controllers/`, Razor markup in `Views/`. |
| **II. Race Condition Prevention** | PASS | PASS | All booking & flash-pass mutations check overlaps and rely on `[Timestamp] RowVersion` with `DbUpdateConcurrencyException` handling. |
| **III. Boundary Value Integrity** | PASS | PASS | Both Player 3-Tap Booking and CourtOwner Flash-Pass Empty Slot validate `>= 30` minutes lead time via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary`. |
| **IV. Modern Venue-Centric UI** | PASS | PASS | Bootstrap 5.3+ + custom CSS design tokens (`#0f766e`, `#15803d`, `#f4f6f8`, `#eab308`); mobile-first light aesthetic centered on instant empty-court visibility for Court Owners. |
| **V. Modern .NET Stack Standards** | PASS | PASS | Targets .NET 10, EF Core 10 + SQL Server 2019, DI-registered services, zero breaking DB changes. |

## Project Structure

### Documentation (this feature)

```text
specs/004-mobile-first-ux-upgrade/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
│   ├── ui-contracts.md
│   └── api-contracts.md
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
PassSlot/
├── Controllers/
│   ├── HomeController.cs                  # Enriched Player Home, filters, Upcoming Match, public Pass slots
│   ├── BookingController.cs               # 3-Tap Booking flow + GetAvailability JSON + 30-min boundary & auto-price
│   └── CourtOwnerController.cs            # QuickPrice JSON, QuickCounterBooking, FlashPassEmptySlot
├── Models/
│   └── ViewModels/
│       ├── PlayerHomeViewModel.cs         # NEW: Player home, upcoming match card, live venue cards
│       ├── QuickBookingViewModel.cs       # NEW: 3-Tap booking & hour availability DTOs
│       ├── QuickOwnerActionRequests.cs    # NEW: Quick counter booking & flash-pass modal payloads
│       └── CourtScheduleMatrixViewModel.cs # EXTENDED: Single-venue & current-hour mobile helpers
├── Services/
│   ├── CourtScheduleService.cs            # EXTENDED: Live availability summary & hour-by-hour availability helper
│   └── DynamicPricingAndBoundaryService.cs # REUSED: Centralized 30-min boundary & live dynamic price
├── Views/
│   ├── Shared/
│   │   └── _Layout.cshtml                 # Mobile-first header fix + role-adaptive 5-item fixed bottom nav bar
│   ├── Home/
│   │   └── Index.cshtml                   # Player hero header, pinned Upcoming Match + QR modal, filters, Venue Cards
│   ├── Booking/
│   │   └── Create.cshtml                  # 3-Tap Booking experience
│   └── CourtOwner/
│       └── Index.cshtml                   # Decluttered header, mobile 3-column square grid, desktop matrix, dual-action modal
└── wwwroot/
    └── css/
        └── site.css                       # Emerald-green sports design system, 4-color unified status tokens, bottom nav styles
```

**Structure Decision**: Retain the single ASP.NET Core MVC layered structure at repository root (`Controllers/`, `Models/ViewModels/`, `Services/`, `Views/`, `wwwroot/`). All new presentation models live under `Models/ViewModels/` and all shared business/availability logic lives under `Services/CourtScheduleService.cs` to preserve strict Clean Architecture without adding extra projects or migrations.

## Complexity Tracking

No Constitution violations were introduced; no exceptions required.
