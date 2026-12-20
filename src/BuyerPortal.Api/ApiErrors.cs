using System.Data.Common;
using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace BuyerPortal.Api;

internal static class ApiErrors
{
    public static void AddApiErrors(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            problem.Instance = context.HttpContext.Request.Path;
            problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        });
    }

    public static void UseApiErrors(this WebApplication app)
    {
        app.UseExceptionHandler(handler => handler.Run(context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var problem = exception switch
            {
                TimeoutException or DbException { IsTransient: true } =>
                    Problem(503, "service_unavailable", "Сервис временно недоступен",
                        "Повторите запрос через несколько секунд."),
                BadHttpRequestException badRequest =>
                    Problem(badRequest.StatusCode, "invalid_request", "Некорректный запрос",
                        "Проверьте параметры запроса."),
                _ => Problem(500, "internal_error", "Ошибка сервера",
                    "Повторите запрос позже. Если ошибка повторится, сообщите поддержке идентификатор запроса.")
            };
            return problem.ExecuteAsync(context);
        }));

        app.UseStatusCodePages(context =>
        {
            var statusCode = context.HttpContext.Response.StatusCode;
            var problem = statusCode switch
            {
                404 => Problem(404, "route_not_found", "Адрес не найден", "Проверьте адрес запроса."),
                405 => Problem(405, "method_not_allowed", "Метод не поддерживается",
                    "Используйте метод из заголовка Allow."),
                _ => Problem(statusCode, "request_failed", "Ошибка запроса", "Проверьте параметры запроса.")
            };
            return problem.ExecuteAsync(context.HttpContext);
        });
    }

    public static IResult Problem(int statusCode, string code, string title, string detail) =>
        Results.Problem(statusCode: statusCode, title: title, detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
