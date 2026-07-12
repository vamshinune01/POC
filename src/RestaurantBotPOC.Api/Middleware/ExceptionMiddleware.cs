using System.Net;
using System.Text.Json;
using FluentValidation;
using RestaurantBotPOC.Contracts.Common;

namespace RestaurantBotPOC.Api.Middleware;

/// <summary>
/// Intercepts all API exceptions to log errors and format a consistent JSON response.
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IWebHostEnvironment _env;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IWebHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        var response = new BaseResponse { Success = false };

        if (exception is ValidationException valException)
        {
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            response.Message = "Request validation failed.";
            response.Errors = valException.Errors.Select(e => e.ErrorMessage).ToList();
        }
        else
        {
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            response.Message = _env.IsDevelopment() ? exception.Message : "An unexpected error occurred.";
            
            if (_env.IsDevelopment())
            {
                response.Errors = new List<string> { exception.StackTrace ?? string.Empty };
            }
            else
            {
                response.Errors = new List<string> { "Please check server logs for more details." };
            }
        }

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
