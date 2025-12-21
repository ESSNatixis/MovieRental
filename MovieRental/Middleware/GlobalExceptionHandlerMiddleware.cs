using MovieRental.Exceptions;
using System.Net;
using System.Text.Json;

namespace MovieRental.Middleware
{
    public class GlobalExceptionHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        public GlobalExceptionHandlerMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionHandlerMiddleware> logger,
            IHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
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

        private Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            var response = new ErrorResponse
            {
                TraceId = context.TraceIdentifier,
                Path = context.Request.Path
            };

            switch (exception)
            {
                case NotFoundException notFoundException:
                    _logger.LogWarning(notFoundException, 
                        "Resource not found: {EntityName} with id {EntityId}", 
                        notFoundException.EntityName, 
                        notFoundException.EntityId);
                    
                    context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                    response.Message = notFoundException.Message;
                    response.StatusCode = (int)HttpStatusCode.NotFound;
                    response.Details = new
                    {
                        EntityName = notFoundException.EntityName,
                        EntityId = notFoundException.EntityId
                    };
                    break;

                case ValidationException validationException:
                    _logger.LogWarning(validationException, 
                        "Validation failed: {ValidationErrors}", 
                        validationException.Errors);
                    
                    context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Message = validationException.Message;
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Errors = validationException.Errors.Count > 0 
                        ? validationException.Errors 
                        : null;
                    break;

                case BadRequestException badRequestException:
                    _logger.LogWarning(badRequestException, 
                        "Bad request: {Message}", 
                        badRequestException.Message);
                    
                    context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Message = badRequestException.Message;
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    response.Errors = badRequestException.Errors;
                    break;

                case ConflictException conflictException:
                    _logger.LogWarning(conflictException, 
                        "Conflict occurred: {ResourceName} - {ConflictingValue}", 
                        conflictException.ResourceName, 
                        conflictException.ConflictingValue);
                    
                    context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                    response.Message = conflictException.Message;
                    response.StatusCode = (int)HttpStatusCode.Conflict;
                    response.Details = new
                    {
                        ResourceName = conflictException.ResourceName,
                        ConflictingValue = conflictException.ConflictingValue
                    };
                    break;

                default:
                    _logger.LogError(exception, 
                        "An unhandled exception occurred. TraceId: {TraceId}", 
                        context.TraceIdentifier);
                    
                    context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    response.Message = _environment.IsDevelopment()
                        ? exception.Message
                        : "An internal server error occurred. Please contact support with the trace ID.";
                    response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    break;
            }

            // Only include stack trace and inner exceptions in development
            if (_environment.IsDevelopment())
            {
                response.StackTrace = exception.StackTrace;
                response.InnerException = exception.InnerException?.Message;
            }

            var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = _environment.IsDevelopment(),
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            });

            return context.Response.WriteAsync(jsonResponse);
        }
    }

    public class ErrorResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? TraceId { get; set; }
        public string? Path { get; set; }
        public Dictionary<string, string[]>? Errors { get; set; }
        public object? Details { get; set; }
        public string? StackTrace { get; set; }
        public string? InnerException { get; set; }
    }
}
