using LicenseManager.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LicenseManager.Tests;

public class PurchaseServiceTests
{
    [Fact]
    public async Task Purchase_uses_database_price_and_keeps_snapshot_and_license_key()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var context = database.Open();
        var service = new PurchaseService(context);
        var checkout = await service.GetCheckoutAsync(1);
        Assert.Equal(47m, checkout!.Price);
        int id = (await service.CreateOrderAsync("client-a", 1))!.Value;
        Assert.Empty(await context.Licenses.ToListAsync());
        Assert.Equal(OrderPaymentStatus.Pending, (await service.GetOrderAsync("client-a", id))!.PaymentStatus);

        var product = await context.Products.FindAsync(1);
        product!.Price = 99m;
        await context.SaveChangesAsync();
        Assert.Equal(PurchaseOutcome.Paid, await service.PayAsync("client-a", id));
        var first = Assert.Single(await context.Licenses.AsNoTracking().ToListAsync());
        Assert.Equal(3, first.DownloadLimit);
        Assert.Equal(PurchaseOutcome.AlreadyPaid, await service.PayAsync("client-a", id));
        Assert.Equal(PurchaseOutcome.AlreadyPaid, await service.CancelAsync("client-a", id));
        Assert.Equal(first.LicenseKey, Assert.Single(await context.Licenses.AsNoTracking().ToListAsync()).LicenseKey);
        Assert.Equal(47m, (await service.GetOrderAsync("client-a", id))!.Total);
    }

    [Fact]
    public async Task Cancel_is_terminal_and_other_client_cannot_access_orders_or_licenses()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var context = database.Open();
        var service = new PurchaseService(context);
        int id = (await service.CreateOrderAsync("client-a", 1))!.Value;
        Assert.Null(await service.GetOrderAsync("client-b", id));
        Assert.Equal(PurchaseOutcome.NotFound, await service.PayAsync("client-b", id));
        Assert.Equal(PurchaseOutcome.NotFound, await service.CancelAsync("client-b", id));
        Assert.Equal(PurchaseOutcome.Cancelled, await service.CancelAsync("client-a", id));
        Assert.Equal(PurchaseOutcome.AlreadyCancelled, await service.CancelAsync("client-a", id));
        Assert.Equal(PurchaseOutcome.AlreadyCancelled, await service.PayAsync("client-a", id));
        Assert.Empty(await context.Licenses.ToListAsync());

        int paid = (await service.CreateOrderAsync("client-a", 2))!.Value;
        await service.PayAsync("client-a", paid);
        int licenseId = (await context.Licenses.SingleAsync()).LicenseId;
        Assert.Null(await service.GetLicenseAsync("client-b", licenseId));
        Assert.NotNull(await service.GetLicenseAsync("client-a", licenseId));
        Assert.Empty((await service.GetLicensesAsync("client-b", null, null, 1)).Items);
        Assert.Empty((await service.GetOrdersAsync("client-b", null, 1)).Items);
        Assert.Null(await service.CreateOrderAsync("client-a", int.MaxValue));
        Assert.Null(await service.GetCheckoutAsync(int.MaxValue));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Stale_pending_actions_keep_first_committed_terminal_state(bool firstPays, bool secondPays)
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        int id;
        await using (var seed = database.Open())
            id = (await new PurchaseService(seed).CreateOrderAsync("client-a", 1))!.Value;

        await using var first = database.Open();
        await using var second = database.Open();
        // Abu kontekstai skaito Pending prieš pirmą įrašymą. EF privalo tikrinti originalią būseną.
        await first.Orders.Include(order => order.Items).SingleAsync(order => order.OrderId == id);
        await second.Orders.Include(order => order.Items).SingleAsync(order => order.OrderId == id);
        var firstService = new PurchaseService(first);
        var secondService = new PurchaseService(second);
        Assert.Equal(firstPays ? PurchaseOutcome.Paid : PurchaseOutcome.Cancelled,
            await Act(firstService, id, firstPays));
        Assert.Equal(firstPays ? PurchaseOutcome.AlreadyPaid : PurchaseOutcome.AlreadyCancelled,
            await Act(secondService, id, secondPays));
        await AssertFinalState(database, id, firstPays);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Overlapping_pay_and_pay_or_cancel_have_one_atomic_winner(bool secondPays)
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        int id;
        await using (var seed = database.Open())
            id = (await new PurchaseService(seed).CreateOrderAsync("client-a", 1))!.Value;

        // Užtvara prie SaveChanges užtikrina, kad abu veiksmai jau perskaitė Pending.
        var barrier = new SaveBarrier();
        await using var first = database.Open(barrier);
        await using var second = database.Open(barrier);
        var outcomes = await Task.WhenAll(
            Task.Run(() => Act(new PurchaseService(first), id, true)),
            Task.Run(() => Act(new PurchaseService(second), id, secondPays)));
        Assert.DoesNotContain(PurchaseOutcome.Retry, outcomes);
        Assert.Single(outcomes, outcome => outcome is PurchaseOutcome.Paid or PurchaseOutcome.Cancelled);
        await using var verify = database.Open();
        bool paid = (await verify.Orders.SingleAsync()).PaymentStatus == OrderPaymentStatus.Paid;
        if (secondPays) Assert.True(paid);
        await AssertFinalState(database, id, paid);
    }

    [Fact]
    public async Task License_insert_failure_rolls_back_status_and_all_new_licenses()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        int id;
        await using (var seed = database.Open())
        {
            // Kelios eilutės tikrina transakcijos invariantą; UI ir toliau perka vieną produktą.
            var order = new Order("client-a");
            order.AddItem(new OrderItem(1, 47m));
            order.AddItem(new OrderItem(2, 57m));
            seed.Orders.Add(order);
            await seed.SaveChangesAsync();
            id = order.OrderId;
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER FailSecondLicense BEFORE INSERT ON Licenses
                WHEN NEW.ProductId = 2 BEGIN SELECT RAISE(ABORT, 'test failure'); END;
                """);
        }
        await using (var context = database.Open())
            await Assert.ThrowsAsync<DbUpdateException>(() => new PurchaseService(context).PayAsync("client-a", id));
        await using var verify = database.Open();
        Assert.Equal(OrderPaymentStatus.Pending, (await verify.Orders.SingleAsync()).PaymentStatus);
        Assert.Empty(await verify.Licenses.ToListAsync());
    }

    [Fact]
    public async Task Database_unique_index_rejects_second_license_for_same_item()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var context = database.Open();
        var service = new PurchaseService(context);
        int id = (await service.CreateOrderAsync("client-a", 1))!.Value;
        await service.PayAsync("client-a", id);
        context.ChangeTracker.Clear();
        context.Licenses.Add(new License(await context.OrderItems.SingleAsync(), 3));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        await using var verify = database.Open();
        Assert.Single(await verify.Licenses.ToListAsync());
    }

    [Fact]
    public async Task Each_item_receives_one_license_and_lists_are_filtered_and_bounded()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var context = database.Open();
        var order = new Order("client-a");
        for (int i = 0; i < 21; i++) order.AddItem(new OrderItem(i == 0 ? 2 : 1, 47m));
        context.Orders.Add(order);
        await context.SaveChangesAsync();
        var service = new PurchaseService(context);
        Assert.Equal(PurchaseOutcome.Paid, await service.PayAsync("client-a", order.OrderId));
        var keys = await context.Licenses.AsNoTracking().OrderBy(license => license.LicenseId)
            .Select(license => license.LicenseKey).ToListAsync();
        Assert.Equal(21, keys.Count);
        Assert.Equal(21, keys.Distinct().Count());
        Assert.Equal(PurchaseOutcome.AlreadyPaid, await service.PayAsync("client-a", order.OrderId));
        Assert.Equal(keys, await context.Licenses.AsNoTracking().OrderBy(license => license.LicenseId)
            .Select(license => license.LicenseKey).ToListAsync());
        var firstPage = await service.GetLicensesAsync("client-a", null, null, 1);
        Assert.Equal(20, firstPage.Items.Count);
        Assert.True(firstPage.HasNext);
        Assert.Single((await service.GetLicensesAsync("client-a", null, null, 2)).Items);
        Assert.Single((await service.GetLicensesAsync("client-a", "Viral", true, 1)).Items);
        Assert.Empty((await service.GetLicensesAsync("client-a", null, false, 1)).Items);
        Assert.Empty((await service.GetOrdersAsync("client-a", OrderPaymentStatus.Pending, 1)).Items);
        Assert.Single((await service.GetOrdersAsync("client-a", OrderPaymentStatus.Paid, 1)).Items);
    }

    private static Task<PurchaseOutcome> Act(PurchaseService service, int id, bool pay) =>
        pay ? service.PayAsync("client-a", id) : service.CancelAsync("client-a", id);

    [Fact]
    public async Task Busy_database_returns_retry_and_can_be_paid_after_lock_is_released()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var context = database.Open();
        var service = new PurchaseService(context);
        int id = (await service.CreateOrderAsync("client-a", 1))!.Value;
        await using (var blocker = new SqliteConnection(database.ConnectionString))
        {
            await blocker.OpenAsync();
            using var transaction = blocker.BeginTransaction();
            Assert.Equal(PurchaseOutcome.Retry, await service.PayAsync("client-a", id));
            transaction.Rollback();
        }
        await using (var verify = database.Open())
        {
            Assert.Equal(OrderPaymentStatus.Pending, (await verify.Orders.SingleAsync()).PaymentStatus);
            Assert.Empty(await verify.Licenses.ToListAsync());
        }
        Assert.Equal(PurchaseOutcome.Paid, await service.PayAsync("client-a", id));
        await AssertFinalState(database, id, true);
    }

    private static async Task AssertFinalState(PurchaseDatabase database, int id, bool paid)
    {
        await using var verify = database.Open();
        var order = await verify.Orders.SingleAsync(order => order.OrderId == id);
        Assert.Equal(paid ? OrderPaymentStatus.Paid : OrderPaymentStatus.Cancelled, order.PaymentStatus);
        Assert.Equal(paid ? 1 : 0, await verify.Licenses.CountAsync());
    }

    private sealed class SaveBarrier : SaveChangesInterceptor
    {
        private int arrivals;
        private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref arrivals) == 2) ready.TrySetResult();
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            return result;
        }
    }
}
