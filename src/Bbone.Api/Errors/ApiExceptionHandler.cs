using Bbone.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api;

public sealed class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    static bool IsDatabaseConflict(Exception error)
    {
        for (Exception? current = error; current != null; current = current.InnerException)
        if (current is Npgsql.PostgresException { SqlState: "40001" or "40P01" or "23505" } or Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 5 or 6 or 19 })
        {
            return true;
        }

        return false;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception ex, CancellationToken cancellationToken)
    {
        var (status, code, message) = ex switch
        {
            BusinessException b => (b.Status, b.Code, b.Message),
            _ when IsDatabaseConflict(ex) => (409, "TRANSACTION_CONFLICT", "Xung đột giao dịch; gửi lại với cùng Idempotency-Key."),
            Npgsql.PostgresException pg when pg.SqlState is "40001" or "40P01" or "23505" => (409, "TRANSACTION_CONFLICT", "Xung đột giao dịch; gửi lại với cùng Idempotency-Key."),
            Microsoft.Data.Sqlite.SqliteException sq when sq.SqliteErrorCode is 5 or 6 or 19 => (409, "TRANSACTION_CONFLICT", "Xung đột giao dịch; gửi lại với cùng Idempotency-Key."),
            DbUpdateConcurrencyException => (409, "VERSION_CONFLICT", "Dữ liệu đã thay đổi. Vui lòng tải lại hoặc gửi lại cùng Idempotency-Key."),
            DbUpdateException => (500, "DATABASE_WRITE_FAILED", "Không thể lưu dữ liệu. Vui lòng kiểm tra migration/schema và mã hỗ trợ."),
            System.Text.Json.JsonException or BadHttpRequestException or FormatException or ArgumentException => (400, "INVALID_REQUEST", "Dữ liệu gửi lên không hợp lệ."),
            OperationCanceledException when cancellationToken.IsCancellationRequested => (499, "REQUEST_CANCELLED", "Yêu cầu đã hủy."),
            _ => (500, "INTERNAL_ERROR", "Có lỗi hệ thống. Vui lòng cung cấp mã hỗ trợ.")
        };
        if (status == 500)
        {
            logger.LogError(ex, "Request failed with status {Status} {ErrorType} {CorrelationId}", status, ex.GetType().Name, httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = status;
        await problems.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Status = status,
                    Title = code,
                    Detail = message,
                    Extensions = {
                        {
                            "code",
                            code
                        },
                        {
                            "correlationId",
                            httpContext.TraceIdentifier
                        }
                    }
                }
            });
        return true;
    }
}
