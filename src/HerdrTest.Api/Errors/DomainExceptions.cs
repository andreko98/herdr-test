namespace HerdrTest.Api.Errors;

/// <summary>A requested resource does not exist (HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The request conflicts with the current state, e.g. a duplicate or overlap (HTTP 409).</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>The request is well-formed but breaks a business rule (HTTP 422).</summary>
public sealed class BusinessRuleException(string message) : Exception(message);
