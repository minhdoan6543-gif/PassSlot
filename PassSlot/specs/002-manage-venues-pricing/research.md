# Research Findings: Venue & Pricing Rules Management

**Branch**: `002-manage-venues-pricing` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

This document resolves the technical decisions, data modeling, pricing resolution algorithms, and UI integration patterns for the Venue & Pricing Rules Management module.

---

## 1. Entity Modeling for `VenuePricingRule`

### Decision
Introduce a new EF Core entity `VenuePricingRule` in `Models/VenuePricingRule.cs`:
```csharp
public enum ApplicableDayType
{
    All = 0,       // Tất cả các ngày
    Weekdays = 1,  // Ngày thường (Thứ 2 - Thứ 6)
    Weekends = 2   // Cuối tuần (Thứ 7 - Chủ Nhật)
}

public enum CourtSlotType
{
    Casual = 0,    // Vãng lai / Khách lẻ
    Fixed = 1,     // Cố định / Khách quen
    Social = 2     // Đánh ghép / Giao lưu
}

public class VenuePricingRule
{
    [Key]
    public int RuleId { get; set; }
    public int VenueId { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public ApplicableDayType DayType { get; set; } = ApplicableDayType.All;
    public CourtSlotType SlotType { get; set; } = CourtSlotType.Casual;
    [Column(TypeName = "decimal(18,0)")]
    public decimal PricePerHour { get; set; }
    public bool IsActive { get; set; } = true;
    public Venue? Venue { get; set; }
}
```

### Rationale
Storing pricing rules as distinct records per venue allows court owners to establish granular pricing policies for morning off-peak, evening prime time, and weekend surges. Using enums for `DayType` and `SlotType` ensures type safety and clean querying.

### Alternatives Considered
- *JSON string field in `Venue.PricingSummary`*: Rejected because querying and validating structured time overlaps and price lookups in SQL Server / EF Core is inefficient and error-prone with JSON text.

---

## 2. Dynamic Schedule Matrix Rows from `TotalUnits`

### Decision
Update `CourtScheduleService.GetScheduleMatrixAsync()` to dynamically compute court labels strictly based on `targetVenue.TotalUnits`:
```csharp
int courtCount = Math.Max(targetVenue.TotalUnits, 1);
var courts = Enumerable.Range(1, courtCount).Select(i => $"Sân số {i}").ToList();
```
If an existing booking exists on a court beyond `TotalUnits` (e.g. if reduced from 6 to 4), include that court to prevent hiding confirmed bookings.

### Rationale
Provides instant reactivity: when an owner changes `TotalUnits` from 4 to 6 in the venue settings, the Schedule Matrix immediately renders 6 court rows without manual caching or restarting.

---

## 3. Auto-Pricing Resolution Algorithm

### Decision
Implement a pricing resolution method `ResolveSlotPrice(int venueId, DateTime date, TimeSpan startTime, TimeSpan endTime, CourtSlotType slotType = CourtSlotType.Casual)` in `DynamicPricingAndBoundaryService` or `CourtScheduleService`:

1. Identify day category from `date.DayOfWeek`:
   - Saturday or Sunday $\rightarrow$ `ApplicableDayType.Weekends`
   - Monday through Friday $\rightarrow$ `ApplicableDayType.Weekdays`
2. Query active pricing rules for the venue:
   ```csharp
   var rules = await _db.VenuePricingRules
       .Where(r => r.VenueId == venueId && r.IsActive)
       .ToListAsync();
   ```
3. Filter rules matching the day and time interval:
   - Day matching: `r.DayType == currentDay || r.DayType == ApplicableDayType.All`
   - Time matching: `r.StartTime <= startTime && r.EndTime >= endTime`
   - Slot matching: `r.SlotType == slotType`
4. Precedence rules:
   - Specific day (`Weekdays` or `Weekends`) takes precedence over `All`.
   - If a rule matches, return `PricePerHour * durationInHours`.
   - Fallback: If no rule matches, return a default calculated from the venue's base pricing (e.g. 80,000 VND/hour).

### Rationale
Automates counter booking intake. When an owner clicks an empty cell at 18:00 on a Saturday, the form opens with 120,000 VND prefilled instead of generic default.

---

## 4. UI / Navigation Architecture

### Decision
Add tab **"5. Quản lý Sân & Bảng giá"** to `_Layout.cshtml` with route `/CourtOwner/Venues`.
Sub-pages:
- `/CourtOwner/Venues`: List of venues with unit count, active rules count, and action buttons.
- `/CourtOwner/CreateVenue`: Form to add a new venue.
- `/CourtOwner/EditVenue?id={venueId}`: Comprehensive venue profile editor + nested list of `VenuePricingRules` with Add/Edit/Delete modals or inline forms.
