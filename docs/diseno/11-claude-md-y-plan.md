# 11 — CLAUDE.md y plan de construcción para Claude Code

Estado: **aprobado** (2026-12-07). Decisiones D126 en adelante.

## 1. Contexto

| Tema | Definición |
|---|---|
| Equipo | Una persona. Experiencia en backend .NET y PostgreSQL; poca en frontend |
| Capacidad | 2 h diarias, lunes a sábado (unas 300 h al 31-05-2027) |
| Herramienta | Claude Code en terminal, en Windows nativo (sin WSL); Docker Desktop para PostgreSQL y pruebas |
| Revisión | El usuario aprueba cada plan antes de ejecutar y hace los pull requests. Claude Code apoya en revisión y pruebas |
| Git | Claude Code solo hace commits locales; push y PR los hace el usuario |
| Repositorio | GitHub, con GitHub Actions |
| Piloto | Farmacia: 7 sucursales y 1 bodega, 1 caja por sucursal, central en nube/VPS |
| Fecha | Meta mayo 2027. Si a fines de marzo hay atraso, **se mueve la fecha**; el alcance no se recorta |

## 2. Alcance del piloto

**Incluye:** venta y caja; usuarios, roles y auditoría; catálogo y precios; lotes y vencimientos; ajustes, regularización y mínimos/máximos; compras en bodega; pago a proveedores desde la central; compras y gastos locales (con pago desde caja); traslados; sincronización; venta de controlados; migración; instalación en 8 nodos; respaldos; licencias y actualización automática; reportes básicos y gerenciales.

**Queda para después:** crédito a clientes, contabilidad, órdenes de compra, cotizaciones, promociones, devoluciones y vales, toma de inventario, preventa, tickets en espera, FEL.

La farmacia factura por fuera: el piloto imprime "No es factura" y permite anotar la factura externa (D83).

| Pantallas y reportes del documento 12 | Piloto |
|---|---|
| Acceso y venta | A01–A05, V01–V07, V10, V15–V18 |
| Catálogo | M01–M03 |
| Inventario | I01–I03, I06–I10 |
| Compras y clientes | C01, C03–C06; T01 sin crédito |
| Gastos | K07 (categorías) |
| Administración | S01–S10 |
| Reportes | R01–R04, R08–R15, R17, R18 |

Efectos del recorte:
- C06 en bodega es solo consulta (no hay órdenes); en sucursal genera solicitud de traslado.
- Sin devoluciones, solo se corrige una venta anulándola con su turno abierto.
- Sin toma de inventario, las existencias iniciales se migran de la base actual; las diferencias se ajustan después.
- Los pagos de C05 se registran con forma (efectivo, cheque, transferencia), número y banco como texto; no hay cuentas bancarias.
- Las categorías de gasto no tienen cuenta contable hasta activar la contabilidad.

## 3. Capacidad y calendario

Estimación inicial, con mucha incertidumbre. Se recalibra al cerrar H2 con las horas reales; C05, R17 y K07 se confirmaron después de estimar.

| Hito | Contenido | Horas | Utilizable al terminar |
|---|---|---|---|
| H0 Preparación | Repositorio, documentos, CLAUDE.md, solución, CI, entorno Windows | 14 | Compila y prueba en CI |
| H1 Base | org, identity, permisos, auditoría, outbox, marco Blazor | 40 | Ingreso y administración de usuarios |
| H2 Catálogo | Productos, presentaciones, combos, principios activos, precios, cálculo | 40 | Catálogo y consulta de precio |
| H3 Inventario | Kardex, existencias, lotes, FEFO, ajustes, mín/máx, costo | 40 | Existencias controladas |
| H4 Venta y caja | Turnos, venta, cobro, impresión, gaveta, anulación, movimientos | 70 | **Nodo único que vende de punta a punta** |
| H5 Multinodo | Sincronización, alta de nodo, certificados, recuperación | 70 | Central y 2 sucursales |
| H6 Abastecimiento | Compras en bodega y sucursal, pagos a proveedor, gastos de caja, traslados | 50 | Ciclo bodega → sucursal |
| H7 Farmacia | Controlados, receta, vencidos, libro | 25 | Venta de controlados |
| H8 Reportes | Tablero, reportes, PDF y Excel | 35 | Gestión |
| H9 Operación | Instalador, respaldos, actualizador, licencias | 60 | Instalable y actualizable |
| H10 Migración | Extracción desde la base actual, carga y verificación | 20 | Datos reales cargados |
| H11 Piloto | Ensayo, instalación en 8 nodos, capacitación, ajustes | 25 | En producción |
| **Total** | | **489** | |

**La estimación supera la capacidad.** Con 12 h semanales, 350–500 h llevan el arranque a **julio–septiembre de 2027**.

**Control del 31-03-2027:** H4 aceptado. Si no, se fija una fecha nueva en ese momento y se avisa al cliente. H0–H4 suman 204 h y para esa fecha habrá unas 198 h disponibles.

**Antes de cada hito:**

| Antes de | Se necesita |
|---|---|
| H3 | Revisión del contador de D53 (P04) |
| H5 | Documento 13: instalación, alta de nodos, certificados y respaldos |
| H7 | Revisión de la normativa del MSPAS (P07) |
| H9 | Documento 13 completo, incluido el lado del proveedor (licencias y actualizaciones) |
| H10 | Motor y esquema de la base actual del cliente |
| H11 | Régimen del cliente, equipos, impresoras e internet de cada local |

## 4. Documentos en el repositorio

- Se copian a `docs/diseno/` y **el repositorio pasa a ser la fuente de verdad**. Si algo se diseña fuera, se copia al repositorio antes de construirlo.
- Un cambio de diseño va en un commit `docs:` propio, con su entrada en el registro de decisiones, antes del código que lo usa.
- Claude Code no cambia decisiones aprobadas: si encuentra un vacío o contradicción, se detiene y pregunta.
- `docs/plan/estado.md`: hito actual, tarea en curso, pendientes. `docs/plan/Hnn.md`: tareas y criterios de aceptación, redactado al iniciar cada hito.

## 5. Estructura del repositorio y de la solución

`Pos` es un nombre provisional.

```text
/
├── CLAUDE.md
├── .claude/            settings.json, rules/
├── docs/diseno/        documentos 00–13
├── docs/plan/          estado.md, H00.md …
├── src/
│   ├── Host/Pos.Server          ASP.NET Core, API, workers, servicio de Windows
│   ├── Client/Pos.Web           Blazor WebAssembly, carpetas por módulo
│   ├── Shared/Pos.Kernel        ids, dinero, redondeo, resultado
│   ├── Shared/Pos.Persistence   DbContext base, transacción compartida y migraciones
│   ├── Shared/Pos.Calculations  precio e IVA (servidor y cliente)
│   ├── Modules/<Modulo>/        Pos.<Modulo> y Pos.<Modulo>.Contracts
│   └── Ops/Pos.Updater
├── tests/              por módulo, Integration, Architecture, E2E
└── tools/              Pos.Migration, Pos.Vendor
```

- Módulos: Org, Identity, Catalog, Inventory, Purchasing, Sales, Cash, Receivables, Accounting, Fiscal, Rules, Audit, Sync, Pharmacy. Un proyecto se crea cuando su hito lo necesita.
- Un módulo referencia de otro **solo** su `.Contracts`; lo verifica una prueba de arquitectura.
- Un `DbContext` por módulo, compartiendo conexión y transacción en cada operación. Migraciones por módulo, en orden fijo.
- Textos de interfaz en archivos de recursos desde el inicio.

**Idioma:** código e identificadores en inglés; interfaz, documentos y commits en español.

**Dependencias**

| Uso | Librería |
|---|---|
| PDF | QuestPDF Community. Gratis con ingresos anuales del proveedor menores a US$1 millón; no aplica a clientes de gobierno ni cotizados en bolsa. Confirmar con QuestPDF el caso de un producto instalado en el cliente |
| Excel | ClosedXML |
| Pruebas | xUnit; Testcontainers con PostgreSQL 18, bUnit, Playwright |
| ESC/POS | Implementación propia mínima |

Toda dependencia nueva se propone en el plan con su licencia. Evitar las que pasaron a licencia comercial (p. ej. MediatR, MassTransit, FluentAssertions 8) y PDFsharp/MigraDoc 6.5 o superior (AGPL).

## 6. Instrucciones para Claude Code

Un `CLAUDE.md` raíz corto (la guía oficial recomienda menos de 200 líneas) y reglas por ruta en `.claude/rules/`. Los documentos de diseño se **citan por ruta**, sin `@`, para no cargarlos en cada sesión.

### 6.1 CLAUDE.md

```markdown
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
- Base local y arranque: (completar en H0)

## Mapa de diseño (`docs/diseno/`)
- 01 alcance · 02 arquitectura · 03 stack · 04 modelo de datos
- 05 sincronización · 06 seguridad y auditoría · 07 reglas y perfiles
- 08 inventario y costo · 09 contabilidad (no construir: pendiente de contador)
- 10 fiscal · 11 plan · 12 pantallas y reportes · 13 instalación y operación
```

### 6.2 Reglas por ruta

| Archivo en `.claude/rules/` | `paths` | Contenido |
|---|---|---|
| dominio.md | `src/Modules/**`, `src/Shared/**` | Inmutabilidad, reversas, redondeo, permisos y auditoría por acción |
| persistencia.md | `**/Persistence/**`, `**/Migrations/**` | Convenciones del doc 04 §1, particiones, migraciones solo aditivas entre versiones contiguas, nunca editar una ya integrada |
| sync.md | `src/Modules/Sync/**`, `**/Events/**` | Sobre del evento, idempotencia, versión de esquema, catálogo del doc 05 |
| ui.md | `src/Client/**` | Fichas del doc 12, atajos, foco en lectura, recursos, componentes MudBlazor |
| pruebas.md | `tests/**` | PostgreSQL real, nombres, datos sintéticos, sin dependencias de orden |

No se usan `CLAUDE.md` anidados al inicio.

### 6.3 Permisos del proyecto

| `.claude/settings.json` | Valor |
|---|---|
| Modo inicial | `plan` |
| Denegar | `git push`, `gh pr`, `git reset --hard`, `git rebase`, `git merge`, `git commit --amend`; lectura de `.env` y secretos, también por consola (`cat`, `Get-Content`) para `.env` |
| Permitir sin preguntar | `dotnet build/test/format`, `git status/diff/log/add/commit` |

- En Windows, cada regla de comandos se escribe dos veces: `Bash(…)` y `PowerShell(…)`.
- El sandbox de comandos de Claude Code no está disponible en Windows nativo, y las reglas comparan el texto del comando (`git -C . push` no coincide con `git push *`). Por eso **proteger `main` en GitHub es obligatorio**.

## 7. Ciclo de una tarea

1. El usuario crea la rama y pide la tarea del plan del hito.
2. Claude Code presenta el plan; el usuario lo corrige o aprueba.
3. Implementa con pruebas y ejecuta compilación, pruebas y formato.
4. Revisión en subagente o sesión nueva, con esta lista: diseño respetado, transacción, outbox, auditoría, permisos en servidor, concurrencia, pruebas de casos límite.
5. Commit local y resumen: qué cambió, qué revisar, cómo probarlo.
6. El usuario revisa, hace push y abre el PR; CI en verde antes de integrar.

Una tarea no supera dos sesiones de 2 horas. Cada sesión termina actualizando `estado.md`.

## 8. Aceptación y pruebas

**Un hito se acepta cuando:**
- Las pruebas automáticas pasan en CI.
- La lista manual, derivada de las fichas del documento 12, pasa en un equipo Windows.
- No quedan defectos que pierdan datos, descuadren caja o existencia, o impidan vender.
- `estado.md` y la documentación están al día.

| Nivel | Cubre |
|---|---|
| Unitarias | Precio, redondeo, IVA, costo promedio, FEFO, permisos |
| Integración (PostgreSQL real) | Transacciones, proyecciones, restricciones, particiones, migraciones |
| Sincronización | Dos o tres nodos: sin conexión, duplicados, desorden, reinicio, restauración |
| Arquitectura | Referencias entre módulos |
| UI | bUnit en componentes con lógica; Playwright en venta, cobro, turno y traslado |
| Carga | 10 000 productos, 8 nodos y el volumen del piloto |

**Metas de rendimiento:** código leído → línea en menos de 300 ms; cobrar → ticket en menos de 2 s; búsqueda por nombre en menos de 500 ms; venta visible en la central en menos de 1 min con conexión.

**CI:** en cada PR, compilar, probar y verificar formato en Linux; compilar y publicar el servicio en Windows. Servicio, certificados, impresora y gaveta se prueban a mano en un equipo Windows.

## 9. Convenciones de Git

- `main` siempre desplegable y protegida.
- Rama corta por tarea: `h04/cobro-efectivo`.
- Conventional Commits en español: `feat(ventas): …`, `fix`, `test`, `docs`, `refactor`, `chore`.
- Un PR por tarea; migraciones y su código en el mismo PR.
- Etiqueta al aceptar cada hito (`h04`); versiones del producto desde H9.
- `.gitattributes` fija el fin de línea, para que Windows y CI en Linux coincidan.

## 10. Dependencias externas

| Pendiente | Qué se construye | Qué espera |
|---|---|---|
| P04 Contador (antes de febrero 2027) | Costeo según D53, aislado para poder cambiarlo; eventos y datos completos | Módulo de contabilidad: después del piloto. Al activarlo parte de saldos de apertura, sin contabilizar hacia atrás |
| P05 FEL | En H4: datos del receptor, impuestos por línea, referencia externa, interfaz de certificador y adaptador vacío | Certificador simulado e integración real: después del piloto |
| P07 MSPAS (la revisan el usuario y Claude, durante H3–H4; valida el regente) | Lotes, vencimientos y principio activo | Receta y libro de controlados (H7) |

P07 puede cambiar el modelo: hoy solo existe `is_controlled` y no distingue estupefacientes de psicotrópicos.

## 11. Migración

- Hay acceso a la base de datos actual. `tools/Pos.Migration` extrae a las plantillas de carga inicial, que validan todo antes de aplicar (doc 08 §8).
- Las existencias iniciales son las de la base actual, sin conteo previo.
- Lo que no traiga lote o vencimiento confiable entra como **lote pendiente** y el cliente lo asigna después en I10. Mientras tanto se vende sin validar vencimiento; avisar al cliente antes de arrancar.
- Inspeccionar motor, esquema y calidad de datos durante H2.
- Se trabaja con una copia anonimizada; los datos reales no entran al repositorio.

## 12. Primeras acciones (H0)

1. Crear el repositorio y proteger `main`.
2. En Windows: SDK de .NET 10, Git for Windows, Docker Desktop y Claude Code.
3. Copiar los documentos a `docs/diseno/`.
4. Pedir a Claude Code el plan de H0: `CLAUDE.md`, reglas, permisos, `.gitattributes`, solución vacía, prueba de arquitectura y CI.
5. En paralelo: agendar al contador, pedir al cliente su régimen y acceso a una copia de la base, y listar equipos e impresoras.
