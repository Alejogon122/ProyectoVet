# ProyectoVet

## Perfiles y vistas

Cada empleado inicia sesión con su correo y contraseña. El sistema abre automáticamente el panel correspondiente a su rol:

| Módulo | Administrador | Veterinario | Secretaria / Recepcionista |
|---|---|---|---|
| Panel de inicio | General | Clínico; agenda asignada al empleado | Recepción; agenda de la clínica |
| Mi perfil | Datos propios | Datos propios | Datos propios |
| Propietarios y mascotas | Gestionar | Consultar | Gestionar |
| Citas | Gestionar | Consultar | Gestionar |
| Consultas y expedientes | Gestionar | Crear, consultar y editar | Sin acceso |
| Medicamentos | Gestionar | Consultar | Sin acceso |
| Empleados, especialidades y permisos | Gestionar | Sin acceso | Sin acceso |

La eliminación de consultas y expedientes queda reservada al administrador. El personal veterinario puede consultar el historial clínico compartido de la clínica; únicamente la agenda de su panel se filtra por empleado. Los menús, botones y rutas HTTP usan la misma matriz de acceso, definida en `ProyectoVet/Security/RoleAccess.cs`.

### Crear las cuentas

1. Reiniciar la aplicación para registrar el rol `Secretaria` y cargar la configuración de autenticación.
2. Iniciar sesión como administrador.
3. Abrir **Administración → Empleados y perfiles → Crear nuevo**.
4. Completar los datos reales, establecer la contraseña, elegir **Veterinario** o **Secretaria** y marcar **Activo**.
5. Iniciar sesión con cada cuenta para abrir su panel. Las cuentas existentes con rol **Recepcionista** usan el panel y los permisos de Secretaria.

No se crean cuentas de veterinario o secretaria con contraseñas predeterminadas. Se conservan los usuarios existentes y no se requiere una migración de tablas. Si una cuenta es desactivada o su rol cambia, el acceso se actualiza en la siguiente petición.

La autenticación usa una cookie protegida de ASP.NET Core, con vencimiento deslizante de dos horas. Cerrar sesión requiere POST y token antiforgery. Las sesiones anteriores a este cambio deben iniciar sesión nuevamente. Los permisos del catálogo `Permisos` son descriptivos; la matriz anterior controla el acceso efectivo.

### Portal del propietario

Desde el login del personal, elegir **Acceder al portal de propietarios** (`/Auth/LoginPropietario`) o **Crear una cuenta de propietario** (`/Auth/Registro`). Las cuentas se guardan en `Duenos`; no se agrega el propietario al catálogo de roles de empleados. El catálogo utiliza la nueva tabla `Servicios` y la relación opcional `Citas.IdServicio`.

El propietario puede:

- Registrarse con nombre, apellidos, cédula, teléfono, correo y contraseña confirmada de 8 a 100 caracteres. Se rechazan correo o cédula ya registrados; el registro público no vincula ni reemplaza una cuenta existente.
- Consultar su perfil y sus mascotas, incluidas las inactivas. Recepción mantiene el registro y la actualización de mascotas; solo las activas pueden reservar citas.
- Consultar veterinarios activos, especialidades y un catálogo independiente de servicios activos con nombre, descripción y duración estimada. No se publican precios.
- Buscar disponibilidad por mascota, veterinario, servicio y fecha. La duración proviene del servicio, no de un parámetro del navegador. Se ofrecen inicios cada 15 minutos, excluyendo conflictos del veterinario y de la mascota. La reserva vuelve a validar el horario al guardar.
- Reservar, consultar y modificar sus propias citas seleccionando un servicio activo. El servidor calcula la finalización a partir del inicio y la duración del servicio; ignora cualquier finalización enviada por el navegador. El estado y el autor de creación no se aceptan del formulario público.
- Cancelar citas futuras pendientes o confirmadas mediante confirmación y POST. Se conserva la cita como cancelada y se libera su horario. Para modificar citas pasadas, completadas, canceladas o con inasistencia, se debe contactar a recepción.

Los identificadores enviados en URL o formularios se verifican contra el propietario autenticado. Una cita ajena responde 404, y los módulos internos quedan bloqueados. La cookie identifica el tipo de cuenta para evitar confundir un `IdDueno` con un `IdEmpleado` del mismo número. Desactivar al propietario revoca su acceso en la siguiente petición.

Las contraseñas nuevas y los restablecimientos de propietarios se guardan con hash de ASP.NET Core Identity, compatible con el campo existente de 100 caracteres. Las contraseñas antiguas de propietarios se convierten a hash al iniciar sesión correctamente. Recepción puede restablecerlas desde **Propietarios → Editar**; dejar el campo vacío conserva la contraseña actual. Las cuentas existentes deben utilizar su acceso actual o solicitar un restablecimiento; crear otra cuenta no recupera sus mascotas.

Las reglas de duración, horario y solapamiento se comparten con recepción en `Services/CitaRules.cs`. En SQL Server, la validación y el guardado de reservas y modificaciones usan una transacción serializable para proteger la comprobación de disponibilidad. La prueba de contención real en SQL Server sigue pendiente: el proveedor en memoria no reproduce bloqueos ni índices.

Correspondencia con los requerimientos del propietario mencionados en la exposición:

| Requerimiento | Implementación y evidencia en `PropietarioHttpTests` |
|---|---|
| RF-01 | Registro público, validación, rechazo de duplicados, hash e inicio de sesión. |
| RF-03 | Listado exclusivo de mascotas propias; bloqueo de módulos internos. |
| RF-04 | Veterinarios activos y catálogo independiente de servicios activos con nombre, descripción y duración. |
| RF-06 | Disponibilidad y reserva por servicio; duración calculada en el servidor y rechazo de mascota ajena, servicio retirado, veterinario inactivo, solapamientos y horarios inválidos. |
| RF-08 | Listado y detalle de citas propias; una cita ajena responde 404. |
| RF-09 | Modificación de cita propia futura pendiente o confirmada, preservando estado y autor. |
| RF-10 | Cancelación confirmada mediante POST y liberación del horario, sin borrar el historial. |

### Administración de servicios y actualización de la base

1. Reiniciar la aplicación para aplicar `Data/Sql/001_catalogo_servicios.sql`. La actualización es aditiva, transaccional e idempotente; requiere permisos para crear la tabla y agregar columna, índice y clave foránea. El SQL está integrado como recurso de la aplicación y también puede ejecutarse manualmente contra la base correspondiente con `sqlcmd -I` o desde SSMS.
2. Ingresar como administrador y abrir **Administración → Servicios de la clínica → Registrar servicio**.
3. Completar nombre único, descripción y duración de 5 a 480 minutos. Marcar **Disponible para reservar** para publicarlo en el portal.
4. Los propietarios pueden abrir **Servicios**, seleccionar uno y buscar horarios. Si no hay servicios activos, las nuevas reservas del portal quedan deshabilitadas.

Desactivar un servicio no elimina registros ni modifica citas. Cambiar su duración tampoco altera los horarios guardados; las nuevas reservas y reprogramaciones usan la duración vigente. El propietario debe seleccionar un servicio activo al reprogramar y puede cancelar una cita aunque su servicio esté inactivo. Las citas anteriores conservan `IdServicio = NULL` y se muestran como **Sin servicio asociado**. Recepción puede seguir registrando atenciones directas sin servicio; cuando selecciona uno, el servidor también aplica su duración. No se crean servicios, tarifas ni datos comerciales ficticios al iniciar.

La aplicación usa `EnsureCreated`, que por sí solo no actualiza bases existentes. Por eso se agregó esta actualización versionada independiente de migraciones EF. Se verificó con SQL Server LocalDB en bases temporales: conservación de citas antiguas, ejecución repetida, creación desde el modelo EF, relación y restricciones de duración. Las bases temporales se eliminaron al terminar. Esta comprobación no sustituye la prueba pendiente de reservas concurrentes.

### Estados de las citas

La política de `Services/CitaStates.cs` controla las opciones del formulario interno y la validación del servidor. Los cambios se comprueban contra el estado guardado en la base, dentro de la transacción de escritura, para rechazar también formularios antiguos o manipulados.

| Estado actual | Cambios permitidos |
|---|---|
| Cita nueva | Pendiente o Confirmada |
| Pendiente | Confirmada o Cancelada |
| Confirmada | Completada, Cancelada o No asistió |
| Completada, Cancelada o No asistió | Ningún cambio de estado |

Se permite conservar el estado actual al corregir otros datos. Una cita cerrada no puede reabrirse: debe registrarse otra cita. No se agregan límites temporales para los cambios del personal; el propietario conserva la restricción de modificar o cancelar únicamente citas futuras pendientes o confirmadas. La cancelación del propietario utiliza la misma política de estados. Se mantienen las equivalencias históricas `En Atención`/`En Atencion` → `Confirmada` y `No asistió` → `No asistio`.

Este cambio no modifica el esquema ni los estados de las citas existentes. Las pruebas cubren las 25 combinaciones de los cinco estados, los estados iniciales, valores históricos e inválidos, opciones del formulario, POST manipulados y formularios abiertos antes de una cancelación.

### Pendientes de la revisión de requerimientos

El control de transiciones de citas está implementado. La lista de trabajo restante es:

1. Probar reservas simultáneas sobre SQL Server real y documentar el resultado.
2. Repetir las pruebas de rendimiento con sesiones autenticadas y verificar el límite de cinco segundos.
3. Actualizar la exposición y la documentación de requerimientos, historias de usuario y trazabilidad con las funcionalidades actuales y las evidencias de pruebas. Falta contrastar las definiciones completas de los 17 requerimientos; el guion de exposición solo identifica siete por número.
4. Documentar el cambio de alcance que incorporó expedientes clínicos.
5. Consolidar un registro de incidencias con correcciones y verificación posterior.

### Verificación

```powershell
dotnet test ProyectoVet.Tests/ProyectoVet.Tests.csproj --configuration Release
```

Las pruebas HTTP arrancan Kestrel con una base aislada en memoria y cuentas sintéticas. Verifican login, paneles, navegación, perfil propio, bloqueo de URL y POST, creación de cuentas por el administrador, cierre de sesión, desactivación y cambios de rol.

La suite contiene 219 casos: 120 unitarios (`Category=Unit`) y 99 de integración HTTP (`Category=Integration`). Las pruebas unitarias usan una base aislada en memoria cuando necesitan persistencia; no requieren SQL Server ni abren un servidor HTTP.

```powershell
# Solo pruebas unitarias
dotnet test ProyectoVet.Tests/ProyectoVet.Tests.csproj --configuration Release --filter "Category=Unit"

# Solo integración HTTP
dotnet test ProyectoVet.Tests/ProyectoVet.Tests.csproj --configuration Release --filter "Category=Integration"
```

La cobertura de los perfiles se distribuye en:

- `AuthControllerTests`: credenciales válidas e inválidas, cuentas inactivas, roles desconocidos, identidad autenticada, cierre de sesión y respuesta 403.
- `HomeRoleTests`: selección del panel, contadores por rol, agenda propia ordenada y limitada, estados vacíos, acceso anónimo y perfil del empleado autenticado.
- `RoleAccessTests`: límites de cada rol, compatibilidad con Recepcionista, rechazo de identidades no autenticadas y autorización sobre la acción resuelta por MVC.
- `RoleAccessHttpTests`: verificación conjunta de cookies, antiforgery, rutas protegidas y vistas Razor.
- `CitaStateTests`: 42 casos unitarios de transiciones, persistencia, estados iniciales, compatibilidad histórica y opciones del formulario interno.
- `PropietarioHttpTests`: 77 casos HTTP sobre registro, contraseñas, separación de cuentas, acceso a datos propios, catálogo y administración de servicios, duración calculada en el servidor, reserva, modificación, cancelación y liberación de horarios, restricciones, antiforgery y control de estados desde el módulo interno.

Las pruebas directas de controladores no ejecutan los filtros de autorización ni antiforgery; esa protección se comprueba con las pruebas HTTP. El proveedor en memoria tampoco comprueba índices, restricciones ni rendimiento de SQL Server.

El informe de `performance/INFORME.md` corresponde a las mediciones anteriores a la protección de rutas. El script de rendimiento anónimo detectará ahora la redirección al login y se detendrá; para nuevas mediciones se necesita una sesión autenticada con los permisos correspondientes.
