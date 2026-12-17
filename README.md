# Inventory API (.NET 8)

API REST de inventario de productos. Un mismo producto puede tener varias **ofertas**: una por combinación proveedor + lote, cada una con su precio y stock.

## Requisitos
- .NET SDK 8
- SQL Server (local o Docker)

```bash
docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Your_password123' -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

## Ejecutar
```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/Inventory.Api
```
Swagger: `https://localhost:<puerto>/swagger`

Al arrancar se crea la base `InventoryDb` y se siembran datos:

| Usuario | Clave      | Rol   |
|---------|------------|-------|
| admin   | Admin123*  | Admin |
| user    | User123*   | User  |

Ajusta la cadena de conexión en `src/Inventory.Api/appsettings.json`.

### Migraciones (recomendado)
Hasta que generes la primera migración, la app usa `EnsureCreated`. Para usar migraciones:
```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add Initial -p src/Inventory.Infrastructure -s src/Inventory.Api -o Persistence/Migrations
```
Desde ese momento la app aplica `Migrate()` automáticamente.

### Secretos
`Jwt:Key` (mínimo 32 caracteres) solo está en `appsettings.Development.json` como valor de desarrollo.
En producción: variable de entorno `Jwt__Key` o user-secrets.

## Endpoints
| Método | Ruta | Acceso |
|---|---|---|
| POST | `/api/auth/login` | Público |
| GET | `/api/products?search=&supplierId=&page=&pageSize=&sortBy=&desc=` | Autenticado |
| GET | `/api/products/{id}` | Autenticado |
| POST | `/api/products` | Admin |
| PUT | `/api/products/{id}` | Admin |
| DELETE | `/api/products/{id}` | Admin |
| GET | `/api/suppliers` | Autenticado |

## Arquitectura y decisiones
- **Capas** (Clean Architecture simplificada): `Domain` (entidades) ← `Application` (casos de uso, DTOs, interfaces) ← `Infrastructure` (EF Core, JWT, BCrypt) ← `Api` (controladores, middleware). Las dependencias apuntan hacia adentro.
- **Patrones**: Repository + Unit of Work (el `DbContext` implementa `IUnitOfWork`), capa de servicios, inyección de dependencias, Options pattern para JWT.
- **Modelo de datos**: `Product` 1—N `ProductOffer` N—1 `Supplier`. Índice único `(ProductId, SupplierId, LotNumber)` y SKU único. Esto resuelve el ejemplo del enunciado (Monitor con precios distintos por proveedor) sin columnas por proveedor.
- **Rendimiento**: `AsNoTracking` + proyección directa a DTO en listados, paginación en base de datos, `AsSplitQuery` para evitar explosión cartesiana, índices en Name/Sku/SupplierId.
- **Seguridad**: JWT con validación de emisor, audiencia, firma y expiración; contraseñas con BCrypt; mismo error ante usuario inexistente o clave errónea; escritura restringida al rol Admin; CORS limitado a los orígenes de `Cors:AllowedOrigins` (Angular en `http://localhost:4200`).
- **Errores y logs**: `ExceptionHandlingMiddleware` convierte excepciones de negocio (404/409/400/401) en `ProblemDetails` con mensajes en español y devuelve un `traceId`; los errores inesperados responden 500 genérico y se registran completos con **Serilog** (consola + archivo diario en `logs/`). `UseSerilogRequestLogging` registra cada petición.
- **Actualización de ofertas**: el PUT sincroniza por (proveedor, lote): actualiza las existentes, agrega las nuevas y elimina las que ya no vienen.

## Pendiente / siguientes pasos
- Frontend Angular (login con guard + interceptor JWT, CRUD, listado paginado, diseño responsivo).
- Concurrencia optimista (`RowVersion`) y refresh tokens si se requiere.
