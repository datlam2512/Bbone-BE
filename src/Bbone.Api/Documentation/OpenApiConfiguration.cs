using Bbone.Api.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerUI;

namespace Bbone.Api.Documentation;

public static class OpenApiConfiguration
{
    public static IServiceCollection AddBboneOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                    {
                        document.Info = new OpenApiInfo
                        {
                            Title = "BBONE API",
                            Version = "v1",
                            Description = "Đăng nhập tại /api/v1/auth/login, sao chép accessToken và bấm Authorize. " + "Chỉ nhập token, không thêm tiền tố Bearer. Các thao tác giao dịch cần Idempotency-Key. " + "VietQR trong Development là mô phỏng, không chuyển tiền thật."
                        };
                        document.Components ??= new OpenApiComponents();
                        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT",
                            Description = "Access token từ response đăng nhập."
                        };
                        return Task.CompletedTask;
                    });
                options.AddOperationTransformer((operation, context, cancellationToken) =>
                    {
                        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
                        {
                            operation.Security ??= [];
                            operation.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [] });
                        }

                        if (metadata.OfType<RequiresIdempotencyKey>().Any())
                        {
                            operation.Parameters ??= [];
                            operation.Parameters.Add(new OpenApiParameter
                                {
                                    Name = "Idempotency-Key",
                                    In = ParameterLocation.Header,
                                    Required = true,
                                    Description = "Mã riêng cho một thao tác. Retry cùng thao tác dùng lại cùng mã và payload.",
                                    Schema = new OpenApiSchema
                                    {
                                        Type = JsonSchemaType.String,
                                        MinLength = 1,
                                        MaxLength = 128
                                    }
                                });
                        }

                        return Task.CompletedTask;
                    });
            });
        return services;
    }

    public static void MapBboneDocumentation(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
        {
            return;
        }

        app.MapOpenApi();
        app.UseSwaggerUI(options =>
            {
                options.RoutePrefix = "swagger";
                options.SwaggerEndpoint("/openapi/v1.json", "BBONE API v1");
                options.DocumentTitle = "BBONE API — Swagger";
                options.DocExpansion(DocExpansion.None);
                options.DisplayRequestDuration();
            });
    }
}
