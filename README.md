# ToolRent API — Trabajo 2: Proyecto de API RESTful

**Autor:** Oscar Carriel

**Caso de negocio:** ToolRent, empresa de arriendo y mantenimiento de herramientas industriales. Centraliza la asignación de maquinaria, el control de inventario y los estados de mantenimiento, reemplazando la gestión dispersa (papel/WhatsApp) que generaba dobles arriendos y pérdida de trazabilidad.

**Tecnologías:** ASP.NET Core Web API (controladores) · Entity Framework Core + SQL Server · JWT + BCrypt · Swagger/OpenAPI · xUnit (pruebas de integración)

---

## 1. Modelo de dominio

| Entidad | Atributos relevantes | Rol en el caso |
|---|---|---|
| **Herramienta** (principal) | código patrimonial único, nombre, marca, tarifa diaria, estado (Disponible / En Prestamo / En Mantencion), FK categoría | recurso CRUD principal |
| Categoría | nombre | clasifica herramientas (seed: 4) |
| Cliente | nombre, email único, teléfono | quien arrienda |
| Arriendo | herramienta FK, cliente FK, fechas, estado (Vigente/Finalizado), monto total | regla: solo herramientas Disponibles |
| Mantención | herramienta FK, fechas, descripción, costo | regla: bloquea la herramienta mientras está en curso |
| Usuario / Rol | nombre, email, password_hash (BCrypt), rol | autenticación y autorización |

**Relaciones:** Categoría 1–N Herramienta · Herramienta 1–N Arriendo · Cliente 1–N Arriendo · Herramienta 1–N Mantención · Rol 1–N Usuario.

**Reglas de negocio implementadas:**
- Una herramienta **no Disponible no se puede arrendar** (409). Al arrendar pasa a `En Prestamo`; al finalizar vuelve a `Disponible`.
- El monto del arriendo se calcula: `tarifa_diaria × días` (mínimo 1 día).
- Registrar una mantención pone la herramienta `En Mantencion` (no arrendable); al finalizar vuelve a `Disponible`.
- No se puede arrendar una herramienta en mantención ni eliminar una arrendada.

## 2. Arquitectura

```
Controllers/  → recibe HTTP, valida, devuelve códigos de estado (sin SQL ni DbContext)
Repositories/ → patrón Repository: interfaz + implementación por entidad (aisla EF Core)
Models/       → entidades de dominio + ToolRentDbContext
DTOs/         → objetos de entrada (evita over-posting y expone solo campos editables)
Middleware/   → RequestLoggingMiddleware (método, ruta, código, duración de cada request)
```

**Inyección de dependencias (scopes):** DbContext → **Scoped** (una instancia por petición HTTP, implícito en `AddDbContext`); todos los repositorios → **Scoped** (comparten ese DbContext dentro del mismo request). Ningún singleton con estado.

**Versionamiento:** por URL → `api/v1/[controller]`.

## 3. Endpoints

### Autenticación (público)
| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/v1/Auth/login` | emite JWT (60 min) con claim de rol |
| POST | `/api/v1/Auth/registro` | crea usuario con rol Cliente (email único → 409) |

### Herramientas (GET: cualquier rol · escritura: solo Administrador)
| Método | Ruta | Respuestas |
|---|---|---|
| GET | `/api/v1/Herramientas` (+ `?estado=`) | 200 |
| GET | `/api/v1/Herramientas/{id}` | 200 / 404 |
| POST | `/api/v1/Herramientas` | 201 / 400 validación / 409 código duplicado |
| PUT | `/api/v1/Herramientas/{id}` | 204 / 404 / 400 / 409 |
| DELETE | `/api/v1/Herramientas/{id}` | 204 / 404 / 409 si arrendada o con historial |

### Categorías y Clientes (solo Administrador)
CRUD completo: `GET/POST/PUT/DELETE /api/v1/Categorias[/{id}]` y `/api/v1/Clientes[/{id}]` (409 email duplicado).

### Arriendos
| Método | Ruta | Rol | Respuestas |
|---|---|---|---|
| GET | `/api/v1/Arriendos` | Admin: todos · Cliente: solo los suyos | 200 |
| GET | `/api/v1/Arriendos/{id}` | Admin o dueño | 200 / 403 / 404 |
| POST | `/api/v1/Arriendos` | Admin o Cliente (este último solo para sí mismo) | 201 / 400 / 404 / 409 |
| PUT | `/api/v1/Arriendos/{id}/finalizar` | Administrador | 204 / 409 |
| DELETE | `/api/v1/Arriendos/{id}` | Administrador, solo histórico | 204 / 409 |

### Mantenciones (solo Administrador)
`GET /api/v1/Mantenciones`, `GET/{id}`, `POST`, `PUT/{id}/finalizar`.

**Códigos de estado:** 200 OK · 201 Created (+Location) · 204 No Content · 400 datos inválidos · 401 sin token/credenciales inválidas · 403 rol insuficiente o recurso ajeno · 404 no existe · 409 conflicto de regla de negocio.

## 4. Cómo ejecutar

### Requisitos
- .NET SDK 8.0+
- SQL Server: instancia local (`.\SQLEXPRESS` en Windows) **o** contenedor Docker.

### SQL Server con Docker (opción recomendada)
```bash
docker run -d --name toolrent-sqlserver \
  -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=TU_PASSWORD_FUERTE" \
  -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

### Secretos (NUNCA en el repositorio)
La API **no arranca** sin estas variables de entorno (falla con mensaje claro a propósito):
```bash
# Linux/macOS
export TOOLRENT_CONNECTIONSTRING="Server=localhost,1433;Database=ToolRentDb;User Id=sa;Password=TU_PASSWORD;TrustServerCertificate=True;"
export TOOLRENT_JWT_KEY="una-clave-secreta-de-al-menos-32-caracteres"
export TOOLRENT_ADMIN_PASSWORD="Admin2026*"   # contraseña del admin sembrado (solo primer arranque)
```
```powershell
# Windows PowerShell (con SQLEXPRESS local)
$env:TOOLRENT_CONNECTIONSTRING="Server=.\SQLEXPRESS;Database=ToolRentDb;Trusted_Connection=True;TrustServerCertificate=True;"
$env:TOOLRENT_JWT_KEY="una-clave-secreta-de-al-menos-32-caracteres"
```
> En producción: secretos de plataforma (Key Vault, variables del servidor). En desarrollo también sirven `dotnet user-secrets set "ConnectionStrings:ToolRentDb" "..."` y `dotnet user-secrets set "Jwt:Key" "..."`.

### Arranque
```bash
cd src/ToolRent.Api
dotnet run
```
Al arrancar, la API **aplica las migraciones automáticamente** (crea `ToolRentDb` con sus tablas y datos base) y **siembra el administrador** si no existe:
```
login: admin@toolrent.cl
password: la de TOOLRENT_ADMIN_PASSWORD (por defecto Admin2026* — cámbiala)
```

### Migraciones manuales (control de versiones del esquema)
```bash
cd src/ToolRent.Api
dotnet ef migrations add NombreDelCambio   # genera la migración
dotnet ef database update                  # la aplica a SQL Server
dotnet ef migrations script                # exporta el SQL (opcional, evidencia)
```

### Documentación interactiva
`https://localhost:7177/swagger` → POST login → copiar token → botón **Authorize** → pegar solo el token → probar los endpoints.

### Pruebas de integración
```bash
dotnet test
```
16 pruebas (xUnit + `WebApplicationFactory`): levantan la API real (routing → controladores → repositorios → EF) con proveedor InMemory, sin necesidad de SQL Server ni secretos. Cubren: login ok/fallido, duplicados, protección 401, autorización 403 por rol, CRUD completo del recurso principal (201/200/204/404/400/409), y las reglas de negocio de arriendos y mantenciones.

## 5. Solución de problemas (los errores más comunes)

| Síntoma | Causa | Solución |
|---|---|---|
| `User: orden no encontrada` al exportar | el connection string lleva `;` y **sin comillas** bash lo corta | usar `export TOOLRENT_CONNECTIONSTRING="Server=...;..."` **con comillas** (igual en `.env`) |
| `Login failed for user 'sa'` | la contraseña del `.env` no es la del contenedor | verificar con `docker inspect toolrent-sqlserver --format '{{range .Config.Env}}{{println .}}{{end}}' \| grep SA_PASSWORD` y corregir `.env` |
| `address already in use` (puerto 5177) | ya hay otra instancia de la API corriendo | `pkill -f ToolRent.Api` o `ss -tlnp \| grep 5177` y matar el proceso |
| Arranca pero login admin da **401** | la BD ya tenía un admin sembrado con **otra** contraseña (el seed no la sobrescribe) | borrar el usuario y reiniciar: `docker exec toolrent-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "TuPassword" -C -d ToolRentDb -Q "DELETE FROM Usuarios;"` → al reiniciar se siembra con `TOOLRENT_ADMIN_PASSWORD` |
| `Falta la cadena de conexión` / `Falta la clave JWT` | no cargaste las variables de entorno | cargar `.env` (`set -a; source .env; set +a`) o `export` las 3 variables |
| `dotnet ef` pide DbContext | faltan las variables de entorno al ejecutar `dotnet ef` | exportarlas antes del comando (el arranque las necesita) |

## 6. Estructura del repositorio
```
ToolRent/
├── ToolRent.sln
├── src/ToolRent.Api/           # API (controladores, modelos, repositorios, middleware)
│   └── Migrations/             # historial del esquema de BD
├── tests/ToolRent.Api.Tests/   # suite de pruebas de integración
└── .env.example                # nombres de las variables (sin valores)
```
