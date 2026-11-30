using Library.Data.Records;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Library.Data;

public class LibraryDbContext(string databasePath) : DbContext
{
    public DbSet<ItemRecord> Items => Set<ItemRecord>();
    public DbSet<MemberRecord> Members => Set<MemberRecord>();
    public DbSet<LoanRecord> Loans => Set<LoanRecord>();
    public DbSet<WaitlistRecord> Waitlist => Set<WaitlistRecord>();
    public DbSet<SettingRecord> Settings => Set<SettingRecord>();
    public DbSet<ActivityRecord> Activity => Set<ActivityRecord>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlite(new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString());

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<ItemRecord>(item =>
        {
            item.ToTable("Items");
            item.Property(i => i.Id).ValueGeneratedNever();   // id sugeneruoja programa, ne duomenu baze
            item.Property(i => i.Title).HasMaxLength(200);
            item.HasDiscriminator<string>("Kind")
                .HasValue<BookRecord>("Book")
                .HasValue<MagazineRecord>("Magazine")
                .HasValue<DvdRecord>("DVD");
        });
        model.Entity<BookRecord>().HasIndex(b => b.Isbn).IsUnique();

        model.Entity<MemberRecord>(member =>
        {
            member.Property(m => m.Id).ValueGeneratedNever();
            member.Property(m => m.Name).HasMaxLength(100);
            member.Property(m => m.Tier).HasConversion<string>().HasMaxLength(20);   // enum saugomas tekstu
        });

        model.Entity<LoanRecord>(loan =>
        {
            loan.Property(l => l.Id).ValueGeneratedNever();
            loan.HasOne(l => l.Item).WithMany(i => i.Loans).HasForeignKey(l => l.ItemId);
            loan.HasOne(l => l.Member).WithMany(m => m.Loans).HasForeignKey(l => l.MemberId);
            loan.HasIndex(l => l.BorrowedOn);
        });

        model.Entity<WaitlistRecord>(entry =>
        {
            entry.HasKey(w => new { w.ItemId, w.MemberId });
            entry.HasOne<ItemRecord>().WithMany().HasForeignKey(w => w.ItemId);
            entry.HasOne<MemberRecord>().WithMany().HasForeignKey(w => w.MemberId);
        });

        model.Entity<SettingRecord>().HasKey(s => s.Key);

        model.Entity<ActivityRecord>(activity =>
        {
            activity.Property(a => a.Type).HasConversion<string>().HasMaxLength(20);
            activity.Property(a => a.Message).HasMaxLength(500);
        });
    }
}
