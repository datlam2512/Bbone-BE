using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Bbone.Domain;
using SkiaSharp;

namespace Bbone.Tests;
public sealed class PublicImageUploadTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new();
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }
    private static byte[] Picture()
    {
        using var bitmap = new SKBitmap(40,30);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png,100);
        return data.ToArray();
    }
    private static async Task<HttpResponseMessage> Upload(HttpClient client, string kind, byte[] bytes, string type = "image/png")
    {
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        content.Add(file,"file","../../unsafe-name.png");
        return await client.PostAsync("/api/v1/admin/media/" + kind,content);
    }

    [Fact]
    public async Task Image_is_reencoded_publicly_available_and_can_be_saved_on_product_and_article()
    {
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var response = await Upload(admin,"products",Picture().Concat(Encoding.UTF8.GetBytes("<script>invalid-trailer</script>")).ToArray());
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var url = body.RootElement.GetProperty("url").GetString()!;
        Assert.StartsWith("/media/uploads/",url);
        Assert.EndsWith(".webp",url);
        var publicResponse = await fixture.CreateClient().GetAsync(url);
        publicResponse.EnsureSuccessStatusCode();
        Assert.Equal("image/webp",publicResponse.Content.Headers.ContentType!.MediaType);
        var bytes = await publicResponse.Content.ReadAsByteArrayAsync();
        Assert.DoesNotContain("invalid-trailer",Encoding.UTF8.GetString(bytes));
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        Assert.Equal(SKEncodedImageFormat.Webp,codec.EncodedFormat);
        Assert.Equal(40,codec.Info.Width);
        var product = await admin.PostAsJsonAsync("/api/v1/admin/products",new {sku="IMAGE-TEST",name="Image test product",category="Test",brand="BBONE",description="Test",imageUrl=url,price=100000,published=false,active=true,version=(Guid?)null});
        product.EnsureSuccessStatusCode();
        var article = await admin.PostAsJsonAsync("/api/v1/admin/articles",new {title="Image test article",slug="image-test-article",category="Test",content="Draft content",requiresMedicalReview=false,coverImageUrl=url,version=(Guid?)null});
        article.EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData(Roles.Customer,"products",false)]
    [InlineData(Roles.Commerce,"products",true)]
    [InlineData(Roles.Commerce,"clinics",false)]
    [InlineData(Roles.Editor,"articles",true)]
    [InlineData(Roles.Editor,"products",false)]
    [InlineData(Roles.Doctor,"articles",true)]
    [InlineData(Roles.Reviewer,"articles",false)]
    [InlineData(Roles.Finance,"products",false)]
    public async Task Upload_respects_catalog_roles(string role,string kind,bool allowed)
    {
        var client = await fixture.ClientAsync(await fixture.UserAsync(role));
        Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden,(await Upload(client,kind,Picture())).StatusCode);
    }

    [Fact]
    public async Task Rejects_spoofed_SVG_mismatched_content_empty_and_oversize_files()
    {
        var client = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(client,"products",Encoding.UTF8.GetBytes("<svg onload='alert(1)'/>"),"image/png")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(client,"products",Picture(),"image/svg+xml")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(client,"products",Picture(),"image/webp")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(client,"products",[])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(client,"products",new byte[5*1024*1024+1])).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await Upload(client,"unknown",Picture())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await Upload(fixture.CreateClient(),"products",Picture())).StatusCode);
    }

    [Fact]
    public async Task Clinic_cover_updates_existing_profile_without_erasing_text_or_gallery_and_checks_profile_version()
    {
        var slot = await fixture.SlotAsync();
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var profileResponse = await admin.PutAsJsonAsync($"/api/v1/admin/clinics/{slot.ClinicId}/profile",new {introduction="Keep introduction",images=new[]{"/media/old.png","/media/gallery.png"},amenities=new[]{"Parking"},workingHours="08:00-17:00",bookingPolicy="By appointment",version=(Guid?)null});
        profileResponse.EnsureSuccessStatusCode();
        using var profile = JsonDocument.Parse(await profileResponse.Content.ReadAsStringAsync());
        var version = profile.RootElement.GetProperty("version").GetGuid();
        var clinic = await fixture.GetAsync<Clinic>(slot.ClinicId);
        var saved = await admin.PutAsJsonAsync($"/api/v1/admin/clinics/{clinic.Id}",new {clinic.Name,clinic.Address,clinic.Phone,clinic.Latitude,clinic.Longitude,clinic.Active,clinic.Version,imageUrl="/media/new.webp",profileVersion=version});
        saved.EnsureSuccessStatusCode();
        using var current = JsonDocument.Parse(await admin.GetStringAsync($"/api/v1/clinics/{clinic.Id}/profile"));
        Assert.Equal("Keep introduction",current.RootElement.GetProperty("introduction").GetString());
        Assert.Equal("[\"/media/new.webp\",\"/media/gallery.png\"]",current.RootElement.GetProperty("imagesJson").GetString());
        var updated = await fixture.GetAsync<Clinic>(clinic.Id);
        var stale = await admin.PutAsJsonAsync($"/api/v1/admin/clinics/{clinic.Id}",new {updated.Name,updated.Address,updated.Phone,updated.Latitude,updated.Longitude,updated.Active,updated.Version,imageUrl="/media/stale.webp",profileVersion=version});
        Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);
    }
}
