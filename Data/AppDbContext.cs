using Microsoft.EntityFrameworkCore;
using Samadhan.API.Models;

namespace Samadhan.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opts) : base(opts) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Case> Cases { get; set; }
    public DbSet<CaseHistory> CaseHistory { get; set; }
    public DbSet<Query> Queries { get; set; }
    public DbSet<Attachment> Attachments { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<Grievance> Grievances { get; set; }

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);

        m.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(256);
        });

        m.Entity<Case>(e =>
        {
            e.HasIndex(c => c.CaseNo).IsUnique();
            // SQL Server - proper decimal type
            e.Property(c => c.Amount).HasColumnType("decimal(18,2)");
            e.HasOne(c => c.Buyer)
             .WithMany(u => u.CasesAsBuyer)
             .HasForeignKey(c => c.BuyerId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Seller)
             .WithMany(u => u.CasesAsSeller)
             .HasForeignKey(c => c.SellerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<CaseHistory>()
         .HasOne(h => h.Case)
         .WithMany(c => c.History)
         .HasForeignKey(h => h.CaseId)
         .OnDelete(DeleteBehavior.Cascade);

        m.Entity<Query>()
         .HasOne(q => q.Case)
         .WithMany(c => c.Queries)
         .HasForeignKey(q => q.CaseId)
         .OnDelete(DeleteBehavior.Cascade);

        m.Entity<Attachment>()
         .HasOne(a => a.Case)
         .WithMany(c => c.Attachments)
         .HasForeignKey(a => a.CaseId)
         .OnDelete(DeleteBehavior.Cascade);

        m.Entity<AuditLog>()
         .HasOne(a => a.User)
         .WithMany(u => u.AuditLogs)
         .HasForeignKey(a => a.UserId)
         .OnDelete(DeleteBehavior.Restrict);

        m.Entity<Grievance>()
         .HasOne(g => g.User)
         .WithMany(u => u.Grievances)
         .HasForeignKey(g => g.UserId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}

// ── Seeder ───────────────────────────────────────────────────
public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Users.Any()) return;

        var admin = new User
        {
            Name = "System Admin",
            Email = "admin@samadhan.gov.in",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = "Admin",
            IsEmailVerified = true,
            IsActive = true,
            GstNo = "ADMIN000",
            MobileNo = "9999999999",
            CreatedAt = DateTime.UtcNow
        };

        var buyer = new User
        {
            Name = "Demo Buyer",
            Email = "buyer@msme.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Buyer@123"),
            Role = "ExternalUser",
            IsEmailVerified = true,
            IsActive = true,
            GstNo = "27ABCDE1234F1Z5",
            MobileNo = "9876543210",
            CreatedAt = DateTime.UtcNow
        };

        var seller = new User
        {
            Name = "Demo Seller",
            Email = "seller@msme.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Seller@123"),
            Role = "ExternalUser",
            IsEmailVerified = true,
            IsActive = true,
            GstNo = "27XYZAB5678G2Z3",
            MobileNo = "9123456789",
            CreatedAt = DateTime.UtcNow
        };

        db.Users.AddRange(admin, buyer, seller);
        db.SaveChanges();

        var rand = new Random(42);
        var statuses = new[] { "Pending", "InProcess", "Settled", "Closed" };

        for (int i = 1; i <= 15; i++)
        {
            var status = statuses[rand.Next(statuses.Length)];
            var c = new Case
            {
                CaseNo = $"C{i:D5}",
                InvoiceNo = $"INV{DateTime.UtcNow:ddMM}/{DateTime.UtcNow.Year}{i:D3}",
                BuyerId = buyer.Id,
                BuyerName = buyer.Name,
                BuyerGst = buyer.GstNo!,
                BuyerSme = "Small",
                BuyerJurisdiction = "Maharashtra",
                BuyerPhone = buyer.MobileNo!,
                BuyerEmail = buyer.Email,
                SellerId = seller.Id,
                SellerName = seller.Name,
                SellerGst = seller.GstNo!,
                SellerSme = "Micro",
                SellerJurisdiction = "Gujarat",
                SellerPhone = seller.MobileNo!,
                SellerEmail = seller.Email,
                Amount = rand.Next(50000, 2000000),
                Currency = "INR",
                Status = status,
                CurrentStatus = status == "Pending" ? "Filed" : status,
                SamadhanAppNo = $"SAM{DateTime.UtcNow.Year}{i:D5}",
                FiledAt = DateTime.UtcNow.AddDays(-rand.Next(1, 90)),
                CL1_SellerInfo = true,
                CL2_BuyerInfo = true,
                CL3_EmOrUdyam = rand.Next(2) == 1,
                CL7_PurchaseOrder = rand.Next(2) == 1,
                CL8_Invoices = true,
            };

            db.Cases.Add(c);
            db.SaveChanges();

            db.CaseHistory.Add(new CaseHistory
            {
                CaseId = c.Id,
                Status = "Pending",
                Remarks = "Case filed",
                ChangedBy = buyer.Id,
                ChangedAt = c.FiledAt
            });

            if (status != "Pending")
            {
                db.CaseHistory.Add(new CaseHistory
                {
                    CaseId = c.Id,
                    Status = status,
                    Remarks = $"Moved to {status}",
                    ChangedBy = admin.Id,
                    ChangedAt = c.FiledAt.AddDays(rand.Next(1, 10))
                });
            }

            if (i <= 5)
            {
                db.Queries.Add(new Query
                {
                    CaseId = c.Id,
                    Text = $"Query regarding payment for Case {c.CaseNo}",
                    Status = i % 2 == 0 ? "Replied" : "Open",
                    RaisedBy = buyer.Id,
                    RaisedAt = c.FiledAt.AddDays(1),
                    Reply = i % 2 == 0 ? "Payment acknowledged." : null,
                    RepliedBy = i % 2 == 0 ? admin.Id : null,
                    RepliedAt = i % 2 == 0 ? c.FiledAt.AddDays(3) : null
                });
            }
        }

        db.AuditLogs.Add(new AuditLog
        {
            UserId = admin.Id,
            EventType = "Login",
            RefNo = admin.Email,
            Status = "Success",
            Details = "Admin seeded",
            Timestamp = DateTime.UtcNow
        });

        db.SaveChanges();
    }
}