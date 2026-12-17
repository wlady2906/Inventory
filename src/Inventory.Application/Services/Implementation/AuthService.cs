using Inventory.Application.Common;
using Inventory.Application.Dtos;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Application.Services.Interfaces;

namespace Inventory.Application.Services.Implementation
{
    public class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens) : IAuthService
    {
        public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
        {
            var user = await users.GetByUsernameAsync(request.Username.Trim(), ct);

            // Mismo error para usuario inexistente o clave incorrecta: no revelamos cuál falló.
            if (user is null || !user.IsActive || !hasher.Verify(request.Password, user.PasswordHash))
                throw new InvalidCredentialsException();

            var (token, expires) = tokens.Create(user);
            return new LoginResponse(token, expires, user.Username, user.FullName, user.Role);
        }
    }
}
