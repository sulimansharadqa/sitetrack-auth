using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SiteTrack.Core.Exceptions;

namespace SiteTrack.API.Middleware
{
    public sealed class GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext context,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, title) = exception switch
            {
                ValidationException =>
                    (StatusCodes.Status400BadRequest, "Validation failed"),

                NotFoundException =>
                    (StatusCodes.Status404NotFound, "Resource not found"),

                BadRequestException =>
                    (StatusCodes.Status400BadRequest, "Bad request"),

                DomainValidationException =>
                    (StatusCodes.Status400BadRequest, "Domain validation failed"),

                InvalidFileException =>
                    (StatusCodes.Status400BadRequest, "Invalid file"),

                UnauthorizedException =>
                    (StatusCodes.Status401Unauthorized, "Unauthorized"),

                ForbiddenException =>
                    (StatusCodes.Status403Forbidden, "Forbidden"),

                ConflictException or DuplicateEmailException or
                DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                    (StatusCodes.Status409Conflict, "Conflict"),

                _ =>
                    (StatusCodes.Status500InternalServerError,
                     "An unexpected error occurred")
            };

            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "An unexpected error occurred.");
            }

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,

                Detail = exception switch
                {
                    NotFoundException or
                    BadRequestException or
                    DomainValidationException or
                    InvalidFileException or
                    UnauthorizedException or
                    ForbiddenException or
                    ConflictException or
                    DuplicateEmailException
                        => exception.Message,

                    ValidationException => null,

                    _ when statusCode == StatusCodes.Status409Conflict
                        => "This record was just created by another request. Reload and try again.",

                    _ => "An unexpected error occurred."
                },

                Instance = context.Request.Path
            };

            if (exception is ValidationException validationException)
            {
                problemDetails.Extensions["errors"] =
                    validationException.Errors
                        .GroupBy(error => error.PropertyName)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(error => error.ErrorMessage).ToArray()
                        );
            }

            context.Response.StatusCode = statusCode;

            var written = await problemDetailsService.TryWriteAsync(
                new ProblemDetailsContext
                {
                    HttpContext = context,
                    ProblemDetails = problemDetails
                });

            if (!written)
            {
                await context.Response.WriteAsJsonAsync(
                    problemDetails,
                    cancellationToken);
            }

            return true;
        }
    }
}
