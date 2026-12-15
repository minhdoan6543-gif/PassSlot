# UI Contracts: Venue & Pricing Rules Management

**Branch**: `002-manage-venues-pricing` | **Date**: 2026-11-24 | **Spec**: [spec.md](../spec.md)

This document specifies the UI routes, actions, forms, and responses for Tab 5: Quản lý Sân & Bảng giá.

---

## 1. Updated Top Navigation Bar Contract

The master layout (`Views/Shared/_Layout.cshtml`) includes the 5th tab:

```html
<li class="nav-item">
    <a class="nav-link px-3 py-2 rounded d-flex align-items-center gap-2 @(ViewContext.RouteData.Values["action"]?.ToString() == "Venues" || ViewContext.RouteData.Values["action"]?.ToString() == "EditVenue" || ViewContext.RouteData.Values["action"]?.ToString() == "CreateVenue" ? "active bg-primary text-white shadow-sm" : "text-dark")"
       asp-controller="CourtOwner" asp-action="Venues">
        <i class="bi bi-gear-wide-connected"></i>
        <span>5. Quản lý Sân & Bảng giá</span>
    </a>
</li>
```

---

## 2. Actions & Views

### 2.1 Venues List View
- **Route**: `GET /CourtOwner/Venues`
- **Controller**: `CourtOwnerController.Venues()`
- **View Model**: `List<VenueItemViewModel>`
- **UI Elements**:
  - Summary header showing total facilities managed in Thái Nguyên.
  - Button `+ Thêm cơ sở sân mới` linking to `/CourtOwner/CreateVenue`.
  - Responsive table of venues:
    - Cụm sân (Name, Address)
    - Quản lý / SĐT
    - Số sân con thi đấu (`TotalUnits`)
    - Số khung giờ định giá (`PricingRulesCount`)
    - Nút thao tác: `Cấu hình & Bảng giá` (links to `EditVenue?id={venueId}`) và `Xem Ma trận Lịch` (links to `Index?venueId={venueId}`).

### 2.2 Create Venue View
- **Route**: `GET /CourtOwner/CreateVenue`, `POST /CourtOwner/CreateVenue`
- **Fields**: `VenueName`, `Address`, `ContactPhone`, `ManagerName`, `TotalUnits`, `PromoNotes`.
- **Validation**: Name required, Phone required regex, TotalUnits >= 1.
- **Success Outcome**: Redirects to `EditVenue?id={newId}` with success alert to immediately configure pricing rules.

### 2.3 Edit Venue & Manage Pricing Rules View
- **Route**: `GET /CourtOwner/EditVenue?id={id}`, `POST /CourtOwner/EditVenue`
- **Form 1 (Venue Info)**: Updates Name, Address, Phone, Manager, TotalUnits, PromoNotes.
- **Section 2 (Bảng giá theo khung giờ - VenuePricingRules)**:
  - Table of active rules: Khung giờ (05:00-11:00, 17:00-20:00), Áp dụng (Ngày thường / Cuối tuần / Tất cả), Loại suất (Vãng lai / Cố định / Đánh ghép), Giá VNĐ/giờ, Thao tác (Xóa).
  - Quick-add rule inline form / modal:
    - `POST /CourtOwner/AddPricingRule`: `VenueId`, `StartTime`, `EndTime`, `DayType`, `SlotType`, `PricePerHour`.
    - `POST /CourtOwner/DeletePricingRule`: `RuleId`, `VenueId`.

### 2.4 Auto-Pricing Integration on Counter Booking
- **Route**: `GET /CourtOwner/CounterBooking?venueId={v}&courtNumber={c}&date={d}&startHour={h}`
- **Behavior**:
  - Tra cứu `CourtScheduleService.ResolveSlotPrice(venueId, date, startTime, endTime, CourtSlotType.Casual)`.
  - Tự động điền giá vào `model.TotalPrice`.
  - Hiển thị badge: `"Đã tự động áp giá theo khung giờ ... từ Bảng giá sân"`.
