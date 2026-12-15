# API Contracts: Court Owner & Slot Booking

**Branch**: `001-court-owner-module` | **Date**: 2026-11-24 | **Spec**: [spec.md](../spec.md)

This document defines the REST API endpoints supporting high-concurrency booking locks, QR check-in automation, and live dynamic pricing.

---

## 1. Concurrency Error Schema (HTTP 409 Conflict)

Whenever an optimistic concurrency collision occurs (e.g. two users booking or locking the same slot simultaneously via `RowVersion` mismatch):

```json
{
  "error": "CONCURRENCY_CONFLICT",
  "message": "Rất tiếc! Một người chơi hoặc thao tác khác vừa cập nhật dữ liệu này trước vài mili-giây.",
  "timestamp": "2026-11-24T14:40:00.000Z"
}
```

---

## 2. Lock Slot for Purchase (Optimistic Concurrency)

- **Endpoint**: `POST /api/slots/{listingId}/lock`
- **Description**: Locks a listed slot for 5 minutes during buyer checkout. Protected by `RowVersion`.
- **Query / Body Parameters**:
  - `buyerId` (string, required): Identifier of purchasing user.

### Responses

#### 200 OK (Slot Successfully Locked)
```json
{
  "success": true,
  "message": "Giữ chỗ thành công trong 5 phút. Vui lòng thanh toán vào ví Escrow.",
  "listingId": 12,
  "lockedPrice": 75000,
  "lockExpiresAt": "2026-11-24T14:45:00.000Z"
}
```

#### 400 Bad Request (Boundary Violation - Under 30 Mins)
```json
{
  "success": false,
  "error": "BOUNDARY_VIOLATION",
  "message": "Vi phạm điều kiện biên: Còn 22 phút (< 30 phút tối thiểu trước giờ G)."
}
```

#### 409 Conflict (Concurrency Collision or Invalid State)
```json
{
  "error": "CONCURRENCY_CONFLICT",
  "message": "Rất tiếc! Một người chơi khác vừa bấm mua nhanh hơn bạn vài mili-giây."
}
```

---

## 3. QR Check-In & Escrow Disbursement API

- **Endpoint**: `POST /api/courtowner/checkin-qr`
- **Description**: Validates check-in QR token, transitions status from `ESCROW_PAID` to `CHECKED_IN`, and triggers escrow disbursement.
- **Request Body**:
```json
{
  "qrToken": "PS-8F2B1C9D"
}
```

### Responses

#### 200 OK (Check-In Successful & Escrow Disbursed)
```json
{
  "success": true,
  "message": "Xác nhận check-in thành công. Tiền ký quỹ đã được giải ngân về ví chủ sân.",
  "data": {
    "listingId": 15,
    "venueName": "Sân Cầu Lông Tiến Bộ Thái Nguyên",
    "courtNumber": "Sân số 2",
    "slotTime": "18:00 - 19:00 24/11/2026",
    "buyerUserId": "Trần Thị Lan",
    "disbursedAmount": 80000,
    "status": "CHECKED_IN"
  }
}
```

#### 400 Bad Request (Invalid Status / Not Paid)
```json
{
  "success": false,
  "error": "INVALID_STATUS",
  "message": "Suất nhượng này đang ở trạng thái LISTED, chưa được thanh toán ký quỹ Escrow."
}
```

#### 404 Not Found
```json
{
  "success": false,
  "error": "TOKEN_NOT_FOUND",
  "message": "Không tìm thấy mã QR này trên hệ thống PassSlot."
}
```

---

## 4. Live Schedule Matrix Data API

- **Endpoint**: `GET /api/courtowner/matrix?venueId={venueId}&date={yyyy-MM-dd}`
- **Description**: Returns JSON matrix structure for real-time polling or front-end reactivity.
- **Response**:
```json
{
  "venueId": 1,
  "venueName": "CLB Cầu Lông Thái Nguyên",
  "date": "2026-11-24",
  "courts": ["Sân số 1", "Sân số 2", "Sân số 3", "Sân số 4"],
  "operatingHours": [5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21],
  "cells": [
    {
      "courtNumber": "Sân số 1",
      "hour": 18,
      "status": "Booked",
      "customerName": "Đoàn Minh",
      "price": 80000,
      "canTransferToPassSlot": true
    },
    {
      "courtNumber": "Sân số 1",
      "hour": 19,
      "status": "Listed",
      "displayPrice": 65000,
      "canTransferToPassSlot": false
    }
  ]
}
```
