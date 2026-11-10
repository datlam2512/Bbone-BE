using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Domain;
using SkiaSharp;

namespace Bbone.Tests;
public sealed class MediaLibraryAndAdminTests : IAsyncLifetime
{
    private readonly ApiFixture fixture=new();
    public Task InitializeAsync()=>fixture.InitializeAsync();
    public Task DisposeAsync(){fixture.Dispose();return Task.CompletedTask;}
    [Fact]
    public async Task Library_reuses_public_images_and_only_admin_can_archive_unused_images_without_breaking_links()
    {
        var admin=await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var editor=await fixture.ClientAsync(await fixture.UserAsync(Roles.Editor));
        using var bitmap=new SKBitmap(20,20);bitmap.Erase(SKColors.Blue);
        using var image=SKImage.FromBitmap(bitmap);using var bytes=image.Encode(SKEncodedImageFormat.Png,100);
        using var form=new MultipartFormDataContent();var file=new ByteArrayContent(bytes.ToArray());file.Headers.ContentType=new MediaTypeHeaderValue("image/png");form.Add(file,"file","picture.png");
        (await admin.PostAsync("/api/v1/admin/media/products",form)).EnsureSuccessStatusCode();
        using var list=JsonDocument.Parse(await editor.GetStringAsync("/api/v1/admin/media"));
        var row=list.RootElement.GetProperty("items")[0];var id=row.GetProperty("id").GetGuid();var url=row.GetProperty("url").GetString();
        Assert.Empty(row.GetProperty("usageKinds").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden,(await editor.PostAsJsonAsync($"/api/v1/admin/media/{id}/archive",new{archived=true})).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await admin.PostAsJsonAsync($"/api/v1/admin/media/{id}/archive",new{archived=true})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await fixture.CreateClient().GetAsync(url)).StatusCode);
        using var active=JsonDocument.Parse(await admin.GetStringAsync("/api/v1/admin/media"));Assert.Equal(0,active.RootElement.GetProperty("total").GetInt32());
        using var archived=JsonDocument.Parse(await admin.GetStringAsync("/api/v1/admin/media?archived=true"));Assert.Equal(1,archived.RootElement.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent,(await admin.PostAsJsonAsync($"/api/v1/admin/media/{id}/archive",new{archived=false})).StatusCode);
        var product=await fixture.ProductAsync();await fixture.SetAsync<Product>(product.Id,p=>p.ImageUrl=url!);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/v1/admin/media/{id}/archive",new{archived=true})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await fixture.CreateClient().GetAsync("/api/v1/admin/media")).StatusCode);
    }
    [Fact]
    public async Task Access_editor_loads_existing_clinic_grants_and_is_admin_only()
    {
        var slot=await fixture.SlotAsync();
        var admin=await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        using var access=JsonDocument.Parse(await admin.GetStringAsync($"/api/v1/admin/users/{slot.DoctorId}/access"));
        Assert.Contains(access.RootElement.GetProperty("clinicIds").EnumerateArray(),x=>x.GetGuid()==slot.ClinicId);
        Assert.Equal("Doctor",access.RootElement.GetProperty("user").GetProperty("role").GetString());
        var customer=await fixture.ClientAsync(await fixture.UserAsync());
        Assert.Equal(HttpStatusCode.Forbidden,(await customer.GetAsync($"/api/v1/admin/users/{slot.DoctorId}/access")).StatusCode);
    }
    [Fact]
    public async Task Closure_preview_lists_affected_appointments_only_for_authorized_clinic_manager()
    {
        var slot=await fixture.SlotAsync();
        var customer=await fixture.ClientAsync(await fixture.UserAsync());
        using var holdRequest=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/appointments/holds/{slot.Id}");holdRequest.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());
        var holdResponse=await customer.SendAsync(holdRequest);holdResponse.EnsureSuccessStatusCode();
        using var hold=JsonDocument.Parse(await holdResponse.Content.ReadAsStringAsync());
        using var booking=new HttpRequestMessage(HttpMethod.Post,"/api/v1/appointments"){Content=JsonContent.Create(new{holdId=hold.RootElement.GetProperty("id").GetGuid(),patientName="Preview patient",phone="0901234567",note="",acceptedPrice=300000})};booking.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());
        (await customer.SendAsync(booking)).EnsureSuccessStatusCode();
        var url=$"/api/v1/staff/scheduling/closures/preview?clinicId={slot.ClinicId}&from={Uri.EscapeDataString(slot.StartsAt.AddHours(-1).ToString("O"))}&to={Uri.EscapeDataString(slot.EndsAt.AddHours(1).ToString("O"))}";
        var admin=await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        using var preview=JsonDocument.Parse(await admin.GetStringAsync(url));Assert.Single(preview.RootElement.EnumerateArray());
        Assert.Equal("Preview patient",preview.RootElement[0].GetProperty("patientName").GetString());
        var manager=await fixture.ClientAsync(await fixture.UserAsync(Roles.ClinicManager));
        Assert.Equal(HttpStatusCode.Forbidden,(await manager.GetAsync(url)).StatusCode);
    }
}
