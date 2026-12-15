# Feature Specification: Venue & Pricing Rules Management (Quản lý Sân & Bảng giá)

**Feature Branch**: `[002-manage-venues-pricing]`

**Created**: 2026-11-24

**Status**: Draft

**Input**: User description: "Bổ sung phân hệ '5. Quản lý Sân & Bảng giá' vào thanh điều hướng của Chủ sân (giữ nguyên giao diện sáng Bootstrap 5 hiện tại): 1. Tự tạo & chỉnh sửa thông tin sân (Venues): Cho phép chủ sân thêm cơ sở mới hoặc sửa Tên sân, Địa chỉ, SĐT, Người quản lý, Số lượng sân thi đấu (TotalUnits) và Ghi chú ưu đãi. Khi đổi TotalUnits, Ma trận Lịch sân tự động cập nhật đúng số hàng sân con tương ứng. 2. Cấu hình giá theo từng mốc thời gian (VenuePricingRules): Trong màn hình chi tiết/chỉnh sửa của mỗi sân, cho phép thêm, sửa, xóa nhiều khung giờ linh hoạt (VD: 05:00-11:00, 17:00-20:00), chọn loại suất (Cố định / Vãng lai / Đánh ghép), áp dụng Ngày thường / Cuối tuần / Tất cả các ngày, và nhập Giá VNĐ. 3. Tự động áp giá khi đặt sân: Khi chủ sân bấm vào một ô giờ trống trên Ma trận Lịch sân để đặt tại quầy, hệ thống tự tra bảng VenuePricingRules theo đúng khung giờ và ngày chơi để điền sẵn Tổng tiền dự kiến."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Venue Creation & Profile Management (Priority: P1)

As a Court Owner, I want to create new venues and update existing venue details (Name, Address, Phone, Manager Name, Total Court Units, Promotion Notes) so that my facility information is always accurate and my schedule matrix reflects the exact number of courts.

**Why this priority**: Foundational functionality for multi-court and multi-venue management. Venue configuration dictates court availability across the entire platform.

**Independent Test**: Can be tested by adding a new venue with 4 courts and updating an existing venue's TotalUnits from 4 to 6, then verifying that the Schedule Matrix immediately renders 6 court rows.

**Acceptance Scenarios**:

1. **Given** a court owner enters valid venue profile information (Venue Name, Address, Contact Phone, Manager, TotalUnits), **When** they submit the form, **Then** the new venue MUST be saved and appear in the venue selector and venue list.
2. **Given** an existing venue with `TotalUnits = 4`, **When** the owner updates `TotalUnits` to `6` and saves, **Then** the Schedule Matrix for that venue MUST render 6 courts (`Sân số 1` through `Sân số 6`).
3. **Given** invalid venue information (e.g. empty name, non-positive TotalUnits, or invalid phone), **When** the owner attempts to save, **Then** the system MUST display field-level validation errors and reject submission.

---

### User Story 2 - Flexible Time-Based Pricing Rules Configuration (Priority: P1)

As a Court Owner, I want to set up custom pricing rules for each venue across flexible time windows (e.g., 05:00-11:00, 17:00-20:00), day categories (Weekdays / Weekends / All Days), and slot types (Fixed / Casual / Social), so that rental prices automatically adapt to peak and off-peak demand.

**Why this priority**: Sports court pricing fluctuates heavily between morning off-peak, afternoon peak, and weekend rush hours. Flexible rules ensure revenue optimization without manual price calculations.

**Independent Test**: Can be tested by navigating to a venue's pricing configuration, creating multiple pricing rules (e.g., Weekday Peak 17:00-20:00 @ 120,000 VND; Weekend All-day @ 140,000 VND), editing one, and deleting another.

**Acceptance Scenarios**:

1. **Given** a selected venue, **When** the owner creates a new pricing rule specifying Start Time, End Time, Day Type (Ngày thường / Cuối tuần / Tất cả), Slot Type (Vãng lai / Cố định / Đánh ghép), and Price, **Then** the rule MUST be saved and displayed in the venue's active pricing rules table.
2. **Given** an existing pricing rule, **When** the owner modifies the hourly rate or time interval, **Then** the updated values MUST be saved and reflected immediately.
3. **Given** an obsolete or incorrect rule, **When** the owner chooses to delete it, **Then** the rule MUST be removed from active pricing evaluations after confirmation.
4. **Given** an invalid time range where `EndTime <= StartTime` or Price is zero/negative, **When** the owner submits, **Then** the system MUST reject the rule with a clear validation message.

---

### User Story 3 - Automatic Pricing Resolution for Counter Booking (Priority: P2)

As a Court Owner or Counter Receptionist, when I click an empty slot on the Schedule Matrix to book for a walk-in or hotline customer, I want the system to automatically look up matching pricing rules for that venue, day, and time slot, and pre-fill the estimated total price.

**Why this priority**: Eliminates mental arithmetic and manual pricing lookup during rapid customer intake at reception, reducing human error and speeding up counter booking to under 10 seconds.

**Independent Test**: Configure an off-peak rule (05:00-11:00 Weekdays = 60,000 VND) and a peak rule (17:00-20:00 Weekdays = 100,000 VND). Click an empty 08:00 slot on a weekday and verify price is pre-filled as 60,000 VND; click an empty 18:00 slot on the same day and verify price is pre-filled as 100,000 VND.

**Acceptance Scenarios**:

1. **Given** a venue has an active pricing rule matching a selected time slot and day of the week, **When** the owner clicks an empty slot in the Schedule Matrix to book at the counter, **Then** the counter booking form MUST open with the Total Price field pre-filled with the calculated rule price.
2. **Given** a time slot that does not match any specific time-window rule, **When** the owner opens counter booking for that slot, **Then** the system MUST fall back to a reasonable venue baseline price.
3. **Given** an automatically calculated pre-filled price, **When** the counter staff needs to offer a custom discount or custom charge, **Then** they MUST be able to manually edit the Total Price field before confirming the booking.

---

### User Story 4 - Seamless 5-Tab Navigation Experience (Priority: P3)

As a Court Owner, I want a dedicated tab "5. Quản lý Sân & Bảng giá" in the top navigation bar with active state highlights and consistent light modern Bootstrap 5 styling, so that I can easily navigate between schedule monitoring, booking, resale, QR check-in, and venue/pricing setup.

**Why this priority**: Unifies the court management workflow into a cohesive 5-pillar operations portal.

**Independent Test**: Navigate across all 5 navigation tabs, confirming correct active state indicators, responsive navbar collapse on mobile/tablet, and consistent light styling.

**Acceptance Scenarios**:

1. **Given** any page in the Court Owner portal, **When** looking at the top navigation bar, **Then** all 5 tabs MUST be displayed in order:
   - `1. Ma trận Lịch sân`
   - `2. Đặt sân tại quầy`
   - `3. Sàn PassSlot`
   - `4. Quầy Check-in QR`
   - `5. Quản lý Sân & Bảng giá`
2. **Given** the owner is on `/CourtOwner/Venues` or `/CourtOwner/EditVenue`, **When** viewing the navigation bar, **Then** tab 5 MUST have active pill styling.

---

### Edge Cases

- **Overlapping Pricing Rules**: What happens if an owner defines two overlapping time ranges for the same day type (e.g. 17:00-20:00 and 18:00-21:00)? The system prioritizes the most specific match (e.g. specific day of week over All Days, and latest updated rule).
- **Reducing TotalUnits with Existing Bookings**: What happens if an owner reduces `TotalUnits` from 6 to 4 while `Sân số 5` already has confirmed bookings on that day? The system warns the owner and keeps existing bookings visible in the matrix with an indicator, preventing data loss.
- **Multi-Hour Booking Across Time Tiers**: How does auto-pricing calculate when a customer books a 2-hour slot spanning two different pricing tiers (e.g. 16:00 to 18:00 where 16:00-17:00 is 70k and 17:00-18:00 is 100k)? The pricing service aggregates each hour's matching price to total 170,000 VND.
- **Special Holidays / Weekend Detection**: The system recognizes Saturday and Sunday as Weekends (`Cuối tuần`), and Monday through Friday as Weekdays (`Ngày thường`).

---

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide a dedicated management interface accessible via tab "5. Quản lý Sân & Bảng giá" in the top navigation bar.
- **FR-002**: System MUST display a comprehensive list of all managed sports venues showing Venue Name, Address, Contact Phone, Manager Name, TotalUnits (number of courts), and the count of configured pricing rules.
- **FR-003**: System MUST provide a form to create a new venue with fields: VenueName, Address, ContactPhone, ManagerName, TotalUnits, and PromoNotes.
- **FR-004**: System MUST provide a form to edit existing venue details.
- **FR-005**: System MUST validate venue input data (Name required, Phone format valid, TotalUnits >= 1).
- **FR-006**: When a venue's `TotalUnits` is modified, the Schedule Matrix MUST automatically render the exact matching number of court units (`Sân số 1` to `Sân số N`) dynamically.
- **FR-007**: System MUST provide an interface within each venue's details/settings to configure time-based pricing rules (`VenuePricingRules`).
- **FR-008**: Each pricing rule MUST capture:
  - Start Time and End Time (flexible hourly time windows, e.g. 05:00 - 11:00, 17:00 - 20:00).
  - Applicable Days: `Ngày thường` (Monday - Friday), `Cuối tuần` (Saturday - Sunday), or `Tất cả các ngày` (All Days).
  - Slot Type / Booking Category: `Cố định` (Fixed / Subscription), `Vãng lai` (Casual / Walk-in), `Đánh ghép` (Social / Mixed).
  - Hourly Price (in VNĐ, positive decimal).
  - Status: Active / Inactive.
- **FR-009**: System MUST allow adding, updating, and deleting pricing rules for any venue.
- **FR-010**: System MUST validate pricing rules so that `EndTime > StartTime` and Price > 0.
- **FR-011**: When a court owner clicks an empty slot in the Schedule Matrix, the system MUST automatically resolve the matching `VenuePricingRule` based on the selected venue, date (day of week), and start/end time, and pre-fill the `TotalPrice` in the Counter Booking form.
- **FR-012**: The Counter Booking form MUST allow the user to manually modify the auto-calculated price before saving.
- **FR-013**: The interface MUST adhere to the light modern Bootstrap 5 styling with clear tables, badges, action buttons, and alert notifications.

### Key Entities

- **Venue**: Represents a physical sports complex/facility. Attributes include `VenueId`, `VenueName`, `Address`, `ContactPhone`, `ManagerName`, `TotalUnits`, `PromoNotes`, `PricingSummary`.
- **VenuePricingRule**: Represents a conditional pricing tier for a venue. Attributes include `RuleId`, `VenueId`, `StartTime`, `EndTime`, `DayType` (All, Weekdays, Weekends), `SlotType` (Casual, Fixed, Social), `PricePerHour`, `IsActive`.
- **Booking**: Represents a reservation, consuming the resolved price from `VenuePricingRule`.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Court owners can create a new venue or add a pricing rule in under 30 seconds.
- **SC-002**: Changes to a venue's `TotalUnits` are reflected on the Schedule Matrix immediately with 0 delay and 0 manual cache clearing required.
- **SC-003**: 100% of counter bookings initiated from matrix clicks automatically pre-fill the correct price according to active pricing rules.
- **SC-004**: Zero double-booking or pricing miscalculations when handling multi-tier time windows.
- **SC-005**: All screens are fully responsive and legible on both desktop screens and 10-inch counter tablets.

---

## Assumptions

- **Target Audience**: Badminton court owners and counter receptionists in Thái Nguyên.
- **Default Currency**: Vietnamese Đồng (VNĐ).
- **Day Categories**: Monday through Friday are treated as Weekdays (`Ngày thường`), Saturday and Sunday are treated as Weekends (`Cuối tuần`).
- **Time Scope**: Venues operate within daily hours from 05:00 to 22:00.
- **Styling**: Bootstrap 5.3 light modern theme matching the existing 4 tabs.
