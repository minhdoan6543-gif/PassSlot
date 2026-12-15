using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PassSlot.Models;

namespace PassSlot.Data
{
    public class PassSlotDbContext : DbContext
    {
        public PassSlotDbContext(DbContextOptions<PassSlotDbContext> options) : base(options) { }

        public DbSet<Venue> Venues { get; set; }
        public DbSet<SlotListing> SlotListings { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<VenuePricingRule> VenuePricingRules { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Chống Race Condition bằng RowVersion trên SlotListing
            modelBuilder.Entity<SlotListing>()
                .Property(s => s.RowVersion)
                .IsRowVersion();

            // Chống Race Condition bằng RowVersion trên Booking
            modelBuilder.Entity<Booking>()
                .Property(b => b.RowVersion)
                .IsRowVersion();

            // Ánh xạ enum SlotStatus sang chuỗi VARCHAR(30) trong SQL Server
            modelBuilder.Entity<SlotListing>()
                .Property(s => s.Status)
                .HasConversion<string>();

            // Cấu hình quan hệ giữa Venue và VenuePricingRule
            modelBuilder.Entity<VenuePricingRule>()
                .HasOne(r => r.Venue)
                .WithMany(v => v.PricingRules)
                .HasForeignKey(r => r.VenueId)
                .OnDelete(DeleteBehavior.Cascade);

            // Cấu hình User: Unique Username
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // Cấu hình quan hệ giữa Venue và User (Chủ sân)
            modelBuilder.Entity<Venue>()
                .HasOne(v => v.Owner)
                .WithMany()
                .HasForeignKey(v => v.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);
        }

        /// <summary>
        /// Khởi tạo dữ liệu mẫu 10 sân cầu lông Thái Nguyên và bảng giá mẫu nếu chưa có dữ liệu
        /// </summary>
        public static void SeedThaiNguyenVenues(PassSlotDbContext db)
        {
            if (!db.Venues.Any())
            {
                var sampleVenues = new List<Venue>
                {
                    new Venue { VenueName = "Sân Cầu Lông Tiến Bộ", CategoryId = 1, ManagerName = "Nguyễn Tiến Bộ", ContactPhone = "0988776655", Address = "Phường Phan Đình Phùng, TP. Thái Nguyên", TotalUnits = 4, PricingSummary = "60k - 90k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "CLB Cầu Lông Thái Nguyên (Sân Tỉnh)", CategoryId = 1, ManagerName = "Hoàng Văn Tuấn", ContactPhone = "0912123456", Address = "Đường Đội Cấn, TP. Thái Nguyên", TotalUnits = 6, PricingSummary = "60k - 110k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông ĐH Sư Phạm Thái Nguyên", CategoryId = 1, ManagerName = "Lê Thị Mai", ContactPhone = "0976543210", Address = "Đường Lương Ngọc Quyến, TP. Thái Nguyên", TotalUnits = 4, PricingSummary = "50k - 80k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Nhà Thi Đấu Gang Thép", CategoryId = 1, ManagerName = "Trần Đình Trọng", ContactPhone = "0903456789", Address = "Khu Gang Thép, TP. Thái Nguyên", TotalUnits = 6, PricingSummary = "60k - 100k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Hoàng Gia (Royal Badminton)", CategoryId = 1, ManagerName = "Vũ Minh Quân", ContactPhone = "0934567890", Address = "Đường Bắc Kạn, TP. Thái Nguyên", TotalUnits = 5, PricingSummary = "80k - 130k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Tân Lập (Hydrus Arena)", CategoryId = 1, ManagerName = "Bùi Văn Nam", ContactPhone = "0945678901", Address = "Phường Tân Lập, TP. Thái Nguyên", TotalUnits = 4, PricingSummary = "60k - 90k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Phổ Yên Central", CategoryId = 1, ManagerName = "Đỗ Hải Long", ContactPhone = "0956789012", Address = "Ba Hàng, TX. Phổ Yên, Thái Nguyên", TotalUnits = 4, PricingSummary = "60k - 90k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Sông Công Sport Club", CategoryId = 1, ManagerName = "Phạm Quang Huy", ContactPhone = "0967890123", Address = "Khu đô thị Kosy, TP. Sông Công, Thái Nguyên", TotalUnits = 4, PricingSummary = "70k - 100k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Đại Từ Sport Arena", CategoryId = 1, ManagerName = "Lý Minh Đức", ContactPhone = "0978901234", Address = "TT. Hùng Sơn, Huyện Đại Từ, Thái Nguyên", TotalUnits = 3, PricingSummary = "50k - 80k/h", IsVerifiedPartner = true },
                    new Venue { VenueName = "Sân Cầu Lông Gia Sàng", CategoryId = 1, ManagerName = "Ngô Văn Hùng", ContactPhone = "0989012345", Address = "Phường Gia Sàng, TP. Thái Nguyên", TotalUnits = 4, PricingSummary = "60k - 90k/h", IsVerifiedPartner = true }
                };
                db.Venues.AddRange(sampleVenues);
                db.SaveChanges();
            }

            // Seed bảng giá mẫu cho các sân nếu chưa có quy tắc nào
            if (!db.VenuePricingRules.Any())
            {
                var venues = db.Venues.ToList();
                var defaultRules = new List<VenuePricingRule>();

                foreach (var v in venues)
                {
                    // 1. Sáng ngày thường (05:00 - 11:00) -> Giá rẻ
                    defaultRules.Add(new VenuePricingRule
                    {
                        VenueId = v.VenueId,
                        StartTime = new TimeSpan(5, 0, 0),
                        EndTime = new TimeSpan(11, 0, 0),
                        DayType = ApplicableDayType.Weekdays,
                        SlotType = CourtSlotType.Casual,
                        PricePerHour = 60000,
                        IsActive = true
                    });

                    // 2. Chiều tối ngày thường (17:00 - 20:00) -> Giờ vàng cao điểm
                    defaultRules.Add(new VenuePricingRule
                    {
                        VenueId = v.VenueId,
                        StartTime = new TimeSpan(17, 0, 0),
                        EndTime = new TimeSpan(20, 0, 0),
                        DayType = ApplicableDayType.Weekdays,
                        SlotType = CourtSlotType.Casual,
                        PricePerHour = 100000,
                        IsActive = true
                    });

                    // 3. Tối ngày thường (20:00 - 22:00) -> Giờ thường
                    defaultRules.Add(new VenuePricingRule
                    {
                        VenueId = v.VenueId,
                        StartTime = new TimeSpan(20, 0, 0),
                        EndTime = new TimeSpan(22, 0, 0),
                        DayType = ApplicableDayType.Weekdays,
                        SlotType = CourtSlotType.Casual,
                        PricePerHour = 80000,
                        IsActive = true
                    });

                    // 4. Cuối tuần (05:00 - 22:00) -> Giá cuối tuần
                    defaultRules.Add(new VenuePricingRule
                    {
                        VenueId = v.VenueId,
                        StartTime = new TimeSpan(5, 0, 0),
                        EndTime = new TimeSpan(22, 0, 0),
                        DayType = ApplicableDayType.Weekends,
                        SlotType = CourtSlotType.Casual,
                        PricePerHour = 120000,
                        IsActive = true
                    });
                }

                db.VenuePricingRules.AddRange(defaultRules);
                db.SaveChanges();
            }
        }

        /// <summary>
        /// Khởi tạo 4 tài khoản người dùng mẫu và gán quyền sở hữu sân
        /// </summary>
        public static void SeedUsersAndOwnership(PassSlotDbContext db, IPasswordHasher<User>? hasher = null)
        {
            var dummyUser = new User { Username = "dummy", PasswordHash = "", FullName = "Dummy" };
            string Hash(string plain) => hasher != null ? hasher.HashPassword(dummyUser, plain) : plain;

            if (!db.Users.Any())
            {
                var sampleUsers = new List<User>
                {
                    new User
                    {
                        Username = "admin",
                        PasswordHash = Hash("123456"),
                        FullName = "Quản Trị Viên Hệ Thống",
                        Phone = "0900000001",
                        Role = "Admin"
                    },
                    new User
                    {
                        Username = "chusan_tienbo",
                        PasswordHash = Hash("123456"),
                        FullName = "Nguyễn Tiến Bộ (Chủ Sân Tiến Bộ)",
                        Phone = "0988776655",
                        Role = "CourtOwner"
                    },
                    new User
                    {
                        Username = "chusan_hydrus",
                        PasswordHash = Hash("123456"),
                        FullName = "Vũ Hydrus (Chủ Sân Hydrus)",
                        Phone = "0945678901",
                        Role = "CourtOwner"
                    },
                    new User
                    {
                        Username = "nguoidung",
                        PasswordHash = Hash("123456"),
                        FullName = "Trần Văn Dũng (Người Chơi)",
                        Phone = "0912345678",
                        Role = "Player"
                    }
                };

                db.Users.AddRange(sampleUsers);
                db.SaveChanges();
            }

            // Gán quyền sở hữu sân cho Chủ sân Tiến Bộ (VenueId=1 / Sân Tiến Bộ)
            var tienBoOwner = db.Users.FirstOrDefault(u => u.Username == "chusan_tienbo");
            if (tienBoOwner != null)
            {
                var v1 = db.Venues.FirstOrDefault(v => v.VenueId == 1)
                         ?? db.Venues.FirstOrDefault(v => v.VenueName.Contains("Tiến Bộ"));
                if (v1 != null && v1.OwnerUserId != tienBoOwner.UserId)
                {
                    v1.OwnerUserId = tienBoOwner.UserId;
                }
            }

            // Gán quyền sở hữu sân cho Chủ sân Hydrus (VenueId=6 / Sân Tân Lập / Hydrus)
            var hydrusOwner = db.Users.FirstOrDefault(u => u.Username == "chusan_hydrus");
            if (hydrusOwner != null)
            {
                var v6 = db.Venues.FirstOrDefault(v => v.VenueId == 6)
                         ?? db.Venues.FirstOrDefault(v => v.VenueName.Contains("Hydrus") || v.VenueName.Contains("Tân Lập"));
                if (v6 != null && v6.OwnerUserId != hydrusOwner.UserId)
                {
                    v6.OwnerUserId = hydrusOwner.UserId;
                }
            }

            db.SaveChanges();
        }
    }
}
