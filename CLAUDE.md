# POS para PYMES

Sistema POS instalable por cliente (Guatemala). .NET 10, PostgreSQL 18,
Blazor WebAssembly + MudBlazor. Monolito modular; mismo despliegue en central y sucursal.

## Antes de trabajar
1. Lee `docs/plan/estado.md` y el plan del hito en `docs/plan/`.
2. Lee el documento de diseño que aplique (mapa abajo). No decidas de memoria.
3. Presenta un plan y espera aprobación. El plan indica: documentos y pantallas
   que cubre, archivos, pruebas, eventos de sincronización, auditoría y permisos.

## Reglas que no se rompen
- No asumas. Ante un vacío o contradicción en el diseño, detente y pregunta.
- No cambies decisiones de `docs/diseno/00-registro-de-decisiones.md`.
- Documentos y movimientos son inmutables: se corrigen con anulación o reversa.
- Cada dato tiene un nodo propietario (doc 02 §4).
- El efecto de una operación en venta, inventario, caja, crédito y auditoría va en
  una sola transacción. Fiscal, contabilidad y sincronización reaccionan a eventos.
- Todo cambio sincronizable escribe en el outbox en la misma transacción.
- Validaciones y cálculos mandan en el servidor; el cliente solo previsualiza.
- El núcleo no pregunta por el rubro: reglas enchufables (doc 07).
- Un módulo solo usa los `.Contracts` de otro.
- Importes numeric(18,2), unitarios (18,6), cantidades (18,4). En C#, decimal.
- Total de línea de venta: redondeo hacia arriba a Q0.10 (doc 04 §3).

## Trabajo
- Tareas pequeñas: una rama, un objetivo, revisable en menos de 30 minutos.
- Prueba primero en cálculo de precio, IVA, costo, existencias, permisos y sync.
- Antes de dar por terminado: compilar sin advertencias, todas las pruebas en verde,
  revisión en un subagente y resumen de qué debe revisar el usuario.
- El usuario sabe poco de frontend: en cambios de UI explica la decisión en dos líneas
  y da pasos para probarlo a mano.
- Git: solo commits locales (Conventional Commits en español). Nunca push, PR,
  merge ni reescritura de historia.
- Datos del cliente o de pacientes: nunca en el repositorio ni en las pruebas.

## Entorno
- Desarrollo en Windows; CI también corre en Linux: usa `Path.Combine` y respeta
  mayúsculas en nombres de archivo.
- Las pruebas de integración requieren Docker Desktop en ejecución.

## Comandos
- Compilar: `dotnet build`
- Probar: `dotnet test`
- Formato: `dotnet format --verify-no-changes`
- Base local (primera vez): copiar `.env.example` a `.env` y definir `POS_PG_PASSWORD` y `POS_APP_PASSWORD`
- Levantar la base: `docker compose up -d --wait`
- Migrar (crea el rol `pos_app`): `dotnet run --project src/Host/Pos.Server -- migrate`
- Ver estado: `docker compose ps`
- Detenerla: `docker compose down` (conserva los datos; `-v` los borra)
- Arrancar el servidor: `dotnet run --project src/Host/Pos.Server` (http://localhost:5080/health)

## Mapa de diseño (`docs/diseno/`)
- 01 alcance · 02 arquitectura · 03 stack · 04 modelo de datos
- 05 sincronización · 06 seguridad y auditoría · 07 reglas y perfiles
- 08 inventario y costo · 09 contabilidad (no construir: pendiente de contador)
- 10 fiscal · 11 plan · 12 pantallas y reportes · 13 instalación y operación
