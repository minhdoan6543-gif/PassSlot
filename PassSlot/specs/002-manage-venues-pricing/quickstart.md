# Quickstart & Validation Guide: Venue & Pricing Rules Management

**Branch**: `002-manage-venues-pricing` | **Date**: 2026-11-24 | **Spec**: [spec.md](./spec.md)

This document provides step-by-step verification procedures to validate the Venue & Pricing Rules Management module.

---

## 1. Prerequisites & Launch

1. Build project:
   ```powershell
   dotnet build
   ```
2. Run server:
   ```powershell
   dotnet run
   ```
3. Open browser at `http://localhost:5000/CourtOwner/Venues`

---

## 2. Validation Scenarios

### Scenario 1: Create & Edit Venue Profile (User Story 1 - P1)
1. Go to Tab **"5. Quản lý Sân & Bảng giá"** (`/CourtOwner/Venues`).
2. Click **"+ Thêm cụm sân mới"**.
3. Enter:
   - Tên sân: `Sân Cầu Lông Bắc Sơn Sport Center`
   - Địa chỉ: `Phường Hoàng Văn Thụ, TP. Thái Nguyên`
   - Số điện thoại: `0987112233`
   - Số sân thi đấu: `6`
4. Click **"Lưu thông tin"**.
5. Navigate to Tab **"1. Ma trận Lịch sân"** (`/CourtOwner/Index`), select `Sân Cầu Lông Bắc Sơn Sport Center`.
6. **Expected Outcome**:
   - The matrix renders exactly 6 courts (`Sân số 1` through `Sân số 6`).

---

### Scenario 2: Configure Time-Based Pricing Rules (User Story 2 - P1)
1. On `/CourtOwner/Venues`, click **"Cấu hình & Bảng giá"** on any venue.
2. Scroll to **"Bảng giá theo khung giờ"**.
3. Add Rule A:
   - Khung giờ: `05:00` đến `11:00`
   - Áp dụng: `Ngày thường (Thứ 2 - 6)`
   - Loại suất: `Vãng lai`
   - Giá: `60,000` VNĐ/h
4. Add Rule B:
   - Khung giờ: `17:00` đến `20:00`
   - Áp dụng: `Ngày thường (Thứ 2 - 6)`
   - Loại suất: `Vãng lai`
   - Giá: `110,000` VNĐ/h
5. **Expected Outcome**:
   - Both rules appear in the table with correct badges and formatted price.

---

### Scenario 3: Auto-Pricing on Counter Booking (User Story 3 - P2)
1. Navigate to Tab **"1. Ma trận Lịch sân"**.
2. Select a weekday (e.g. Wednesday or current weekday).
3. Click an empty slot at `08:00 - 09:00`:
   - **Expected Outcome**: Counter booking opens with `TotalPrice` automatically set to `60,000` VNĐ.
4. Go back to Matrix, click an empty slot at `18:00 - 19:00`:
   - **Expected Outcome**: Counter booking opens with `TotalPrice` automatically set to `110,000` VNĐ.
5. Manually edit price to `100,000` VNĐ and click **"Xác nhận đặt sân"**:
   - **Expected Outcome**: Booking is saved with `100,000` VNĐ.

---

### Scenario 4: 5-Tab Navigation Bar (User Story 4 - P3)
1. Verify top navbar contains 5 tabs:
   - `1. Ma trận Lịch sân`
   - `2. Đặt sân tại quầy`
   - `3. Sàn PassSlot`
   - `4. Quầy Check-in QR`
   - `5. Quản lý Sân & Bảng giá`
2. Click each tab and verify active state highlight.
