
namespace SiteTrack.Core.Exceptions
{
    // Not Found - 404
    public class NotFoundException : Exception
    {
        public NotFoundException(string message)
            : base(message)
        {
        }
    }

    // Bad Request - 400
    public class BadRequestException : Exception
    {
        public BadRequestException(string message)
            : base(message)
        {
        }
    }

    // Unauthorized - 401
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException(string message)
            : base(message)
        {
        }
    }

    // Forbidden - 403
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message)
            : base(message)
        {
        }
    }

    // Conflict - 409
    public class ConflictException : Exception
    {
        public ConflictException(string message)
            : base(message)
        {
        }
    }

    // Domain Validation - 400
    public class DomainValidationException : Exception
    {
        public DomainValidationException(string message)
            : base(message)
        {
        }
    }

    // Invalid File - 400
    public class InvalidFileException : Exception
    {
        public InvalidFileException(string message)
            : base(message)
        {
        }
    }

    // Duplicate Email - 409
    public class DuplicateEmailException : Exception
    {
        public DuplicateEmailException(string message)
            : base(message)
        {
        }
    }
}
