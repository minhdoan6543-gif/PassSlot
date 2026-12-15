<!--
<sync-impact-report>
  <version-change>
    <old>[UNVERSIONED]</old>
    <new>1.0.0</new>
  </version-change>
  <modified-principles>
    <principle name="I. Clean Architecture & Layering" action="Defined" />
    <principle name="II. Race Condition Prevention" action="Defined" />
    <principle name="III. Boundary Value Integrity" action="Defined" />
    <principle name="IV. Modern Venue-Centric UI" action="Defined" />
    <principle name="V. Modern .NET Stack Standards" action="Defined" />
  </modified-principles>
  <added-sections>
    <section name="Technical Constraints" />
    <section name="Quality Gates" />
  </added-sections>
</sync-impact-report>
-->

# PassSlot Constitution
Governing principles and technical standards for the PassSlot Booking & Resale platform.

## Core Principles

### I. Clean Architecture & Layering
The project MUST strictly adhere to a layered architecture: Models (Entities), Data (EF Core Context/Mappings), Services (Business Logic), Controllers (API/Web Routing), and Views (UI). Cross-cutting concerns like logging and pricing logic reside in Services. This ensures separation of concerns and maintainability as the platform scales.

### II. Race Condition Prevention (NON-NEGOTIABLE)
Every slot booking or state-changing transaction MUST use `RowVersion` (Timestamp) for optimistic concurrency control. Conflicts must result in a user-friendly error (e.g., HTTP 409 Conflict) to prevent double-booking or inconsistent state during high-concurrency resale events.

### III. Boundary Value Integrity
All transactions (listing, locking, or booking) MUST be validated against a minimum 30-minute lead time before the slot start time ("Giờ G"). Logic for this validation MUST be centralized in the `DynamicPricingAndBoundaryService` to ensure consistency across API and Web interfaces.

### IV. Modern Venue-Centric UI
The interface MUST be modern, light, and clean, utilizing Bootstrap 5 and custom CSS. Design focus is on usability for Venue Owners (Chủ sân), ensuring high visibility of slot status and simplified management workflows.

### V. Modern .NET Stack Standards
The project target is .NET 10. Usage of Entity Framework Core for data access and SQL Server 2019 for persistence is mandatory. Code must leverage modern C# features (e.g., File-scoped namespaces, Required members) and follow Microsoft's best practices for ASP.NET Core MVC.

## Technical Constraints

- **Platform**: .NET 10.0 Web SDK.
- **Database**: SQL Server 2019 (PassSlotDB) using `Microsoft.EntityFrameworkCore.SqlServer`.
- **UI Framework**: Bootstrap 5.3+ with site-specific custom CSS for a light, professional aesthetic.
- **Service Registry**: All business logic MUST be registered in `Program.cs` via Dependency Injection (Scoped/Singleton as appropriate).

## Quality Gates

- **Concurrency Check**: No PR shall be merged if it modifies `SlotListing` or `Booking` state without verifying `RowVersion`.
- **Validation Check**: Core services MUST include boundary testing for the 30-minute "Giờ G" rule.
- **UI Standard**: New views must pass responsive checks and adhere to the light-theme design system.

## Governance

This constitution supersedes all other documentation. Amendments require a MINOR version bump and must be documented in the commit history. All developers are expected to audit their code against these principles before submission.

**Version**: 1.0.0 | **Ratified**: 2026-11-19 | **Last Amended**: 2026-11-19
