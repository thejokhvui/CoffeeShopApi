using System.Net;
using System.Text.Json;

namespace CoffeeShopApi.Middlewares
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context); 
            }
            catch (Exception) when (context.RequestAborted.IsCancellationRequested)
            {
                // Клієнт сам закрив з'єднання, це не помилка сервера
                _logger.LogInformation("Клієнт перервав запит.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Сталася непередбачена помилка.");
                await HandleExceptionAsync(context);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            var result = JsonSerializer.Serialize(new
            {
                StatusCode = context.Response.StatusCode,
                Message = "Виникла внутрішня помилка сервера. Будь ласка, спробуйте пізніше."
            });

            return context.Response.WriteAsync(result);
        }
    }
}