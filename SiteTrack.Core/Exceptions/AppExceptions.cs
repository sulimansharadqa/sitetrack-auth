namespace SiteTrack.Core.Exceptions
{
    // Not Found - 404
    public class NotFoundException(string message) : Exception(message)
    {

    }

    // Bad Request - 400
    public class BadRequestException(string message) : Exception(message)
    {

    }

    // Unauthorized - 401
    public class UnauthorizedException(string message) : Exception(message)
    {
    }

    // Forbidden - 403
    public class ForbiddenException(string message) : Exception(message)
    {

    }

    // Conflict - 409
    public class ConflictException(string message) : Exception(message)
    {
    }

    // Domain Validation - 400
    public class DomainValidationException(string message) : Exception(message)
    {

    }

    // Invalid File - 400
    public class InvalidFileException(string message) : Exception(message)
    {

    }

    // Duplicate Email - 409
    public class DuplicateEmailException(string message) : Exception(message)
    {

    }
}
