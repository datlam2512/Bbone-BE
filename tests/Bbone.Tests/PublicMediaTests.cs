using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Tests;

public sealed class PublicMediaTests
{
    [Theory]
    [InlineData("")]
    [InlineData("/media/demo/v1/products/joint-plus.png")]
    [InlineData("https://cdn.example.com/product.png")]
    public void Allows_public_catalogue_images(string url) => Assert.Equal(url, PublicMedia.ImageUrl(url));

    [Theory]
    [InlineData("/media/../private-evidence/file.png")]
    [InlineData("/media/%2e%2e/private.png")]
    [InlineData("/api/v1/admin/files")]
    [InlineData("http://example.com/image.png")]
    [InlineData("https://user:secret@example.com/image.png")]
    [InlineData("javascript:alert(1)")]
    public void Rejects_private_paths_and_unsafe_urls(string url) => Assert.Throws<BusinessException>(() => PublicMedia.ImageUrl(url));
}
