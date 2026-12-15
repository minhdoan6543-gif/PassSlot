# Data Model: Mobile App-Shell, Card & Bottom Sheet Upgrade

**Feature**: `005-mobile-app-shell-ux`  
**Date**: 2026-12-15  
**Database Compatibility**: **ZERO schema changes** — existing SQL Server (`PassSlotDB`) tables (`Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`) are 100% preserved.

## 1. Existing Persistent Entities (Unchanged)

| Entity / Table | Key Fields Reused | Purpose in Feature |
|---|---|---|
| `Venue` (`Venues`) | `VenueId`, `VenueName`, `Address`, `ContactPhone`, `ManagerName`, `TotalUnits`, `PromoNotes`, `OwnerUserId` | E-ticket venue name & Google Maps address, mobile Venue Management cards, RBAC venue ownership checks. |
| `VenuePricingRule` (`VenuePricingRules`) | `RuleId`, `VenueId`, `StartTime`, `EndTime`, `DayType`, `SlotType`, `PricePerHour`, `IsActive` | Proportional auto-pricing for `1h` / `1.5h` / `2h` Quick Counter Booking and Flash-Pass original price. |
| `Booking` (`Bookings`) | `BookingId`, `VenueId`, `CustomerName`, `CustomerPhone`, `CourtNumber`, `BookingDate`, `StartTime`, `EndTime`, `TotalPrice`, `BookingStatus`, `SlotListingId`, `RowVersion` | E-ticket Upcoming/History split, `#BK-{BookingId}` QR check-in verification, fractional `EndTime` (`+90m` for `1.5h`), 7-day counter revenue aggregation, `RowVersion` concurrency. |
| `SlotListing` (`SlotListings`) | `ListingId`, `VenueId`, `BookingId`, `SellerUserId`, `BuyerUserId`, `CourtNumber`, `SlotStartTime`, `SlotEndTime`, `OriginalPrice`, `FloorPrice`, `CurrentAskedPrice`, `IsDynamicPricingEnabled`, `Status`, `CheckInQrToken`, `RowVersion` | Pass Market countdown & stepped dynamic price, Escrow Bottom Sheet confirmation, Camera QR check-in (`CHECKED_IN`), 7-day Pass revenue aggregation, `RowVersion` concurrency. |
| `User` (`Users`) | `UserId`, `Username`, `FullName`, `Phone`, `Role` | Auto-filled buyer identity in Escrow Bottom Sheet, e-ticket booker display, role-based visibility. |

## 2. New & Extended ViewModels (Presentation Layer Only)

### 2.1 `PlayerBookingTicketViewModel` & `PlayerBookingHistoryViewModel` (New — `Models/ViewModels/PlayerBookingHistoryViewModel.cs`)
Powers the E-Ticket + QR `Booking/Index` experience:
- `PlayerBookingHistoryViewModel`:
  - `UpcomingTickets` (`List<PlayerBookingTicketViewModel>`): `BookingStatus == "CONFIRMED"` and `EndDateTime > Now`.
  - `HistoryTickets` (`List<PlayerBookingTicketViewModel>`): Past, `"PASSED"`, or cancelled bookings.
- `PlayerBookingTicketViewModel`:
  - `BookingId` (`int`)
  - `OrderCode` (`string`): `"#BK-" + BookingId`
  - `QrCodeValue` (`string`): Linked `SlotListing.CheckInQrToken` if present, else `$"BK-{BookingId:D6}"`
  - `VenueName` (`string`), `VenueAddress` (`string`)
  - `GoogleMapsUrl` (`string`): Encoded Google Maps search/directions URL from `VenueName` + `VenueAddress`
  - `CourtNumber` (`string`), `BookingDate` (`DateTime`), `StartTime` (`TimeSpan`), `EndTime` (`TimeSpan`)
  - `TimeRangeFormatted` (`string`): `HH:mm - HH:mm`
  - `CustomerName` (`string`), `CustomerPhone` (`string`)
  - `TotalPrice` (`decimal`)
  - `BookingStatus` (`string`)
  - `IsUpcoming` (`bool`)
  - `CanPassNow` (`bool`): `BookingStatus == "CONFIRMED"` and `DynamicPricingAndBoundaryService.ValidateCutoffBoundary(StartDateTime, Now).IsValid`

### 2.2 `QuickCounterBookingRequest` (Updated — `Models/ViewModels/QuickOwnerActionRequests.cs`)
- `DurationHours` (`decimal`, `[Range(0.5, 4.0)]`, default `1.0m`): Supports `1m` (`1h`), `1.5m` (`1.5h`), and `2m` (`2h`) chips cleanly.
- `CustomerName` (`string?`, default `"Khách vãng lai"`), `CustomerPhone` (`string?`, fallback `"0900000000"`).

### 2.3 `QrCheckInViewModel` (Extended — `Models/ViewModels/QrCheckInViewModel.cs`)
- `BookingId` (`int?`): Populated when scanning/entering a direct booking e-ticket code (`BK-000123` / `#BK-123`).
- `IsDirectBooking` (`bool`): Distinguishes direct booking check-in confirmation from PassSlot Escrow disbursement (`ListingId.HasValue`).
- `CustomerPhone` (`string?`): Shown when verifying a direct booking.

### 2.4 `DailyRevenuePoint` & `CourtOwnerRevenueViewModel` (Extended — `Models/ViewModels/CourtOwnerRevenueViewModel.cs`)
- `DailyRevenuePoint`:
  - `Date` (`DateTime`)
  - `Label` (`string`): Short label for vertical mobile chart (e.g. `"12/12"`)
  - `CounterRevenue` (`decimal`)
  - `PassRevenue` (`decimal`)
  - `TotalRevenue` (`decimal`)
- `CourtOwnerRevenueViewModel` additions:
  - `Last7Days` (`List<DailyRevenuePoint>`): Exactly 7 chronological points ending on `SelectedDate`.
  - `MonthlyTotalTransactions` (`int`): `MonthlyBookingCount + MonthlyPassCount`.
  - `DailyTotalTransactions` (`int`): `DailyBookingCount + DailyPassCount`.

## 3. Validation & Concurrency Rules

1. **Fractional Duration (`1.5h`) Overlap Validation**:
   - `endTime = startTime.Add(TimeSpan.FromMinutes((int)Math.Round(durationHours * 60m)))`.
   - Reject if `endTime > TimeSpan.FromHours(23)` (exceeds operating hours).
   - Overlap check uses exact interval inequality: `startTime < existing.EndTime && endTime > existing.StartTime` across both `Bookings` (`CONFIRMED`) and `SlotListings` (`Status != CANCELLED`).
2. **Boundary Value Rule ("Giờ G" >= 30 phút)**:
   - Enforced via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary` for E-Ticket "Bận đột xuất? Pass sân" button, Escrow Bottom Sheet lock (`POST /api/slots/{id}/lock`), and Court Owner Flash-Pass (`POST /CourtOwner/FlashPassEmptySlot`).
3. **Optimistic Concurrency (`RowVersion`)**:
   - All `Booking` and `SlotListing` state mutations catch `DbUpdateConcurrencyException` and report conflict cleanly via Toast notification.
