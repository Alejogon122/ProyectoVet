# Validación de concurrencia SQL y rendimiento autenticado

Fecha local: 7 de diciembre de 2026 (Costa Rica).

## Resultado

- Concurrencia: 0/12 lotes aprobados. 47 respuestas HTTP 500 en 60 reservas.
- Lectura autenticada: 81,000 solicitudes medidas; 0 errores; 0 respuestas superiores a 5 segundos. Máximo observado: 240.721 ms.

Los dos puntos solicitados se ejecutaron. La validación de concurrencia detectó un defecto; no debe marcarse como aprobada. No se modificó la lógica de producción durante esta evaluación.

## Entorno y método

- Compilación Release, aplicación net8.0, Windows y SQL Server LocalDB en el mismo equipo. El ejecutor reutiliza controladores, vistas Razor, autenticación, autorización y servicios de la aplicación; arranca un host de prueba Kestrel en un puerto local aleatorio. No ejecuta el sembrado de Program.cs ni usa su conexión.
- Base temporal con nombre aleatorio, creada desde el modelo EF y eliminada al finalizar. Datos exclusivamente sintéticos: 1 propietario, 10 mascotas, 6 empleados (1 administrador y 5 veterinarios), 1 servicio de 30 minutos, 10 expedientes y 100 consultas. Las citas son las que persistieron durante la prueba de contención.
- Motor: Microsoft SQL Server 2025 (RTM-CU3) (KB5077896) - 17.0.4025.3 (X64) .
- Contención: cuatro escenarios, tres repeticiones, cinco clientes independientes por lote (60 POST). Todos obtienen cookie y token antiforgery válidos antes de liberar una barrera de envío. Se comprueban respuestas y registros SQL después de cada lote; no se consideran aprobadas las respuestas HTTP 500.
- Se usan fechas futuras distintas por lote, de lunes a sábado. Los inicios escalonados difieren en cinco minutos y duran treinta, para probar solapamientos que los índices de inicio único no bastan para impedir.
- Lectura: nueve rutas, concurrencias de 1, 5 y 10, 1 000 solicitudes por lote y tres repeticiones (81 000 solicitudes). Cada trabajador inicia una sesión propia antes del lote; login fuera de las estadísticas. Administrador en módulos internos y propietario en su portal. Cinco solicitudes de calentamiento por ruta.
- Las redirecciones no se siguen; solo HTTP 200 cuenta como lectura correcta. Se mide hasta recibir todo el HTML, sin recursos estáticos ni renderizado del navegador. Umbral: toda respuesta medida debe tardar como máximo 5 000 ms, además de no presentar errores. Las muestras CSV permiten recalcular percentiles.
- Rendimiento y contención se ejecutan secuencialmente; no se mezclan sus tiempos.

## Reservas simultáneas

| Escenario | Ronda | Esperadas | Guardadas | Solapamientos | HTTP 500 | Aprobado |
|---|---:|---:|---:|---|---:|---|
| Mismo veterinario, mascotas distintas | 1 | 1 | 1 | No | 4 | No |
| Mismo veterinario, mascotas distintas | 2 | 1 | 1 | No | 3 | No |
| Mismo veterinario, mascotas distintas | 3 | 1 | 1 | No | 4 | No |
| Misma mascota, veterinarios distintos | 1 | 1 | 1 | No | 4 | No |
| Misma mascota, veterinarios distintos | 2 | 1 | 1 | No | 4 | No |
| Misma mascota, veterinarios distintos | 3 | 1 | 1 | No | 4 | No |
| Mismo veterinario, inicios escalonados | 1 | 1 | 1 | No | 4 | No |
| Mismo veterinario, inicios escalonados | 2 | 1 | 1 | No | 4 | No |
| Mismo veterinario, inicios escalonados | 3 | 1 | 1 | No | 4 | No |
| Mascotas y veterinarios distintos | 1 | 5 | 1 | No | 4 | No |
| Mascotas y veterinarios distintos | 2 | 5 | 1 | No | 4 | No |
| Mascotas y veterinarios distintos | 3 | 5 | 1 | No | 4 | No |

La ausencia de solapamientos acredita integridad en estos intentos, pero no disponibilidad: las reservas independientes deben poder completarse. Es necesario corregir el manejo de contención y repetir la prueba antes de cerrar el defecto. Los tiempos de las escrituras están en concurrency.json; no forman parte del resultado de lectura.

### Diagnóstico del defecto

Una repetición separada de cuatro lotes confirmó interbloqueos SQL (error 1205). EF Core los propaga como InvalidOperationException con una SqlException interna. El filtro de excepciones de SaveAppointmentAsync captura DbUpdateException o SqlException, pero no esa envoltura; por eso la petición termina en HTTP 500. La evidencia resumida está en `sql-diagnostic/exception.txt`; los resultados de la repetición se conservan en `sql-diagnostic/concurrency.json`. Esta repetición no coincidió con las mediciones de rendimiento.

Corrección pendiente: revisar el alcance de los bloqueos y aplicar, si corresponde, reintentos acotados de la transacción completa (validación y guardado), con respuesta controlada al agotar los intentos. Reintentar únicamente SaveChanges o capturar la excepción sin resolver las reservas independientes no bastaría para aprobar estos escenarios. No se implementó esa corrección porque el alcance solicitado fue ejecutar y documentar las dos evaluaciones.

## Lecturas con sesión autenticada

| Ruta | Clientes | Muestras | Promedio ms | p95 ms | Máximo ms | Errores | >5 s |
|---|---:|---:|---:|---:|---:|---:|---:|
| `/Consultas/Index` | 1 | 3000 | 12.060 | 21.033 | 229.075 | 0 | 0 |
| `/Consultas/Index` | 5 | 3000 | 22.381 | 28.402 | 187.306 | 0 | 0 |
| `/Consultas/Index` | 10 | 3000 | 35.871 | 50.667 | 240.721 | 0 | 0 |
| `/Consultas/Create` | 1 | 3000 | 5.589 | 8.623 | 17.878 | 0 | 0 |
| `/Consultas/Create` | 5 | 3000 | 11.009 | 23.349 | 164.290 | 0 | 0 |
| `/Consultas/Create` | 10 | 3000 | 17.931 | 30.442 | 169.600 | 0 | 0 |
| `/Mascotas/Index` | 1 | 3000 | 4.094 | 6.649 | 42.575 | 0 | 0 |
| `/Mascotas/Index` | 5 | 3000 | 5.158 | 6.890 | 21.140 | 0 | 0 |
| `/Mascotas/Index` | 10 | 3000 | 9.704 | 15.107 | 127.138 | 0 | 0 |
| `/Citas/Index` | 1 | 3000 | 5.470 | 9.625 | 106.512 | 0 | 0 |
| `/Citas/Index` | 5 | 3000 | 6.991 | 9.355 | 32.772 | 0 | 0 |
| `/Citas/Index` | 10 | 3000 | 10.865 | 14.367 | 101.032 | 0 | 0 |
| `/Consultas/Details/1` | 1 | 3000 | 4.421 | 8.398 | 98.927 | 0 | 0 |
| `/Consultas/Details/1` | 5 | 3000 | 4.861 | 6.604 | 21.343 | 0 | 0 |
| `/Consultas/Details/1` | 10 | 3000 | 7.321 | 10.513 | 86.572 | 0 | 0 |
| `/Propietario/Index` | 1 | 3000 | 4.616 | 7.634 | 106.278 | 0 | 0 |
| `/Propietario/Index` | 5 | 3000 | 6.206 | 8.215 | 13.060 | 0 | 0 |
| `/Propietario/Index` | 10 | 3000 | 8.940 | 12.031 | 25.026 | 0 | 0 |
| `/Propietario/Mascotas` | 1 | 3000 | 3.009 | 4.818 | 7.890 | 0 | 0 |
| `/Propietario/Mascotas` | 5 | 3000 | 4.648 | 6.544 | 23.080 | 0 | 0 |
| `/Propietario/Mascotas` | 10 | 3000 | 7.875 | 14.887 | 38.529 | 0 | 0 |
| `/Propietario/Citas` | 1 | 3000 | 4.370 | 7.424 | 118.125 | 0 | 0 |
| `/Propietario/Citas` | 5 | 3000 | 7.888 | 16.081 | 148.923 | 0 | 0 |
| `/Propietario/Citas` | 10 | 3000 | 9.229 | 13.525 | 111.547 | 0 | 0 |
| `/Propietario/Disponibilidad` | 1 | 3000 | 7.221 | 10.014 | 19.592 | 0 | 0 |
| `/Propietario/Disponibilidad` | 5 | 3000 | 11.196 | 14.317 | 25.406 | 0 | 0 |
| `/Propietario/Disponibilidad` | 10 | 3000 | 18.157 | 28.785 | 154.268 | 0 | 0 |

## Alcance de la evidencia

El cumplimiento del umbral solo se refiere a estas lecturas locales, con esta base pequeña y cachés calientes. No acredita tiempos de escritura, experiencia completa del navegador, capacidad de producción, carga sostenida ni bases grandes. Las cuentas se autentican realmente, pero son sintéticas. No se ensayaron simultáneamente cambios y cancelaciones del personal. La base se creó desde el modelo actual: no verifica los índices de una instalación existente.

## Repetir

Desde la raíz del repositorio, con .NET 8 o superior, Python 3 y LocalDB disponibles:

```powershell
dotnet run --project performance/SqlValidation/SqlValidation.csproj --configuration Release
python performance/summarize_validation.py
```

El ejecutor devuelve código 1 si falla algún escenario o el criterio de rendimiento, conserva la evidencia y elimina su base temporal mediante finally. No imprime ni guarda cookies, tokens o contraseñas. Los archivos de authenticated se sobrescriben al repetir; copiar los resultados si se necesita compararlos.

Para ejecutar solo contención (una ronda por escenario) y registrar diagnóstico SQL:

```powershell
dotnet run --project performance/SqlValidation/SqlValidation.csproj --configuration Release -- --concurrency-only
```

La ejecución completa guarda `authenticated/concurrency.json`, `authenticated/results.json` y `authenticated/results.csv`. El diagnóstico separado escribe `sql-diagnostic/concurrency.json`. El informe de noviembre se conserva como referencia histórica.
