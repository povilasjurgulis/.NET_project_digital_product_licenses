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
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<CartState> CartStates => Set<CartState>();
    public DbSet<Notification> Notifications => Set<Notification>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (ChangeTracker.Entries<AuditEntry>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Audito įrašų keisti negalima.");
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ProductMedia>().HasOne(x=>x.Product).WithMany().HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ProductMedia>().HasIndex(x=>new{x.ProductId,x.IsCover,x.DisplayOrder});
        modelBuilder.Entity<Product>().Property(x=>x.MediaRevision).IsConcurrencyToken();
        modelBuilder.Entity<ExchangeRateSet>().HasKey(x=>x.Id);
        modelBuilder.Entity<ExchangeRateRefresh>().HasKey(x=>x.Id);
        modelBuilder.Entity<CurrencyPreference>().HasKey(x=>x.ClientId);
        modelBuilder.Entity<CurrencyPreference>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApiKey>().HasIndex(x => x.ReplacesKeyId).IsUnique();
        modelBuilder.Entity<ApiKey>().HasOne<ApiKey>().WithMany().HasForeignKey(x => x.ReplacesKeyId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GrantImportBatch>().HasKey(x => x.Id);
        modelBuilder.Entity<GrantImportBatch>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.AdministratorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GrantImportRow>().HasKey(x => new { x.GrantImportBatchId, x.RowNumber });
        modelBuilder.Entity<GrantImportRow>().HasOne<GrantImportBatch>().WithMany().HasForeignKey(x => x.GrantImportBatchId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LicenseReminder>().HasKey(x => new { x.LicenseId, x.ExpiryVersion, x.Kind });
        modelBuilder.Entity<LicenseReminder>().HasOne<License>().WithMany().HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReminderRun>().HasKey(x => x.Id);
        modelBuilder.Entity<RenewalOffer>().Property(x => x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<RenewalOffer>().HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.LicensePlanId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RenewalPrice>().HasKey(x => new { x.RenewalOfferId, x.Currency });
        modelBuilder.Entity<RenewalPrice>().HasOne<RenewalOffer>().WithMany(x => x.Prices).HasForeignKey(x => x.RenewalOfferId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RenewalPrice>().ToTable(t => t.HasCheckConstraint("CK_RenewalPrice_Amount", "AmountMinor >= 0 AND length(Currency)=3"));
        modelBuilder.Entity<RenewalPurchase>().HasKey(x => x.OrderId);
        modelBuilder.Entity<RenewalPurchase>().HasOne(x => x.Order).WithOne(x => x.Renewal).HasForeignKey<RenewalPurchase>(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RenewalPurchase>().HasOne(x => x.License).WithMany().HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RenewalHistory>().HasKey(x => x.OrderId);
        modelBuilder.Entity<RenewalHistory>().HasOne(x => x.Purchase).WithOne().HasForeignKey<RenewalHistory>(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<License>().Property(x => x.ExpiryVersion).HasDefaultValue("legacy");
        modelBuilder.Entity<DemoSeedRun>().HasKey(x=>x.Id);
        modelBuilder.Entity<ProductBundle>().Property(x=>x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<BundleComponent>().HasKey(x=>new{x.ProductBundleId,x.ProductId});
        modelBuilder.Entity<BundleComponent>().HasOne<ProductBundle>().WithMany(x=>x.Components).HasForeignKey(x=>x.ProductBundleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BundleComponent>().HasOne(x=>x.Product).WithMany().HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BundlePrice>().HasKey(x=>new{x.ProductBundleId,x.Currency});
        modelBuilder.Entity<BundlePrice>().HasOne<ProductBundle>().WithMany(x=>x.Prices).HasForeignKey(x=>x.ProductBundleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BundlePrice>().ToTable(t=>t.HasCheckConstraint("CK_BundlePrice_Amount","AmountMinor >= 0 AND length(Currency)=3"));
        modelBuilder.Entity<BundleCartItem>().HasIndex(x=>new{x.ClientId,x.ProductBundleId}).IsUnique();
        modelBuilder.Entity<BundleCartItem>().HasOne(x=>x.Bundle).WithMany().HasForeignKey(x=>x.ProductBundleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BundleCartItem>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApiKey>().HasIndex(x=>x.SecretHash).IsUnique();
        modelBuilder.Entity<ApiKey>().HasIndex(x=>new{x.OwnerId,x.Id});
        modelBuilder.Entity<ApiKey>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApiKey>().Property(x=>x.Name).HasMaxLength(80);
        modelBuilder.Entity<ApiKey>().Property(x=>x.SecretHash).HasMaxLength(64);
        modelBuilder.Entity<Product>().Property(x=>x.HasEurPrice).HasDefaultValue(true);
        modelBuilder.Entity<ProductPrice>().HasKey(x=>new{x.ProductId,x.Currency});
        modelBuilder.Entity<ProductPrice>().HasOne<Product>().WithMany(x=>x.CurrencyPrices).HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ProductPrice>().ToTable(t=>t.HasCheckConstraint("CK_ProductPrice_Currency", "Currency <> 'EUR' AND length(Currency) = 3 AND AmountMinor >= 0"));
        modelBuilder.Entity<AdminSeenItem>().HasKey(x=>new{x.AdminId,x.Kind,x.EntityId});
        modelBuilder.Entity<AdminSeenItem>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.AdminId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Review>().Property(x=>x.CustomerActivityVersion).HasDefaultValue(1L);
        modelBuilder.Entity<CartState>().Property(x=>x.Currency).HasDefaultValue("EUR");
        modelBuilder.Entity<Order>().Property(x=>x.Currency).HasDefaultValue("EUR");
        modelBuilder.Entity<Coupon>().Property(x=>x.Currency).HasDefaultValue("EUR");
        modelBuilder.Entity<Coupon>().Property(x=>x.MinimumCurrency).HasDefaultValue("EUR");
        modelBuilder.Entity<Review>().HasIndex(x=>new{x.ClientId,x.ProductId}).IsUnique().HasFilter("\"IsDeleted\" = 0");
        modelBuilder.Entity<Review>().Property(x=>x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<Review>().Property(x=>x.Text).HasMaxLength(2000);
        modelBuilder.Entity<Review>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Review>().HasOne(x=>x.Product).WithMany().HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>().HasIndex(x=>new{x.ClientId,x.EventKey}).IsUnique();
        modelBuilder.Entity<Notification>().HasIndex(x=>new{x.ClientId,x.ReadAtUtc,x.Id});
        modelBuilder.Entity<Notification>().HasOne<IdentityUser>().WithMany().HasForeignKey(x=>x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>().Property(x=>x.EventKey).HasMaxLength(150);
        modelBuilder.Entity<SupportTicket>().Property(x => x.Revision).IsConcurrencyToken();
        modelBuilder.Entity<SupportTicket>().Property(x => x.Subject).HasMaxLength(150);
        modelBuilder.Entity<SupportTicket>().HasIndex(x => new { x.ClientId, x.UpdatedAtUtc });
        modelBuilder.Entity<SupportTicket>().HasIndex(x => x.LicenseId).IsUnique().HasFilter("\"Kind\" = 1 AND \"Decision\" = 0");
        modelBuilder.Entity<SupportTicket>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SupportTicket>().HasOne(x => x.License).WithMany().HasForeignKey(x => x.LicenseId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SupportMessage>().Property(x => x.Text).HasMaxLength(2000);
        modelBuilder.Entity<SupportMessage>().HasIndex(x => new { x.SupportTicketId, x.Id });
        modelBuilder.Entity<SupportMessage>().HasOne<SupportTicket>().WithMany().HasForeignKey(x => x.SupportTicketId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SupportMessage>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Coupon>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Coupon>().Property(x => x.Code).HasMaxLength(40);
        modelBuilder.Entity<Coupon>().Property(x => x.Value).HasConversion(x => Money.Cents(x), x => Money.Euros(x));
        modelBuilder.Entity<Coupon>().Property(x => x.MinimumTotal).HasConversion(x => Money.Cents(x), x => Money.Euros(x));
        modelBuilder.Entity<Coupon>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Coupon>().HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CouponRedemption>().HasIndex(x => x.OrderId).IsUnique();
        modelBuilder.Entity<CouponRedemption>().HasIndex(x => new { x.CouponId, x.ClientId });
        modelBuilder.Entity<CouponRedemption>().HasOne<Coupon>().WithMany().HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CouponRedemption>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CouponRedemption>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Product>().Property(x => x.Price).HasConversion(x => Money.Cents(x), x => Money.Euros(x));
        modelBuilder.Entity<OrderItem>().Property(x => x.PriceAtTheTime).HasConversion(x => Money.Cents(x), x => Money.Euros(x));
        modelBuilder.Entity<Order>().Property(x => x.Discount).HasConversion(x => Money.Cents(x), x => Money.Euros(x));
        modelBuilder.Entity<Order>().HasIndex(x => new { x.ClientId, x.CheckoutKey }).IsUnique();
        modelBuilder.Entity<Order>().Property(x => x.CheckoutKey).HasMaxLength(32);
        modelBuilder.Entity<CartItem>().HasIndex(x => new { x.ClientId, x.ProductId }).IsUnique();
        modelBuilder.Entity<CartItem>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CartItem>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CartState>().HasKey(x => x.ClientId);
        modelBuilder.Entity<CartState>().HasOne<IdentityUser>().WithOne().HasForeignKey<CartState>(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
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
        modelBuilder.Entity<Product>().Property(x => x.Compatibility).HasDefaultValue("");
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
            new Product(1, "Shake Presets", 47m){Compatibility="After Effects"},
            new Product(2, "Viral Transitions", 57m){Compatibility="After Effects"},
            new Product(3, "Impact Presets", 57m){Compatibility="After Effects"}
        );
    }
}
