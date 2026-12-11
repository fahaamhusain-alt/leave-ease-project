using System.Net;

namespace LeaveEase.Api.Domain.Exceptions;

public abstract class DomainException(string message, HttpStatusCode statusCode, string title) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

public sealed class NotFoundException(string message)
    : DomainException(message, HttpStatusCode.NotFound, "Resource Not Found");

public sealed class ForbiddenException(string message)
    : DomainException(message, HttpStatusCode.Forbidden, "Access Denied");

public sealed class BusinessRuleException(string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
    : DomainException(message, statusCode, "Business Rule Violation");

public sealed class UnauthorizedException(string message)
    : DomainException(message, HttpStatusCode.Unauthorized, "Authentication Failed");
