using SRE_Tekla_API.Entities;
using System.Reflection.Emit;
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public readonly ICurrentUserService _currentUserService;
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options , 
            ICurrentUserService currentUserService) : base(options) 
        { 
            _currentUserService = currentUserService;
        }
        // --- SYS TABLES ---
        public DbSet<SYS_User> SYS_Users { get; set; }
        public DbSet<SYS_ApiKey> ApiKeys { get; set; }
        // --- TEKLA SYNC TABLES ---
        public DbSet<Tekla_PieceMarkData> Tekla_PieceMarkDatas { get; set; }
        public DbSet<Tekla_JointData> Tekla_JointDatas { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            #region SYS_User Configuration
            // Cấu hình Unique Indexes cho SYS_User
            modelBuilder.Entity<SYS_User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<SYS_User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Soft Delete Filter cho SYS_User
            modelBuilder.Entity<SYS_User>().HasQueryFilter(u => !u.IsDeleted);
            #endregion

            #region TeklaPieceMarkData Configuration
            // Index giúp tìm kiếm nhanh bằng TeklaObjectID (GUID) hoặc PartID
            modelBuilder.Entity<Tekla_PieceMarkData>()
                .HasIndex(p => p.TeklaObjectID);

            modelBuilder.Entity<Tekla_PieceMarkData>()
                .HasIndex(p => p.TeklaPartID);

            // Soft Delete Filter
            modelBuilder.Entity<Tekla_PieceMarkData>().HasQueryFilter(p => !p.IsDeleted);
            #endregion

            #region TeklaJointData Configuration
            // Index giúp tìm kiếm cực nhanh bằng TeklaObjectID (GUID) hoặc PartID
            modelBuilder.Entity<Tekla_JointData>()
                .HasIndex(j => j.TeklaObjectID);

            modelBuilder.Entity<Tekla_JointData>()
                .HasIndex(j => j.TeklaPartID);

            // Soft Delete Filter
            modelBuilder.Entity<Tekla_JointData>().HasQueryFilter(j => !j.IsDeleted);
            #endregion

            #region SYS_ApiKey Configuration
            modelBuilder.Entity<SYS_ApiKey>()
                .HasIndex(a => a.Key)
                .IsUnique();
            #endregion
        }

        // TỰ ĐỘNG CAN THIỆP VÀO QUÁ TRÌNH LƯU DATABASE
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var currentUser = _currentUserService.UserName ?? "System";
            var now = DateTime.UtcNow;

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;
                        entry.Entity.CreatedBy = currentUser;
                        entry.Entity.IsDeleted = false;
                        break;

                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        entry.Entity.UpdatedBy = currentUser;
                        break;

                    case EntityState.Deleted:
                        // Chuyển hành động Xóa Cứng thành Xóa Mềm (Soft Delete)
                        entry.State = EntityState.Modified;
                        entry.Entity.IsDeleted = true;
                        entry.Entity.DeletedAt = now;
                        entry.Entity.DeletedBy = currentUser;
                        break;
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }

    }
}
