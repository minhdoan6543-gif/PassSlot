# Implementation Plan: Nâng cấp giao diện chuẩn Mobile App (App-Shell, Card & Bottom Sheet)

**Branch**: `005-mobile-app-shell-ux` | **Date**: 2026-12-15 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/005-mobile-app-shell-ux/spec.md`

## Summary

Elevate PassSlot from responsive web pages into an authentic Mobile App-Shell experience across both Player and Court Owner workflows while keeping 100% SQL Server `PassSlotDB` schema compatibility (`Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`). Core upgrades: (1) replace all mobile `< 768px` tables in `Booking/Index`, `CourtOwner/Market`, `CourtOwner/Venues`, and `CourtOwner/Revenue` with `16px`-rounded cards, remove verbose intro copy & duplicate Home buttons, replace layout-shifting alerts with floating Bootstrap 5 Toasts, and standardize mobile `.ps-bottom-sheet` slide-up modals; (2) redesign `Booking/Index` as a 2-tab (**Sắp tới** / **Lịch sử**) E-Ticket system with compact 4-field cards and a Bottom Sheet containing `#BK-...`, address, `qrcodejs` scannable QR, Google Maps link, and 30-min-guarded "Bận đột xuất? Pass sân"; (3) add live countdown timers and an Escrow Confirmation Bottom Sheet to the PassSlot market; (4) upgrade `CourtOwner/Index` empty-slot Bottom Sheet with `1h` / `1.5h` / `2h` duration chips (exact fractional pricing & overlap check) + Flash-Pass, upgrade `CourtOwner/CheckIn` with streamlined `html5-qrcode` camera scanning + dual `PS-...`/`BK-...` verification, and upgrade `CourtOwner/Revenue` with 3 prominent KPI cards + a portrait-friendly 7-day `Chart.js` bar chart.

## Technical Context

**Language/Version**: C# / .NET 10.0 (`net10.0`, ASP.NET Core MVC, Razor Views)

**Primary Dependencies**: Entity Framework Core 10.0.15 (`Microsoft.EntityFrameworkCore.SqlServer`), Bootstrap 5.3+, Bootstrap Icons 1.11.3, `qrcodejs` (CDN), `html5-qrcode` (CDN), `Chart.js` 4.x (CDN)

**Storage**: SQL Server 2019 (`PassSlotDB`) — **ZERO schema migrations** (reusing existing `Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`; fractional `1.5h` stored natively in `Bookings.EndTime` `time` column)

**Testing**: `dotnet build --no-restore` compile verification + end-to-end mobile (`375px`) & desktop (`1280px`) validation per `quickstart.md`

**Target Platform**: Mobile-First Web App (`< 768px` App-Shell with Bottom Nav & Bottom Sheets, `>= 768px` streamlined desktop views)

**Project Type**: Single ASP.NET Core MVC Web Application

**Performance Goals**: Zero layout shift (CLS = 0) via floating Toast stack; `< 3s` QR ticket & Maps access; `< 10s` `1h/1.5h/2h` counter booking; smooth 60fps Bottom Sheet transitions

**Constraints**: Zero database schema changes; centralized 30-min Giờ G boundary check via `DynamicPricingAndBoundaryService`; `RowVersion` optimistic concurrency on all mutations; strict RBAC venue ownership enforcement

**Scale/Scope**: 6 Razor views upgraded (`_Layout.cshtml`, `Booking/Index.cshtml`, `Home/Index.cshtml`, `CourtOwner/Index.cshtml`, `CourtOwner/Market.cshtml`, `CourtOwner/Venues.cshtml`, `CourtOwner/CheckIn.cshtml`, `CourtOwner/Revenue.cshtml`), 2 global asset files (`wwwroot/css/site.css`, `wwwroot/js/site.js`), 2 controllers & 1 service extended (`BookingController`, `CourtOwnerController`, `CourtScheduleService`)

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Pre-Design Status | Post-Design Status | Notes |
|---|---|---|---|
| **I. Clean Architecture & Layering** | PASS | PASS | ViewModels in `Models/ViewModels/`, 7-day revenue aggregation & fractional pricing in `Services/CourtScheduleService.cs`, thin actions in `Controllers/`, clean Razor Views. |
| **II. Race Condition Prevention** | PASS | PASS | `RowVersion` concurrency & interval overlap validation preserved across `QuickCounterBooking` (`1h/1.5h/2h`), `FlashPassEmptySlot`, `CheckIn`, and Escrow lock. |
| **III. Boundary Value Integrity** | PASS | PASS | Centralized `DynamicPricingAndBoundaryService.ValidateCutoffBoundary` governs E-ticket "Pass sân", Escrow Bottom Sheet, and Owner Flash-Pass. |
| **IV. Modern Venue-Centric UI** | PASS | PASS | Bootstrap 5.3+ + custom CSS App-Shell (`#0f766e` / `#15803d` / `#f4f6f8` / `#eab308`), native-feeling Bottom Sheets, Toast stack, zero cramped mobile tables. |
| **V. Modern .NET Stack Standards** | PASS | PASS | .NET 10 + EF Core 10 + SQL Server 2019, zero breaking DB schema modifications. |

## Project Structure

### Documentation (this feature)

```text
specs/005-mobile-app-shell-ux/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/
│   ├── ui-contracts.md
│   └── api-contracts.md
└── tasks.md             # Phase 2 output (/speckit-tasks)
```

### Source Code (repository root)

```text
PassSlot/
├── Controllers/
│   ├── BookingController.cs                  # E-Ticket Upcoming/History split + QR & CanPassNow mapping
│   └── CourtOwnerController.cs               # Fractional 1h/1.5h/2h QuickPrice & QuickCounterBooking + dual PS/BK CheckIn
├── Models/
│   └── ViewModels/
│       ├── PlayerBookingHistoryViewModel.cs  # NEW: E-Ticket 2-tab ViewModel
│       ├── QuickOwnerActionRequests.cs       # UPDATED: decimal DurationHours (1, 1.5, 2)
│       ├── QrCheckInViewModel.cs             # EXTENDED: Direct booking check-in fields
│       └── CourtOwnerRevenueViewModel.cs     # EXTENDED: Last7Days DailyRevenuePoint list & KPI totals
├── Services/
│   └── CourtScheduleService.cs               # EXTENDED: 7-day revenue series & CHECKED_IN/COMPLETED Pass aggregation
├── Views/
│   ├── Shared/
│   │   └── _Layout.cshtml                    # Floating Toast stack (replaces layout-shifting alerts) + Bottom Sheet support
│   ├── Booking/
│   │   └── Index.cshtml                      # 2-tab E-Ticket Card list + QR & Maps Bottom Sheet
│   ├── Home/
│   │   └── Index.cshtml                      # Pass Market live countdown + Escrow Confirmation Bottom Sheet + Toasts
│   └── CourtOwner/
│       ├── Index.cshtml                      # Bottom Sheet with 1h/1.5h/2h chips + Flash-Pass
│       ├── Market.cshtml                     # Mobile Pass Cards with live countdown + decluttered header
│       ├── Venues.cshtml                     # Mobile Venue Cards + decluttered header
│       ├── CheckIn.cshtml                    # Streamlined manual + html5-qrcode camera scanner + Toast errors
│       └── Revenue.cshtml                    # 3 KPI cards + Chart.js 7-day bar chart + mobile Transaction Cards
└── wwwroot/
    ├── css/
    │   └── site.css                          # .ps-bottom-sheet, floating Toast stack, E-ticket & KPI card styles
    └── js/
        └── site.js                           # Global window.showPassSlotToast() & live countdown helper
```

**Structure Decision**: Continue using the single layered ASP.NET Core MVC structure at repository root with zero new projects and zero database migrations.

## Complexity Tracking

No Constitution violations; no exceptions required.
