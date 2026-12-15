# Implementation Plan: Venue & Pricing Rules Management

**Branch**: `002-manage-venues-pricing` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

**Input**: User request and feature specification from `specs/002-manage-venues-pricing/spec.md`:
"Bổ sung phân hệ '5. Quản lý Sân & Bảng giá' vào thanh điều hướng của Chủ sân (giữ nguyên giao diện sáng Bootstrap 5 hiện tại):
1. Tự tạo & chỉnh sửa thông tin sân (Venues)
2. Cấu hình giá theo từng mốc thời gian (VenuePricingRules)
3. Tự động áp giá khi đặt sân từ Ma trận Lịch sân"

## Summary

This plan outlines the architecture, data structures, and implementation steps to add Venue and Time-Based Pricing Rules management to PassSlot. Court owners can manage multiple sports venues, dynamically alter court counts (`TotalUnits`), define granular pricing policies across morning/peak/weekend hours, and have counter bookings automatically calculate estimated fees according to the configured pricing rules.

## Technical Context

**Language/Version**: C# 13 / .NET 10.0 (Web SDK)
**Primary Dependencies**: ASP.NET Core MVC (.NET 10), Microsoft.EntityFrameworkCore.SqlServer (10.0.15), Bootstrap 5.3+ & Bootstrap Icons
**Storage**: Microsoft SQL Server 2019 / Express (`PassSlotDB`) via `PassSlotDbContext`
**Target Platform**: Web (Desktop & Tablet)
**Performance Goals**: Price resolution < 10ms, Venue save < 500ms, Schedule matrix court re-rendering instant.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Status | Notes |
|---|---|---|
| **I. Clean Architecture & Layering** | **PASSED** | Models (`Venue`, `VenuePricingRule`), Data (`PassSlotDbContext`), Services (`CourtScheduleService`), Controllers (`CourtOwnerController`), Views (`Views/CourtOwner/Venues.cshtml`, `EditVenue.cshtml`). |
| **II. Race Condition Prevention** | **PASSED** | Booking still protected by `RowVersion`. |
| **III. Boundary Value Integrity** | **PASSED** | 30-min rule preserved for resale. |
| **IV. Modern Venue-Centric UI** | **PASSED** | Light Bootstrap 5 theme, unified 5-tab navbar. |
| **V. Modern .NET Stack Standards** | **PASSED** | .NET 10, C# 13, EF Core 10. |

## Project Structure

### Documentation
```text
specs/002-manage-venues-pricing/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── ui-contracts.md
└── checklists/
    └── requirements.md
```

### Source Code
```text
PassSlot/
├── Models/
│   ├── Venue.cs                     # UPDATED: TotalUnits range & PricingRules navigation
│   ├── VenuePricingRule.cs          # NEW: Entity for time/day/type pricing rules
│   └── ViewModels/
│       ├── VenueItemViewModel.cs    # NEW: Venue list summary viewmodel
│       ├── VenueEditViewModel.cs    # NEW: Venue & rules management viewmodel
│       └── PricingRuleFormViewModel.cs # NEW: Rule add/edit form viewmodel
├── Data/
│   └── PassSlotDbContext.cs         # UPDATED: DbSet<VenuePricingRule> & seed helper
├── Services/
│   └── CourtScheduleService.cs      # UPDATED: Auto-pricing resolution & dynamic court units
├── Controllers/
│   └── CourtOwnerController.cs      # UPDATED: Venues, EditVenue, AddRule, DeleteRule actions
└── Views/
    ├── CourtOwner/
    │   ├── Venues.cshtml            # NEW: Tab 5 - Venue list
    │   ├── CreateVenue.cshtml       # NEW: Add venue form
    │   └── EditVenue.cshtml         # NEW: Edit venue & pricing rules table
    └── Shared/
        └── _Layout.cshtml           # UPDATED: 5-tab top navbar
```
