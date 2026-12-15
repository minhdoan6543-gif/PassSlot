# Data Model: Venue & Pricing Rules Management

**Branch**: `002-manage-venues-pricing` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

This document specifies the database entities, constraints, enums, view models, and validation rules for the Venue & Pricing Rules Management sub-module.

---

## 1. Entity-Relationship Diagram

```mermaid
erDiagram
    VENUE ||--o{ VENUE_PRICING_RULE : "configures"
    VENUE ||--o{ BOOKING : "hosts"
    VENUE ||--o{ SLOT_LISTING : "contains"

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

    VENUE_PRICING_RULE {
        int RuleId PK
        int VenueId FK
        time StartTime
        time EndTime
        int DayType "Enum: All, Weekdays, Weekends"
        int SlotType "Enum: Casual, Fixed, Social"
        decimal PricePerHour
        bool IsActive
    }
```

---

## 2. Entity Specifications

### 2.1 Venue (`Models/Venue.cs`) - Extended

| Field | Type | Nullable | Validation / Constraints |
|---|---|---|---|
| `Venue.VenueId` | `int` | No | Primary Key, Auto-increment |
| `Venue.CategoryId` | `int` | No | Sports category (1 = Badminton) |
| `Venue.VenueName` | `string` | No | Required, max 200 chars |
| `Venue.ManagerName` | `string` | Yes | Manager/Contact person name |
| `Venue.ContactPhone`| `string` | No | Required, Regex `^0\d{9,10}$` |
| `Venue.Address` | `string` | No | Required full address |
| `Venue.TotalUnits` | `int` | No | Required, Range [1, 50], dynamically drives matrix court rows |
| `Venue.PricingSummary`| `string`| Yes | General summary text |
| `Venue.PromoNotes` | `string` | Yes | Promotional notes |
| `Venue.IsVerifiedPartner`| `bool`| No | Default `true` |
| `Venue.PricingRules` | `ICollection<VenuePricingRule>` | Yes | Navigation property |

### 2.2 VenuePricingRule (`Models/VenuePricingRule.cs`) - NEW

| Field | Type | Nullable | Validation / Constraints |
|---|---|---|---|
| `VenuePricingRule.RuleId` | `int` | No | Primary Key, Auto-increment |
| `VenuePricingRule.VenueId` | `int` | No | Foreign Key to `Venue` |
| `VenuePricingRule.StartTime` | `TimeSpan` | No | Start of time window (e.g. `05:00:00`) |
| `VenuePricingRule.EndTime` | `TimeSpan` | No | End of time window (`EndTime > StartTime`) |
| `VenuePricingRule.DayType` | `ApplicableDayType` | No | Enum: `All = 0`, `Weekdays = 1`, `Weekends = 2` |
| `VenuePricingRule.SlotType`| `CourtSlotType` | No | Enum: `Casual = 0`, `Fixed = 1`, `Social = 2` |
| `VenuePricingRule.PricePerHour` | `decimal` | No | Required, Range [10000, 10000000] VNĐ |
| `VenuePricingRule.IsActive` | `bool` | No | Default `true` |

---

## 3. View Models

### 3.1 `VenueItemViewModel`
```csharp
public class VenueItemViewModel
{
    public int VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public int TotalUnits { get; set; }
    public string? PromoNotes { get; set; }
    public int PricingRulesCount { get; set; }
}
```

### 3.2 `VenueEditViewModel`
```csharp
public class VenueEditViewModel
{
    public int VenueId { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tên cụm sân.")]
    public string VenueName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    public string Address { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string ContactPhone { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    [Range(1, 50, ErrorMessage = "Số lượng sân phải từ 1 đến 50 sân.")]
    public int TotalUnits { get; set; } = 4;
    public string? PromoNotes { get; set; }
    public List<VenuePricingRule> PricingRules { get; set; } = new();
}
```

### 3.3 `PricingRuleFormViewModel`
```csharp
public class PricingRuleFormViewModel
{
    public int RuleId { get; set; }
    public int VenueId { get; set; }
    public TimeSpan StartTime { get; set; } = new TimeSpan(17, 0, 0);
    public TimeSpan EndTime { get; set; } = new TimeSpan(20, 0, 0);
    public ApplicableDayType DayType { get; set; } = ApplicableDayType.All;
    public CourtSlotType SlotType { get; set; } = CourtSlotType.Casual;
    [Range(10000, 10000000, ErrorMessage = "Giá tiền từ 10.000 đến 10.000.000 VNĐ/giờ.")]
    public decimal PricePerHour { get; set; } = 100000;
}
```
