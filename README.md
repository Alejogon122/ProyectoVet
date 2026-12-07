# ProyectoVet

ProyectoVet es una aplicación web para organizar la atención de una clínica veterinaria. Centraliza los datos de propietarios y mascotas, la agenda, las consultas médicas, los expedientes clínicos y los catálogos administrativos. Incluye un portal para que los clientes consulten sus mascotas y gestionen sus citas.

## Funciones del sistema

### 1. Inicio de sesión y control de acceso

El personal ingresa con correo y contraseña desde `/Auth/Login`. Los clientes utilizan el acceso independiente de propietarios en `/Auth/LoginPropietario`. El sistema comprueba que la cuenta esté activa, abre el panel correspondiente y muestra los menús y acciones autorizados para su perfil.

Los perfiles del personal son Administrador, Veterinario y Secretaria / Recepcionista. El propietario tiene acceso a su portal y a sus datos. Se puede cerrar la sesión desde la aplicación; desactivar una cuenta revoca su acceso en la siguiente petición. Las rutas y operaciones también verifican los permisos cuando se accede directamente por URL.

### 2. Panel de inicio y perfil personal

- **Administrador:** consulta los totales de mascotas y propietarios activos, las citas del día, el total de consultas y las próximas citas de la clínica. Tiene accesos a los módulos operativos y administrativos.
- **Veterinario:** consulta su agenda asignada y sus citas del día, junto con los accesos a pacientes y atención médica. El historial clínico disponible para consulta es compartido por la clínica.
- **Secretaria / Recepcionista:** consulta la agenda de la clínica y los indicadores de recepción, con accesos para gestionar propietarios, mascotas y citas.
- **Propietario:** consulta la cantidad de mascotas registradas a su nombre y hasta cinco próximas citas pendientes o confirmadas.

La opción **Mi perfil** permite consultar nombre, correo, teléfono y rol de la cuenta autenticada. La actualización de datos de las cuentas se realiza desde los módulos de gestión correspondientes.

### 3. Gestión de propietarios

Permite listar, consultar el detalle, registrar, editar y solicitar la eliminación de propietarios. Se guardan nombre, apellidos, cédula, teléfono principal, teléfono opcional, correo, contraseña, estado activo y fecha de registro. Se valida que el correo y la cédula no correspondan a otra cuenta.

El administrador y recepción gestionan estos registros; el veterinario puede consultarlos. Desde la edición se puede activar o desactivar una cuenta y restablecer su contraseña. Dejar la contraseña vacía al editar conserva la actual. Las contraseñas nuevas de propietarios se guardan con hash.

### 4. Gestión de mascotas

Permite listar, consultar el detalle, registrar, editar y solicitar la eliminación de mascotas, asociando cada paciente con su propietario. La ficha contiene nombre, especie, especie alternativa cuando corresponde, raza, sexo, fecha de nacimiento, color, microchip, estado activo y observaciones.

Para registrar una mascota debe existir un propietario activo. Se valida la fecha de nacimiento y se exige especificar la especie cuando se selecciona **Otra**. El administrador y recepción gestionan las fichas; el veterinario puede consultarlas. El propietario ve sus mascotas desde el portal, incluidas las inactivas, y solicita los cambios a recepción.

### 5. Agenda y gestión interna de citas

Permite listar las citas, consultar su detalle, registrar nuevas atenciones, editar su programación y estado, y solicitar su eliminación. Cada cita relaciona mascota y veterinario, con servicio opcional, fecha y hora de inicio y fin, motivo, observaciones y datos del empleado creador cuando se registran.

El administrador y recepción gestionan la agenda; el veterinario puede consultar las citas. Las reglas comprueban que la atención inicie y termine el mismo día, de lunes a sábado entre las 08:00 y las 19:00, con duración de 5 a 480 minutos. Se rechazan horarios solapados para el mismo veterinario o la misma mascota, excluyendo las citas canceladas. Cuando se elige un servicio, el servidor calcula la hora final con su duración.

Los estados disponibles son **Pendiente**, **Confirmada**, **Completada**, **Cancelada** y **No asistió**. Los cambios permitidos se detallan en la sección **Estados de las citas**. Cancelar conserva el registro y libera el horario; la eliminación es una operación distinta del módulo interno.

### 6. Consultas médicas

Permite registrar la atención realizada a un paciente y consultar o actualizar sus datos clínicos. Cada consulta se asocia a un expediente y a un veterinario, y puede vincularse con una cita. Incluye fecha, motivo de consulta, síntomas, diagnóstico, tratamiento indicado, peso, temperatura y observaciones.

El listado presenta las consultas ordenadas de la más reciente a la más antigua. La vista de detalle reúne la información de la consulta y sus relaciones con expediente, paciente, propietario, veterinario y cita cuando existe. El administrador y el veterinario pueden crear, consultar y editar; la eliminación corresponde al administrador.

### 7. Expedientes clínicos

Permite abrir un expediente por mascota, consultar su detalle y actualizar fecha de apertura, alergias, antecedentes y observaciones generales. El sistema verifica que la mascota exista y que no tenga otro expediente registrado.

El detalle del expediente reúne la ficha del paciente, su propietario y las consultas asociadas con sus veterinarios. El administrador y el veterinario pueden crear, consultar y editar expedientes; su eliminación corresponde al administrador. Recepción y propietarios no tienen acceso a este módulo.

### 8. Catálogo de medicamentos

Permite listar y consultar medicamentos con nombre, principio activo, presentación, concentración, estado activo y observaciones. El administrador puede registrar, editar y solicitar la eliminación de entradas; el veterinario puede consultar el catálogo. Este módulo mantiene la información descriptiva de los medicamentos; no incluye control de existencias, compras o ventas.

### 9. Administración de empleados

Permite registrar, listar, consultar, editar y solicitar la eliminación de empleados. La ficha contiene nombre, apellidos, cédula, teléfono, correo, contraseña, rol, estado activo y fecha de contratación. El administrador asigna el perfil y puede activar o desactivar cuentas.

Al editar, dejar vacía la contraseña conserva la actual. Los cambios de rol o estado se comprueban en la siguiente petición del empleado. Este módulo está reservado al administrador.

### 10. Catálogos de especialidades y permisos

- **Especialidades:** el administrador puede registrar, listar, consultar, editar y solicitar la eliminación de especialidades con nombre y descripción. El portal muestra la especialidad asociada al veterinario cuando esa relación existe en la base de datos.
- **Permisos:** el administrador puede registrar, listar, consultar, editar y solicitar la eliminación de entradas con nombre y descripción. Es un catálogo descriptivo; el acceso efectivo a los módulos se define en la matriz de roles del sistema. Editar una entrada del catálogo no cambia esa matriz.

### 11. Catálogo de servicios de la clínica

El administrador puede listar, registrar y editar servicios, así como activarlos, desactivarlos o reactivarlos. Cada servicio tiene nombre único, descripción y duración de 5 a 480 minutos. Los servicios activos se publican en el portal y pueden seleccionarse al reservar.

Desactivar un servicio conserva sus citas históricas. Cambiar su duración se aplica a nuevas reservas y reprogramaciones, sin alterar automáticamente las citas guardadas. El catálogo no publica precios y no ofrece eliminación de servicios.

### 12. Portal del cliente o propietario

El cliente puede crear una cuenta con nombre, apellidos, cédula, teléfono, correo y contraseña confirmada. Si recepción ya registró sus datos, debe utilizar esa cuenta o solicitar un restablecimiento de contraseña; el registro público no vincula cuentas existentes.

Desde el portal puede:

- Consultar su perfil, sus mascotas y el resumen de sus próximas citas.
- Consultar los veterinarios activos, sus especialidades disponibles y los servicios activos con su descripción y duración.
- Buscar horarios por mascota, veterinario, servicio y fecha. La búsqueda ofrece inicios cada 15 minutos y considera las citas del veterinario y de la mascota.
- Reservar para una mascota propia activa, seleccionando veterinario y servicio activos. La cita se registra inicialmente como pendiente.
- Consultar el listado y detalle de sus citas, con los datos de mascota, veterinario, servicio y horario.
- Modificar o cancelar citas propias futuras que estén pendientes o confirmadas. La cancelación requiere confirmación y conserva la cita en el historial.

La disponibilidad se busca desde hoy hasta un año adelante, y las reservas deben tener inicio futuro. El servidor vuelve a comprobar las reglas al guardar. Cada propietario accede exclusivamente a sus mascotas y citas; no puede entrar a los módulos internos ni consultar expedientes clínicos.

### Consideraciones sobre las operaciones

Las eliminaciones disponibles en los módulos internos requieren confirmación y están sujetas a las relaciones y restricciones de la base de datos. Activar o desactivar registros es una operación diferente de eliminarlos.

Las reglas de citas están implementadas, pero la prueba de reservas simultáneas en SQL Server detectó interbloqueos y respuestas HTTP 500. La corrección sigue pendiente; consultar el [informe de concurrencia y rendimiento](performance/VALIDACION_SQL_Y_RENDIMIENTO.md) para conocer el alcance y los resultados de la evaluación.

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
| Servicios de la clínica | Crear, consultar, editar y activar/desactivar | Sin acceso | Sin acceso |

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

Las reglas de duración, horario y solapamiento se comparten con recepción en `Services/CitaRules.cs`. En SQL Server, la validación y el guardado de reservas y modificaciones usan una transacción serializable para proteger la comprobación de disponibilidad. Se ejecutó la prueba de contención real en SQL Server LocalDB: no se guardaron solapamientos, pero se detectaron respuestas HTTP 500 y fallos al reservar recursos independientes. La validación no está aprobada; ver [resultados y reproducción](performance/VALIDACION_SQL_Y_RENDIMIENTO.md). El proveedor en memoria no reproduce estos bloqueos.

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

La aplicación usa `EnsureCreated`, que por sí solo no actualiza bases existentes. Por eso se agregó esta actualización versionada independiente de migraciones EF. Se verificó con SQL Server LocalDB en bases temporales: conservación de citas antiguas, ejecución repetida, creación desde el modelo EF, relación y restricciones de duración. Las bases temporales se eliminaron al terminar. La evaluación de reservas concurrentes está documentada por separado en el informe de validación.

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

1. Prueba de reservas simultáneas ejecutada y documentada: corregir el defecto de contención detectado y repetir hasta aprobar. No se modificó la lógica de producción en esta evaluación.
2. Prueba de rendimiento con sesiones autenticadas ejecutada; consultar la evidencia y el cumplimiento del límite de cinco segundos en [el informe](performance/VALIDACION_SQL_Y_RENDIMIENTO.md). Su alcance son lecturas HTTP locales con datos sintéticos.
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

El informe de `performance/INFORME.md` conserva las mediciones históricas anteriores a la protección de rutas. La evaluación actual está en [performance/VALIDACION_SQL_Y_RENDIMIENTO.md](performance/VALIDACION_SQL_Y_RENDIMIENTO.md). El ejecutor `performance/SqlValidation` crea y elimina una base SQL temporal, prueba contención y luego inicia el medidor con sesiones independientes de administrador y propietario. Devuelve código distinto de cero ante fallos; conserva resultados JSON y muestras CSV. Para medir otra instancia local, `http_benchmark.py` exige las variables `VET_BENCH_EMAIL` y `VET_BENCH_PASSWORD`; `--include-owner` también exige `VET_BENCH_OWNER_EMAIL` y `VET_BENCH_OWNER_PASSWORD`. Las credenciales y las cookies no se guardan en los resultados.
