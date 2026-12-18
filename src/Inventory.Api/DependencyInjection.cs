using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

namespace Inventory.Api
{
    public static class DependencyInjection
    {
        public static async void UseDatabase(this IHost app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (db.Database.GetMigrations().Any())  
                await db.Database.MigrateAsync();
            else 
                await db.Database.EnsureCreatedAsync(); // hasta que generes la primera migración

            await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
        }
        public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration config)
        {
            // ---------- JWT ----------
            var jwt = config.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
            if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
                throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres (usa user-secrets o variables de entorno).");

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(30),
                        RoleClaimType = System.Security.Claims.ClaimTypes.Role
                    };
                    o.Events = new JwtBearerEvents
                    {
                        OnForbidden = async ctx =>
                        {
                            ctx.Response.StatusCode = 403;
                            await ctx.Response.WriteAsJsonAsync(new ProblemDetails
                            {
                                Status = 403,
                                Title = "Acceso denegado",
                                Detail = "No tienes permisos para realizar esta acción."
                            }, options: null, contentType: "application/problem+json");
                        }
                    };
                });

            services.AddAuthorizationBuilder()
                .AddPolicy("AdminOnly", p => p.RequireRole(Roles.Admin));

            return services;
        }

        public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration config)
        {
            // ---------- CORS ----------
            // Solo los orígenes configurados (el front Angular) pueden llamar a la API desde el navegador.
            var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"];
            services.AddCors(o => o.AddPolicy("Frontend", p => p
                .WithOrigins(origins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()));
            return services;
        }

        public static IServiceCollection AddSwaggerDocs(this IServiceCollection services)
        {
            // ---------- Swagger ----------
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(o =>
            {
                o.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Inventory API",
                    Version = "v1",
                    Description = "API REST de inventario de productos. Usa POST /api/auth/login y luego el botón Authorize. Todos los métodos requieren de autenticación."
                });

                var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
                if (File.Exists(xml)) o.IncludeXmlComments(xml);

                o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "Pega solo el token JWT (sin la palabra Bearer).",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                });
                o.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
                        Array.Empty<string>()
                    }
                });
            });
            return services;
        }
    }
}
