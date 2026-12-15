# API & Controller Contracts: Mobile-First UX/UI Upgrade

**Feature**: `004-mobile-first-ux-upgrade`  
**Date**: 2026-12-12

## 1. Player Home & Discovery

### `GET /Home/Index`
- **Auth**: Public (`[AllowAnonymous]`)
- **Query Params**:
  - `q` (`string?`): Search keyword (venue name or address)
  - `category` (`int?`): `1..5` (Cầu lông, Pickleball, Bóng đá, Gym, Spa)
  - `filter` (`string?`): `"pass"` | `"available"` | `"social"`
- **Response**: Renders `Views/Home/Index.cshtml` with `PlayerHomeViewModel`.

## 2. Player 3-Tap Booking

### `GET /Booking/GetAvailability`
- **Auth**: `[Authorize]`
- **Query Params**:
  - `venueId` (`int`, required)
  - `date` (`DateTime`, required, `yyyy-MM-dd`)
- **Response (`200 OK`, JSON)**:
```json
{
  "venueId": 1,
  "date": "2026-12-12",
  "hours": [
    {
      "hour": 17,
      "label": "17:00 - 18:00",
      "pricePerHour": 100000,
      "isPastOrCutoff": false,
      "availableCourts": ["Sân số 1", "Sân số 3"]
    }
  ]
}
```

### `POST /Booking/Create`
- **Auth**: `[Authorize]`, `[ValidateAntiForgeryToken]`
- **Behavior**:
  - Validates `DynamicPricingAndBoundaryService.ValidateCutoffBoundary(bookingDate + startTime, DateTime.Now)` (`>= 30` minutes).
  - Validates no overlapping `CONFIRMED` `Booking` or active `SlotListing`.
  - Recalculates authoritative `TotalPrice` via `CourtScheduleService.ResolveSlotPriceAsync`.
  - Saves `Booking` with `RowVersion` concurrency catch (`DbUpdateConcurrencyException`).

## 3. Court Owner Quick Counter Booking & Flash-Pass

### `GET /CourtOwner/QuickPrice`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]` + venue ownership check
- **Query Params**:
  - `venueId` (`int`)
  - `date` (`DateTime`, `yyyy-MM-dd`)
  - `startHour` (`int`, `5..21`)
  - `durationHours` (`int`, `1..4`)
- **Response (`200 OK`, JSON)**:
```json
{
  "totalPrice": 160000,
  "ruleDescription": "Áp dụng khung giờ 17:00 - 21:00 (Cuối tuần): 80,000 đ/giờ",
  "suggestedPassPrice": 120000,
  "suggestedFloorPrice": 80000,
  "canFlashPass": true,
  "boundaryMessage": "Hợp lệ để giao dịch."
}
```

### `POST /CourtOwner/QuickCounterBooking`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]`, `[ValidateAntiForgeryToken]` + venue ownership check
- **Form Fields**: `VenueId`, `CourtNumber`, `BookingDate`, `StartHour`, `DurationHours`, `CustomerName` (defaults to `"Khách vãng lai"`), `CustomerPhone` (optional, defaults to `"0900000000"`)
- **Validation**:
  - Checks every requested hour `StartHour .. StartHour + DurationHours - 1` for overlap against `Bookings` (`CONFIRMED`) and `SlotListings` (`Status != CANCELLED`).
  - Auto-calculates `TotalPrice` via `CourtScheduleService.ResolveSlotPriceAsync`.
- **Response**: Redirects to `CourtOwner/Index?venueId={VenueId}&date={yyyy-MM-dd}&activeHour={StartHour}` with `TempData["SuccessMessage"]` or `TempData["ErrorMessage"]`.

### `POST /CourtOwner/FlashPassEmptySlot`
- **Auth**: `[Authorize(Roles = "Admin,CourtOwner")]`, `[ValidateAntiForgeryToken]` + venue ownership check
- **Form Fields**: `VenueId`, `CourtNumber`, `BookingDate`, `StartHour`, `DurationHours` (default `1`), `DiscountedPrice`, `FloorPrice`
- **Validation**:
  - Validates `DynamicPricingAndBoundaryService.ValidateCutoffBoundary(slotStartTime, DateTime.Now)` (`>= 30` min before Giờ G).
  - Validates no overlapping `CONFIRMED` `Booking` or active `SlotListing` (`Status != CANCELLED`).
  - Validates `0 < FloorPrice <= DiscountedPrice`.
- **Persistence**:
  - Creates `SlotListing` (`BookingId = null`, `SellerUserId = venue.VenueName`, `Status = SlotStatus.LISTED`, `CheckInQrToken = "PS-" + ...`, `OriginalPrice` from `VenuePricingRules`, `CurrentAskedPrice = DiscountedPrice`, `FloorPrice = FloorPrice`, `IsDynamicPricingEnabled = true`).
  - Catches `DbUpdateConcurrencyException`.
- **Response**: Redirects to `CourtOwner/Index?venueId={VenueId}&date={yyyy-MM-dd}&activeHour={StartHour}` with `TempData["SuccessMessage"]` or `TempData["ErrorMessage"]`.
