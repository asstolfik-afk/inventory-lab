using Domain01.Model;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api03;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var problem = exception switch
        {
            DomainException { Error: DomainError.Missing } error => Problem(404, error.Message),
            DomainException { Error: DomainError.Conflict } error => Problem(409, error.Message),
            DomainException error => Problem(400, error.Message),
            DbUpdateConcurrencyException => Problem(409, "Запись изменилась. Обновите страницу."),
            SqliteException { SqliteErrorCode: 5 or 6 } => Problem(503, "База занята другой операцией. Повторите попытку."),
            DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 5 or 6 } } =>
                Problem(503, "База занята другой операцией. Повторите попытку."),
            DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 19 } } =>
                Problem(409, "Изменение нарушает уникальность записи или связь с другой записью."),
            _ => null,
        };
        if (problem is null)
            return false;

        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }

    private static ProblemDetails Problem(int status, string message) => new() { Status = status, Title = message };
}
