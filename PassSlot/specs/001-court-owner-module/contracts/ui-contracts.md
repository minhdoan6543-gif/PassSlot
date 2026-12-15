# UI Contracts: Court Owner Module

**Branch**: `001-court-owner-module` | **Date**: 2026-11-24 | **Spec**: [spec.md](../spec.md)

This document defines the UI routing, page contracts, view models, form submissions, and user interactions for the Court Owner (Chủ Sân) portal.

---

## 1. Top Navigation Bar Contract

The master layout (`Views/Shared/_Layout.cshtml`) provides a prominent, light modern navigation bar with active state highlights:

```html
<nav class="navbar navbar-expand-lg navbar-light bg-white border-bottom shadow-sm">
  <div class="container-fluid">
    <a class="navbar-brand fw-bold text-primary" asp-controller="CourtOwner" asp-action="Index">
      <i class="bi bi-calendar3"></i> PassSlot <span class="badge bg-primary-subtle text-primary border border-primary-subtle fs-6">Chủ Sân</span>
    </a>
    <div class="navbar-nav me-auto">
      <a class="nav-link px-3" asp-controller="CourtOwner" asp-action="Index">
        <i class="bi bi-grid-3x3-gap-fill me-1"></i> 1. Ma trận Lịch sân
      </a>
      <a class="nav-link px-3" asp-controller="CourtOwner" asp-action="CounterBooking">
        <i class="bi bi-plus-circle me-1"></i> 2. Đặt sân tại quầy
      </a>
      <a class="nav-link px-3" asp-controller="CourtOwner" asp-action="Market">
        <i class="bi bi-shop me-1"></i> 3. Sàn PassSlot
      </a>
      <a class="nav-link px-3" asp-controller="CourtOwner" asp-action="CheckIn">
        <i class="bi bi-qr-code-scan me-1"></i> 4. Quầy Check-in QR
      </a>
    </div>
  </div>
</nav>
```

---

## 2. Page & Action Contracts

### 2.1 Tab 1: Ma trận Lịch sân (Court Schedule Matrix)

- **Route**: `GET /CourtOwner` or `GET /CourtOwner/Index`
- **Query Parameters**:
  - `venueId` (int, optional): Selected venue ID (defaults to 1st venue in Thái Nguyên).
  - `date` (DateTime, optional): Selected date (defaults to `DateTime.Today`).
- **View Model**: `CourtScheduleMatrixViewModel`
- **UI Elements**:
  - **Venue & Date Filter Bar**: Dropdown to select from the 10 Thái Nguyên badminton venues; date picker with "Hôm nay", "Ngày mai" quick buttons.
  - **Status Legend**:
    - 🟩 **Ô trống**: `#f8f9fa` (Click để đặt nhanh tại quầy).
    - 🟨 **Đã đặt**: `#fff3cd` (Khách quầy/hotline - có nút chuyển Pass).
    - 🟦 **Đang rao Pass**: `#cfe2ff` (Hiển thị giá giảm bậc thang theo thời gian thực).
    - 🟩 **Đã ký quỹ Escrow**: `#d1e7dd` (Đã thanh toán, chờ khách tới quét QR).
    - ⬜ **Đã vào sân**: `#e2e3e5` (Check-in thành công).
  - **Interactive Matrix Grid**:
    - Rows: Danh sách sân (Sân 1, Sân 2, Sân 3...).
    - Columns: 17 khung giờ trong ngày (05:00 - 06:00, ..., 21:00 - 22:00).
    - Each cell provides direct click triggers:
      - Clicking an **Ô trống**: Navigates to `/CourtOwner/CounterBooking?venueId=X&court=Y&date=Z&hour=H`.
      - Clicking a **Đã đặt**: Displays popover/modal with customer phone and "Chuyển sang PassSlot" button (disabled if < 30 mins).
      - Clicking **Đã ký quỹ**: Navigates directly to QR Check-in with prefilled token or verification trigger.

---

### 2.2 Tab 2: Đặt sân tại quầy (Instant Counter Booking)

- **Route**: `GET /CourtOwner/CounterBooking`
- **Query Parameters**:
  - `venueId` (int, optional)
  - `courtNumber` (string, optional)
  - `date` (DateTime, optional)
  - `startHour` (int, optional, 5-21)
- **Form Submission**: `POST /CourtOwner/CounterBooking`
- **Request Body (Form)**:
  - `VenueId` (int, required)
  - `CourtNumber` (string, required)
  - `BookingDate` (DateTime, required)
  - `StartTime` (TimeSpan, required)
  - `EndTime` (TimeSpan, required)
  - `CustomerName` (string, required, e.g. "Nguyễn Văn A")
  - `CustomerPhone` (string, required, e.g. "0912345678")
  - `TotalPrice` (decimal, required, e.g. 100,000 VND)
  - `RowVersion` (hidden byte[], for concurrency protection)
  - `__RequestVerificationToken` (anti-forgery token)
- **Validation Rules**:
  - `CustomerName` and `CustomerPhone` cannot be empty.
  - `EndTime` must be strictly greater than `StartTime`.
  - Overlap check: No overlapping confirmed booking on the same venue/court/time.
  - Optimistic concurrency: If another user booked concurrently, returns HTTP 409 Conflict message: *"Sân vừa có người khác đặt trong cùng khung giờ. Vui lòng chọn giờ khác."*
- **Success Outcome**: Redirects to `/CourtOwner/Index?venueId={VenueId}&date={Date}` with success alert.

---

### 2.3 Tab 3: Sàn PassSlot & Chuyển nhượng Khẩn cấp (Resale Market)

- **Route**: `GET /CourtOwner/Market`
- **Query Parameters**:
  - `venueId` (int, optional)
- **View Model**: `PassSlotMarketViewModel`
- **Listing Action (Emergency Transfer)**:
  - **Route**: `POST /CourtOwner/TransferToPassSlot`
  - **Request Body (Form)**:
    - `BookingId` (int, required)
    - `RowVersion` (hidden byte[], required)
  - **Processing & Boundary Gate**:
    - Retrieves `Booking` by `BookingId`.
    - Evaluates: `_pricingService.ValidateCutoffBoundary(bookingDate + startTime, DateTime.Now)`.
    - **Failure (< 30 mins)**: Redirects with error: *"Vi phạm điều kiện biên: Còn {X} phút (< 30 phút tối thiểu trước giờ G). Không thể chuyển sang sàn PassSlot."*
    - **Success (>= 30 mins)**: Creates `SlotListing` with ladder pricing enabled, generates `CheckInQrToken`, updates `Booking.BookingStatus = "PASSED"`.
- **Market Table View**:
  - Displays all active `SlotListings` with:
    - Sân & Venue
    - Giờ thi đấu (Start - End)
    - Thời gian còn lại tới giờ G (Countdown badges: >2h, 1-2h, 45-60m, 30-45m)
    - Giá niêm yết ban đầu vs. Giá động hiện tại (`CalculateLivePrice()`) vs. Giá sàn
    - Trạng thái (`LISTED`, `LOCKED`, `ESCROW_PAID`)
    - Nút thao tác (Giữ chỗ test, Chi tiết mã QR).

---

### 2.4 Tab 4: Quầy Check-in QR (QR Verification & Disbursement)

- **Route**: `GET /CourtOwner/CheckIn`
- **Form Submission**: `POST /CourtOwner/CheckIn`
- **Request Body (Form)**:
  - `QrToken` (string, required, e.g. `"PS-A1B2C3D4"`)
  - `__RequestVerificationToken`
- **View Model**: `QrCheckInViewModel`
- **Verification Workflow**:
  - Searches `SlotListings` where `CheckInQrToken == QrToken`.
  - **If Token Not Found**:
    - Returns error card: *"Mã QR không tồn tại trên hệ thống PassSlot."*
  - **If Status == CHECKED_IN or COMPLETED**:
    - Returns warning card: *"Mã QR này đã được check-in vào lúc {timestamp}. Không thể check-in lại."*
  - **If Status != ESCROW_PAID** (e.g. `LISTED` or `LOCKED`):
    - Returns danger card: *"Suất nhượng chưa được người mua thanh toán vào ví ký quỹ Escrow (Trạng thái: {Status}). Khách chưa được phép vào sân!"*
  - **If Status == ESCROW_PAID**:
    - Updates `SlotListing.Status = SlotStatus.CHECKED_IN`.
    - Records check-in timestamp.
    - Simulates Escrow payout disbursement to venue owner wallet.
    - Returns success card:
      - Sân: {VenueName} - {CourtNumber}
      - Khung giờ: {SlotStartTime:HH:mm} - {SlotEndTime:HH:mm}
      - Khách mua: {BuyerUserId}
      - Số tiền giải ngân ký quỹ: {CurrentAskedPrice:N0} VNĐ (Đã chuyển ví chủ sân)
      - Trạng thái: ✅ ĐÃ CHECK-IN THÀNH CÔNG.
