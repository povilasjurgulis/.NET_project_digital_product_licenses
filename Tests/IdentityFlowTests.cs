using System.Net;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class IdentityFlowTests
{
    [Fact]
    public async Task Registration_is_real_identity_does_not_accept_role_and_ignores_external_return_url()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var client=factory.Anonymous();string form=await client.GetStringAsync("/Identity/Account/Register?returnUrl=https://example.test/evil");
        string password="T!a1"+Guid.NewGuid().ToString("N");
        var response=await Post(client,"/Identity/Account/Register?returnUrl=https://example.test/evil",form,
            ("Input.Email","registered@example.test"),("Input.Password",password),("Input.ConfirmPassword",password),("Role","Admin"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);Assert.Equal("/Products",response.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/Orders")).StatusCode);
        await using var db=database.Open();var user=await db.Users.SingleAsync(x=>x.NormalizedEmail=="REGISTERED@EXAMPLE.TEST");
        Assert.False(await db.UserRoles.AnyAsync(x=>x.UserId==user.Id));
    }
}
