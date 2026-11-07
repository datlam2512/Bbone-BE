using System.Collections;
using System.Reflection;
using Bbone.Domain;

namespace Bbone.Api;

public sealed class RequestValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        foreach (var item in context.Arguments)
        {
            if (item != null)
            {
                Validate(item, 0);
            }
        }

        return await next(context);
    }

    static void Validate(object value, int depth)
    {
        Guard.Against(depth > 8, "INVALID_REQUEST", "Cấu trúc dữ liệu quá sâu.");
        if (value is string text)
        {
            Guard.Against(text.Length > 100000, "INVALID_REQUEST", "Nội dung vượt giới hạn.");
            return;
        }

        if (value is IDictionary dictionary)
        {
            Guard.Against(dictionary.Count > 1000, "INVALID_REQUEST", "Quá nhiều mục dữ liệu.");
            foreach (DictionaryEntry entry in dictionary)
            {
                Guard.Against(entry.Value == null, "INVALID_REQUEST", "Giá trị không được null.");
                Validate(entry.Value!, depth + 1);
            }

            return;
        }

        if (value is IEnumerable list && value is not string)
        {
            var count = 0;
            foreach (var item in list)
            {
                Guard.Against(++count > 1000 || item == null, "INVALID_REQUEST", "Danh sách quá dài hoặc có mục null.");
                Validate(item!, depth + 1);
            }

            return;
        }

        var type = value.GetType();
        if (type.Namespace is not ("Bbone.Application" or "Bbone.Api"))
        {
            return;
        }

        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.CanRead && p.GetIndexParameters().Length == 0))
        {
            var item = property.GetValue(value);
            var required = new NullabilityInfoContext().Create(property).ReadState == NullabilityState.NotNull;
            Guard.Against(required && item == null, "VALIDATION", $"Trường {property.Name} không được null.");
            if (item != null)
            {
                Validate(item, depth + 1);
            }
        }
    }
}
