# Feature Specification: Court Owner Module

**Feature Branch**: `[001-court-owner-module]`

**Created**: 2026-11-19

**Status**: Draft

**Input**: User description: "Xây dựng phân hệ dành cho Chủ Sân (Court Owner First) trên PassSlot sử dụng dữ liệu 10 sân cầu lông Thái Nguyên trong bảng Venues: - UC-01: Chủ sân xem Ma trận Lịch sân trực quan theo khung giờ trong ngày (ô trống, đã đặt, đang rao Pass, đã ký quỹ). - UC-02: Chủ sân bấm vào ô trống để đặt sân nhanh cho khách tại quầy/hotline (chống trùng lịch trên bảng Bookings). - UC-03: Khi khách đặt báo bận đột xuất, chủ sân bấm 1 nút chuyển lịch đặt sang sàn PassSlot (chặn nếu còn dưới 30 phút trước giờ G) với giá giảm bậc thang tự động. - UC-04: Quầy Check-in QR cho chủ sân nhập/quét mã QR của người mua suất Pass để xác nhận khách vào sân và giải ngân ví Escrow. - Giao diện sáng hiện đại, dễ nhìn, có thanh điều hướng rõ ràng giữa Lịch sân Chủ sân, Sàn PassSlot và Quầy QR Check-in."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Visual Schedule Management (Priority: P1)

As a Court Owner, I want to see a visual matrix of all my courts and their status across time slots for the current day, so I can quickly assess availability and manage bookings.

**Why this priority**: Core value proposition for the Court Owner; essential for daily operations.

**Independent Test**: Can be tested by navigating to the "Lịch sân" view and verifying that all 10 courts are displayed with accurate status indicators (Empty, Booked, Listed on PassSlot, Escrow Paid).

**Acceptance Scenarios**:

1. **Given** a court has no bookings for a specific hour, **When** I view the schedule matrix, **Then** the slot for that hour and court MUST be displayed as "Empty" (ô trống).
2. **Given** a court is already booked in the `Bookings` table, **When** I view the schedule matrix, **Then** the slot MUST be displayed as "Booked" (đã đặt).
3. **Given** a booking has been transferred to PassSlot and is active on the market, **When** I view the schedule matrix, **Then** the slot MUST be displayed as "Listed" (đang rao Pass).

---

### User Story 2 - Instant Counter Booking (Priority: P1)

As a Court Owner, I want to book an empty slot immediately for a walk-in or hotline customer, ensuring no double-bookings occur.

**Why this priority**: Essential for handling offline revenue and maintaining schedule accuracy.

**Independent Test**: Can be tested by clicking an "Empty" slot, entering customer details, and confirming the booking appears in the matrix and the `Bookings` table.

**Acceptance Scenarios**:

1. **Given** an empty slot in the matrix, **When** I click the slot and submit customer information, **Then** a new record MUST be created in the `Bookings` table.
2. **Given** two users attempt to book the same slot simultaneously, **When** the first booking is saved, **Then** the second attempt MUST fail with a concurrency error (RowVersion protection).

---

### User Story 3 - Emergency PassSlot Transfer (Priority: P2)

As a Court Owner, when a customer cancels last minute, I want to list their slot on the PassSlot market with a single click to recover revenue, provided it's at least 30 minutes before the start time.

**Why this priority**: Key differentiator for PassSlot; enables liquidity for "stuck" bookings.

**Independent Test**: Can be tested by clicking "Transfer to PassSlot" on a booked slot >= 30 mins before start time and verifying it appears on the public market with dynamic pricing.

**Acceptance Scenarios**:

1. **Given** a booked slot is more than 30 minutes away from starting, **When** I click the "Transfer" button, **Then** the slot MUST be listed on the PassSlot market.
2. **Given** a booked slot is less than 30 minutes from starting, **When** I attempt to transfer it, **Then** the system MUST block the action with a "Boundary Violation" message.

---

### User Story 4 - QR Check-in & Disbursement (Priority: P2)

As a Court Owner, I want to scan or enter a buyer's QR code to verify their purchase and trigger the release of escrow funds.

**Why this priority**: Completes the transaction loop and ensures the owner gets paid.

**Independent Test**: Can be tested by entering a valid `CheckInQrToken` in the QR Counter and verifying the slot status changes to "Checked-In" or "Completed".

**Acceptance Scenarios**:

1. **Given** a buyer has paid for a slot via Escrow, **When** I scan their QR code at the counter, **Then** the system MUST validate the token and update the slot status to allow fund disbursement.

---

### Edge Cases

- **Concurrent Booking**: What happens when a court owner books at the counter at the exact same moment a user locks the slot online? (Handled by RowVersion).
- **Grace Period Expiry**: How does the system handle a transfer that was initiated 31 minutes before G but submitted at 29 minutes? (MUST re-validate at Save).
- **Invalid QR**: How does the system handle an expired or already used QR token? (MUST show clear error).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST display a matrix view for 10 courts (Thái Nguyên venues) with hourly time slots.
- **FR-002**: System MUST distinguish between 4 statuses in the matrix: Empty, Booked (Offline), Listed (PassSlot), and Escrow Paid.
- **FR-003**: System MUST provide an "Instant Booking" form for empty slots requiring Customer Name and Phone.
- **FR-004**: System MUST implement a "Transfer to PassSlot" action for existing bookings.
- **FR-005**: System MUST enforce the 30-minute "Giờ G" boundary rule for all PassSlot transfers.
- **FR-006**: System MUST implement dynamic pricing (ladder reduction) automatically for transferred slots.
- **FR-007**: System MUST provide a QR Check-in interface for token validation.
- **FR-008**: System MUST use `RowVersion` for all state-changing operations on slots/bookings to prevent race conditions.
- **FR-009**: System MUST provide a clear navigation bar between "Schedule", "PassSlot Market", and "QR Check-in".

### Key Entities

- **Venue**: Represents the physical location (e.g., Badminton Court Thái Nguyên).
- **Booking**: Represents a traditional/offline booking (BookingDate, StartTime, EndTime, CustomerInfo).
- **SlotListing**: Represents a slot available on the PassSlot market (includes Status, RowVersion, and Pricing).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Court Owners can view the full daily schedule matrix for 10 courts in under 1 second.
- **SC-002**: Instant counter booking can be completed in under 15 seconds (fewer than 3 clicks + data entry).
- **SC-003**: 100% of PassSlot transfers are blocked if within 30 minutes of start time.
- **SC-004**: System correctly handles 100% of concurrent booking attempts via RowVersion exceptions.

## Assumptions

- **Target Users**: Court Owners (Chủ sân) in Thái Nguyên with basic computer/smartphone literacy.
- **Connectivity**: Owners have stable internet at the court counter.
- **Data**: Initial setup includes 10 specific Badminton Venues in the database.
- **UI Standard**: Design follows Bootstrap 5 "Light Modern" aesthetic as per the Constitution.
