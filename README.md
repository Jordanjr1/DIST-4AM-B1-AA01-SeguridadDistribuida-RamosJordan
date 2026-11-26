# INSTITUTO SUPERIOR TECNOLÓGICO CORDILLERA
## CARRERA DE DESARROLLO DE SOFTWARE
### ASIGNATURA: APLICACIONES DISTRIBUIDAS
**ACTIVIDAD DE APRENDIZAJE 01 (AA01):** Sistema Distribuido de Autenticación, Gestión de Perfiles y Notificaciones con Seguridad Robusta  
**Estudiante:** Jordan Ramos  
**Nivel / Paralelo:** 4to Semestre - "A" Matutino (4AM)  
**Período Lectivo:** 2026-B1  

---

## 1. Descripción General del Proyecto

Este proyecto implementa una solución distribuida en **.NET 9** compuesta por **tres microservicios independientes** con bases de datos desacopladas en **SQL Server**, orientada a resolver las problemáticas de seguridad, identidad federada, trazabilidad y comunicación interna sin recurrir a mecanismos monolíticos ni almacenamiento centralizado.

La solución cumple estrictamente con el principio de aislamiento de datos: ningún microservicio comparte `DbContext`, tablas físicas ni claves foráneas. La sincronización e identidad se articulan exclusivamente a través de identificadores lógicos (`UsuarioId`) y contratos RESTful protegidos por tokens JWT y cabeceras de seguridad interna.

```
                                  ARQUITECTURA DE LA SOLUCIÓN
                                  
   +---------------------------------------------------------------------------------+
   |                                 CLIENTES / FRONTEND                             |
   |           [ Web App / SPA - Frontend/index.html & reset-password.html ]         |
   |                                [ Postman / Swagger ]                            |
   +---------------------------------------------------------------------------------+
                         |                                      |
                         | Autenticación                        | Peticiones Bearer
                         | & Recuperación                       | (JWT con Sub Claim)
                         v                                      v
       +-----------------------------------+  Internal HTTP   +------------------------------------+
       |             Auth.Api              | ---------------> |            Usuarios.Api            |
       |       https://localhost:7011      |  X-Internal-Key  |       https://localhost:7012       |
       |       (Identity, JWT, OAuth)      |                  |   (Perfiles, Historial, Ownership) |
       +-----------------------------------+                  +------------------------------------+
                         |                                      |
                         | Enviar Correos                       | Enviar Correos
                         | (Bienvenida / Reset)                 | (Notificación de Cambio)
                         | X-Internal-Key                       | X-Internal-Key
                         +-------------------+  +---------------+
                                             |  |
                                             v  v
                             +------------------------------------+
                             |         Notificaciones.Api         |
                             |       https://localhost:7013       |
                             |     (SMTP Gmail, Auditoría)        |
                             +------------------------------------+
                                             |
                                             v Servidor SMTP
                                    [ Google Mail / SMTP ]
```

---

## 2. Microservicios del Sistema

| Microservicio | Puerto HTTPS | Puerto HTTP | Base de Datos | Responsabilidad Principal |
| :--- | :--- | :--- | :--- | :--- |
| **`Auth.Api`** | `https://localhost:7011` | `http://localhost:5011` | `AuthDB` | Gestión de identidad con ASP.NET Core Identity, hashes seguros (PBKDF2), políticas de bloqueo (Lockout), emisión de tokens JWT, autenticación federada con Google OpenID Connect y restablecimiento de contraseña. |
| **`Usuarios.Api`** | `https://localhost:7012` | `http://localhost:5012` | `UsuariosDB` | Gestión del ciclo de vida del perfil de usuario, verificación de propiedad de recursos (`Ownership Check` con `403 Forbidden`), auditoría campo por campo en historial de modificaciones. |
| **`Notificaciones.Api`** | `https://localhost:7013` | `http://localhost:5013` | `NotificacionesDB` | Envío real de correos mediante SMTP (Gmail TLS/SSL), auditoría de envíos y protección perimetral exclusiva mediante API Key interna. |

---

## 3. Pilares de Seguridad Implementados

1. **Gestión Criptográfica de Contraseñas:**  
   Implementación de `ASP.NET Core Identity` basada en el algoritmo PBKDF2 con sal aleatoria criptográfica por cada usuario. Se prohíbe el uso de texto plano o cifrados reversibles.
2. **Defensa contra Ataques de Fuerza Bruta (Lockout Policy):**  
   Bloqueo automático de la cuenta tras **3 intentos fallidos consecutivos** durante un periodo de **15 minutos**.
3. **Autenticación Basada en Tokens (JWT):**  
   Firma criptográfica HMAC-SHA256 (`HmacSha256Signature`), expiración estricta de 60 minutos con `ClockSkew = TimeSpan.Zero`, validación integral de Emisor (`Issuer`), Audiencia (`Audience`), Tiempo de Vida (`ValidateLifetime`) y Llave de Firma.
4. **Verificación de Propiedad de Recursos (Ownership Check):**  
   Tanto en la consulta como en la modificación de perfiles (`/api/usuarios/{usuarioId}`), se valida que el `UsuarioId` recibido coincida exactamente con el `ClaimTypes.NameIdentifier` (`sub`) del token JWT. Si un usuario intenta acceder o modificar la información de otro, el microservicio rechaza la solicitud de inmediato con código **`403 Forbidden`**. Los usuarios con rol `Administrador` tienen acceso de lectura global.
5. **Autenticación Federada con Google (OpenID Connect / OAuth 2.0):**  
   Validación del token de identidad (`credential` JWT emitido por Google Identity Services) en el backend con la librería oficial `Google.Apis.Auth`, verificando firma, audiencia y emisor antes de aprovisionar o autenticar la cuenta localmente.
6. **Seguridad Inter-Servicio con Cabecera Interna (`X-Internal-Api-Key`):**  
   Los endpoints internos de creación de perfil (`POST /api/usuarios/interno`) y envío de notificaciones (`POST /api/notificaciones/*`) exigen la presencia y validez de la cabecera `X-Internal-Api-Key`. Toda solicitud entrante externa sin dicha clave es rechazada con **`401 Unauthorized`**.
7. **Protección de Datos Sensibles y Política de Cero Secretos:**  
   Los archivos `appsettings.json` están libres de credenciales, contraseñas SMTP y llaves criptográficas. Toda configuración sensible se gestiona de manera desacoplada a través de `dotnet user-secrets`.

---

## 4. Requisitos Previos

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [SQL Server](https://www.microsoft.com/sql-server/) (Instancia local por defecto: `Server=JR\JORDAN` o `Server=localhost`)
- PowerShell 7 o Windows PowerShell (para ejecución mediante script automatizado)
- Navegador Web moderno (Chrome, Edge o Firefox)

---

## 5. Configuración de Secretos (`dotnet user-secrets`)

Antes de iniciar la aplicación por primera vez, configure los secretos locales ejecutando los siguientes comandos en su terminal:

### 5.1. Inicializar User Secrets
```powershell
dotnet user-secrets init --project src/Auth.Api/Auth.Api.csproj
dotnet user-secrets init --project src/Usuarios.Api/Usuarios.Api.csproj
dotnet user-secrets init --project src/Notificaciones.Api/Notificaciones.Api.csproj
```

### 5.2. Secretos para `Auth.Api`
```powershell
dotnet user-secrets set "Jwt:Key" "ClaveSecretaSuperSeguraParaJWT_SeguridadDistribuida_2026_#987654321" --project src/Auth.Api/Auth.Api.csproj
dotnet user-secrets set "InternalSecurity:ApiKey" "InternalApiKey_SeguridadDistribuida_2026_#XYZ789" --project src/Auth.Api/Auth.Api.csproj
dotnet user-secrets set "AdminSeed:Email" "admin@seguridad.local" --project src/Auth.Api/Auth.Api.csproj
dotnet user-secrets set "AdminSeed:Password" "Admin123*!" --project src/Auth.Api/Auth.Api.csproj
dotnet user-secrets set "Google:ClientId" "TU_GOOGLE_CLIENT_ID.apps.googleusercontent.com" --project src/Auth.Api/Auth.Api.csproj
dotnet user-secrets set "Google:ClientSecret" "TU_GOOGLE_CLIENT_SECRET" --project src/Auth.Api/Auth.Api.csproj
```

### 5.3. Secretos para `Usuarios.Api`
```powershell
dotnet user-secrets set "Jwt:Key" "ClaveSecretaSuperSeguraParaJWT_SeguridadDistribuida_2026_#987654321" --project src/Usuarios.Api/Usuarios.Api.csproj
dotnet user-secrets set "InternalSecurity:ApiKey" "InternalApiKey_SeguridadDistribuida_2026_#XYZ789" --project src/Usuarios.Api/Usuarios.Api.csproj
```

### 5.4. Secretos para `Notificaciones.Api`
```powershell
dotnet user-secrets set "InternalSecurity:ApiKey" "InternalApiKey_SeguridadDistribuida_2026_#XYZ789" --project src/Notificaciones.Api/Notificaciones.Api.csproj
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project src/Notificaciones.Api/Notificaciones.Api.csproj
dotnet user-secrets set "Smtp:User" "tu_correo@gmail.com" --project src/Notificaciones.Api/Notificaciones.Api.csproj
dotnet user-secrets set "Smtp:Password" "tu_contrasena_de_aplicacion_gmail" --project src/Notificaciones.Api/Notificaciones.Api.csproj
dotnet user-secrets set "Smtp:From" "tu_correo@gmail.com" --project src/Notificaciones.Api/Notificaciones.Api.csproj
```

---

## 6. Despliegue y Ejecución

### Opción A: Inicio Automatizado (Recomendado)
El proyecto incluye el script `run-all.ps1`, el cual levanta los tres microservicios en consolas independientes y abre automáticamente las tres pestañas de Swagger:

```powershell
.\run-all.ps1
```

### Opción B: Inicio Manual
En tres terminales separadas, ejecute:

```powershell
# Terminal 1 - Notificaciones.Api (:7013)
dotnet run --project src/Notificaciones.Api/Notificaciones.Api.csproj --launch-profile https

# Terminal 2 - Usuarios.Api (:7012)
dotnet run --project src/Usuarios.Api/Usuarios.Api.csproj --launch-profile https

# Terminal 3 - Auth.Api (:7011)
dotnet run --project src/Auth.Api/Auth.Api.csproj --launch-profile https
```

> **Nota sobre Base de Datos:** Los microservicios aplican automáticamente las migraciones pendientes de Entity Framework Core Code-First (`db.Database.Migrate()`) y ejecutan el sembrado del usuario Administrador (`admin@seguridad.local` / `Admin123*!`) al inicializarse.

---

## 7. Interfaces de Swagger y Aplicación Web Frontend

Una vez levantados los servicios, puede interactuar con cada microservicio:

- **Swagger Auth.Api:** [https://localhost:7011/swagger](https://localhost:7011/swagger)
- **Swagger Usuarios.Api:** [https://localhost:7012/swagger](https://localhost:7012/swagger)
- **Swagger Notificaciones.Api:** [https://localhost:7013/swagger](https://localhost:7013/swagger)

Para realizar pruebas visuales de registro, login local, Google Sign-In, bloqueo de cuenta y gestión de perfiles, abra en su navegador el archivo:
- `Frontend/index.html` (o acceda a través del servidor web de Auth en `https://localhost:7011/Frontend/index.html`).
- `Frontend/reset-password.html` para la interfaz de recuperación de contraseña tras recibir el enlace por correo electrónico.

---

## 8. Matriz de Casos de Prueba (16 Pruebas con Postman / Swagger)

| N° | Microservicio | Método | Endpoint | Cabeceras / Autenticación | Objetivo de la Prueba | Código Esperado |
| :---: | :--- | :---: | :--- | :--- | :--- | :---: |
| **01** | `Auth.Api` | `POST` | `/api/auth/registro` | Ninguna | Registro exitoso de nuevo usuario y creación sincronizada de perfil en `Usuarios.Api`. | `201 Created` |
| **02** | `Auth.Api` | `POST` | `/api/auth/registro` | Ninguna | Intento de registro con contraseña débil (falla validación de complejidad). | `400 Bad Request` |
| **03** | `Auth.Api` | `POST` | `/api/auth/login` | Ninguna | Autenticación satisfactoria y entrega de token JWT con claims `sub`, `email`, `role`. | `200 OK` |
| **04** | `Auth.Api` | `POST` | `/api/auth/login` | Ninguna | Credenciales erróneas (primer o segundo intento fallido). | `401 Unauthorized` |
| **05** | `Auth.Api` | `POST` | `/api/auth/login` | Ninguna | **Tercer intento fallido consecutivo:** activación de política de bloqueo (Lockout). | `423 Locked` |
| **06** | `Auth.Api` | `POST` | `/api/auth/google` | Ninguna | Autenticación federada mediante token de identidad OpenID Connect de Google. | `200 OK` |
| **07** | `Auth.Api` | `POST` | `/api/auth/olvide-contrasena` | Ninguna | Solicitud de recuperación y envío real de correo con enlace seguro mediante SMTP. | `200 OK` |
| **08** | `Auth.Api` | `POST` | `/api/auth/restablecer-contrasena` | Ninguna | Restablecimiento de contraseña con token criptográfico válido y desbloqueo de cuenta. | `200 OK` |
| **09** | `Auth.Api` | `GET` | `/api/admin/usuarios` | `Bearer {Token_Admin}` | Consulta de todos los usuarios registrados (exclusivo para rol `Administrador`). | `200 OK` |
| **10** | `Auth.Api` | `GET` | `/api/admin/usuarios` | `Bearer {Token_Usuario}` | Intento de acceso a endpoint administrativo por parte de un usuario regular. | `403 Forbidden` |
| **11** | `Usuarios.Api` | `GET` | `/api/usuarios/mi-perfil` | `Bearer {Token_Usuario}` | Consulta del perfil propio extrayendo el `UsuarioId` del token JWT. | `200 OK` |
| **12** | `Usuarios.Api` | `GET` | `/api/usuarios/{usuarioId}` | `Bearer {Token_Otro_Usuario}` | **Verificación de Propiedad:** Intento de consultar el perfil de otro usuario. | `403 Forbidden` |
| **13** | `Usuarios.Api` | `PUT` | `/api/usuarios/{usuarioId}` | `Bearer {Token_Propio}` | Actualización de perfil propio y registro automático en historial de auditoría. | `200 OK` |
| **14** | `Usuarios.Api` | `GET` | `/api/usuarios/{usuarioId}/historial` | `Bearer {Token_Propio}` | Consulta del historial de cambios de campos del perfil. | `200 OK` |
| **15** | `Usuarios.Api` | `POST` | `/api/usuarios/interno` | Sin cabecera `X-Internal-Api-Key` | Intento de invocar endpoint interno sin autorización inter-servicio. | `401 Unauthorized` |
| **16** | `Notificaciones.Api`| `POST` | `/api/notificaciones/bienvenida` | `X-Internal-Api-Key: {ApiKey}` | Envío real de correo SMTP y registro de auditoría en tabla `EnviosCorreo`. | `200 OK` |

---

## 9. Estructura del Repositorio

```
SeguridadDistribuida/
├── .gitignore                         # Exclusiones estándar de .NET, artefactos de compilación y secretos
├── README.md                          # Documentación técnica y académica de la solución
├── SeguridadDistribuida.sln           # Solución global en .NET 9
├── run-all.ps1                        # Script para iniciar los 3 servicios y abrir Swagger en paralelo
├── Frontend/
│   ├── index.html                     # Portal interactivo web (Registro, Login, Google, Perfiles)
│   └── reset-password.html            # Vista para cambio de contraseña desde enlace recibido por correo
└── src/
    ├── Auth.Api/                      # Microservicio de Identidad, JWT y OAuth
    │   ├── Controllers/               # AuthController, AdminController
    │   ├── Data/                      # AuthDbContext, ApplicationUser, DataSeeder
    │   ├── DTOs/                      # Contratos de transferencia de datos
    │   ├── Migrations/                # Migraciones EF Core Code-First (AuthDB)
    │   ├── Services/                  # TokenService, GoogleAuthService, InternalIntegrationService
    │   └── Program.cs
    ├── Usuarios.Api/                  # Microservicio de Perfiles y Trazabilidad
    │   ├── Controllers/               # UsuariosController
    │   ├── Data/                      # UsuariosDbContext, PerfilUsuario, HistorialPerfil
    │   ├── DTOs/                      # Contratos de perfil e historial
    │   ├── Filters/                   # ApiKeyAuthFilter (Validación X-Internal-Api-Key)
    │   ├── Migrations/                # Migraciones EF Core Code-First (UsuariosDB)
    │   ├── Services/                  # NotificacionesClientService
    │   └── Program.cs
    └── Notificaciones.Api/            # Microservicio de Notificaciones y SMTP
        ├── Controllers/               # NotificacionesController
        ├── Data/                      # NotificacionesDbContext, EnvioCorreo
        ├── DTOs/                      # Contratos de envío de correo
        ├── Filters/                   # ApiKeyAuthFilter (Validación X-Internal-Api-Key)
        ├── Migrations/                # Migraciones EF Core Code-First (NotificacionesDB)
        ├── Services/                  # EmailSenderService (SMTP MailKit / SmtpClient)
        └── Program.cs
```

---

## 10. Conclusiones

1. **Desacoplamiento Efectivo:** Se demostró la viabilidad de una arquitectura de microservicios con bases de datos 100% aisladas, evitando dependencias circulares mediante identificadores lógicos (`UsuarioId`) y clientes HTTP nombrados.
2. **Seguridad en Capas:** La combinación de ASP.NET Core Identity (PBKDF2), control de bloqueo por intentos fallidos, tokens JWT firmados, verificación estricta de propiedad de recursos (`Ownership Check`) y validación de API Key interna brinda una protección robusta en todos los niveles del sistema.
3. **Buenas Prácticas de Desarrollo:** El uso de Entity Framework Core Code-First garantiza la repetibilidad del esquema de base de datos, mientras que la separación de secretos mediante `dotnet user-secrets` protege la confidencialidad de las credenciales del sistema en repositorios de código abierto.
