using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        // Visa reikalinga šio konstruktoriaus funkcija yra perduoti nustatymus tėvinei klasei, todėl čia nėra jokio kodo.
    }

    // Products suteikia prieigą prie produktų įrašų (čia Products yra AppDbContext property):
    public DbSet<Product> Products => Set<Product>(); // Leidžia dirbti su duomenų bazėje saugomais produktais

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<License> Licenses => Set<License>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductRelease> ProductReleases => Set<ProductRelease>();
    public DbSet<LicensePlan> LicensePlans => Set<LicensePlan>();
    public DbSet<DownloadTicket> DownloadTickets => Set<DownloadTicket>();
    public DbSet<DownloadAttempt> DownloadAttempts => Set<DownloadAttempt>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (ChangeTracker.Entries<AuditEntry>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Audito įrašų keisti negalima.");
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<DownloadTicket>().HasIndex(x=>x.TokenHash).IsUnique();
        modelBuilder.Entity<DownloadTicket>().HasOne(x=>x.License).WithMany().HasForeignKey(x=>x.LicenseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DownloadTicket>().HasOne(x=>x.ProductRelease).WithMany().HasForeignKey(x=>x.ProductReleaseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DownloadTicket>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DownloadTicket>().HasIndex(x=>new{x.ClientId,x.LicenseId,x.ExpiresAtUtc});
        modelBuilder.Entity<DownloadAttempt>().HasOne(x=>x.License).WithMany().HasForeignKey(x=>x.LicenseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DownloadAttempt>().HasOne(x=>x.ProductRelease).WithMany().HasForeignKey(x=>x.ProductReleaseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DownloadAttempt>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DownloadAttempt>().HasIndex(x=>new{x.ClientId,x.CreatedAtUtc});
        modelBuilder.Entity<LicensePlan>().HasIndex(x => x.NormalizedName).IsUnique();
        modelBuilder.Entity<LicensePlan>().HasData(new LicensePlan { Id=1,Name="Standartinis",NormalizedName="STANDARTINIS",DownloadLimit=3 });
        modelBuilder.Entity<Product>().Property(x => x.DefaultLicensePlanId).HasDefaultValue(1);
        modelBuilder.Entity<Product>().HasOne(x => x.DefaultLicensePlan).WithMany().HasForeignKey(x=>x.DefaultLicensePlanId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<License>().Property(x=>x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<License>().Property(x=>x.PlanName).HasDefaultValue("Standartinis");
        modelBuilder.Entity<ProductRelease>().Property(x => x.VersionLabel).UseCollation("NOCASE");
        modelBuilder.Entity<ProductRelease>().HasIndex(x => new { x.ProductId, x.VersionLabel }).IsUnique();
        modelBuilder.Entity<ProductRelease>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ProductRelease>().Property(x => x.Status).IsConcurrencyToken();
        modelBuilder.Entity<Category>().HasIndex(x => x.NormalizedName).IsUnique();
        modelBuilder.Entity<Category>().HasData(new Category { Id = 1, Name = "Be kategorijos", NormalizedName = "BE KATEGORIJOS" });
        modelBuilder.Entity<Product>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Product>().Property(x => x.CategoryId).HasDefaultValue(1);
        modelBuilder.Entity<Product>().Property(x => x.Kind).HasDefaultValue("Presetai");
        modelBuilder.Entity<Product>().Property(x => x.Compatibility).HasDefaultValue("After Effects");
        modelBuilder.Entity<Product>().Property(x => x.CoverPath).HasDefaultValue("/images/product-cover.svg");
        modelBuilder.Entity<AuditEntry>().HasIndex(x => x.CreatedAtUtc);
        modelBuilder.Entity<AuditEntry>().HasIndex(x => new { x.EntityType, x.EntityId });

        // SQLite tikrina pradinę būseną UPDATE WHERE sąlygoje; rowversion nereikia.
        modelBuilder.Entity<Order>()
            .Property(order => order.PaymentStatus)
            .IsConcurrencyToken();

        // Klientas gali turėti daug užsakymų.
        modelBuilder.Entity<Order>()
            .HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(order => order.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Užsakymas turi daug eilučių.
        // Kiekviena eilutė priklauso vienam užsakymui.
        modelBuilder.Entity<Order>()
            .HasMany(order => order.Items)
            .WithOne(item => item.Order)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        // EF Core turi naudoti tikrąjį privatų sąrašą.
        modelBuilder.Entity<Order>()
            .Navigation(order => order.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Produktas gali būti daugelyje užsakymo eilučių.
        modelBuilder.Entity<OrderItem>()
            .HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Vienai užsakymo eilutei gali priklausyti
        // daugiausia viena licencija.
        modelBuilder.Entity<License>()
            .HasOne(license => license.OrderItem)
            .WithOne()
            .HasForeignKey<License>(license => license.OrderItemId)
            .OnDelete(DeleteBehavior.Restrict);

        // Licencijoje jau turimas ProductId taip pat susiejamas su produktu.
        modelBuilder.Entity<License>()
            .HasOne<Product>()
            .WithMany()
            .HasForeignKey(license => license.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Licencijos raktas duomenų bazėje turi būti unikalus.
        modelBuilder.Entity<License>()
            .HasIndex(license => license.LicenseKey)
            .IsUnique();

        modelBuilder.Entity<Product>().HasData(
            new Product(1, "Shake Presets", 47m),
            new Product(2, "Viral Transitions", 57m),
            new Product(3, "Impact Presets", 57m)
        );
    }
}
