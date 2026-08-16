namespace EventBookingPlatform.Api.Common;

// Thrown when a requested resource doesn't exist -> mapped to 404.
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

// Thrown for business-rule conflicts, including lost optimistic-concurrency
// races -> mapped to 409. This is the exception the concurrency tests assert on.
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

// Thrown when a user is authenticated but not allowed to perform the action
// (e.g. an Attendee trying to confirm someone else's hold) -> mapped to 403.
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}

// Thrown for domain/input validation failures that don't fit [ApiController]'s
// automatic model validation -> mapped to 400.
public class ValidationAppException : Exception
{
    public ValidationAppException(string message) : base(message) { }
}
