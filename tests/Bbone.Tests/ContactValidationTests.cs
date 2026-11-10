using Bbone.Application;
using Bbone.Domain;
namespace Bbone.Tests;
public sealed class ContactValidationTests
{
    [Theory]
    [InlineData("0000000000")]
    [InlineData("hello")]
    [InlineData("123")]
    [InlineData("0900<script>")]
    [InlineData("1234567890123456")]
    [InlineData(null)]
    public void Invalid_contact_data_is_rejected(string? value) => Assert.Throws<BusinessException>(() => ContactValidation.Phone(value));

    [Theory]
    [InlineData("090 123 4567", "0901234567")]
    [InlineData("+84 (90) 123-4567", "+84901234567")]
    public void Phone_formats_are_normalized(string value, string expected) => Assert.Equal(expected, ContactValidation.Phone(value));
}
