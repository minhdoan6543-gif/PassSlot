# Implementation Plan: Authentication & Role-Based Access Control (Xác thực & Phân quyền 3 Vai trò)

**Branch**: `003-auth-role-permissions` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

**Input**: User request and feature specification from `specs/003-auth-role-permissions/spec.md`:
"Bổ sung hệ thống Xác thực & Phân quyền 3 vai trò (Admin, CourtOwner, Player) cho dự án PassSlot bằng Cookie Authentication (bảng Users + Claims Role và UserId):
1. Dữ liệu & Tài khoản mẫu (Seed): Bảng Users + OwnerUserId trên Venues + Seed 4 tài khoản test (`admin`, `chusan_tienbo`, `chusan_hydrus`, `nguoidung`).
2. Trang Đăng nhập / Đăng ký (/Account/Login, /Account/Register) & Thanh điều hướng động theo Role + badge tên/vai trò góc phải.
3. Quy tắc phân quyền, Cách ly dữ liệu & Doanh thu riêng (Admin, CourtOwner - chỉ thao tác sân của mình / chặn IDOR bằng HTTP 403, Tab 'Doanh thu sân của tôi', Player - tự phục vụ đặt/pass, chặn quản trị)."

## Summary

This plan defines the architectural design, data models, authentication mechanisms, and role-based access control (RBAC) boundaries to introduce multi-tenant court facility ownership and user identity management into PassSlot. The solution leverages ASP.NET Core native Cookie Authentication with custom identity claims, cryptographic PBKDF2 password hashing, strict server-side venue ownership isolation (preventing Insecure Direct Object References), dynamic Bootstrap 5 navigation rendering, and a dedicated venue revenue analytics engine for Court Owners.

## Technical Context

**Language/Version**: C# 13 / .NET 10.0 (Web SDK)  
**Primary Dependencies**: ASP.NET Core MVC (.NET 10), Microsoft.AspNetCore.Authentication.Cookies, Microsoft.EntityFrameworkCore.SqlServer (10.0.15), Bootstrap 5.3+ & Bootstrap Icons  
**Storage**: Microsoft SQL Server 2019 / Express (`PassSlotDB`) via `PassSlotDbContext`  
**Target Platform**: Web (Desktop & Mobile Responsive)  
**Performance Goals**: Authentication check < 1ms (in-memory ticket decrypt), Venue ownership verification < 5ms, Revenue aggregation queries < 10ms.  
**Security Constraints**: Secure HttpOnly cookies, CSRF protection via `[ValidateAntiForgeryToken]`, PBKDF2 salted password hashing, IDOR protection with HTTP 403 status codes.  

## Constitution Check

*GATE: Evaluated pre-research and re-evaluated post-design.*

| Principle | Status | Notes |
|---|---|---|
| **I. Clean Architecture & Layering** | **PASSED** | Layered separation strictly maintained: Entities (`User`, `Venue`), DbContext mappings (`PassSlotDbContext`), Business Logic (`CourtScheduleService`), Web Controllers (`AccountController`, `CourtOwnerController`, `AdminController`), and Views. |
| **II. Race Condition Prevention** | **PASSED** | All booking and slot state changes continue to enforce optimistic concurrency control via `RowVersion` (Timestamp). |
| **III. Boundary Value Integrity** | **PASSED** | 30-minute lead time rule ("Giờ G") for resale listings is preserved across player and court owner operations. |
| **IV. Modern Venue-Centric UI** | **PASSED** | Light Bootstrap 5 styling with clear role badges (`Admin` = danger, `CourtOwner` = primary, `Player` = success) and dynamic responsive navigation. |
| **V. Modern .NET Stack Standards** | **PASSED** | .NET 10.0 Web SDK, C# 13 file-scoped namespaces, required properties, and ASP.NET Core native cookie authentication best practices. |

## Project Structure

### Documentation
```text
specs/003-auth-role-permissions/
├── plan.md              # Implementation plan (this document)
├── research.md          # Phase 0: Technical research & architectural decisions
├── data-model.md        # Phase 1: Data schemas, seed definitions & RBAC matrix
├── quickstart.md        # Phase 1: End-to-end verification and testing scenarios
├── contracts/           # Phase 1: Interface contracts & API specifications
│   └── auth-and-rbac.md
└── checklists/
    └── requirements.md
```

### Source Code
```text
PassSlot/
├── Models/
│   ├── User.cs                          # NEW: User entity (UserId, Username, PasswordHash, FullName, Phone, Role)
│   ├── Venue.cs                         # UPDATED: Added OwnerUserId (int? FK) & Owner navigation property
│   └── ViewModels/
│       ├── LoginViewModel.cs            # NEW: Login form model
│       ├── RegisterViewModel.cs         # NEW: Registration form model
│       ├── CourtOwnerRevenueViewModel.cs# NEW: Revenue dashboard model for Court Owner
│       └── AdminVenueManageViewModel.cs # NEW: Admin venue assignment model
├── Data/
│   └── PassSlotDbContext.cs             # UPDATED: Added DbSet<User>, FK configuration & SeedUsersAndOwnership
├── Services/
│   └── CourtScheduleService.cs          # UPDATED: Ownership filtering helper & revenue aggregation methods
├── Controllers/
│   ├── AccountController.cs             # NEW: Login, Register, Logout, AccessDenied
│   ├── CourtOwnerController.cs          # UPDATED: [Authorize(Roles = "Admin,CourtOwner")], ownership guard, Revenue action
│   ├── AdminController.cs               # NEW: [Authorize(Roles = "Admin")], venue assignment & system analytics
│   └── BookingController.cs             # UPDATED: Associate bookings with logged-in Player
├── Views/
│   ├── Account/
│   │   ├── Login.cshtml                 # NEW: Clean login card view
│   │   ├── Register.cshtml              # NEW: Player registration form
│   │   └── AccessDenied.cshtml          # NEW: Friendly HTTP 403 forbidden page
│   ├── CourtOwner/
│   │   └── Revenue.cshtml               # NEW: Tab 6 - "Doanh thu sân của tôi" dashboard
│   ├── Admin/
│   │   └── Venues.cshtml                # NEW: All venues list with owner assignment modal/form
│   └── Shared/
│       └── _Layout.cshtml               # UPDATED: Dynamic role-based navigation & identity badge
└── Program.cs                           # UPDATED: AddAuthentication(CookieAuthenticationDefaults), UseAuthentication()
```
