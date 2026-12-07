"""Genera el informe a partir de muestras reales, sin promediar percentiles."""
import csv
import json
import math
from pathlib import Path
import statistics

root = Path(__file__).resolve().parent
folder = root / 'authenticated'
concurrency = json.loads((folder / 'concurrency.json').read_text(encoding='utf-8'))
benchmark = json.loads((folder / 'results.json').read_text(encoding='utf-8'))
with (folder / 'results.csv').open(encoding='utf-8', newline='') as file:
    samples = list(csv.DictReader(file))
errors = sum(s['status'] != '200' for s in samples)
over = sum(float(s['latency_ms']) > benchmark['limit_ms'] for s in samples)
cases = concurrency['results']
responses = [r for case in cases for r in case['responses']]
lines = [
    '# Validación de concurrencia SQL y rendimiento autenticado', '',
    'Fecha local: 7 de diciembre de 2026 (Costa Rica).', '',
    '## Resultado', '',
    f'- Concurrencia: {sum(c["passed"] for c in cases)}/{len(cases)} lotes aprobados. '
    f'{sum(r["status"] >= 500 for r in responses)} respuestas HTTP 500 en {len(responses)} reservas.',
    f'- Lectura autenticada: {len(samples):,} solicitudes medidas; {errors} errores; '
    f'{over} respuestas superiores a {benchmark["limit_ms"] / 1000:g} segundos. '
    f'Máximo observado: {max(float(s["latency_ms"]) for s in samples):.3f} ms.', '',
    'Los dos puntos solicitados se ejecutaron. La validación de concurrencia detectó un defecto; '
    'no debe marcarse como aprobada. No se modificó la lógica de producción durante esta evaluación.', '',
    '## Entorno y método', '',
    '- Compilación Release, aplicación net8.0, Windows y SQL Server LocalDB en el mismo equipo. '
    'El ejecutor reutiliza controladores, vistas Razor, autenticación, autorización y servicios de la aplicación; '
    'arranca un host de prueba Kestrel en un puerto local aleatorio. No ejecuta el sembrado de Program.cs ni usa su conexión.',
    '- Base temporal con nombre aleatorio, creada desde el modelo EF y eliminada al finalizar. '
    'Datos exclusivamente sintéticos: 1 propietario, 10 mascotas, 6 empleados (1 administrador y 5 veterinarios), '
    '1 servicio de 30 minutos, 10 expedientes y 100 consultas. Las citas son las que persistieron durante la prueba de contención.',
    '- Motor: ' + concurrency['sql_version'].split('\n')[0] + '.',
    '- Contención: cuatro escenarios, tres repeticiones, cinco clientes independientes por lote (60 POST). '
    'Todos obtienen cookie y token antiforgery válidos antes de liberar una barrera de envío. '
    'Se comprueban respuestas y registros SQL después de cada lote; no se consideran aprobadas las respuestas HTTP 500.',
    '- Se usan fechas futuras distintas por lote, de lunes a sábado. Los inicios escalonados difieren '
    'en cinco minutos y duran treinta, para probar solapamientos que los índices de inicio único no bastan para impedir.',
    '- Lectura: nueve rutas, concurrencias de 1, 5 y 10, 1 000 solicitudes por lote y tres repeticiones '
    '(81 000 solicitudes). Cada trabajador inicia una sesión propia antes del lote; login fuera de las estadísticas. '
    'Administrador en módulos internos y propietario en su portal. Cinco solicitudes de calentamiento por ruta.',
    '- Las redirecciones no se siguen; solo HTTP 200 cuenta como lectura correcta. Se mide hasta recibir todo el HTML, '
    'sin recursos estáticos ni renderizado del navegador. Umbral: toda respuesta medida debe tardar como máximo 5 000 ms, '
    'además de no presentar errores. Las muestras CSV permiten recalcular percentiles.',
    '- Rendimiento y contención se ejecutan secuencialmente; no se mezclan sus tiempos.', '',
    '## Reservas simultáneas', '',
    '| Escenario | Ronda | Esperadas | Guardadas | Solapamientos | HTTP 500 | Aprobado |',
    '|---|---:|---:|---:|---|---:|---|'
]
labels = {'same_vet': 'Mismo veterinario, mascotas distintas', 'same_pet': 'Misma mascota, veterinarios distintos',
          'staggered_overlap': 'Mismo veterinario, inicios escalonados', 'independent': 'Mascotas y veterinarios distintos'}
for c in cases:
    lines.append(f'| {labels[c["scenario"]]} | {c["round"]} | {c["expected"]} | {c["stored"]} | '
                 f'{"Sí" if c["overlaps"] else "No"} | {sum(r["status"] >= 500 for r in c["responses"])} | '
                 f'{"Sí" if c["passed"] else "No"} |')
lines += ['', 'La ausencia de solapamientos acredita integridad en estos intentos, pero no disponibilidad: '
          'las reservas independientes deben poder completarse. Es necesario corregir el manejo de contención '
          'y repetir la prueba antes de cerrar el defecto. Los tiempos de las escrituras están en concurrency.json; '
          'no forman parte del resultado de lectura.', '',
          '### Diagnóstico del defecto', '',
          'Una repetición separada de cuatro lotes confirmó interbloqueos SQL (error 1205). '
          'EF Core los propaga como InvalidOperationException con una SqlException interna. '
          'El filtro de excepciones de SaveAppointmentAsync captura DbUpdateException o SqlException, '
          'pero no esa envoltura; por eso la petición termina en HTTP 500. '
          'La evidencia resumida está en `sql-diagnostic/exception.txt`; los resultados de la repetición '
          'se conservan en `sql-diagnostic/concurrency.json`. Esta repetición no coincidió con las mediciones de rendimiento.', '',
          'Corrección pendiente: revisar el alcance de los bloqueos y aplicar, si corresponde, reintentos acotados '
          'de la transacción completa (validación y guardado), con respuesta controlada al agotar los intentos. '
          'Reintentar únicamente SaveChanges o capturar la excepción sin resolver las reservas independientes '
          'no bastaría para aprobar estos escenarios. No se implementó esa corrección porque el alcance solicitado '
          'fue ejecutar y documentar las dos evaluaciones.', '', '## Lecturas con sesión autenticada', '',
          '| Ruta | Clientes | Muestras | Promedio ms | p95 ms | Máximo ms | Errores | >5 s |',
          '|---|---:|---:|---:|---:|---:|---:|---:|']
for path in dict.fromkeys(s['path'] for s in samples):
    for clients in (1, 5, 10):
        group = [s for s in samples if s['path'] == path and int(s['concurrency']) == clients]
        values = sorted(float(s['latency_ms']) for s in group)
        lines.append(f'| `{path}` | {clients} | {len(group)} | {statistics.mean(values):.3f} | '
                     f'{values[math.ceil(len(values)*.95)-1]:.3f} | {max(values):.3f} | '
                     f'{sum(s["status"] != "200" for s in group)} | {sum(v > 5000 for v in values)} |')
lines += ['', '## Alcance de la evidencia', '',
          'El cumplimiento del umbral solo se refiere a estas lecturas locales, con esta base pequeña y cachés calientes. '
          'No acredita tiempos de escritura, experiencia completa del navegador, capacidad de producción, carga sostenida '
          'ni bases grandes. Las cuentas se autentican realmente, pero son sintéticas. '
          'No se ensayaron simultáneamente cambios y cancelaciones del personal. '
          'La base se creó desde el modelo actual: no verifica los índices de una instalación existente.', '',
          '## Repetir', '', 'Desde la raíz del repositorio, con .NET 8 o superior, Python 3 y LocalDB disponibles:', '',
          '```powershell',
          'dotnet run --project performance/SqlValidation/SqlValidation.csproj --configuration Release',
          'python performance/summarize_validation.py', '```', '',
          'El ejecutor devuelve código 1 si falla algún escenario o el criterio de rendimiento, conserva la evidencia '
          'y elimina su base temporal mediante finally. No imprime ni guarda cookies, tokens o contraseñas. '
          'Los archivos de authenticated se sobrescriben al repetir; copiar los resultados si se necesita compararlos.', '',
          'Para ejecutar solo contención (una ronda por escenario) y registrar diagnóstico SQL:', '', '```powershell',
          'dotnet run --project performance/SqlValidation/SqlValidation.csproj --configuration Release -- --concurrency-only',
          '```', '',
          'La ejecución completa guarda `authenticated/concurrency.json`, `authenticated/results.json` y '
          '`authenticated/results.csv`. El diagnóstico separado escribe `sql-diagnostic/concurrency.json`. '
          'El informe de noviembre se conserva como referencia histórica.']
(root / 'VALIDACION_SQL_Y_RENDIMIENTO.md').write_text('\n'.join(lines) + '\n', encoding='utf-8')
print(f'Informe generado: {len(samples)} lecturas; {errors} errores; {over} sobre el límite.')
