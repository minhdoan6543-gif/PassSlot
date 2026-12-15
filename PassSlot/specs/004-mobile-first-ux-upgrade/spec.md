# Feature Specification: Nâng cấp giao diện và trải nghiệm Mobile-First (Mobile-First UX/UI Upgrade)

**Feature Branch**: `004-mobile-first-ux-upgrade`

**Created**: 2026-12-12

**Status**: Draft

**Input**: User description: "Nâng cấp toàn diện giao diện và trải nghiệm người dùng (Mobile-First UX/UI) cho ứng dụng PassSlot theo phong cách app đặt sân thể thao hiện đại (tông xanh lá đậm #0f766e / #15803d, nền xám sáng #f4f6f8, nút CTA vàng #eab308, bo góc mềm mại, gọn gàng không rườm rà). Giữ nguyên cấu trúc bảng và cột SQL Server PassSlotDB hiện có (Venues, VenuePricingRules, Bookings, SlotListings, Users) để không phát sinh lỗi database. 1. Khung giao diện Mobile-First & Thanh công cụ dưới đáy (Bottom Navigation Bar)... 2. Màn hình Người chơi (Home/Index & Booking) — Đơn giản trong 3 chạm... 3. Màn hình Chủ sân (CourtOwner/Index) — Mở lên thấy ngay sân trống..."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Khung giao diện Mobile-First và Thanh điều hướng dưới đáy theo vai trò (Priority: P1)

Người dùng truy cập PassSlot trên điện thoại không còn gặp tình trạng chữ trên thanh tiêu đề bị đè lên nhau hay phải mở menu hamburger rườm rà. Toàn bộ ứng dụng áp dụng bảng màu thể thao hiện đại (xanh lá đậm `#0f766e` / `#15803d`, nền xám sáng `#f4f6f8`, nút hành động chính màu vàng `#eab308`, thẻ bo góc mềm mại) cùng thanh điều hướng cố định dưới đáy màn hình (`< 768px`) gồm 5 mục với 1 nút tròn nổi bật ở chính giữa, tự động thay đổi đúng chức năng theo vai trò đăng nhập (Người chơi/Khách vs Chủ sân/Quản trị viên).

**Why this priority**: Đây là khung giao diện nền tảng bao trùm toàn bộ ứng dụng; việc sửa lỗi hiển thị mobile và thiết lập thanh điều hướng 1 chạm theo vai trò là điều kiện tiên quyết để mọi màn hình con hoạt động mượt mà trên điện thoại.

**Independent Test**: Mở ứng dụng trên kích thước màn hình điện thoại (`< 768px`) và máy tính (`>= 768px`) dưới 3 trạng thái: Khách chưa đăng nhập, Người chơi (Player), và Chủ sân (CourtOwner) / Quản trị viên (Admin). Kiểm tra tiêu đề không đè chữ, menu hamburger ẩn trên mobile, và thanh điều hướng dưới đáy hiển thị đúng 5 mục theo vai trò.

**Acceptance Scenarios**:

1. **Given** người dùng mở ứng dụng trên màn hình điện thoại (chiều rộng dưới 768px) ở trạng thái Khách hoặc đăng nhập vai trò Người chơi, **When** trang tải hoàn tất, **Then** thanh tiêu đề hiển thị gọn gàng không bị đè chữ, menu hamburger cũ được ẩn đi, và thanh điều hướng cố định dưới đáy hiển thị đúng 5 mục: **Trang chủ**, **Lịch của tôi**, nút tròn nổi bật ở giữa **Săn Pass**, **Đánh ghép**, và **Tài khoản**.
2. **Given** người dùng đăng nhập với vai trò Chủ sân hoặc Quản trị viên trên màn hình điện thoại (chiều rộng dưới 768px), **When** trang tải hoàn tất, **Then** thanh điều hướng cố định dưới đáy tự động hiển thị đúng 5 mục: **Sân trống**, **Sàn Pass**, nút tròn nổi bật ở giữa **Quét QR**, **Doanh thu**, và **Quản lý sân**.
3. **Given** người dùng đang đứng ở một mục bất kỳ trên thanh điều hướng dưới đáy, **When** chạm vào mục khác, **Then** ứng dụng điều hướng tới đúng chức năng tương ứng, làm nổi bật mục đang chọn và nội dung trang không bị thanh điều hướng dưới đáy che khuất ở cuối trang.
4. **Given** người dùng mở ứng dụng trên màn hình máy tính (chiều rộng từ 768px trở lên), **When** trang tải hoàn tất, **Then** thanh điều hướng dưới đáy được ẩn và hệ thống sử dụng bố cục điều hướng phù hợp màn hình lớn với cùng bảng màu và phong cách bo góc hiện đại.

---

### User Story 2 - Màn hình trang chủ Người chơi và Quy trình đặt sân 3 chạm (Priority: P1)

Người chơi mở trang chủ trên điện thoại thấy ngay phần đầu trang màu xanh lá đậm với ảnh đại diện chữ cái đầu, ngày hiện tại, lời chào cá nhân hóa và thanh tìm kiếm màu trắng nổi bật có sẵn nút Quét QR. Nếu có trận sắp chơi hoặc suất Pass đã mua, thẻ "Trận sắp tới" ghim ngay dưới thanh tìm kiếm giúp mở mã QR check-in to rõ hoặc đẩy sang nhượng suất chơi chỉ bằng 1 chạm. Người chơi lọc sân dễ dàng qua hàng icon môn thể thao và 3 chip lọc tiếng Việt rõ nghĩa, xem thẻ sân với số sân trống trực tiếp và đặt sân hoàn chỉnh chỉ trong 3 chạm.

**Why this priority**: Trải nghiệm tìm sân, check-in nhanh và đặt sân 3 chạm là luồng tạo giá trị cốt lõi cho người chơi cuối, quyết định trực tiếp tỷ lệ chuyển đổi đặt sân và sử dụng tính năng PassSlot.

**Independent Test**: Đăng nhập tài khoản Người chơi có sẵn ít nhất 1 lịch đặt sắp tới và một số cơ sở sân có lịch trống và suất Pass. Thực hiện tìm kiếm, lọc theo môn/chip, mở popup QR từ thẻ "Trận sắp tới", và hoàn tất 1 lượt đặt sân mới từ thẻ sân trong đúng 3 chạm chính.

**Acceptance Scenarios**:

1. **Given** Người chơi đã đăng nhập và mở trang chủ, **When** trang tải xong, **Then** phần đầu trang xanh lá đậm hiển thị ảnh đại diện chữ cái đầu tên người dùng, ngày hiện tại, lời chào kèm tên người dùng, và thanh tìm kiếm màu trắng nổi lên trên có biểu tượng Quét QR bên trong.
2. **Given** Người chơi có ít nhất 1 lịch đặt sắp diễn ra hoặc suất Pass đã mua, **When** mở trang chủ, **Then** 1 thẻ **Trận sắp tới** gọn gàng được ghim ngay dưới thanh tìm kiếm kèm 2 nút: **Mở mã QR Check-in** (bấm vào hiện hộp thoại mã QR to rõ dễ quét) và **Bận đột xuất? Pass ngay** (dẫn thẳng tới màn hình đăng bán lại suất chơi đó).
3. **Given** Người chơi không có lịch sắp diễn ra, **When** mở trang chủ, **Then** thẻ **Trận sắp tới** không hiển thị để giữ màn hình gọn gàng.
4. **Given** Người chơi xem danh sách sân trên trang chủ, **When** chạm vào 1 trong 5 biểu tượng môn thể thao (**Cầu lông**, **Pickleball**, **Bóng đá**, **Gym**, **Spa**) hoặc 1 trong 3 chip lọc nhanh (**Có suất Pass rẻ**, **Trống giờ này**, **Đánh ghép**), **Then** danh sách thẻ sân cập nhật tương ứng; mỗi thẻ sân hiển thị nhãn sống **Trống X sân (khung giờ hiện tại)**, tên sân, địa chỉ, mức giá tham khảo lấy từ quy tắc giá của cơ sở, dải nổi bật màu cam nếu cơ sở đang có suất Pass giờ chót giá giảm, và nút **ĐẶT LỊCH** màu vàng.
5. **Given** Người chơi đã đăng nhập và bấm nút **ĐẶT LỊCH** trên một thẻ sân, **When** người chơi (Chạm 1) chọn ngày **Hôm nay** hoặc **Ngày mai**, (Chạm 2) chạm vào một khung giờ còn trống có hiển thị sẵn giá tiền và chọn sân con trống, rồi (Chạm 3) bấm **Xác nhận**, **Then** tên và số điện thoại được điền sẵn từ hồ sơ tài khoản đang đăng nhập và lịch đặt sân được tạo thành công.

---

### User Story 3 - Màn hình Chủ sân tối giản: Mở lên thấy ngay sân trống (Priority: P1)

Chủ sân mở bảng điều khiển trên điện thoại trong giờ cao điểm cần nhìn thấy ngay khung giờ hiện tại đang trống bao nhiêu sân mà không phải cuộn qua các giờ đã qua hay bị rối mắt bởi các khối chú thích dài dòng. Trên mobile, giao diện tự động nhảy vào khung giờ hiện tại, ẩn giờ đã qua (có nút gạt xem lại khi cần), hiển thị dải chọn khung giờ cuộn ngang, dòng tóm tắt ngắn gọn kèm nút lọc "Chỉ xem sân trống" và lưới 3 cột các ô sân vuông lớn dễ bấm bằng ngón cái theo 4 màu trạng thái đồng nhất. Trên máy tính, bảng ma trận tổng quan vẫn được giữ nhưng tinh gọn hơn.

**Why this priority**: Chủ sân là đối tượng vận hành trực tiếp tại quầy bằng điện thoại; việc rút ngắn thời gian quan sát sân trống từ vài thao tác xuống ngay lập tức khi mở màn hình mang lại giá trị vận hành cao nhất.

**Independent Test**: Đăng nhập tài khoản Chủ sân sở hữu 1 cơ sở và tài khoản Chủ sân sở hữu từ 2 cơ sở trở lên, kiểm tra trên cả màn hình điện thoại (`< 768px`) và máy tính (`>= 768px`) các trạng thái sân trống, đã đặt, đang Pass và đã ký quỹ chờ QR.

**Acceptance Scenarios**:

1. **Given** Chủ sân chỉ sở hữu duy nhất 1 cơ sở thể thao, **When** mở màn hình quản lý sân, **Then** hộp chọn thả xuống (dropdown) chọn cơ sở được ẩn đi và chỉ hiển thị gọn tên cơ sở trên thanh tiêu đề; nút "Làm mới dữ liệu" cỡ lớn và khối chú thích 5 dòng dài dòng đều được loại bỏ.
2. **Given** Chủ sân sở hữu từ 2 cơ sở trở lên, **When** mở màn hình quản lý sân, **Then** bộ chọn cơ sở vẫn hiển thị gọn gàng để chuyển đổi giữa các cơ sở.
3. **Given** Chủ sân mở màn hình quản lý sân trên điện thoại (dưới 768px), **When** trang tải xong, **Then** hệ thống tự động chọn khung giờ hiện tại, ẩn các khung giờ đã trôi qua trong ngày (kèm nút gạt cho phép hiện lại nếu cần), hiển thị dải nút khung giờ cuộn ngang, 1 dòng tóm tắt **Khung HH:00: Còn X/Y sân trống** kèm nút lọc **Chỉ xem sân trống**, và lưới 3 cột các ô sân vuông lớn theo đúng 4 màu đồng nhất: **Xanh lá** (Trống), **Vàng** (Đã đặt), **Cam** (Đang Pass), **Xanh dương** (Đã ký quỹ chờ QR).
4. **Given** Chủ sân đang xem lưới 3 cột trên điện thoại, **When** bật nút lọc **Chỉ xem sân trống**, **Then** lưới chỉ hiển thị các ô sân màu xanh lá đang còn trống trong khung giờ đang chọn.
5. **Given** Chủ sân mở màn hình quản lý sân trên máy tính (từ 768px trở lên), **When** trang tải xong, **Then** hệ thống hiển thị bảng ma trận đầy đủ các khung giờ và sân con một cách gọn gàng, sử dụng cùng hệ thống 4 màu trạng thái đồng nhất.

---

### User Story 4 - Đặt sân tại quầy siêu tốc và Xả sân trống giờ chót cho Chủ sân (Priority: P2)

Khi khách vãng lai đến hỏi thuê sân trực tiếp tại quầy hoặc khi gần tới giờ chơi mà sân vẫn còn trống, Chủ sân chỉ cần chạm vào ô sân trống (màu xanh lá) để mở hộp thoại thao tác nhanh. Từ cùng một hộp thoại này, Chủ sân có thể ghi nhận đặt sân tại quầy trong vài giây (tên mặc định "Khách vãng lai", chọn số giờ, tự động tính tổng tiền theo bảng giá khung giờ của sân) hoặc bấm 1 nút "Xả sân trống giờ chót" để đẩy ngay ô sân trống đó lên sàn PassSlot với giá ưu đãi, vẫn tuân thủ chặt chẽ quy định biên thời gian tối thiểu 30 phút trước giờ bắt đầu.

**Why this priority**: Hoàn thiện chuỗi nghiệp vụ doanh thu tức thời cho Chủ sân trên giao diện mới, kết nối trực tiếp lịch sân trống với sàn nhượng suất PassSlot để giảm tỷ lệ sân trống giờ chót.

**Independent Test**: Từ màn hình Chủ sân, chạm vào một ô sân trống cách giờ bắt đầu trên 30 phút và một ô sân trống cách giờ bắt đầu dưới 30 phút. Kiểm tra cả luồng đặt tại quầy (tự tính giá) lẫn luồng xả sân giờ chót (thành công khi `>= 30` phút, từ chối rõ ràng khi `< 30` phút).

**Acceptance Scenarios**:

1. **Given** Chủ sân chạm vào một ô sân trống (màu xanh lá), **When** hộp thoại thao tác nhanh mở ra, **Then** trường tên khách được điền sẵn mặc định **Khách vãng lai**, cho phép chọn số giờ chơi, và hệ thống tự động tra cứu quy tắc giá của cơ sở để hiển thị ngay tổng tiền dự kiến.
2. **Given** Chủ sân đã kiểm tra tên khách, số giờ và tổng tiền trong hộp thoại đặt tại quầy, **When** bấm xác nhận đặt sân, **Then** lịch đặt được lưu thành công, ô sân chuyển sang màu vàng (**Đã đặt**) và số lượng sân trống trong dòng tóm tắt cập nhật giảm tương ứng.
3. **Given** Chủ sân mở hộp thoại của một ô sân trống còn cách giờ bắt đầu từ 30 phút trở lên, **When** Chủ sân nhập/chọn mức giá ưu đãi và bấm nút **Xả sân trống giờ chót**, **Then** ô sân đó được đăng thẳng lên sàn PassSlot với giá ưu đãi và trạng thái ô sân chuyển sang màu cam (**Đang Pass**).
4. **Given** Chủ sân mở hộp thoại của một ô sân trống chỉ còn cách giờ bắt đầu dưới 30 phút (vi phạm biên Giờ G), **When** Chủ sân xem hoặc thử thực hiện **Xả sân trống giờ chót**, **Then** hệ thống ngăn thao tác và hiển thị thông báo rõ ràng rằng suất chơi phải cách giờ bắt đầu tối thiểu 30 phút.
5. **Given** hai người dùng (ví dụ: Chủ sân tại quầy và một Người chơi trực tuyến) cùng thao tác trên cùng một ô sân trống tại cùng thời điểm, **When** người thứ nhất xác nhận thành công trước, **Then** người thứ hai nhận được thông báo lịch sân đã thay đổi và không bị đặt trùng lặp.

---

### Edge Cases

- **Khách chưa đăng nhập trên trang chủ**: Ảnh đại diện chữ cái đầu và lời chào tên người dùng chuyển sang trạng thái khách (ví dụ: biểu tượng người dùng và lời chào chung kèm lối vào đăng nhập); thẻ "Trận sắp tới" được ẩn; khi bấm "ĐẶT LỊCH" và tới bước xác nhận (hoặc chọn đặt), hệ thống yêu cầu đăng nhập hoặc điền thông tin liên hệ theo chính sách xác thực hiện hành mà không làm mất ngữ cảnh sân đang chọn.
- **Tất cả khung giờ trong ngày đã trôi qua (cuối ngày)**: Trên màn hình Chủ sân mobile, khi ẩn các khung giờ đã qua mà không còn khung giờ nào trong ngày hiện tại, hệ thống hiển thị thông báo gọn ràng rằng đã hết khung giờ hôm nay cùng nút chuyển nhanh sang **Ngày mai** hoặc bật nút gạt **Xem giờ đã qua**.
- **Cơ sở chưa cấu hình quy tắc giá cho một khung giờ cụ thể**: Khi hiển thị giá tham khảo trên thẻ sân hoặc tính tổng tiền đặt tại quầy, nếu khung giờ không khớp quy tắc giá đặc biệt, hệ thống dùng mức giá cơ bản mặc định của cơ sở hoặc hiển thị rõ trạng thái "Liên hệ / Chưa cấu hình giá" thay vì gây lỗi trang.
- **Đặt nhiều giờ liên tiếp tại quầy đụng khung giờ đã có người đặt**: Nếu Chủ sân chọn số giờ kéo dài sang khung giờ kế tiếp mà sân con đó đã có lịch đặt hoặc đang Pass, hệ thống từ chối và thông báo rõ khung giờ bị trùng.
- **Tài khoản Chủ sân chưa có cơ sở nào**: Hiển thị trạng thái trống rõ ràng với nút dẫn tới trang tạo/quản lý cơ sở thay vì hiển thị lỗi hoặc bảng trống khó hiểu.
- **Thiết bị có màn hình nhỏ (320px–375px)**: Nhãn văn bản trên 5 mục của thanh điều hướng dưới đáy, dòng tóm tắt khung giờ và các ô sân lưới 3 cột không bị tràn ngang, xuống dòng vỡ khung hay chồng chữ lên nhau.
- **Mất đồng bộ trạng thái đồng thời**: Khi Người chơi đang ở bước 2 của luồng đặt 3 chạm nhưng sân con vừa bị người khác đặt hoặc xả Pass, hệ thống báo xung đột thân thiện và cho phép chọn lại sân con khác ngay lập tức.

## Requirements *(mandatory)*

### Functional Requirements

#### Khung giao diện & Điều hướng Mobile-First

- **FR-001**: Hệ thống MUST áp dụng bộ nhận diện thị giác đồng nhất trên toàn ứng dụng gồm tông xanh lá đậm (`#0f766e` / `#15803d`), nền xám sáng (`#f4f6f8`), nút hành động chính màu vàng (`#eab308`), thẻ nội dung bo góc mềm mại và bố cục gọn gàng, không rườm rà.
- **FR-002**: Hệ thống MUST khắc phục triệt để lỗi đè chữ trên thanh tiêu đề ở mọi kích thước màn hình điện thoại (chiều rộng từ 320px đến dưới 768px).
- **FR-003**: Trên màn hình điện thoại (`< 768px`), hệ thống MUST ẩn menu hamburger cũ và hiển thị thanh điều hướng cố định dưới đáy màn hình gồm 5 mục với 1 nút tròn nổi bật ở vị trí chính giữa; đồng thời tạo khoảng đệm dưới đủ lớn để nội dung trang không bị thanh điều hướng che khuất.
- **FR-004**: Thanh điều hướng dưới đáy MUST tự động hiển thị đúng bộ 5 mục theo vai trò người dùng hiện tại:
  - Vai trò Người chơi hoặc Khách chưa đăng nhập: **Trang chủ** | **Lịch của tôi** | **[Nút tròn giữa: Săn Pass]** | **Đánh ghép** | **Tài khoản**.
  - Vai trò Chủ sân hoặc Quản trị viên: **Sân trống** | **Sàn Pass** | **[Nút tròn giữa: Quét QR]** | **Doanh thu** | **Quản lý sân**.
- **FR-005**: Hệ thống MUST giữ nguyên hoàn toàn cấu trúc dữ liệu hiện có của 5 thực thể cốt lõi (**Venues**, **VenuePricingRules**, **Bookings**, **SlotListings**, **Users**), không thêm, xóa hay sửa đổi cấu trúc lưu trữ hiện tại.

#### Màn hình Người chơi & Đặt sân 3 chạm

- **FR-006**: Trang chủ Người chơi MUST hiển thị phần đầu trang màu xanh lá đậm gồm ảnh đại diện chữ cái đầu (hoặc biểu tượng mặc định cho khách), ngày hiện tại, lời chào kèm tên người dùng, và thanh tìm kiếm màu trắng nổi lên trên có tích hợp nút biểu tượng **Quét QR** bên trong.
- **FR-007**: Khi Người chơi có ít nhất 1 lịch đặt sắp diễn ra hoặc suất Pass đã mua còn hiệu lực, trang chủ MUST ghim gọn 1 thẻ **Trận sắp tới** ngay dưới thanh tìm kiếm với 2 nút hành động: **Mở mã QR Check-in** (mở hộp thoại hiển thị mã QR kích thước lớn, tương phản cao) và **Bận đột xuất? Pass ngay** (chuyển thẳng sang thao tác đăng nhượng lại suất chơi đó).
- **FR-008**: Trang chủ Người chơi MUST cung cấp 1 hàng gồm 5 biểu tượng chọn môn thể thao (**Cầu lông**, **Pickleball**, **Bóng đá**, **Gym**, **Spa**) và 3 chip lọc nhanh tiếng Việt (**Có suất Pass rẻ**, **Trống giờ này**, **Đánh ghép**) có khả năng lọc danh sách cơ sở sân theo tiêu chí tương ứng.
- **FR-009**: Mỗi thẻ sân (Venue Card) trên trang chủ MUST hiển thị đầy đủ và trực quan: nhãn sống **Trống X sân (khung giờ hiện tại)**, tên cơ sở, địa chỉ, giá tham khảo tra cứu từ quy tắc giá của cơ sở, dải nổi bật màu cam khi cơ sở đang có suất Pass giờ chót giá giảm, và nút hành động chính **ĐẶT LỊCH** màu vàng.
- **FR-010**: Quy trình đặt sân của Người chơi MUST được tinh gọn trong 3 bước chạm chính:
  1. Chọn ngày (**Hôm nay** / **Ngày mai** hoặc ngày khác).
  2. Chạm vào nút khung giờ còn trống (hiển thị sẵn mức giá) và chọn sân con còn trống.
  3. Bấm **Xác nhận** với tên và số điện thoại được tự động điền sẵn từ tài khoản đang đăng nhập.
- **FR-011**: Mọi thao tác đặt sân của Người chơi MUST kiểm tra biên thời gian tối thiểu 30 phút trước giờ bắt đầu (Giờ G) và kiểm soát xung đột đồng thời để ngăn chặn đặt trùng sân.

#### Màn hình Chủ sân (Court Owner Dashboard)

- **FR-012**: Trên màn hình quản lý lịch sân của Chủ sân, nếu Chủ sân chỉ sở hữu 1 cơ sở thì hệ thống MUST ẩn hộp chọn thả xuống (dropdown) chọn sân và chỉ hiển thị gọn tên cơ sở trên phần đầu trang; đồng thời loại bỏ nút "Làm mới dữ liệu" cỡ ngang lớn và khối chú thích 5 dòng dài dòng.
- **FR-013**: Trên màn hình điện thoại (`< 768px`), màn hình Chủ sân MUST mặc định nhảy thẳng vào khung giờ hiện tại, ẩn các khung giờ đã qua trong ngày kèm nút gạt cho phép xem lại khi cần, hiển thị dải nút chọn khung giờ cuộn ngang, dòng tóm tắt 1 dòng **Khung HH:00: Còn X/Y sân trống**, nút lọc **Chỉ xem sân trống**, và lưới 3 cột các ô sân vuông lớn dễ thao tác bằng ngón cái.
- **FR-014**: Tất cả các ô sân trên cả giao diện điện thoại (`< 768px`) và bảng ma trận trên máy tính (`>= 768px`) MUST sử dụng đồng nhất 4 màu trạng thái: **Xanh lá** (Trống), **Vàng** (Đã đặt), **Cam** (Đang Pass), và **Xanh dương** (Đã ký quỹ chờ QR).
- **FR-015**: Trên màn hình máy tính (`>= 768px`), màn hình Chủ sân MUST duy trì bảng ma trận đầy đủ theo khung giờ và sân con nhưng trình bày gọn gàng, loại bỏ các thành phần thừa theo FR-012.
- **FR-016**: Khi Chủ sân chạm vào một ô sân trống (màu xanh lá), hệ thống MUST mở hộp thoại thao tác nhanh hỗ trợ **Đặt sân tại quầy siêu tốc** với tên khách điền sẵn mặc định là **Khách vãng lai**, cho phép chọn số giờ chơi, và tự động tra cứu quy tắc giá của cơ sở để tính và hiển thị tổng tiền chính xác trước khi xác nhận.
- **FR-017**: Trong cùng hộp thoại của ô sân trống, hệ thống MUST cung cấp nút **Xả sân trống giờ chót** cho phép Chủ sân đẩy trực tiếp ô sân trống của cơ sở mình lên sàn PassSlot với mức giá ưu đãi, bắt buộc tuân thủ điều kiện thời điểm bắt đầu còn cách hiện tại tối thiểu 30 phút (biên Giờ G) và kiểm soát xung đột đồng thời.

### Key Entities *(include if feature involves data)*

- **Cơ sở sân (Venues)**: Đại diện cho địa điểm thể thao (tên cơ sở, địa chỉ, loại môn thể thao, số lượng sân con, chủ sở hữu). Dùng để hiển thị thẻ sân, lọc theo môn thể thao và xác định quyền hiển thị 1 hay nhiều cơ sở cho Chủ sân.
- **Quy tắc giá sân (VenuePricingRules)**: Quy định mức giá theo cơ sở, khung giờ và ngày trong tuần. Dùng để hiển thị giá tham khảo trên thẻ sân, giá từng khung giờ ở luồng đặt 3 chạm và tự động tính tổng tiền khi Chủ sân đặt sân tại quầy.
- **Lịch đặt sân (Bookings)**: Lưu thông tin đặt sân của người chơi hoặc khách vãng lai tại quầy (cơ sở, sân con, ngày, khung giờ, người đặt/tên khách, trạng thái, mã check-in và dấu kiểm soát đồng thời). Dùng để hiển thị thẻ "Trận sắp tới", mã QR Check-in và trạng thái "Đã đặt" trên lưới Chủ sân.
- **Suất nhượng trên sàn Pass (SlotListings)**: Đại diện cho các suất chơi được người chơi đăng Pass lại hoặc do Chủ sân xả sân trống giờ chót (giá gốc, giá ưu đãi, trạng thái đang mở bán hoặc đã ký quỹ chờ quét QR, dấu kiểm soát đồng thời). Dùng để hiển thị dải cam Pass giờ chót, bộ lọc "Có suất Pass rẻ" và trạng thái "Đang Pass" / "Đã ký quỹ chờ QR".
- **Người dùng (Users)**: Lưu thông tin tài khoản (họ tên, số điện thoại, vai trò Người chơi / Chủ sân / Quản trị viên). Dùng để cá nhân hóa lời chào, ảnh đại diện chữ cái đầu, tự điền thông tin khi đặt sân 3 chạm và quyết định bộ 5 nút trên thanh điều hướng dưới đáy.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% các màn hình chính (Trang chủ Người chơi, Đặt sân, Sàn Pass, Bảng điều khiển Chủ sân) hiển thị không bị đè chữ, không tràn ngang ở mọi kích thước màn hình điện thoại từ 320px đến 767px.
- **SC-002**: Người chơi đã đăng nhập có thể hoàn tất quy trình đặt một khung giờ sân trống từ thẻ sân trên trang chủ trong đúng 3 bước chạm chính và tổng thời gian thao tác dưới 20 giây.
- **SC-003**: Người chơi có lịch sắp chơi mở được mã QR Check-in ngay từ trang chủ chỉ trong 1 chạm (dưới 2 giây sau khi trang tải xong) mà không cần điều hướng qua nhiều menu.
- **SC-004**: Chủ sân mở màn hình quản lý trên điện thoại nhìn thấy ngay số lượng và danh sách sân trống của khung giờ hiện tại ngay trong màn hình đầu tiên (above the fold) mà không cần cuộn qua các khung giờ đã qua.
- **SC-005**: Chủ sân hoàn tất ghi nhận một lượt đặt sân khách vãng lai tại quầy hoặc đẩy một ô sân trống lên sàn PassSlot trong dưới 15 giây (tối đa 3 chạm từ ô sân trống).
- **SC-006**: 100% thao tác xả sân trống giờ chót hoặc đặt sân vi phạm biên dưới 30 phút trước giờ G hoặc xung đột đặt trùng cùng thời điểm đều bị chặn lại với thông báo rõ ràng, đạt 0 trường hợp đặt trùng lặp.
- **SC-007**: Toàn bộ tính năng nâng cấp hoạt động ổn định trên dữ liệu hiện hữu với 0 thay đổi cấu trúc bảng hoặc cột dữ liệu.

## Assumptions

- **Điều hướng các mục trên thanh dưới đáy**: Các mục như **Đánh ghép** (cho Người chơi) và **Doanh thu** (cho Chủ sân) sẽ liên kết tới màn hình tương ứng sẵn có hoặc trang/bộ lọc chuyên biệt phù hợp với nghiệp vụ hiện tại của ứng dụng để đảm bảo không có liên kết chết trên thanh điều hướng 5 nút.
- **Lọc môn thể thao trên cấu trúc dữ liệu hiện có**: Vì không thay đổi cấu trúc bảng và cột dữ liệu hiện có, việc phân loại 5 môn thể thao (**Cầu lông**, **Pickleball**, **Bóng đá**, **Gym**, **Spa**) và bộ lọc **Đánh ghép** sẽ tận dụng các trường thông tin sẵn có của cơ sở sân/suất chơi (ví dụ tên, mô tả, loại hình hoặc ghi chú sẵn có) mà không thêm cột mới vào cơ sở dữ liệu.
- **Quét QR từ thanh tìm kiếm và nút giữa Chủ sân**: Nút biểu tượng Quét QR dẫn tới màn hình/công cụ quét hoặc nhập mã QR check-in hiện có của hệ thống.
- **Giá ưu đãi khi Chủ sân xả sân giờ chót**: Khi Chủ sân bấm "Xả sân trống giờ chót", hệ thống gợi ý mức giá ưu đãi thấp hơn giá gốc tính từ quy tắc giá của sân (ví dụ giảm mặc định một tỷ lệ hợp lý hoặc cho phép Chủ sân nhập nhanh mức giá ưu đãi trước khi xác nhận đăng bán).
- **Khung giờ hiện tại**: Khung giờ hiện tại được xác định theo giờ địa phương của máy chủ/ứng dụng (múi giờ Việt Nam UTC+7) làm tròn theo từng khung giờ hoạt động của cơ sở.
- **Phạm vi thiết bị**: Trải nghiệm mobile áp dụng cho màn hình có chiều rộng `< 768px`, trải nghiệm máy tính bảng lớn/máy tính để bàn áp dụng cho màn hình `>= 768px`.
