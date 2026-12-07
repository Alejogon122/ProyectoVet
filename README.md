# ProyectoVet

ProyectoVet es una aplicación web para gestionar una clínica veterinaria. Reúne propietarios, mascotas, agenda, consultas médicas, expedientes clínicos y catálogos administrativos. Incluye un portal para que los clientes consulten sus mascotas y gestionen sus citas.

## Tecnologías

- C# y ASP.NET Core MVC sobre .NET 8.
- Vistas Razor, Bootstrap y jQuery Validation.
- Entity Framework Core 8 con SQL Server.
- Autenticación mediante cookies y autorización por roles.
- xUnit para pruebas unitarias y de integración HTTP.
- Python para las herramientas de medición de rendimiento.

## Configuración y ejecución

Se necesita el SDK de .NET 8 o uno compatible y una instancia accesible de SQL Server. La conexión se obtiene de `ConnectionStrings:ConexionVeterinaria`, configurable en `ProyectoVet/appsettings.json`, en la configuración de desarrollo o mediante la variable de entorno `ConnectionStrings__ConexionVeterinaria`.

Desde la raíz del repositorio:

```powershell
dotnet restore ProyectoVet/ProyectoVet.csproj
dotnet run --project ProyectoVet/ProyectoVet.csproj --launch-profile http
```

El perfil HTTP utiliza `http://localhost:5126`. El perfil HTTPS utiliza `https://localhost:7193` y se puede iniciar con `--launch-profile https`.

Al iniciar, la aplicación crea la base desde el modelo si no existe, ejecuta la actualización del catálogo de servicios y registra los roles del personal que falten. `Program.cs` también inicializa una cuenta de administrador: la crea si no existe y, si encuentra la cuenta definida en ese código, le asigna el rol Administrador y la activa. Las cuentas de veterinario y recepción se crean desde **Administración → Empleados y perfiles**.

La actualización de servicios está en `ProyectoVet/Data/Sql/001_catalogo_servicios.sql` y se ejecuta mediante `ServiciosSchema`. La conexión necesita permisos para crear la base cuando corresponda y aplicar los cambios del esquema. `EnsureCreated` por sí solo no actualiza una base existente.

## Acceso y perfiles

| Acceso | Ruta |
|---|---|
| Personal de la clínica | `/Auth/Login` |
| Clientes o propietarios | `/Auth/LoginPropietario` |
| Registro de propietarios | `/Auth/Registro` |
| Perfil de la cuenta autenticada | `/Home/Perfil` |

Cada cuenta debe estar activa. El cierre de sesión utiliza POST con token antiforgery. La cookie de autenticación tiene vencimiento deslizante de dos horas; los cambios de rol y la desactivación se comprueban en la siguiente petición.

| Módulo | Administrador | Veterinario | Secretaria / Recepcionista | Propietario |
|---|---|---|---|---|
| Inicio | Panel general | Panel clínico y agenda asignada | Panel de recepción y agenda general | Resumen de mascotas y próximas citas |
| Mi perfil | Consultar datos propios | Consultar datos propios | Consultar datos propios | Consultar datos propios |
| Propietarios | Gestionar | Consultar | Gestionar | Consultar su perfil |
| Mascotas | Gestionar | Consultar | Gestionar | Consultar las propias |
| Citas | Gestionar | Consultar | Gestionar | Reservar, consultar, modificar y cancelar las propias según las reglas del portal |
| Consultas y expedientes | Gestionar | Crear, consultar y editar | Sin acceso | Sin acceso |
| Medicamentos | Gestionar | Consultar | Sin acceso | Sin acceso |
| Empleados, especialidades y permisos | Gestionar | Sin acceso | Sin acceso | Sin acceso |
| Servicios | Crear, consultar, editar y activar/desactivar | Sin acceso al módulo administrativo | Sin acceso al módulo administrativo | Consultar servicios activos |
| Veterinarios y disponibilidad del portal | Sin acceso al portal del propietario | Sin acceso al portal del propietario | Sin acceso al portal del propietario | Consultar |

En los módulos que ofrecen eliminación, **Gestionar** comprende crear, consultar, editar y eliminar, sujeto a las relaciones de la base de datos. La eliminación de consultas y expedientes corresponde exclusivamente al administrador. El rol Recepcionista utiliza los mismos permisos que Secretaria. La matriz efectiva de acceso está definida en `ProyectoVet/Security/RoleAccess.cs`; el catálogo de permisos es descriptivo.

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

## Reglas de las citas

Las reglas de horario, duración y solapamiento están en `ProyectoVet/Services/CitaRules.cs`; las transiciones de estado están en `ProyectoVet/Services/CitaStates.cs`.

| Estado actual | Cambios permitidos |
|---|---|
| Cita nueva | Pendiente o Confirmada |
| Pendiente | Confirmada o Cancelada |
| Confirmada | Completada, Cancelada o No asistió |
| Completada, Cancelada o No asistió | Conservar el estado actual |

Se puede conservar el estado al corregir otros datos. Una cita cerrada no puede reabrirse mediante un cambio de estado. El propietario solo puede modificar o cancelar citas propias futuras pendientes o confirmadas.

El servicio es obligatorio para reservar o reprogramar desde el portal. En el módulo interno es opcional; cuando se selecciona, su duración determina la hora final. Desactivar un servicio o modificar su duración conserva el horario de las citas existentes. Las citas sin servicio asociado se muestran con esa indicación.

En SQL Server, las reservas y modificaciones utilizan una transacción con aislamiento Serializable para validar y guardar. Cancelar conserva la cita y libera el horario; eliminarla es una operación distinta del módulo interno, sujeta a las relaciones de la base de datos.

## Organización del repositorio

| Ruta | Contenido |
|---|---|
| `ProyectoVet/Controllers` | Acciones de los módulos y del portal |
| `ProyectoVet/Models` | Entidades y modelos de las vistas |
| `ProyectoVet/Views` | Vistas Razor de cada módulo |
| `ProyectoVet/Data` | Contexto EF Core y actualización SQL de servicios |
| `ProyectoVet/Security` | Autenticación, validación de cookies, roles y contraseñas de propietarios |
| `ProyectoVet/Services` | Reglas, estados y transacciones de citas |
| `ProyectoVet/wwwroot` | Estilos, scripts y recursos estáticos |
| `ProyectoVet.Tests` | Pruebas unitarias y de integración HTTP |
| `performance` | Herramientas, muestras e informes de concurrencia y rendimiento |

## Pruebas

Ejecutar la suite funcional desde la raíz:

```powershell
dotnet test ProyectoVet.Tests/ProyectoVet.Tests.csproj --configuration Release
```

Se pueden seleccionar las categorías por separado:

```powershell
dotnet test ProyectoVet.Tests/ProyectoVet.Tests.csproj --configuration Release --filter "Category=Unit"
dotnet test ProyectoVet.Tests/ProyectoVet.Tests.csproj --configuration Release --filter "Category=Integration"
```

Las pruebas cubren autenticación, roles, paneles, gestión de pacientes, atención clínica, transiciones de citas y operaciones del propietario. Las pruebas HTTP ejecutan cookies, antiforgery, autorización y vistas Razor con una base aislada en memoria. Ese proveedor no reproduce los bloqueos, índices ni el rendimiento de SQL Server.

### Concurrencia SQL y rendimiento autenticado

Para ejecutar la evaluación con SQL Server LocalDB, Python 3 y datos sintéticos:

```powershell
dotnet run --project performance/SqlValidation/SqlValidation.csproj --configuration Release
python performance/summarize_validation.py
```

El ejecutor crea una base temporal independiente de la conexión de la aplicación, prueba reservas simultáneas, mide lecturas con sesiones autenticadas y elimina su base al finalizar. Guarda las muestras y resultados en `performance/authenticated`. Devuelve código distinto de cero si falla algún escenario o se supera el criterio de rendimiento.

La evidencia disponible registra 81 000 lecturas autenticadas, sin errores y con máximo de 240.721 ms. La evaluación de concurrencia registró 47 respuestas HTTP 500 en 60 reservas y no aprobó ninguno de los 12 lotes. No se guardaron citas solapadas, pero también fallaron reservas con recursos independientes.

El [informe de validación](performance/VALIDACION_SQL_Y_RENDIMIENTO.md) contiene el método, los resultados y los pasos de reproducción. Los tiempos corresponden a lecturas HTTP locales con datos sintéticos y una base pequeña; no acreditan el rendimiento de escrituras ni capacidad de producción.

## Limitaciones actuales

- Las reservas simultáneas en SQL Server pueden producir interbloqueos (error 1205). EF Core puede envolverlos en una excepción que el controlador no captura, causando HTTP 500. La corrección sigue pendiente.
- Las contraseñas de propietarios se guardan con hash; las cuentas antiguas con contraseña sin hash se convierten después de un inicio de sesión correcto. La autenticación de empleados compara actualmente la contraseña con el valor guardado en la base.
- El propietario consulta su perfil y sus mascotas, pero la actualización de esos datos y el restablecimiento de su contraseña se realizan mediante recepción o administración.
- El catálogo de medicamentos mantiene datos descriptivos; no administra existencias ni ventas. El catálogo de servicios mantiene nombre, descripción, duración y disponibilidad, sin precios.
