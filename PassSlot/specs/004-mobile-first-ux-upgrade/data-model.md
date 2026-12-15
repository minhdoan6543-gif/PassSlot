# Data Model: Mobile-First UX/UI Upgrade

**Feature**: `004-mobile-first-ux-upgrade`  
**Date**: 2026-12-12  
**Database Compatibility**: **ZERO schema changes** — all 5 existing SQL Server (`PassSlotDB`) tables (`Venues`, `VenuePricingRules`, `Bookings`, `SlotListings`, `Users`) remain untouched.

## 1. Existing Persistent Entities (Read/Write Without Schema Modification)

| Entity / Table | Key Columns Used | Role in Feature |
|---|---|---|
| `Venue` (`Venues`) | `VenueId`, `CategoryId`, `VenueName`, `Address`, `ContactPhone`, `TotalUnits`, `PricingSummary`, `PromoNotes`, `OwnerUserId`, `PricingRules` | Venue cards, sport category filtering, single-vs-multi venue owner header logic, court count (`1..TotalUnits`). |
| `VenuePricingRule` (`VenuePricingRules`) | `RuleId`, `VenueId`, `StartTime`, `EndTime`, `DayType`, `SlotType`, `PricePerHour`, `IsActive` | Reference price on Venue Cards, per-hour price in 3-Tap Booking, auto-calculated total price in Quick Counter Booking, original price in Flash-Pass, and "Đánh ghép" (`SlotType == Social`) filter. |
| `Booking` (`Bookings`) | `BookingId`, `VenueId`, `CustomerName`, `CustomerPhone`, `CourtNumber`, `BookingDate`, `StartTime`, `EndTime`, `TotalPrice`, `BookingStatus`, `SlotListingId`, `RowVersion` | Live availability calculation, Player "Trận sắp tới" card, 3-Tap Booking creation, Quick Counter Booking creation, `RowVersion` concurrency protection. |
| `SlotListing` (`SlotListings`) | `ListingId`, `VenueId`, `BookingId`, `SellerUserId`, `BuyerUserId`, `CourtNumber`, `SlotStartTime`, `SlotEndTime`, `OriginalPrice`, `FloorPrice`, `CurrentAskedPrice`, `IsDynamicPricingEnabled`, `Status`, `CheckInQrToken`, `RowVersion` | Orange last-minute Pass banner, "Có suất Pass rẻ" filter, Player purchased Pass in "Trận sắp tới" + QR Check-in popup, CourtOwner Flash-Pass creation (`BookingId = null`), `RowVersion` concurrency protection. |
| `User` (`Users`) | `UserId`, `Username`, `FullName`, `Phone`, `Role` | Player header initial avatar & greeting, auto-fill `CustomerName` & `CustomerPhone` in 3-Tap Booking, role-adaptive 5-item bottom navigation bar. |

## 2. New & Extended ViewModels (In-Memory Presentation Layer Only)

### 2.1 `PlayerHomeViewModel` (New — `Models/ViewModels/PlayerHomeViewModel.cs`)
Powers the upgraded `Home/Index` Mobile-First player dashboard.
- `DisplayName` (`string`): User's `FullName` or `"Khách"` when unauthenticated.
- `AvatarInitial` (`string`): First uppercase character of `DisplayName` (or `"?"` for guest).
- `CurrentDateFormatted` (`string`): Vietnamese formatted date (e.g., `"Thứ 7, 12/12/2026"`).
- `CurrentHour` (`int`): Current local hour (clamped to display operating window `5..21`).
- `SelectedCategory` (`int?`): Active sport filter (`1=Cầu lông, 2=Pickleball, 3=Bóng đá, 4=Gym, 5=Spa`).
- `SelectedQuickFilter` (`string?`): Active Vietnamese chip (`"pass"`, `"available"`, `"social"`).
- `SearchQuery` (`string?`): Search text for venue name or address.
- `UpcomingMatch` (`UpcomingMatchCardViewModel?`): Pinned next upcoming match (earliest future `Booking` with `CONFIRMED` or purchased `SlotListing` with `ESCROW_PAID`/`LOCKED` for the signed-in user).
- `VenueCards` (`List<VenueCardViewModel>`): Enriched venue cards with live availability, reference price, and Pass badge.
- `ActivePassSlots` (`List<MarketListingItemViewModel>`): Publicly browsable last-minute Pass slots (`Status == LISTED` and `SlotStartTime > Now`).

### 2.2 `UpcomingMatchCardViewModel` (New — inside `PlayerHomeViewModel.cs`)
- `IsPassSlot` (`bool`): `true` if from `SlotListing`, `false` if from direct `Booking`.
- `BookingId` (`int?`): For direct "Bận đột xuất? Pass ngay" link (`Home/CreateSlot?bookingId=...`).
- `ListingId` (`int?`): For purchased Pass slots.
- `VenueName` (`string`)
- `CourtNumber` (`string`)
- `MatchDate` (`DateTime`)
- `TimeRangeFormatted` (`string`): e.g., `"18:00 - 19:00"`.
- `QrCodeValue` (`string`): `CheckInQrToken` (for Pass slot) or `"BK-{BookingId}"` (for direct booking).
- `CanPassNow` (`bool`): `true` when `!IsPassSlot` and `(StartDateTime - Now).TotalMinutes >= 30`.

### 2.3 `VenueCardViewModel` (New — inside `PlayerHomeViewModel.cs`)
- `VenueId` (`int`)
- `CategoryId` (`int`)
- `VenueName` (`string`)
- `Address` (`string`)
- `ContactPhone` (`string`)
- `TotalUnits` (`int`)
- `AvailableCourtsNow` (`int`): Live empty courts in the current hour slot.
- `CurrentSlotLabel` (`string`): e.g., `"15:00 - 16:00"`.
- `ReferencePriceText` (`string`): Derived from active `VenuePricingRules` (e.g., `"80.000đ - 120.000đ/giờ"` or fallback `PricingSummary`).
- `HasActivePassSlots` (`bool`)
- `ActivePassCount` (`int`)
- `LowestPassPrice` (`decimal?`): Lowest live dynamic price among active `LISTED` slots at this venue.
- `SupportsSocialPlay` (`bool`): True if venue has an active `VenuePricingRule` with `SlotType == CourtSlotType.Social` or matching promo note.

### 2.4 `QuickBookingViewModel` & Availability DTOs (New — `Models/ViewModels/QuickBookingViewModel.cs`)
Supports the 3-Tap Booking screen (`Booking/Create`) and `GET /Booking/GetAvailability`.
- `VenueId` (`int`), `VenueName` (`string`), `VenueAddress` (`string`)
- `SelectedDate` (`DateTime`)
- `SelectedHour` (`int?`), `DurationHours` (`int`, default `1`)
- `SelectedCourtNumber` (`string?`)
- `CustomerName` (`string`, pre-filled from `Users.FullName`)
- `CustomerPhone` (`string`, pre-filled from `Users.Phone`)
- `TotalPrice` (`decimal`)
- `AvailableVenues` (`List<Venue>`)
- `HourSlotAvailabilityDto`: `Hour` (`int`), `Label` (`string`), `PricePerHour` (`decimal`), `IsPastOrCutoff` (`bool`), `AvailableCourts` (`List<string>`).

### 2.5 `CourtScheduleMatrixViewModel` (Extended — `Models/ViewModels/CourtScheduleMatrixViewModel.cs`)
Add non-breaking helper properties for the mobile 3-column grid:
- `IsSingleVenueOwner` (`bool`): `AvailableVenues.Count == 1`.
- `DefaultActiveHour` (`int`): Current hour clamped to `OperatingHours` when `SelectedDate == DateTime.Today`, else first operating hour.
- `CurrentHourNow` (`int`): `DateTime.Now.Hour`.

### 2.6 `QuickCounterBookingRequest` & `FlashPassRequest` (New — `Models/ViewModels/QuickOwnerActionRequests.cs`)
- `QuickCounterBookingRequest`: `VenueId`, `CourtNumber`, `BookingDate`, `StartHour`, `DurationHours` (`1..4`), `CustomerName` (default `"Khách vãng lai"`), `CustomerPhone` (optional, default `"0900000000"` if walk-in has no phone so existing `Booking.CustomerPhone` regex `^0\d{9,10}$` always passes cleanly).
- `FlashPassRequest`: `VenueId`, `CourtNumber`, `BookingDate`, `StartHour`, `DurationHours` (`1..2`), `DiscountedPrice` (`decimal`), `FloorPrice` (`decimal?`).

## 3. Validation Rules & State Transitions

1. **Boundary Value Rule ("Giờ G" >= 30 phút)**:
   - Enforced via `DynamicPricingAndBoundaryService.ValidateCutoffBoundary(slotStartTime, DateTime.Now)` on:
     - `POST /Booking/Create` (Player 3-Tap Booking)
     - `POST /CourtOwner/FlashPassEmptySlot` (Owner Last-Minute Flash-Pass)
     - `POST /Home/CreateSlot` (Player Resale Listing)
     - `POST /api/slots/{id}/lock` (Escrow Lock)
2. **Overlap & Optimistic Concurrency**:
   - Before creating a `Booking` or `SlotListing`, verify no active `Booking` (`CONFIRMED`) and no active `SlotListing` (`Status != CANCELLED`) overlaps `(VenueId, CourtNumber, Date, StartTime..EndTime)`.
   - Catch `DbUpdateConcurrencyException` on all state-changing saves and return user-friendly Vietnamese conflict messages.
3. **4-Color Unified Matrix State Mapping**:
   - `MatrixCellStatus.Empty` → Green (**Trống**)
   - `MatrixCellStatus.Booked` → Yellow (**Đã đặt**)
   - `MatrixCellStatus.Listed` → Orange (**Đang Pass**)
   - `MatrixCellStatus.EscrowPaid` → Blue (**Đã ký quỹ chờ QR**)
   - `MatrixCellStatus.CheckedIn` → Neutral muted badge (compact, non-cluttering).
