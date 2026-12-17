namespace Inventory.Application.Common;

/// <summary>Error de negocio controlado. El middleware lo traduce a una respuesta HTTP con mensaje claro.</summary>
public abstract class AppException : Exception
{
    protected AppException(string message, int statusCode) : base(message) => StatusCode = statusCode;
    public int StatusCode { get; }
}

public class NotFoundException(string message) : AppException(message, 404);
public class ConflictException(string message) : AppException(message, 409);
public class BadRequestException(string message) : AppException(message, 400);
public class InvalidCredentialsException() : AppException("Usuario o contraseña incorrectos.", 401);
