# Quickstart & Validation Guide: Court Owner Module

**Branch**: `001-court-owner-module` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

This quickstart guide details the prerequisites, running commands, and end-to-end verification scenarios to validate all 4 user stories of the Court Owner Module.

---

## 1. Prerequisites & Environment Setup

- **SDK**: .NET 10.0 SDK (`dotnet --version` >= 10.0)
- **Database**: SQL Server 2019 / Express with `PassSlotDB` database
- **Connection String**: Verified in `appsettings.json`:
  ```json
  "DefaultConnection": "Server=LAPTOP-1ADCQU9B\\SQLEXPRESS;Database=PassSlotDB;Trusted_Connection=True;TrustServerCertificate=True;"
  ```
- **Dependencies**: Entity Framework Core SqlServer 10.0.15

---

## 2. Launching the Application

1. Open PowerShell terminal in project root `c:\Users\ADMIN\source\repos\PassSlot\PassSlot`.
2. Build the solution:
   ```powershell
   dotnet build
   ```
3. Run the web server:
   ```powershell
   dotnet run
   ```
4. Access the web interface in your browser:
   `http://localhost:5000/CourtOwner` or `https://localhost:5001/CourtOwner`

---

## 3. End-to-End Validation Scenarios

### Scenario 1: Visual Schedule Matrix Inspection (User Story 1 - P1)
**Goal**: Verify that the daily court schedule matrix displays all 10 Thái Nguyên badminton courts with distinct visual statuses.

1. Navigate to `/CourtOwner` (Tab 1: **Ma trận Lịch sân**).
2. Choose a venue from the dropdown (e.g. *"Sân Cầu Lông Số 1 Thái Nguyên"*).
3. Select today's date or click **"Hôm nay"**.
4. **Expected Result**:
   - The matrix renders a grid with 17 hourly columns (05:00 - 22:00) across courts.
   - Cells display status colors corresponding to [data-model.md](./data-model.md#3-state-machines--status-transitions):
     - Empty slots: Light neutral (`#f8f9fa`) with a clickable "+" button.
     - Booked slots: Light amber (`#fff3cd`) with customer name.
     - Listed slots: Light cyan (`#cfe2ff`) with live dynamic asking price.
     - Escrow paid slots: Light emerald (`#d1e7dd`) indicating readiness for check-in.

---

### Scenario 2: Instant Counter Booking (User Story 2 - P1)
**Goal**: Walk-in or hotline booking directly from the matrix with overlap and concurrency protection.

1. On the matrix view, click any **Ô trống** cell (e.g. Sân 1, 18:00 - 19:00).
2. The browser navigates to `/CourtOwner/CounterBooking` with venue, court, date, and hour prefilled.
3. Enter:
   - **Tên khách hàng**: `Trần Hải Nam`
   - **Số điện thoại**: `0977889900`
   - **Giá tiền**: `100,000` VNĐ
4. Click **"Xác nhận đặt sân"**.
5. **Expected Result**:
   - Booking record is saved in `Bookings` with `BookingStatus = "CONFIRMED"`.
   - Browser redirects back to the Matrix; the slot now displays as **Đã đặt** (amber badge) with "Trần Hải Nam".
   - *Negative Test (Overlap)*: Attempt to submit another booking for the exact same court and time slot. System blocks with validation error: *"Sân đã có người đặt trong khung giờ này."*

---

### Scenario 3: Emergency PassSlot Transfer & 30-Min Boundary Enforcement (User Story 3 - P2)
**Goal**: Test 1-click resale listing and verify the strict 30-minute lead time boundary check.

1. On the matrix or booking list, locate a booked slot:
   - **Case A: Start time > 30 minutes away** (e.g., 2 hours in the future):
     - Click **"Chuyển sang PassSlot"**.
     - Confirm transfer.
     - **Result**: `BookingStatus` becomes `"PASSED"`. A new `SlotListing` is created with status `LISTED`, dynamic ladder pricing enabled, and unique `CheckInQrToken` (e.g. `PS-XXXXXX`). In the matrix, the slot turns blue (**Đang rao Pass**).
   - **Case B: Start time < 30 minutes away** (e.g., starts in 20 minutes):
     - Attempt to click transfer.
     - **Result**: The action is blocked by `DynamicPricingAndBoundaryService.ValidateCutoffBoundary()`. A boundary error alert displays: *"Vi phạm điều kiện biên: Còn ... phút (< 30 phút tối thiểu trước giờ G). Không thể chuyển sang sàn PassSlot."*

---

### Scenario 4: QR Check-In & Escrow Disbursement (User Story 4 - P2)
**Goal**: Verify QR code validation, state transition, and disbursement trigger.

1. Navigate to `/CourtOwner/CheckIn` (Tab 4: **Quầy Check-in QR**).
2. Enter the token of an `ESCROW_PAID` slot: `PS-TEST1234` (or scan via webcam).
3. Click **"Xác nhận Check-in"**.
4. **Expected Result**:
   - Status changes from `ESCROW_PAID` to `CHECKED_IN`.
   - Escrow funds are simulated as released to venue owner.
   - Screen displays success banner with customer name, court number, match time, and payout amount.
   - Matrix cell updates to **Đã vào sân** (`#e2e3e5`).
   - *Negative Test*: Submitting the same token a second time displays warning: *"Mã QR này đã được check-in lúc {timestamp}!"*

---

## 4. Verification Checklist

| Scenario | Tested Feature | Expected Outcome |
|----------|----------------|------------------|
| S1 | Matrix Display | Load < 1s, accurate 4-color status indicators |
| S2 | Counter Booking | Book in < 15s, overlap blocked, RowVersion present |
| S3 | PassSlot Transfer | Blocked when < 30 mins; creates listed slot when >= 30 mins |
| S4 | QR Check-in | Transitions `ESCROW_PAID` -> `CHECKED_IN`, prevents reuse |
