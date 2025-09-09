using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Serilog;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using static LHS_WEB_API.InterfaceServices.EmployeeService;

namespace LHS_WEB_API.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IHostEnvironment _env;

        public ExceptionMiddleware(RequestDelegate next, IHostEnvironment env)
        {
            _next = next;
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
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            var statusCode = HttpStatusCode.InternalServerError;
            var errorMessage = "An internal server error occurred.";
            var errorDetails = string.Empty;

            switch (ex)
            {
                case UnauthorizedAccessException:
                    statusCode = HttpStatusCode.Unauthorized;
                    errorMessage = "You are not authorized to access this resource.";
                    break;

                case ValidationException validationEx:
                    statusCode = HttpStatusCode.BadRequest;
                    errorMessage = validationEx.Message;
                    break;

                case ArgumentException argEx:
                    statusCode = HttpStatusCode.BadRequest;
                    errorMessage = argEx.Message;
                    break;
                case BadRequestException badReqEx:
                    statusCode = HttpStatusCode.BadRequest;
                    errorMessage = badReqEx.Message;
                    break;
                default:
                    Log.Error(ex, "Unhandled exception occurred");
                    if (_env.IsDevelopment())
                    {
                        errorMessage = ex.Message;
                        errorDetails = ex.StackTrace ?? "";
                    }
                    break;
            }

            var response = new
            {
                error = errorMessage,
                detail = _env.IsDevelopment() ? errorDetails : null,
                timestamp = DateTime.UtcNow,
                path = context.Request.Path
            };

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var json = JsonSerializer.Serialize(response,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

            await context.Response.WriteAsync(json);
        }
    }
}
