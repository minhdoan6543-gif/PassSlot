# Data Model: Court Owner Module

**Branch**: `001-court-owner-module` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

This document specifies the database entities, relationships, validation constraints, state machines, and view models for the Court Owner module.

---

## 1. Entity-Relationship Diagram

```mermaid
erDiagram
    VENUE ||--o{ BOOKING : hosts
    VENUE ||--o{ SLOT_LISTING : contains
    BOOKING ||--o| SLOT_LISTING : "transfers to"

    VENUE {
        int VenueId PK
        int CategoryId
        string VenueName
        string ManagerName
        string ContactPhone
        string Address
        int TotalUnits
        string PricingSummary
        string PromoNotes
        bool IsVerifiedPartner
    }

    BOOKING {
        int BookingId PK
        int VenueId FK
        string CustomerName
        string CustomerPhone
        string CourtNumber
        DateTime BookingDate
        TimeSpan StartTime
        TimeSpan EndTime
        decimal TotalPrice
        string BookingStatus
        int SlotListingId FK "Nullable"
        DateTime CreatedAt
        byte[] RowVersion "Timestamp/Concurrency"
    }

    SLOT_LISTING {
        int ListingId PK
        int VenueId FK
        int BookingId FK "Nullable"
        string SellerUserId
        string BuyerUserId "Nullable"
        string CourtNumber
        DateTime SlotStartTime
        DateTime SlotEndTime
        decimal OriginalPrice
        decimal FloorPrice
        decimal CurrentAskedPrice
        bool IsDynamicPricingEnabled
        string Status "Enum"
        DateTime LockExpiresAt "Nullable"
        string CheckInQrToken "Nullable"
        byte[] RowVersion "Timestamp/Concurrency"
    }
```

---

## 2. Entity Specifications

### 2.1 Venue (`Models/Venue.cs`)
Represents a badminton facility in Thái Nguyên.

| Property | Type | Nullable | Description / Validation |
|----------|------|----------|--------------------------|
| `VenueId` | `int` | No | Primary Key, Auto-increment |
| `CategoryId` | `int` | No | Sports category (1 = Badminton) |
| `VenueName` | `string` | No | Name of the venue (max 200 chars) |
| `ManagerName` | `string` | Yes | Name of venue owner / manager |
| `ContactPhone` | `string` | No | Phone number (10-11 digits) |
| `Address` | `string` | No | Full street address in Thái Nguyên |
| `TotalUnits` | `int` | No | Number of court units (e.g. 2, 4, 6 courts) |
| `PricingSummary` | `string` | Yes | Descriptive pricing text (e.g. "60k - 120k/h") |
| `PromoNotes` | `string` | Yes | Promotion notes |
| `IsVerifiedPartner` | `bool` | No | Verification status on PassSlot |

### 2.2 Booking (`Models/Booking.cs`)
Represents an offline or direct reservation made at the counter or via hotline.

| Property | Type | Nullable | Description / Validation |
|----------|------|----------|--------------------------|
| `BookingId` | `int` | No | Primary Key, Auto-increment |
| `VenueId` | `int` | No | Foreign Key to `Venue` |
| `CustomerName` | `string` | No | Full name of walk-in/hotline customer |
| `CustomerPhone` | `string` | No | Contact phone number (Validation: Phone regex) |
| `CourtNumber` | `string` | No | Court identifier (e.g. "Sân số 1", "Sân số 2") |
| `BookingDate` | `DateTime` | No | Date of match (`[DataType(DataType.Date)]`) |
| `StartTime` | `TimeSpan` | No | Start time (e.g. `18:00:00`) |
| `EndTime` | `TimeSpan` | No | End time (`EndTime > StartTime`) |
| `TotalPrice` | `decimal` | No | Total amount in VND (`decimal(18,0)`) |
| `BookingStatus` | `string` | No | `CONFIRMED`, `CANCELLED`, `PASSED` |
| `SlotListingId` | `int?` | Yes | Linked `SlotListing` when transferred to PassSlot |
| `CreatedAt` | `DateTime` | No | Creation timestamp (default `DateTime.Now`) |
| `RowVersion` | `byte[]` | No | `[Timestamp]` Optimistic concurrency token |

### 2.3 SlotListing (`Models/SlotListing.cs`)
Represents a slot placed on the PassSlot resale / liquidity exchange.

| Property | Type | Nullable | Description / Validation |
|----------|------|----------|--------------------------|
| `ListingId` | `int` | No | Primary Key, Auto-increment |
| `VenueId` | `int` | No | Foreign Key to `Venue` |
| `BookingId` | `int?` | Yes | Original offline booking if transferred |
| `SellerUserId` | `string` | No | ID or name of the seller |
| `BuyerUserId` | `string` | Yes | ID or name of the buyer who locked/paid |
| `CourtNumber` | `string` | No | Court identifier |
| `SlotStartTime` | `DateTime` | No | Combined Date + StartTime |
| `SlotEndTime` | `DateTime` | No | Combined Date + EndTime |
| `OriginalPrice` | `decimal` | No | Base standard court fee (`decimal(18,0)`) |
| `FloorPrice` | `decimal` | No | Minimum acceptable resale price (`decimal(18,0)`) |
| `CurrentAskedPrice`| `decimal` | No | Initial asking price (`decimal(18,0)`) |
| `IsDynamicPricingEnabled` | `bool`| No | If true, price decays based on ladder formula |
| `Status` | `SlotStatus`| No | Enum mapped to VARCHAR(30) in database |
| `LockExpiresAt` | `DateTime?`| Yes | Lock expiration timestamp (5 mins from lock) |
| `CheckInQrToken` | `string?` | Yes | Unique check-in token (e.g. `"PS-A1B2C3D4"`) |
| `RowVersion` | `byte[]` | No | `[Timestamp]` Optimistic concurrency token |

---

## 3. State Machines & Status Transitions

### 3.1 SlotListing Status Lifecycle

```mermaid
stateDiagram-v2
    [*] --> LISTED : Transfer from Booking / Owner List (>= 30 mins before G)
    LISTED --> LOCKED : Buyer locks slot (5-min countdown)
    LOCKED --> LISTED : 5-min timeout expired without payment
    LOCKED --> ESCROW_PAID : Buyer completes payment to Escrow
    ESCROW_PAID --> CHECKED_IN : Court Owner scans QR token at counter
    CHECKED_IN --> COMPLETED : Escrow funds disbursed to seller
    LISTED --> CANCELLED : Seller cancels listing (>= 30 mins before G)
    LOCKED --> DISPUTED : Payment/Slot dispute raised
```

### 3.2 Booking Status Lifecycle

```mermaid
stateDiagram-v2
    [*] --> CONFIRMED : Counter booking created (Instant Booking)
    CONFIRMED --> PASSED : Transferred to PassSlot resale market (>= 30m before G)
    CONFIRMED --> CANCELLED : Customer cancelled directly
    PASSED --> CONFIRMED : Reverted if listing cancelled
```

---

## 4. Concurrency & Integrity Invariants

1. **Optimistic Concurrency**:
   - Any update to `Booking` or `SlotListing` validates that the client's submitted `RowVersion` matches the current database record.
   - If mismatch occurs: EF Core throws `DbUpdateConcurrencyException`, translated to HTTP 409 Conflict.
2. **Overlap Integrity**:
   - For any new `Booking` or `SlotListing`, no other confirmed booking or active listing may overlap on the same `VenueId`, `CourtNumber`, and time range.
3. **Boundary Value Invariant ("Giờ G" Rule)**:
   - A `Booking` CANNOT be transferred to `SlotListing` if `SlotStartTime - DateTime.Now < 30 minutes`.
   - A `SlotListing` CANNOT be locked if `SlotStartTime - DateTime.Now < 30 minutes`.
4. **Pricing Invariants**:
   - `FloorPrice <= CurrentAskedPrice <= OriginalPrice`.
   - `FloorPrice >= 0`.
5. **QR Check-In Invariant**:
   - Check-in is ONLY permitted if `Status == SlotStatus.ESCROW_PAID`.
   - Once checked in, status transitions to `CHECKED_IN`, preventing double check-in.

---

## 5. View Models (Data Transfer Objects)

### 5.1 `CourtScheduleMatrixViewModel`
Used to render the visual schedule matrix tab.
```csharp
public class CourtScheduleMatrixViewModel
{
    public int SelectedVenueId { get; set; }
    public DateTime SelectedDate { get; set; }
    public List<Venue> AvailableVenues { get; set; } = new();
    public List<string> Courts { get; set; } = new();
    public List<int> OperatingHours { get; set; } = new(); // 5 to 21 (representing 5:00-6:00 to 21:00-22:00)
    public Dictionary<string, SlotCellViewModel> Cells { get; set; } = new(); // Key: "{CourtNumber}_{Hour}"
}
```

### 5.2 `SlotCellViewModel`
Represents a single cell in the matrix.
```csharp
public enum MatrixCellStatus
{
    Empty,       // Ô trống
    Booked,      // Đã đặt tại quầy
    Listed,      // Đang rao Pass (LISTED / LOCKED)
    EscrowPaid,  // Đã ký quỹ, chờ khách tới
    CheckedIn    // Đã check-in vào sân
}

public class SlotCellViewModel
{
    public string CourtNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int Hour { get; set; }
    public MatrixCellStatus Status { get; set; } = MatrixCellStatus.Empty;
    public int? BookingId { get; set; }
    public int? ListingId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public decimal DisplayPrice { get; set; }
    public string? CheckInQrToken { get; set; }
    public bool CanTransferToPassSlot { get; set; }
    public double MinutesToStart { get; set; }
}
```

### 5.3 `QrCheckInViewModel`
Used for the QR Check-in Counter.
```csharp
public class QrCheckInViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập hoặc quét mã QR.")]
    public string? QrToken { get; set; }

    public bool HasResult { get; set; }
    public bool IsSuccess { get; set; }
    public string? Message { get; set; }
    public int? ListingId { get; set; }
    public string? VenueName { get; set; }
    public string? CourtNumber { get; set; }
    public DateTime? SlotStartTime { get; set; }
    public DateTime? SlotEndTime { get; set; }
    public string? BuyerName { get; set; }
    public decimal DisbursedAmount { get; set; }
    public DateTime? CheckedInAt { get; set; }
}
```
