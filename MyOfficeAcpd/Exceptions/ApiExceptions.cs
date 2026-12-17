namespace MyOfficeAcpd.Exceptions;

public sealed class ValidationApiException(string message) : Exception(message);

public sealed class NotFoundApiException(string message) : Exception(message);

public sealed class ConflictApiException(string message) : Exception(message);