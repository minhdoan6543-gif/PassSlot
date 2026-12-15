# Feature Specification: Nâng cấp giao diện chuẩn Mobile App (App-Shell, Card & Bottom Sheet)

**Feature Branch**: `005-mobile-app-shell-ux`

**Created**: 2026-12-15

**Status**: Draft

**Input**: User description: "Nâng cấp toàn diện UI/UX theo chuẩn Mobile App thực thụ (App-Shell, Card + Bottom Sheet, tối giản chữ thừa) cho cả Người chơi và Chủ sân trên PassSlot. Giữ nguyên 100% cấu trúc bảng/cột SQL Server PassSlotDB hiện có (Venues, VenuePricingRules, Bookings, SlotListings, Users). 1. Chuẩn hóa UI Mobile-First toàn hệ thống... 2. Nâng cấp trang 'Lịch sử Đặt sân của tôi' (Booking/Index) dạng Vé Điện Tử + QR... 3. Nâng cấp Sàn PassSlot & Trải nghiệm Người chơi... 4. Nâng cấp trải nghiệm Chủ sân (CourtOwner)..."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Chuẩn hóa trải nghiệm Mobile App toàn hệ thống (Card, Bottom Sheet & Toast) (Priority: P1)

Khi sử dụng PassSlot trên điện thoại (`< 768px`), cả Người chơi và Chủ sân đều trải nghiệm cảm giác như một ứng dụng di động thực thụ: không còn các bảng dữ liệu dàn ngang chật hẹp phải cuộn trái-phải ở các trang Lịch sử đặt sân, Sàn Pass, Quản lý sân và Doanh thu; không còn các đoạn văn giải thích dài dòng hay nút quay về Trang chủ lặp lại vốn đã có trên thanh điều hướng dưới đáy. Thay vào đó, mọi danh sách hiển thị dưới dạng thẻ gọn (bo góc mềm mại, đổ bóng nhẹ, khoảng cách thoáng), mọi thông báo trạng thái xuất hiện dạng thông báo nổi (Toast) không làm xô lệch bố cục trang, và mọi thao tác xem chi tiết, xác nhận hay hiển thị mã QR đều trượt mượt từ cạnh dưới màn hình lên (Bottom Sheet).

**Why this priority**: Thiết lập ngôn ngữ tương tác đồng nhất (App-Shell, Card, Bottom Sheet, Toast) cho toàn bộ các màn hình con giúp loại bỏ hoàn toàn trải nghiệm web truyền thống rườm rà trên điện thoại và tạo nền tảng trực tiếp cho tất cả các luồng nghiệp vụ phía sau.

**Independent Test**: Mở lần lượt 4 màn hình (**Lịch sử đặt sân**, **Sàn Pass**, **Quản lý sân**, **Doanh thu**) trên kích thước màn hình điện thoại (`< 768px`). Xác nhận không còn bảng dữ liệu dàn ngang, không còn đoạn mô tả dài thừa hay nút "Trang chủ" lặp lại; kích hoạt một thao tác thành công/lỗi để xác nhận thông báo xuất hiện dạng Toast nổi không đẩy nội dung trang; mở một hộp thoại chi tiết để xác nhận hiệu ứng trượt từ cạnh dưới lên (Bottom Sheet).

**Acceptance Scenarios**:

1. **Given** người dùng mở các trang Lịch sử đặt sân, Sàn Pass, Quản lý sân hoặc Doanh thu trên màn hình điện thoại (chiều rộng dưới 768px), **When** dữ liệu được hiển thị, **Then** toàn bộ danh sách hiển thị dưới dạng các thẻ bo góc mềm mại, đổ bóng nhẹ, khoảng đệm thoáng, không cần cuộn ngang và không xuất hiện bảng nhiều cột chật hẹp.
2. **Given** người dùng truy cập các màn hình chính trên điện thoại, **When** quan sát phần đầu trang, **Then** các đoạn văn mô tả giải thích dài dòng và các nút quay về "Trang chủ" thừa (vì đã có thanh điều hướng dưới đáy) được loại bỏ để ưu tiên hiển thị nội dung chính ngay trong vùng nhìn đầu tiên.
3. **Given** người dùng thực hiện một thao tác phát sinh thông báo thành công, cảnh báo hoặc lỗi, **When** phản hồi trả về, **Then** hệ thống hiển thị thông báo nổi (Toast) gọn gàng tự động ẩn sau vài giây mà không đẩy hay làm giật bố cục trang bên dưới.
4. **Given** người dùng chạm vào một mục cần xem chi tiết, đặt nhanh, xác nhận mua hoặc mở mã QR trên điện thoại, **When** hộp thoại mở ra, **Then** giao diện trượt mượt từ cạnh dưới màn hình lên (Bottom Sheet), có thể đóng dễ dàng bằng nút đóng hoặc chạm vùng nền mờ.

---

### User Story 2 - Trang "Lịch sử Đặt sân của tôi" dạng Vé Điện Tử kèm mã QR & Chỉ đường (Priority: P1)

Người chơi mở mục "Lịch của tôi" muốn kiểm tra nhanh các trận sắp đá/đánh hoặc xem lại lịch sử cũ mà không bị ngập trong bảng thông tin dày đặc. Trang được chia rõ 2 tab **"Sắp tới"** và **"Lịch sử"**. Bên ngoài danh sách, mỗi vé chỉ hiển thị đúng 4 thông tin cốt lõi giúp quét mắt trong 1 giây. Khi chạm vào một tấm vé, Bottom Sheet trượt lên như một vé điện tử hoàn chỉnh gồm mã đơn, địa chỉ, thông tin người đặt, mã QR to rõ để Chủ sân quét check-in, nút mở bản đồ chỉ đường ngay tới sân, và nút đăng Pass sân nhanh nếu bận đột xuất.

**Why this priority**: Đây là màn hình người chơi mở lại nhiều nhất ngay trước giờ ra sân để xuất trình check-in, xem đường đi hoặc chuyển nhượng khẩn cấp khi bận đột xuất.

**Independent Test**: Đăng nhập tài khoản Người chơi có ít nhất 1 lịch đặt sắp tới (còn `>= 30` phút trước giờ chơi), 1 lịch sắp tới sát giờ G (`< 30` phút) và 1 lịch đã qua/đã Pass. Kiểm tra phân tách 2 tab "Sắp tới" và "Lịch sử", kiểm tra thẻ danh sách chỉ gồm 4 thông tin, chạm vào thẻ để mở Bottom Sheet kiểm tra mã đơn `#BK-...`, mã QR quét được, liên kết chỉ đường bản đồ và trạng thái hiển thị nút "Bận đột xuất? Pass sân".

**Acceptance Scenarios**:

1. **Given** Người chơi mở trang Lịch sử đặt sân của tôi, **When** trang tải xong, **Then** giao diện hiển thị 2 tab chuyển đổi rõ ràng là **Sắp tới** (mặc định đang chọn) và **Lịch sử**, phân loại chính xác các lịch còn hiệu lực sắp diễn ra với các lịch đã kết thúc, đã hủy hoặc đã đăng Pass.
2. **Given** Người chơi xem danh sách vé trong tab **Sắp tới** hoặc **Lịch sử**, **When** quan sát mỗi thẻ vé bên ngoài danh sách, **Then** thẻ chỉ hiển thị gọn 4 thông tin: **Tên sân**, **Sân con + Khung giờ + Ngày**, **Tổng tiền**, và **Nhãn trạng thái**.
3. **Given** Người chơi chạm vào một thẻ vé bất kỳ, **When** Bottom Sheet chi tiết vé điện tử mở ra, **Then** hiển thị đầy đủ mã đơn (dạng `#BK-...`), địa chỉ cụm sân, thông tin người đặt, mã QR xác nhận kích thước lớn dễ quét (tạo từ mã đơn hoặc mã check-in QR tương ứng), và nút mở chỉ đường bản đồ theo địa chỉ sân.
4. **Given** Người chơi mở Bottom Sheet của một vé sắp tới còn cách giờ bắt đầu từ 30 phút trở lên, **When** xem khu vực hành động, **Then** nút **Bận đột xuất? Pass sân** hiển thị rõ ràng và dẫn thẳng sang màn hình đăng bán lại suất chơi đó.
5. **Given** Người chơi mở Bottom Sheet của một vé đã sát giờ G (còn dưới 30 phút) hoặc thuộc tab Lịch sử, **When** xem khu vực hành động, **Then** nút **Bận đột xuất? Pass sân** bị ẩn hoặc vô hiệu hóa kèm ghi chú rõ ràng về quy định tối thiểu 30 phút trước giờ G.

---

### User Story 3 - Sàn PassSlot với Đồng hồ đếm ngược, Giá giảm bậc thang & Bottom Sheet Mua ngay Escrow (Priority: P2)

Người chơi săn suất giờ chót trên Sàn PassSlot cần nắm ngay áp lực thời gian và mức tiết kiệm của từng suất. Mỗi thẻ suất Pass hiển thị đồng hồ đếm ngược trực tiếp tới giờ chơi, giá gốc gạch ngang đi kèm giá hiện tại đang giảm theo bậc thang, và nút **"Mua ngay (Escrow)"** 1 chạm mở ngay Bottom Sheet xác nhận giao dịch an toàn thay vì hộp nhập liệu thô sơ hay tải lại trang đột ngột.

**Why this priority**: Trực quan hóa đồng hồ đếm ngược và mức giá giảm động kết hợp xác nhận qua Bottom Sheet giúp tăng tốc độ chốt suất giờ chót và tăng độ tin cậy vào cơ chế ký quỹ Escrow.

**Independent Test**: Mở Sàn PassSlot khi có ít nhất 1 suất Pass đang mở bán (`>= 30` phút trước giờ G). Kiểm tra đồng hồ đếm ngược tự động cập nhật, hiển thị giá gốc gạch ngang → giá hiện tại, chạm "Mua ngay (Escrow)" để xác nhận mở Bottom Sheet và hoàn tất giữ chỗ ký quỹ (kèm kiểm tra phản hồi Toast khi thành công hoặc khi gặp xung đột mua trùng).

**Acceptance Scenarios**:

1. **Given** Người chơi xem Sàn PassSlot có các suất đang mở bán, **When** trang hiển thị, **Then** mỗi thẻ suất Pass trình bày rõ ràng đồng hồ đếm ngược thời gian còn lại tới giờ chơi, giá gốc có gạch ngang bên cạnh giá hiện tại đang áp dụng theo cơ chế giảm giá bậc thang, và nút **Mua ngay (Escrow)**.
2. **Given** Người chơi chạm vào nút **Mua ngay (Escrow)** trên một thẻ suất Pass, **When** Bottom Sheet xác nhận mở ra, **Then** hiển thị tóm tắt đầy đủ sân, giờ chơi, mức giá chốt ký quỹ hiện tại, thông tin người mua (tự điền nếu đã đăng nhập) và nút xác nhận giữ chỗ 1 chạm.
3. **Given** Người chơi bấm xác nhận trong Bottom Sheet giữ chỗ, **When** giao dịch hợp lệ (còn `>= 30` phút và chưa bị người khác mua trước), **Then** suất chơi được giữ chỗ ký quỹ thành công, thẻ cập nhật trạng thái và thông báo nổi (Toast) xác nhận hiển thị rõ ràng.
4. **Given** hai người chơi cùng bấm xác nhận mua một suất Pass tại cùng thời điểm hoặc suất đã rơi vào dưới 30 phút trước giờ G, **When** người thứ hai xác nhận, **Then** hệ thống chặn giao dịch trùng lặp hoặc vi phạm giờ G và hiển thị thông báo nổi (Toast) giải thích rõ lý do.

---

### User Story 4 - Chủ sân: Bottom Sheet đặt quầy siêu tốc (1h / 1.5h / 2h) & Quét QR trực tiếp bằng Camera (Priority: P1)

Trong lúc đông khách tại quầy, Chủ sân thao tác 1 tay trên điện thoại cần hai công cụ siêu nhanh: (1) chạm ô sân trống để mở Bottom Sheet chọn nhanh thời lượng bằng các chip **1h / 1.5h / 2h** (tự động tính đúng giá theo khung giờ, mặc định tên `"Khách vãng lai"`, có sẵn nút **"Xả sân giờ chót lên PassSlot"**), và (2) tại Quầy Check-in QR có thể quét trực tiếp mã QR từ màn hình điện thoại người chơi bằng camera ngay trong trang bên cạnh ô nhập mã thủ công.

**Why this priority**: Hỗ trợ đặt lẻ 1.5 giờ và quét mã QR trực tiếp qua camera loại bỏ hoàn toàn thao tác gõ tay chậm chạp, giúp Chủ sân xử lý khách vãng lai và check-in vé điện tử chỉ trong vài giây.

**Independent Test**: Đăng nhập Chủ sân trên điện thoại: (a) chạm ô sân trống, lần lượt bấm các chip `1h`, `1.5h`, `2h` kiểm tra tổng tiền tự tính theo quy tắc giá và kiểm tra đặt quầy thành công cũng như nút xả sân giờ chót; (b) mở Quầy Check-in QR, kiểm tra khung quét camera hoạt động (hoặc báo quyền camera thân thiện khi từ chối) song song với ô nhập mã tay, và kiểm tra xác thực thành công khi quét/nhập mã hợp lệ.

**Acceptance Scenarios**:

1. **Given** Chủ sân chạm vào một ô sân trống trên lưới lịch sân, **When** Bottom Sheet đặt tại quầy siêu tốc trượt lên, **Then** tên khách được điền sẵn là **Khách vãng lai**, hiển thị 3 chip chọn nhanh thời lượng gồm **1h**, **1.5h**, và **2h**, đồng thời tự động tra cứu quy tắc giá của sân để hiển thị tổng tiền chính xác cho từng mức thời lượng.
2. **Given** Chủ sân chọn thời lượng **1.5h** (hoặc **1h** / **2h**) và xác nhận đặt tại quầy, **When** khung giờ kéo dài không trùng với lịch khác, **Then** lịch đặt được lưu thành công với tổng tiền tương ứng và thông báo nổi (Toast) xác nhận hiển thị.
3. **Given** Chủ sân mở Bottom Sheet của một ô sân trống còn cách giờ bắt đầu từ 30 phút trở lên, **When** sử dụng chức năng **Xả sân giờ chót lên PassSlot**, **Then** ô sân được đẩy trực tiếp lên Sàn PassSlot với giá ưu đãi; nếu còn dưới 30 phút trước giờ G thì hệ thống chặn thao tác và báo rõ quy định biên 30 phút.
4. **Given** Chủ sân mở trang Quầy Check-in QR, **When** chọn bật quét mã bằng camera, **Then** khung camera hiển thị trực tiếp ngay trên trang để quét mã QR từ điện thoại người chơi và tự động gửi kiểm tra check-in ngay khi nhận diện được mã; đồng thời ô nhập mã thủ công vẫn luôn sẵn sàng sử dụng.
5. **Given** thiết bị không có camera hoặc người dùng từ chối cấp quyền camera, **When** mở trang Quầy Check-in QR, **Then** hệ thống hiển thị thông báo thân thiện và cho phép tiếp tục nhập mã tay bình thường mà không gây lỗi trang.

---

### User Story 5 - Trang Doanh thu Chủ sân trực quan (3 Thẻ KPI & Biểu đồ cột 7 ngày) (Priority: P2)

Chủ sân muốn nắm nhanh tình hình kinh doanh trên màn hình dọc điện thoại chỉ trong một cái liếc mắt mà không phải đọc bảng số liệu nhỏ li ti. Trang Doanh thu trình bày 3 thẻ chỉ số nổi bật (**Hôm nay**, **Tháng này**, **Tổng lượt đặt/Pass**) đi kèm 1 biểu đồ cột thể hiện doanh thu 7 ngày gần nhất gọn đẹp, phía dưới là danh sách giao dịch dạng thẻ tối giản thay cho bảng dàn ngang.

**Why this priority**: Biến dữ liệu doanh thu thành góc nhìn trực quan trên di động giúp Chủ sân đánh giá hiệu quả đặt quầy và kênh xả sân PassSlot nhanh chóng mỗi ngày.

**Independent Test**: Đăng nhập Chủ sân có phát sinh dữ liệu đặt sân và/hoặc suất Pass hoàn tất trong 7 ngày gần nhất; mở trang Doanh thu trên màn hình dọc (`375px`) và màn hình lớn (`1280px`), xác nhận hiển thị chính xác 3 thẻ KPI, biểu đồ cột đủ 7 ngày gần nhất không bị tràn khung, và danh sách giao dịch chi tiết hiển thị dạng thẻ trên mobile.

**Acceptance Scenarios**:

1. **Given** Chủ sân mở trang Doanh thu trên điện thoại màn hình dọc, **When** trang tải hoàn tất, **Then** 3 thẻ KPI nổi bật hiển thị rõ ràng gồm **Hôm nay**, **Tháng này**, và **Tổng lượt đặt/Pass** với số liệu khớp dữ liệu thực tế của cơ sở đang chọn.
2. **Given** Chủ sân quan sát khu vực thống kê trực quan trên trang Doanh thu, **When** xem biểu đồ, **Then** hiển thị 1 biểu đồ cột doanh thu 7 ngày gần nhất (từ 6 ngày trước đến ngày đang chọn/hôm nay) cân đối trên màn hình dọc, có nhãn ngày và giá trị rõ ràng khi chạm vào cột.
3. **Given** Chủ sân xem danh sách chi tiết các lượt đặt/Pass trong ngày trên màn hình điện thoại (`< 768px`), **When** cuộn xuống dưới biểu đồ, **Then** các giao dịch hiển thị dưới dạng danh sách thẻ gọn bo góc thay vì bảng dàn ngang.

---

### Edge Cases

- **Đặt 1.5h đụng lịch ở khung giờ kế tiếp**: Khi Chủ sân chọn chip `1.5h` (ví dụ `17:00 - 18:30`) nhưng sân con đó đã có khách đặt lúc `18:00`, hệ thống phát hiện xung đột khoảng thời gian, không cho lưu trùng và hiển thị thông báo nổi (Toast) báo rõ khung giờ bị vướng.
- **Đặt 1.5h ở khung giờ cuối ngày**: Khi Chủ sân chọn `1.5h` hoặc `2h` làm giờ kết thúc vượt quá khung giờ đóng cửa của sân, hệ thống thông báo hợp lý thay vì tạo lịch tràn sang ngày hôm sau.
- **Quét mã QR Vé đặt trực tiếp (`#BK-...`) vs mã QR Suất Pass (`PS-...`)**: Khi Chủ sân quét mã QR từ điện thoại Người chơi tại Quầy Check-in QR, hệ thống nhận diện và xử lý đúng cả mã suất Pass (giải ngân ký quỹ & chuyển trạng thái đã vào sân) lẫn mã vé đặt trực tiếp (hiển thị xác nhận thông tin đặt sân hợp lệ để khách vào sân), đồng thời báo rõ nếu mã không tồn tại, không thuộc sân của Chủ sân hoặc đã check-in trước đó.
- **Danh sách trống ở các tab/trang**: Khi tab "Sắp tới", tab "Lịch sử", Sàn Pass, Quản lý sân hoặc Doanh thu 7 ngày chưa có dữ liệu, hệ thống hiển thị trạng thái trống (Empty State) gọn đẹp với nút hành động gợi ý phù hợp thay vì màn hình trắng hoặc biểu đồ lỗi.
- **Quyền camera bị từ chối hoặc trình duyệt không hỗ trợ camera**: Trang Quầy Check-in QR tự động chuyển mượt sang chế độ nhập mã tay với hướng dẫn ngắn gọn, không treo giao diện.
- **Tài khoản chưa đăng nhập chạm "Mua ngay (Escrow)"**: Bottom Sheet xác nhận mua cho phép nhập tên người mua hoặc dẫn sang đăng nhập một cách rõ ràng mà không làm mất suất đang chọn.
- **Mất kết nối mạng tạm thời khi mở Bottom Sheet tra giá hoặc tạo mã QR**: Hiển thị thông báo lỗi gọn gàng kèm mã văn bản dự phòng (`#BK-...` / `PS-...`) để người dùng vẫn đọc được mã check-in cho Chủ sân.

## Requirements *(mandatory)*

### Functional Requirements

#### Chuẩn hóa Mobile App-Shell, Card, Bottom Sheet & Toast

- **FR-001**: Trên màn hình điện thoại (chiều rộng `< 768px`), hệ thống MUST thay thế toàn bộ chế độ hiển thị dạng bảng nhiều cột ở 4 trang (**Lịch sử đặt sân**, **Sàn Pass**, **Quản lý sân**, và **Doanh thu**) bằng danh sách Thẻ gọn (bo góc mềm mại `16px`, đổ bóng nhẹ, khoảng đệm thoáng, không tràn ngang).
- **FR-002**: Hệ thống MUST loại bỏ các đoạn văn bản giải thích dài dòng ở đầu các trang chức năng và loại bỏ các nút điều hướng "Trang chủ" lặp lại trên giao diện khi thanh điều hướng dưới đáy đã đảm nhiệm vai trò này.
- **FR-003**: Hệ thống MUST thay thế các khối cảnh báo phản hồi đẩy bố cục trang bằng hệ thống thông báo nổi (Toast) gọn gàng cho trạng thái thành công, cảnh báo và lỗi.
- **FR-004**: Trên màn hình điện thoại (`< 768px`), mọi hộp thoại xem chi tiết vé, xác nhận mua suất Pass, đặt nhanh tại quầy và hiển thị mã QR MUST hiển thị theo dạng Bottom Sheet trượt từ cạnh dưới màn hình lên.
- **FR-005**: Hệ thống MUST giữ nguyên 100% cấu trúc dữ liệu hiện có của 5 thực thể (**Venues**, **VenuePricingRules**, **Bookings**, **SlotListings**, **Users**), không thêm, xóa hay thay đổi bất kỳ bảng hoặc trường dữ liệu lưu trữ nào.

#### Trang "Lịch sử Đặt sân của tôi" dạng Vé Điện Tử + QR

- **FR-006**: Trang Lịch sử Đặt sân của tôi MUST chia thành 2 tab rõ ràng: **Sắp tới** (các đơn còn hiệu lực chưa kết thúc) và **Lịch sử** (các đơn đã qua giờ chơi, đã đăng Pass hoặc đã hủy).
- **FR-007**: Trên danh sách vé ở cả 2 tab, mỗi thẻ vé bên ngoài MUST chỉ hiển thị gọn 4 thông tin: **Tên sân**, **Sân con + Khung giờ + Ngày**, **Tổng tiền**, và **Badge trạng thái**.
- **FR-008**: Khi người dùng chạm vào một thẻ vé, hệ thống MUST mở Bottom Sheet Vé Điện Tử hiển thị đầy đủ: mã đơn (dạng `#BK-...`), địa chỉ sân, thông tin người đặt, mã QR xác nhận kích thước lớn dễ quét (tạo từ mã đơn hoặc mã check-in QR tương ứng), và nút mở chỉ đường trên Google Maps theo địa chỉ sân.
- **FR-009**: Trong Bottom Sheet Vé Điện Tử của các lịch sắp tới còn cách giờ bắt đầu từ 30 phút trở lên (biên Giờ G), hệ thống MUST cung cấp nút **Bận đột xuất? Pass sân** chuyển thẳng sang quy trình đăng nhượng lại suất chơi; nếu còn dưới 30 phút hoặc đã kết thúc thì không cho phép đăng Pass.

#### Sàn PassSlot & Trải nghiệm Người chơi

- **FR-010**: Mỗi thẻ suất Pass trên Sàn PassSlot MUST hiển thị đồng hồ đếm ngược trực tiếp tới giờ chơi, giá gốc gạch ngang bên cạnh giá hiện tại đang áp dụng giảm bậc thang, và nút hành động **Mua ngay (Escrow)**.
- **FR-011**: Khi Người chơi chạm nút **Mua ngay (Escrow)** trên một thẻ suất Pass, hệ thống MUST mở Bottom Sheet xác nhận giao dịch hiển thị đầy đủ thông tin suất chơi, mức giá chốt ký quỹ hiện tại và nút xác nhận 1 chạm, đồng thời tuân thủ nghiêm ngặt điều kiện biên `>= 30 phút` trước giờ G và kiểm soát xung đột mua trùng đồng thời.

#### Trải nghiệm Chủ sân: Bottom Sheet 1h/1.5h/2h, Camera Check-in QR & Biểu đồ Doanh thu

- **FR-012**: Khi Chủ sân chạm vào ô sân trống trên lưới lịch sân, hệ thống MUST mở Bottom Sheet đặt sân tại quầy siêu tốc hỗ trợ 3 chip chọn nhanh thời lượng **1h**, **1.5h**, và **2h**, điền sẵn tên khách mặc định là **Khách vãng lai**, và tự động tính tổng tiền chính xác theo quy tắc giá của cơ sở (**VenuePricingRules**).
- **FR-013**: Bottom Sheet của ô sân trống MUST tích hợp sẵn chức năng **Xả sân giờ chót lên PassSlot** cho phép đẩy thẳng ô sân trống lên Sàn PassSlot với giá ưu đãi, tuân thủ bắt buộc điều kiện biên `>= 30 phút` trước giờ G và kiểm tra không trùng lặp lịch.
- **FR-014**: Mọi lượt đặt tại quầy (bao gồm thời lượng **1.5h**) MUST kiểm tra không chồng lấn khoảng thời gian với các lịch đặt đã xác nhận hoặc suất Pass đang hoạt động trên cùng sân con, đồng thời áp dụng bảo vệ xung đột đồng thời.
- **FR-015**: Trang Quầy Check-in QR của Chủ sân MUST giữ nguyên ô nhập mã thủ công và tích hợp thêm khung quét mã QR trực tiếp qua camera ngay trong trang để quét mã từ điện thoại người chơi và tự động xử lý xác thực check-in (hỗ trợ cả mã suất Pass và mã vé đặt trực tiếp của cơ sở thuộc quyền quản lý).
- **FR-016**: Trang Doanh thu của Chủ sân MUST hiển thị 3 thẻ KPI nổi bật (**Hôm nay**, **Tháng này**, **Tổng lượt đặt/Pass**) và 1 biểu đồ cột doanh thu 7 ngày gần nhất tối ưu cho màn hình dọc điện thoại, đi kèm danh sách giao dịch dạng thẻ trên mobile.

### Key Entities *(include if feature involves data)*

- **Cơ sở sân (Venues)**: Cung cấp tên cơ sở, địa chỉ (dùng hiển thị trên vé điện tử và tạo liên kết chỉ đường Google Maps), số lượng sân con và thông tin chủ sở hữu để cách ly dữ liệu Chủ sân.
- **Quy tắc giá sân (VenuePricingRules)**: Cung cấp đơn giá theo khung giờ và loại ngày để tính tổng tiền tự động cho các mức thời lượng `1h`, `1.5h`, `2h` và xác định giá gốc khi xả sân giờ chót.
- **Lịch đặt sân (Bookings)**: Lưu thông tin đơn đặt của người chơi và khách vãng lai tại quầy (thời gian bắt đầu/kết thúc hỗ trợ phút lẻ như `1.5h`, tổng tiền, trạng thái, dấu kiểm soát đồng thời) — là nguồn dữ liệu cho Vé Điện Tử (tab Sắp tới / Lịch sử), mã check-in `#BK-...` và doanh thu đặt quầy 7 ngày.
- **Suất nhượng trên sàn Pass (SlotListings)**: Lưu suất chơi đang rao bán, giá gốc, giá giảm bậc thang, giá sàn, trạng thái ký quỹ/check-in, mã check-in QR (`CheckInQrToken`) và dấu kiểm soát đồng thời — phục vụ đồng hồ đếm ngược Sàn Pass, Bottom Sheet Mua ngay Escrow, Quầy Check-in QR và doanh thu kênh PassSlot 7 ngày.
- **Người dùng (Users)**: Lưu họ tên, số điện thoại và vai trò để tự điền thông tin trên vé điện tử, Bottom Sheet mua Pass và phân quyền hiển thị giữa Người chơi và Chủ sân.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 bảng dữ liệu gây cuộn ngang xuất hiện trên màn hình điện thoại (`320px` đến `767px`) tại 4 trang Lịch sử đặt sân, Sàn Pass, Quản lý sân và Doanh thu; 100% danh sách trên mobile hiển thị dạng thẻ gọn.
- **SC-002**: 100% thông báo phản hồi sau thao tác hiển thị dưới dạng thông báo nổi (Toast) không làm dịch chuyển bố cục nội dung trang.
- **SC-003**: Người chơi mở được mã QR Vé Điện Tử hoặc nhấn chỉ đường Google Maps từ trang Lịch của tôi trong tối đa 2 chạm (dưới 3 giây sau khi mở trang).
- **SC-004**: Người chơi hoàn tất xác nhận giữ chỗ ký quỹ (Escrow) một suất Pass trên Sàn PassSlot trong tối đa 2 chạm thông qua Bottom Sheet xác nhận, với 0 trường hợp mua trùng hoặc vượt biên dưới 30 phút.
- **SC-005**: Chủ sân hoàn tất đặt sân tại quầy với thời lượng `1h`, `1.5h` hoặc `2h` (có giá tự tính) từ lưới lịch sân trong dưới 10 giây (tối đa 3 chạm).
- **SC-006**: Chủ sân quét thành công mã QR hiển thị trên điện thoại người chơi qua khung camera tại Quầy Check-in QR và nhận kết quả xác thực trong dưới 3 giây mà không cần gõ tay mã.
- **SC-007**: Chủ sân quan sát trọn vẹn 3 thẻ KPI và biểu đồ cột doanh thu 7 ngày gần nhất trên màn hình dọc điện thoại (`375px`) mà không bị vỡ khung, chồng chữ hay tràn ngang.
- **SC-008**: Toàn bộ nâng cấp hoạt động ổn định với 0 thay đổi cấu trúc bảng hoặc cột dữ liệu hiện hữu.

## Assumptions

- **Biểu diễn thời lượng 1.5h trên dữ liệu hiện có**: Trường giờ bắt đầu và giờ kết thúc của lịch đặt hiện tại đã hỗ trợ đầy đủ đơn vị giờ và phút (ví dụ `17:00` đến `18:30`), do đó việc đặt `1.5h` và tính tiền theo tỷ lệ `1.5` lần đơn giá khung giờ không cần thay đổi cấu trúc lưu trữ.
- **Định dạng mã QR cho Vé đặt trực tiếp và Suất Pass**: Suất Pass tiếp tục dùng mã `CheckInQrToken` sẵn có (`PS-...`); vé đặt trực tiếp chưa có mã riêng sẽ dùng định dạng định danh nhất quán từ mã đơn (ví dụ `BK-{BookingId}`) để tạo mã QR và được Quầy Check-in QR của Chủ sân nhận diện xác thực thuộc đúng cơ sở của mình.
- **Chỉ đường Google Maps**: Nút chỉ đường mở liên kết tìm kiếm/chỉ đường Google Maps tiêu chuẩn theo tên và địa chỉ sân trong tab mới hoặc ứng dụng bản đồ mặc định trên điện thoại mà không yêu cầu khóa API trả phí.
- **Quét QR bằng camera trên thiết bị di động**: Trình duyệt yêu cầu ngữ cảnh bảo mật (HTTPS hoặc localhost) và quyền truy cập camera từ người dùng; khi không có quyền camera, hệ thống luôn đảm bảo luồng nhập mã thủ công hoạt động đầy đủ.
- **Phạm vi dữ liệu 7 ngày trên biểu đồ Doanh thu**: Biểu đồ cột thống kê tổng doanh thu mỗi ngày (gồm doanh thu đặt sân đã xác nhận và doanh thu suất Pass đã hoàn tất/check-in) trong 7 ngày liên tiếp kết thúc tại ngày đang chọn (mặc định là hôm nay).
- **Hiển thị trên máy tính (`>= 768px`)**: Các màn hình trên máy tính vẫn giữ bố cục rộng rãi gọn gàng và cùng sử dụng phong cách thẻ hiện đại, Toast nổi và các tiện ích nâng cấp (KPI, biểu đồ 7 ngày, camera QR, chip 1.5h) một cách nhất quán.
