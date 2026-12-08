using System.IO.Compression;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class DemoSeedService(AppDbContext db,UserManager<IdentityUser> users,RoleManager<IdentityRole> roles,
    IFileStorage storage,AuditService audit,TimeProvider clock,IHostEnvironment environment,IConfiguration configuration)
{
    public static readonly string[] Emails=["demo-admin@creatorvault.example.test","demo-alex@creatorvault.example.test","demo-sam@creatorvault.example.test"];
    public async Task<bool> RunAsync()
    {
        if(!environment.IsDevelopment())throw new InvalidOperationException("Demo seed is only available in Development.");
        if(await db.Set<DemoSeedRun>().AnyAsync(x=>x.Id=="creatorvault-v1"))return false;
        string password=configuration["Demo:Password"]??throw new InvalidOperationException("Set Demo:Password through User Secrets or the environment.");
        var files=new List<string>();
        try {
            await using var tx=await db.Database.BeginTransactionAsync();
            // Recheck under SQLite's write lock; a repeat never changes passwords or real records.
            if(await db.Set<DemoSeedRun>().AnyAsync(x=>x.Id=="creatorvault-v1"))return false;
            if(await db.Users.AnyAsync(x=>Emails.Contains(x.Email!)) || await db.Products.AnyAsync(x=>x.Name.StartsWith("[Demo]")) || await db.Set<Coupon>().AnyAsync(x=>x.Code.StartsWith("CV-DEMO")))
                throw new InvalidOperationException("Demo names already exist without the seed marker. Use a fresh demo database; existing records were not changed.");
            var accounts=new List<IdentityUser>();
            foreach(string email in Emails){
                var user=new IdentityUser(email){Email=email,EmailConfirmed=true};
                Check(await users.CreateAsync(user,password));accounts.Add(user);
            }
            if(!await roles.RoleExistsAsync("Admin"))Check(await roles.CreateAsync(new IdentityRole("Admin")));
            Check(await users.AddToRoleAsync(accounts[0],"Admin"));
            var categories=new[]{new Category{Name="[Demo] Motion",NormalizedName="[DEMO] MOTION"},new Category{Name="[Demo] Colour",NormalizedName="[DEMO] COLOUR"},new Category{Name="[Demo] Textures",NormalizedName="[DEMO] TEXTURES"}};
            db.AddRange(categories);var plan=new LicensePlan{Name="[Demo] Standard",NormalizedName="[DEMO] STANDARD",DownloadLimit=2};db.Add(plan);await db.SaveChangesAsync();
            var products=new List<Product>();
            for(int i=0;i<12;i++){
                var p=new Product($"[Demo] {new[]{"Motion","Colour","Texture"}[i%3]} pack {i+1:00}",10m+i){Description="A small demonstration product. Contains sample text only.",Kind="Presets",CategoryId=categories[i%3].Id,DefaultLicensePlanId=plan.Id};
                p.CurrencyPrices.Add(new(){Currency="USD",AmountMinor=1400+i*100});p.CurrencyPrices.Add(new(){Currency="GBP",AmountMinor=900+i*100});
                db.Add(p);products.Add(p);
            }
            await db.SaveChangesAsync();
            db.Add(new ProductBundle{Name="[Demo] Motion duo",Description="Two sample products, one bundle price.",
                Components=[new(){ProductId=products[0].Id},new(){ProductId=products[1].Id}],
                Prices=[new(){Currency="EUR",AmountMinor=1501},new(){Currency="USD",AmountMinor=1901},new(){Currency="GBP",AmountMinor=1301}]});
            DateTime now=clock.GetUtcNow().UtcDateTime;
            // Explicit demo publication, never an upload hook. Ordinary uploads still create drafts.
            for(int i=0;i<products.Count;i++){
                int versions=i==0?2:1;
                for(int v=1;v<=versions;v++){
                    using var zip=CreateZip($"CreatorVault demo: {products[i].Name}, version {v}. No commercial files.");
                    var file=await storage.StoreAsync(zip,$"demo-pack-{i+1}-v{v}.zip");files.Add(file.Key);
                    db.Add(new ProductRelease{ProductId=products[i].Id,VersionLabel=$"{v}.0",Changelog="Demonstration release.",StorageKey=file.Key,OriginalFileName=file.Name,SizeBytes=file.SizeBytes,Sha256=file.Sha256,
                        Status=i==11?ReleaseStatus.Draft:ReleaseStatus.Published,CreatedAtUtc=now,PublishedAtUtc=i==11?null:now});
                }
            }
            db.AddRange(new Coupon{Code="CV-DEMO20",Kind=CouponKind.Percentage,Value=20},new Coupon{Code="CV-DEMO5",Kind=CouponKind.Fixed,Value=5,Currency="EUR",MinimumCurrency="EUR"});
            for(int i=0;i<6;i++){
                var order=new Order(accounts[i%2+1].Id){Currency=i==1?"USD":"EUR"};
                var item=new OrderItem(products[i].Id,i==1?14:products[i].Price);item.Snapshot(products[i]);order.AddItem(item);
                if(i==4)order.Cancel();else if(i!=5){order.MarkAsPaid();var license=new License(item,now);if(i==2)license.Suspend();if(i==3)license.ChangeExpiry(now.AddDays(-1));db.Add(license);}
                db.Add(order);
            }
            await db.SaveChangesAsync();
            var owned=await db.Licenses.Include(x=>x.OrderItem).ThenInclude(x=>x.Order).Where(x=>x.OrderItem.Order.ClientId==accounts[1].Id).OrderBy(x=>x.LicenseId).FirstAsync();
            while(owned.TryUseDownload()) { }
            var ticket=new SupportTicket{ClientId=accounts[1].Id,LicenseId=owned.LicenseId,Kind=SupportKind.DownloadReset,Subject=$"Download reset — {owned.OrderItem.ProductName}",CreatedAtUtc=now,UpdatedAtUtc=now};
            db.Add(ticket);await db.SaveChangesAsync();
            var message=new SupportMessage{SupportTicketId=ticket.Id,AuthorId=accounts[1].Id,Text="Please reset my demo download allowance for another device.",CreatedAtUtc=now};db.Add(message);await db.SaveChangesAsync();ticket.CustomerActivityVersion=message.Id;
            db.Add(new SupportTicket{ClientId=accounts[2].Id,Subject="Demo installation question",Status=SupportStatus.Resolved,CreatedAtUtc=now,UpdatedAtUtc=now});
            db.Add(new Review{ClientId=accounts[1].Id,ProductId=owned.ProductId,Rating=5,Text="Useful demonstration pack.",CreatedAtUtc=now,UpdatedAtUtc=now});
            db.Add(new Notification{ClientId=accounts[1].Id,EventKey="demo:ready",Title="Your demo library is ready",Body="Open My Library to explore your products.",Url="/Licenses",CreatedAtUtc=now});
            db.Add(new DemoSeedRun{Id="creatorvault-v1",CompletedAtUtc=now});
            audit.Record("Demo.Seeded","DemoSeedRun","creatorvault-v1","Explicit Development demo seed","","12 products; 3 demo accounts; private sample ZIPs",systemActor:"system:demo-seed");
            await db.SaveChangesAsync();await tx.CommitAsync();return true;
        }
        catch {foreach(string file in files)storage.Delete(file);throw;}
    }
    private static void Check(IdentityResult result)
    {if(!result.Succeeded)throw new InvalidOperationException("Demo identity setup failed: "+string.Join("; ",result.Errors.Select(x=>x.Description)));}
    public static MemoryStream CreateZip(string text)
    {
        var stream=new MemoryStream();
        using(var archive=new ZipArchive(stream,ZipArchiveMode.Create,true))
        using(var writer=new StreamWriter(archive.CreateEntry("README.txt").Open()))writer.Write(text);
        stream.Position=0;return stream;
    }
}
