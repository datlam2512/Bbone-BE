using System.Text.RegularExpressions;
using Bbone.Domain;
namespace Bbone.Application;

/// <summary>Shared normalization for public phone input; no provider lookup or false verification.</summary>
public static class ContactValidation
{
    public static string Phone(string? value)
    {
        var text = Guard.Text(value ?? "", "Số điện thoại", 30);
        Guard.Against(!Regex.IsMatch(text, @"^\+?[0-9][0-9 ().-]*$"), "INVALID_PHONE", "Số điện thoại chỉ gồm chữ số và ký tự định dạng thông dụng.");
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());
        Guard.Against(digits.Length < 9 || digits.Length > 15 || digits.All(c => c == '0'), "INVALID_PHONE", "Số điện thoại cần từ 9 đến 15 chữ số hợp lệ.");
        return text.StartsWith('+') ? "+" + digits : digits;
    }
}
