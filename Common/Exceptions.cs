namespace TaskManagementAPI.Common;

public class NotFoundException(string entity, object id)
    : Exception($"{entity} with id '{id}' was not found.");

public class ConflictException(string message)
    : Exception(message);

public class ForbiddenException(string message = "You do not have permission to perform this action.")
    : Exception(message);

public class BadRequestException(string message)
    : Exception(message);

public class UnauthorizedException(string message = "Authentication required.")
    : Exception(message);
