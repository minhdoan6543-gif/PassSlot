# API & Controller Contracts: Mobile App-Shell, Card & Bottom Sheet Upgrade

**Feature**: `005-mobile-app-shell-ux`  
**Date**: 2026-12-15

## 1. Player E-Ticket Booking History

### `GET /Booking/Index`
- **Auth**: `[Authorize]`
- **Model**: `PlayerBookingHistoryViewModel` (splits bookings into `UpcomingTickets` and `HistoryTickets`, links `SlotListings.CheckInQrToken` when `Booking.SlotListingId != null`, computes `CanPassNow` via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary`).

## 2. Court Owner Quick Counter Booking (`1h` / `1.5h` / `2h`)

### `GET /CourtOwner/QuickPrice`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]` + venue ownership validation
- **Query Params**:
  - `venueId` (`int`)
  - `date` (`DateTime`, `yyyy-MM-dd`)
  - `startHour` (`int`, `5..21`)
  - `durationHours` (`decimal`, supports `1`, `1.5`, `2`)
- **Response (`200 OK`, JSON)**:
```json
{
  "totalPrice": 120000,
  "ruleDescription": "Áp dụng khung giờ 17:00 - 21:00 (Ngày thường): 80,000 đ/giờ",
  "endTimeFormatted": "18:30",
  "suggestedPassPrice": 60000,
  "suggestedFloorPrice": 44000,
  "canFlashPass": true,
  "boundaryMessage": "Hợp lệ để giao dịch."
}
```

### `POST /CourtOwner/QuickCounterBooking`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]`, `[ValidateAntiForgeryToken]` + venue ownership validation
- **Form Fields**: `VenueId`, `CourtNumber`, `BookingDate`, `StartHour`, `DurationHours` (`decimal`: `1`, `1.5`, `2`), `CustomerName` (defaults `"Khách vãng lai"`), `CustomerPhone` (optional, defaults `"0900000000"`).
- **Behavior**:
  - Computes `endTime = startTime.Add(TimeSpan.FromMinutes((int)Math.Round(durationHours * 60m)))`.
  - Validates `endTime <= TimeSpan.FromHours(23)`.
  - Checks interval overlap against `Bookings` (`CONFIRMED`) and `SlotListings` (`Status != CANCELLED`).
  - Calculates authoritative `TotalPrice` via `CourtScheduleService.ResolveSlotPriceAsync`.
  - Redirects to `CourtOwner/Index` with Toast via `TempData`.

## 3. Court Owner Dual-Token Check-in (`PS-...` & `BK-...`)

### `GET/POST /CourtOwner/CheckIn`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]`
- **Token Formats Supported**:
  1. `PS-...` (`SlotListings.CheckInQrToken`) — Existing Escrow check-in & disbursement flow (`ESCROW_PAID -> CHECKED_IN`, `RowVersion` protected).
  2. `BK-{id}` or `#BK-{id}` (`Bookings.BookingId`) — Looks up `Booking` including `Venue`, verifies `ValidateVenueOwnershipAsync(booking.VenueId)`, validates `BookingStatus == "CONFIRMED"`, returns `QrCheckInViewModel` with `IsDirectBooking = true` and verified ticket details.

## 4. Court Owner Revenue & 7-Day Chart

### `GET /CourtOwner/Revenue`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]` + venue ownership validation
- **Model**: `CourtOwnerRevenueViewModel` including `Last7Days` (`7` `DailyRevenuePoint` entries ending on `SelectedDate`), `DailyTotalRevenue`, `MonthlyTotalRevenue`, `MonthlyTotalTransactions`, `DailyBookings`, and `DailyPassSlots` (counting both `CHECKED_IN` and `COMPLETED` Pass slots).
