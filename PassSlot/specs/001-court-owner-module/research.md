# Research Findings: Court Owner Module

**Branch**: `001-court-owner-module` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

This document resolves all technical unknowns, best practice requirements, and integration patterns for the Court Owner (Chủ Sân) module on PassSlot.

---

## 1. Architecture & Layering Pattern

### Decision
Follow the strict layered architecture mandated by Principle I of the Constitution:
- **Models**: `Venue.cs`, `Booking.cs`, `SlotListing.cs`, plus ViewModels in `Models/ViewModels/` (`CourtScheduleMatrixViewModel`, `SlotCellViewModel`, `CounterBookingViewModel`, `PassSlotTransferViewModel`, `QrCheckInViewModel`).
- **Data**: `PassSlotDbContext.cs` mapping EF Core entities with SQL Server 2019.
- **Services**:
  - `CourtScheduleService`: Business logic for assembling the daily multi-court matrix, resolving status collisions, and computing slot availabilities.
  - `DynamicPricingAndBoundaryService`: Centralized boundary value validation (minimum 30-minute lead time before "Giờ G") and step-down ladder dynamic pricing calculation.
- **Controllers**:
  - `CourtOwnerController`: Main web controller managing the 4 primary tabs (Ma trận Lịch sân, Đặt sân tại quầy, Sàn PassSlot, Quầy Check-in QR).
  - `SlotBookingController`: REST API endpoints for high-concurrency operations (Lock slot, Check-in QR) returning JSON and proper HTTP status codes (200, 400, 409).
- **Views**: Strongly typed Razor views using Bootstrap 5.3 light modern styling.

### Rationale
Separating the schedule aggregation logic into `CourtScheduleService` keeps controllers thin, testable, and reusable across web and API requests. Centralizing the boundary check in `DynamicPricingAndBoundaryService` guarantees that no booking or transfer bypasses the 30-minute "Giờ G" rule.

### Alternatives Considered
- *Fat Controllers (putting all query logic directly in `CourtOwnerController`)*: Rejected because it violates Constitution Principle I and makes unit/integration testing difficult.
- *Repository & Unit of Work pattern*: Rejected because EF Core `DbContext` and `DbSet` already act as Unit of Work and Repository; adding an extra layer adds unnecessary boilerplate for this scale without tangible benefits.

---

## 2. Race Condition Prevention & Optimistic Concurrency

### Decision
Implement `[Timestamp] byte[] RowVersion { get; set; } = Array.Empty<byte>();` on both `Booking` and `SlotListing` entities. Configure `IsRowVersion()` in `PassSlotDbContext.OnModelCreating()`. Catch `DbUpdateConcurrencyException` in services/controllers and convert it to user-friendly HTTP 409 Conflict responses or form error banners.

### Rationale
Constitution Principle II (Race Condition Prevention) explicitly mandates:
> "Every slot booking or state-changing transaction MUST use `RowVersion` (Timestamp) for optimistic concurrency control. Conflicts must result in a user-friendly error (e.g., HTTP 409 Conflict) to prevent double-booking or inconsistent state during high-concurrency resale events."

Currently, `SlotListing` already contains `RowVersion`, but `Booking` does not. Adding `RowVersion` to `Booking` prevents offline counter bookings from colliding with online bookings or simultaneous multi-staff bookings.

### Alternatives Considered
- *Pessimistic locking (`SELECT FOR UPDATE` or SQL transaction locks with Serializable isolation)*: Rejected because pessimistic locks hold database connections open, degrade throughput under peak booking rushes, and risk deadlocks.
- *In-memory semaphore / `lock` statement*: Rejected because it does not scale across multiple server instances or process restarts.

---

## 3. Visual Schedule Matrix Structure & Status Mapping

### Decision
Construct an hourly time matrix for the 10 courts (Thái Nguyen badminton venues).
- **Time Scope**: 05:00 to 22:00 (17 one-hour intervals: 05:00-06:00, 06:00-07:00, ..., 21:00-22:00).
- **Grid Layout**: Courts as Y-axis rows; Time Slots as X-axis columns.
- **Status Hierarchy & Colors (Bootstrap 5 Light Palette)**:
  1. `Empty (Ô trống)`: No `Booking` and no `SlotListing`. Color: Light neutral `#f8f9fa`, border `#dee2e6`, green "+" button. Action: Opens Quick Counter Booking.
  2. `Booked (Đã đặt)`: `Booking.BookingStatus == "CONFIRMED"` with no active `SlotListing`. Color: Light amber `#fff3cd`, border `#ffe69c`, text `#664d03`. Action: Displays customer info and a "Chuyển sang PassSlot" button (disabled if < 30m).
  3. `Listed (Đang rao Pass)`: `SlotListing.Status == LISTED` or `LOCKED`. Color: Light cyan/blue `#cfe2ff`, border `#9ec5fe`, text `#084298`. Shows current dynamic price and remaining countdown to Giờ G.
  4. `Escrow Paid (Đã ký quỹ)`: `SlotListing.Status == ESCROW_PAID`. Color: Light emerald `#d1e7dd`, border `#a3cfbb`, text `#0f5132`. Indicates slot is purchased, waiting for customer to show QR at counter.
  5. `Checked-In / Completed (Đã vào sân)`: `SlotListing.Status == CHECKED_IN` or `COMPLETED`. Color: Soft slate `#e2e3e5`, border `#c4c8cb`, text `#41464b`.

### Rationale
An hourly grid with courts as rows matches industry-standard court management systems (e.g. Playtomic, CourtReserve), enabling staff to scan availability in under 1 second. High-contrast pastel colors ensure legibility in bright court reception lighting.

### Alternatives Considered
- *Time as rows, Courts as columns*: Works well for 3-4 courts, but for 10 courts with customer names and pricing details, horizontal timeline rows provide better readable density and smoother horizontal scrolling on tablets.

---

## 4. Emergency PassSlot Transfer & 30-Minute Boundary Check

### Decision
When an offline customer cancels or reports an emergency ("báo bận đột xuất"):
1. The court owner clicks "Chuyển sang PassSlot" on the booked cell or booking row.
2. The system calculates slot start timestamp: `DateTime slotStart = booking.BookingDate.Date + booking.StartTime`.
3. The system executes `_pricingService.ValidateCutoffBoundary(slotStart, DateTime.Now)`.
   - **If minutes remaining < 30**: Transaction is rejected immediately with boundary error: `"Vi phạm điều kiện biên: Còn {X} phút (< 30 phút tối thiểu trước giờ G). Không thể chuyển sang sàn PassSlot."`
   - **If minutes remaining >= 30**: System prompts or auto-calculates:
     - `OriginalPrice` = `booking.TotalPrice`
     - `CurrentAskedPrice` = `Math.Round(booking.TotalPrice * 0.85m / 1000m) * 1000m`
     - `FloorPrice` = `Math.Round(booking.TotalPrice * 0.55m / 1000m) * 1000m`
     - `IsDynamicPricingEnabled` = `true`
     - `Status` = `SlotStatus.LISTED`
     - Generates token: `CheckInQrToken` = `"PS-" + Guid.NewGuid().ToString("N")[..8].ToUpper()`
     - Updates `booking.BookingStatus` = `"PASSED"` and sets `booking.SlotListingId = listing.ListingId`
     - Atomically commits both changes in `PassSlotDbContext.SaveChangesAsync()`.

### Rationale
Guarantees compliance with Constitution Principle III (Boundary Value Integrity) and specification FR-004 / FR-005. Automating the pricing calculation allows court owners to complete transfers in 1 click.

### Alternatives Considered
- *Hard deleting the booking upon transfer*: Rejected because historical audit trails and customer tracking are required for bookkeeping.

---

## 5. Dynamic Step-Down Pricing Formula

### Decision
Integrate and standardize the dynamic pricing ladder from `DynamicPricingAndBoundaryService.CalculateLivePrice()`:
$$\text{minsLeft} = (\text{SlotStartTime} - \text{currentTime}).\text{TotalMinutes}$$
$$\text{spread} = \max(0, \text{CurrentAskedPrice} - \text{FloorPrice})$$

- $\text{minsLeft} > 120$: Price = $\text{CurrentAskedPrice}$ (100%)
- $60 \le \text{minsLeft} \le 120$: Price = $\text{CurrentAskedPrice} - 0.35 \times \text{spread}$ (rounded to nearest 1,000 VND)
- $45 \le \text{minsLeft} < 60$: Price = $\text{CurrentAskedPrice} - 0.70 \times \text{spread}$ (rounded to nearest 1,000 VND)
- $30 \le \text{minsLeft} < 45$: Price = $\text{FloorPrice}$
- $\text{minsLeft} < 30$: Cutoff reached, trading closed.

### Rationale
Automates urgent liquidation as game time approaches without requiring manual price changes by the owner, increasing buyer fill rates while protecting seller floor value.

---

## 6. QR Check-In Counter & Escrow Disbursement Logic

### Decision
Provide a dual-input QR validation interface:
1. **Interactive Camera Scanner**: Uses lightweight JavaScript scanner (`html5-qrcode`) to read QR from customer phone.
2. **Manual Token Entry**: Fallback text field for typing the 8-character token (e.g. `PS-B8D24F9A`).

**Verification & Disbursement Rules**:
1. Query `SlotListing` where `CheckInQrToken == token`.
2. If record does not exist: Return error `"Mã QR không hợp lệ hoặc không tồn tại trong hệ thống."`
3. If `Status == SlotStatus.CHECKED_IN` or `Status == SlotStatus.COMPLETED`: Return warning `"Mã QR này đã được check-in lúc {time}!"`
4. If `Status == SlotStatus.LISTED` or `Status == SlotStatus.LOCKED`: Return error `"Suất nhượng chưa được thanh toán ký quỹ Escrow (Trạng thái: {Status}). Khách chưa thể vào sân."`
5. If `Status == SlotStatus.ESCROW_PAID`:
   - Change `Status = SlotStatus.CHECKED_IN`.
   - Record check-in timestamp.
   - Trigger Escrow disbursement simulation (releases funds to `SellerUserId` or court owner wallet).
   - Return success confirmation with court name, slot time, buyer info, and payout amount.

### Rationale
Satisfies UC-04, FR-007, and provides immediate visual feedback to court counter staff.

---

## 7. UI / UX Design & Navigation Architecture

### Decision
- **Bootstrap 5.3 Theme**: Crisp, high-contrast light theme with custom CSS in `wwwroot/css/site.css`.
- **Top Navigation Bar**: Prominently displays the 4 required tabs with active pill styling and icons:
  1. 📅 **Ma trận Lịch sân** (`/CourtOwner` or `/CourtOwner/Index`)
  2. 📝 **Đặt sân tại quầy** (`/CourtOwner/CounterBooking`)
  3. 🏸 **Sàn PassSlot** (`/CourtOwner/Market`)
  4. 📲 **Quầy Check-in QR** (`/CourtOwner/CheckIn`)
- **Responsive & Accessible**: Works seamlessly on desktop monitors and 10-inch tablets used at reception counters.
- **Vietnamese Language Support**: Clear, natural Vietnamese terminology throughout all screens (Sân trống, Đã đặt, Rao Pass, Đã ký quỹ, Quét mã QR).

---

## 8. Clarifications Resolution Summary

| Item | Resolution |
|------|------------|
| **Venues / Courts count** | Uses the 10 Thái Nguyên venues from the `Venues` table (`VenueId` 1 to 10). Matrix supports selecting venue or viewing court units. |
| **Operating Hours** | 05:00 - 22:00 daily (17 hourly slots per court). |
| **Concurrency Protection** | Implemented on both `SlotListing` and `Booking` using `[Timestamp] byte[] RowVersion`. |
| **Boundary Cutoff** | Strictly 30 minutes before slot start time; enforced server-side. |
| **Database Connection** | Uses existing connection string to SQL Server `PassSlotDB`. |
