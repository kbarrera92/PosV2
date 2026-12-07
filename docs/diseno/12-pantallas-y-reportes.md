# 12 — Pantallas y reportes (v1)

Estado: **aprobado** (2026-12-07); actualizado con el documento 11. Resuelve P21. Las propuestas marcadas **(P)** quedaron aprobadas (D125); la marca se conserva solo como referencia de su origen. El subconjunto del piloto está en el documento 11, sección 2.

Las secciones 2 a 12 recogen las decisiones D88 a D124 y lo ya aprobado en los documentos 01 a 10. La sección 14 indica dónde quedó cada ajuste.

## 1. Convenciones

- **Nodo:** C = central, S = sucursal. El nodo único tiene ambos.
- **Dispositivo:** PC salvo que se indique T (tableta).
- **Permiso:** los códigos son **(P)** en su totalidad. "—" = basta la sesión. El catálogo completo está en la sección 12.
- **Autoriza:** si el usuario no tiene el permiso, puede autorizar otro en la misma pantalla (A03). En las acciones de la sección 3 del documento 06, el motivo es obligatorio.
- Las validaciones se aplican en el servidor; el cliente solo previsualiza.

## 2. Criterios generales

- Venta pensada para **teclado y lector**; el táctil es secundario.
- **Tabletas:** preventa, toma de inventario, recepción de compras y traslados, consulta de precio y existencia. No cobran. Leen códigos con **lector externo** (Bluetooth o USB, modo teclado).
- **Costos y márgenes:** visibles solo con `cost.view`, en pantallas, reportes y exportaciones de cualquier nodo. **(P)** Quien registra una compra u orden ve el costo que está digitando.
- **Alertas:** solo dentro del sistema; sin correo.
- **Impresos:**

| Impreso | Medio |
|---|---|
| Venta (comprobante o factura), preventa con código, reimpresión marcada COPIA | Ticket |
| Cotización | Carta / PDF |
| Orden de compra | PDF |
| Guía de traslado | Carta |
| **(P)** Vale, devolución, abono, retiro, pago a proveedor, apertura y cierre de turno | Ticket |

**(P)** Carta y PDF se generan en el servidor y se imprimen desde el navegador.

### Atajos de la pantalla de venta (P)

| Tecla | Acción | Tecla | Acción |
|---|---|---|---|
| F2 | Buscar producto | F8 | Poner en espera |
| F3 | Cantidad | F9 | Recuperar pendiente |
| F4 | Cliente | F10 | Cobrar |
| F6 | Descuento manual | Supr | Quitar línea |
| F7 | Cambiar lote | Esc | Cerrar panel |

Se evitan F5, F11 y F12 por el navegador. El foco vuelve siempre al campo de lectura.

## 3. Acceso y marco

### A01 Ingreso
- **Nodo:** C, S (PC, T) · **Permiso:** —
- **Datos:** usuario, contraseña; ubicación, solo en un equipo sin registrar de un nodo con varias (D166).
- **Validaciones:** bloqueo por intentos fallidos; usuario activo.

### A02 Cambio de cajero y bloqueo de pantalla
- **Nodo:** S · **Permiso:** —
- **Datos:** usuario (lista), PIN de 6 dígitos.
- **Validaciones:** solo equipos registrados. En turno por caja el PIN cambia de cajero; en turno por cajero solo desbloquea al dueño del turno (para que entre otro, se cierra el turno).

### A03 Autorización en el momento (diálogo)
- **Datos:** acción, usuario autorizador, PIN, motivo.
- **Validaciones:** el autorizador tiene el permiso en esa ubicación. Vale para una sola operación; guarda `authorized_by`.

### A04 Inicio (tablero)
- **Nodo:** C, S · **Permiso:** `dashboard.view`
- **Datos:** ventas del día, margen (`cost.view`), alertas, estado de sucursales (solo C). En S, solo la propia sucursal.
- **Acciones:** abrir el detalle de cada indicador.
- Quien no tiene el permiso entra directo a su menú **(P)**.

### A05 Centro de alertas
- **Nodo:** C, S · **Permiso:** cada alerta se muestra según el permiso del módulo.
- **Alertas:** stock mínimo, vencimientos, existencia negativa, lotes pendientes, recepciones por conciliar, diferencias de traslado, órdenes por aprobar, crédito sobre el límite, sincronización atrasada, rechazos y contingencias fiscales, licencia por vencer.

**En el marco de toda pantalla:** usuario, ubicación, caja y turno; indicador de conexión, pendientes y última sincronización (en S).

## 4. Venta y caja

### V01 Apertura de turno
- **Nodo:** S · **Permiso:** `cash.shift`
- **Datos:** caja, cantidad por denominación; el sistema suma.
- **Validaciones:** un turno abierto por caja y, en modo por cajero, uno por usuario. Requiere usuario y contraseña.

### V02 Venta
- **Nodo:** S · **Permiso:** `sales.sell`
- **Datos:** líneas (producto, presentación, lote, cantidad, precio, origen del precio, total), cliente (CF por defecto), totales.
- **Acciones:** leer código, buscar, cambiar cantidad y presentación, quitar línea, cambiar lote, descuento manual (`sales.discount`, autoriza), poner en espera, recuperar pendiente, cargar cotización, cobrar.
- **Validaciones:** resolución de precio y redondeo de línea (doc. 04); venta sin existencia permitida y auditada, salvo producto bloqueado; sin lotes vencidos si aplica el bloqueo; cantidades según decimales de la unidad. Las líneas se recalculan hasta cobrar.

### V03 Búsqueda de producto (panel)
- **Datos:** nombre, SKU, código, principio activo; precio y existencia propia y de otras sucursales (con hora del dato; sin bodega).
- **Acciones:** agregar, ver equivalentes (Farmacia).

### V04 Selección de lote (panel)
- **Datos:** lotes no vencidos con existencia, en orden FEFO, vencimiento y cantidad.
- **Acciones:** repartir la línea entre lotes. Cambiar el sugerido queda auditado.

### V05 Receta (panel, Farmacia)
- **Datos:** número, médico, colegiado, paciente, fecha, retenida.
- **Validaciones:** obligatoria y completa para cobrar productos controlados. Se captura en tableta o en caja.

### V06 Cliente (panel)
- **Datos:** NIT o CF, nombre, dirección, correo; saldo y límite.
- **Acciones:** buscar, crear (también sin conexión con la central).
- **Validaciones:** identificación obligatoria desde el monto parametrizado (modo FEL, doc. 10).

### V07 Cobro
- **Nodo:** S · **Permiso:** `sales.sell`
- **Datos:** total, pagos (efectivo, tarjeta con referencia, crédito, vale), cambio.
- **Validaciones:** los pagos cubren el total; el crédito exige cliente identificado (sobre el límite: `sales.over_limit`, autoriza, también sin conexión con la central); vale de la misma sucursal, vigente y con saldo; receta completa.
- **Resultado:** guarda, imprime y abre gaveta. Si la impresora falla, la venta queda y se reimprime.

### V08 Pendientes (preventas y tickets en espera)
- **Nodo:** S · **Permiso:** `sales.sell`
- **Datos:** número, tipo, cliente, creador, hora, total. Visibles en todas las cajas de la sucursal.
- **Acciones:** recuperar por lectura del código o desde la lista, descartar.
- **Reglas:** no reservan existencia; se descartan al terminar el día; los precios se recalculan al recuperar. **(P)** Un pendiente abierto en una caja queda bloqueado para las demás.

### V09 Preventa (T)
- **Nodo:** S · **Permiso:** `sales.presale`
- **Datos:** como V02, sin pagos. Admite capturar receta.
- **Acciones:** armar pedido, guardar e imprimir ticket con código.
- **Validaciones:** no aplica descuento manual **(P)**.

### V10 Ventas realizadas
- **Nodo:** S, C (consulta) · **Permiso:** `sales.history`
- **Datos:** filtros por fecha, número, cliente, caja, cajero; detalle, pagos, estado fiscal.
- **Acciones:** reimprimir (libre, auditado, COPIA); anular (`sales.void`, autoriza); iniciar devolución; anotar factura externa (modo sin FEL).
- **Validaciones:** anulación solo con el turno de la venta abierto. En modo FEL aplica además el plazo del doc. 10.

### V11 Devolución
- **Nodo:** S (solo la de la venta) · **Permiso:** `sales.return` (autoriza)
- **Datos:** venta, líneas y cantidades, destino (inventario o descarte), liquidación (efectivo, vale, deuda), motivo.
- **Devolución excepcional:** producto sin plazo o con plazo vencido, con `sales.return_exception` (autoriza). Solo ventas de hasta 12 meses. Se liquida en el turno actual.
- **Validaciones:** dentro del plazo del producto, salvo devolución excepcional; devuelto acumulado ≤ vendido; combos completos; en crédito, primero la deuda y el excedente contra el saldo total.

### V12 Vales
- **Nodo:** S · **Permiso:** `sales.history`
- **Datos:** código, saldo, vencimiento, movimientos.

### V13 Cotizaciones
- **Nodo:** S · **Permiso:** `sales.quote`
- **Datos:** cliente, vigencia, líneas con precio ofrecido.
- **Acciones:** crear, imprimir o exportar en carta/PDF, convertir en venta.
- **Reglas:** no reservan existencia. Vencida: se cargan precios del día y se avisa. Vigente: por línea aplica el menor entre el precio cotizado y el actual; si cambia la cantidad, esa línea usa el precio actual.

### V14 Abonos de clientes
- **Nodo:** S, C · **Permiso:** `receivables.payment`
- **Datos:** cliente, saldo, cargos abiertos, monto, forma de pago.
- **Acciones:** registrar; revertir (`receivables.reverse`, autoriza).
- **Reglas:** en S exige turno abierto; la central aplica del cargo más antiguo al más reciente.

### V15 Movimientos de caja
- **Nodo:** S · **Permiso:** según la acción.
- **Acciones:** ingreso (`cash.deposit` **(P)**), retiro (`cash.withdraw`), abrir gaveta sin venta (`cash.drawer`), gasto desde caja (`expense.cash`), pago a proveedor (`purchasing.pay_cash`).
- **Pago a proveedor:** solo compras de esa sucursal asignadas a que las pague la sucursal; el usuario elige facturas y montos.
- **Reversas:** ingresos y retiros (`cash.reverse`), gastos (`expense.reverse`), pagos a proveedor (`payable.reverse`). Ver "Reversas".
- **Validaciones:** motivo obligatorio; auditado; autoriza.

### Reversas (abonos, pagos a proveedor, gastos, movimientos de caja)
- Sin límite de plazo; permiso por tipo, motivo obligatorio, auditadas.
- No se edita el original: se registra una reversa con fecha de hoy, en el turno actual (caja, exige turno abierto) o en el período contable actual (central).
- **(P)** Se revierte en el nodo donde se registró; una sola vez y por el importe completo; imprime ticket en caja.

### V16 Cierre de turno
- **Nodo:** S · **Permiso:** `cash.shift`
- **Datos:** efectivo por denominación; total de las demás formas de pago **(P)**.
- **Reglas:** **cierre ciego**: no se muestra lo esperado ni la diferencia. El ticket de cierre del cajero solo lleva lo contado **(P)**.
- **Validaciones (P):** avisa si hay pendientes sin cobrar creados en esa caja.

### V17 Revisión de turnos
- **Nodo:** S, C · **Permiso:** `cash.review`
- **Datos:** esperado, contado, diferencia, movimientos y ventas del turno.

### V18 Consulta de precio y existencia (PC, T)
- **Nodo:** S, C · **Permiso:** —
- **Datos:** precios por presentación y cantidad, promoción vigente, existencia propia y de otras sucursales, equivalentes.

## 5. Catálogo y precios

El mantenimiento de precios es **producto por producto**: sin cambio masivo, importación desde Excel, aviso de margen al comprar ni programación a futuro.

### M01 Productos
- **Nodo:** C · **Permiso:** `catalog.edit`
- **Datos:** generales (SKU, nombre, tipo, categoría, unidad base, tasa), presentaciones y códigos, componentes (combo), lotes, controlado, días de devolución, bloqueo sin existencia (heredar, sí, no), principios activos y forma farmacéutica.
- **Acciones:** crear, editar, desactivar.
- **Validaciones:** código de barras único; unidad base y factor fijos si hay movimientos; componentes con la misma tasa que el combo.

### M02 Categorías, unidades y tasas
- **Nodo:** C · **Permiso:** `catalog.edit`
- La categoría permite bloquear la venta sin existencia.

### M03 Precios (pestaña de M01)
- **Nodo:** C · **Permiso:** `catalog.price`
- **Datos:** presentación, sucursal (o general), cantidad mínima, precio con IVA, historial.
- **Reglas:** rige desde que se guarda y, en cada sucursal, al sincronizar. Sin vigencias traslapadas.

### M04 Promociones
- **Nodo:** C · **Permiso:** `catalog.price`
- **Datos:** nombre, porcentaje o monto, vigencia, productos (porcentaje) o presentaciones (monto), sucursales.

## 6. Inventario y traslados

### I01 Existencias y kardex
- **Nodo:** S, C · **Permiso:** `inventory.view`
- **Datos:** existencia por ubicación y lote, movimientos con documento de origen.

### I02 Mínimos y máximos
- **Nodo:** C, S · **Permiso:** `inventory.policy`
- **Datos:** mínimo y máximo por producto y ubicación.
- **Validaciones:** máximo ≥ mínimo.
- **Conflicto:** si central y sucursal cambian el mismo registro, prevalece la edición más reciente; la anterior queda en auditoría.

### I03 Ajustes
- **Nodo:** S, C · **Permiso:** `inventory.adjust` (autoriza)
- **Datos:** producto, lote, cantidad con signo, motivo.

### I04 Toma de inventario
- **Nodo:** S, C · **Permiso:** `inventory.count_manage`
- **Datos:** alcance, avance, diferencias.
- **Acciones:** abrir, enviar a revisión, pedir reconteo **(P)**, aplicar (genera ajuste), cancelar.

### I05 Conteo (T, PC)
- **Nodo:** S, C · **Permiso:** `inventory.count`
- **Datos:** producto, lote, cantidad contada.
- **Reglas:** ciego; guarda `counted_at` por línea; se sigue vendiendo.

### I06 Solicitud de traslado
- **Nodo:** S, C · **Permiso:** `transfer.request`
- **Datos:** origen, destino, líneas. No mueve existencia.

### I07 Despacho
- **Nodo:** S, C · **Permiso:** `transfer.dispatch`
- **Datos:** solicitud (opcional), destino, producto, presentación, lote, cantidad.
- **Resultado:** descuenta en origen e imprime guía en carta.

### I08 Recepción de traslado (T, PC)
- **Nodo:** S, C · **Permiso:** `transfer.receive`
- **Datos:** guía, cantidades despachadas **visibles**, cantidades recibidas, lote.
- **Acciones:** confirmar o corregir; recepción manual (origen, guía, líneas) si el despacho no ha llegado.
- **Validaciones:** única por origen y guía.

### I09 Diferencias y conciliación
- **Nodo:** C, S · **Permiso:** `transfer.reconcile`
- **Datos:** despachado, recibido, diferencia, mercadería en tránsito con antigüedad.
- **Acciones:** resolver con ajuste en origen o destino.

### I10 Regularización
- **Nodo:** S, C · **Permiso:** `inventory.regularize`
- **Datos:** existencias negativas, lotes pendientes (vendidos sin lote o existencia inicial sin lote), lotes vencidos.
- **Acciones:** asignar lote y vencimiento, ajustar, descartar.

## 7. Compras y proveedores

### C01 Proveedores
- **Nodo:** C, S (consulta) **(P)** · **Permiso:** `purchasing.supplier`
- **Datos:** NIT, nombre, contacto, días de crédito.

### C02 Órdenes de compra
- **Nodo:** C, S · **Permiso:** `purchasing.order`; aprobar con `purchasing.approve`
- **Datos:** proveedor, fecha esperada, líneas con costo esperado, estado.
- **Acciones:** crear, aprobar (si está configurado), emitir, exportar PDF, cancelar.
- **Validaciones:** editable solo en borrador.

### C03 Registro de compra y recepción (T, PC)
- **Nodo:** C; S con permiso · **Permiso:** `purchasing.receive`; sin orden `purchasing.direct`; en sucursal `purchasing.branch`
- **Datos:** orden (cantidades esperadas **visibles**), documento del proveedor, condición, líneas (cantidad, costo, lote, vencimiento), bonificaciones; en compra local a crédito, **quién paga** (sucursal o central).
- **Acciones:** confirmar o corregir; recepción parcial; pago de contado, incluso desde caja en sucursal **(P)**.
- **Validaciones:** documento no repetido por proveedor **(P)**; lote obligatorio si el producto lo controla.
- **(P)** En tableta se capturan cantidades, lotes y vencimientos; los datos del documento y los costos pueden completarse en PC antes de confirmar.

### C04 Compras realizadas
- **Nodo:** C, S · **Permiso:** `purchasing.view`
- **Acciones:** consultar; anular (`purchasing.void`, motivo); en S, ceder el pago a la central (`purchasing.pay_cash` **(P)**).
- **Validaciones:** sin límite de tiempo; se bloquea si el período contable está cerrado o hay pagos aplicados (primero se revierten). La sucursal usa el último período cerrado que recibió de la central.
- El pago solo se cede de sucursal a central, nunca al revés.

### C05 Cuentas por pagar y pagos
- **Nodo:** C · **Permiso:** `payable.pay`
- **Datos:** facturas abiertas, vencimiento, saldo, quién paga.
- **Acciones:** pagar **eligiendo facturas** y montos; ajuste de saldo; revertir pago (`payable.reverse`).
- **Forma de pago:** efectivo, cheque o transferencia. Sin contabilidad activa, número y banco se anotan como texto.
- **Validaciones:** aplicado ≤ saldo de cada factura. La central no paga las compras locales asignadas a la sucursal; esas se pagan desde V15.

### C06 Sugerido de compra
- **Nodo:** C, S · **Permiso:** `purchasing.order`
- **Datos:** productos en el mínimo o debajo; sugerido = máximo − existencia − pendiente en órdenes − en tránsito hacia la ubicación, editable. **(P)** Nunca negativo.
- **Resultado:** en bodega o nodo único, orden de compra; en sucursal con bodega, solicitud de traslado (`transfer.request`).

## 8. Clientes

### T01 Clientes
- **Nodo:** C, S · **Permiso:** `customer.edit`; límite y plazo con `customer.credit` **(P: solo C)**
- **Datos:** datos fiscales, límite, días, saldo, estado de cuenta.
- **Acciones:** crear, editar, unificar duplicados (C), ajuste de saldo (`receivables.adjust`).

## 9. Contabilidad (solo C)

No aparece si `accounting_enabled` está apagado; gastos, categorías de gasto (K07) y libros de compras y ventas siguen disponibles **(P)**.

| ID | Pantalla | Permiso | Datos y acciones | Validaciones |
|---|---|---|---|---|
| K01 | Catálogo y cuentas por función | `accounting.setup` | Árbol de cuentas; asignar funciones | Solo cuentas de detalle reciben partidas; todas las funciones asignadas |
| K02 | Partidas | `accounting.entry` | Consultar con documento de origen, crear manual, revertir | Cuadrada; período abierto; no se edita |
| K03 | Gastos | `expense.manage` | Proveedor, documento, categoría, importe, IVA, forma de pago, ubicación; revertir (`expense.reverse`) | Categoría con cuenta si la contabilidad está activa |
| K04 | Bancos y conciliación | `bank.manage` | Cuentas, movimientos, marcar conciliados, comparar saldo | Un movimiento se concilia una vez |
| K05 | Liquidación de tarjetas | `bank.manage` | Cobros pendientes, depósito, comisiones, retenciones | Cuadra contra tarjetas por liquidar |
| K06 | Períodos y cierres | `accounting.close` | Cerrar, reabrir, cierre anual | Todas las sucursales sincronizadas al fin del período; reapertura auditada |
| K07 | Categorías de gasto | `expense.manage` | Nombre, cuenta; crear, editar, desactivar. Se distribuyen a las sucursales | Cuenta obligatoria solo con la contabilidad activa |

## 10. Fiscal

### F01 Bandeja fiscal
- **Nodo:** S, C · **Permiso:** `fiscal.resolve` ("gestionar documentos fiscales", incluido en Administrador)
- **Datos:** documentos pendientes, en contingencia, rechazados por el certificador o por SAT; sucursal, error, intentos.
- **Acciones:** reintentar, corregir y reemitir, desde la sucursal o la central. Siempre certifica la sucursal: desde la central se envía una orden que se ejecuta al sincronizar.
- Solo visible en modo FEL. El detalle del flujo de corrección se define al integrar (P05).

### F02 Configuración del certificador
- **Nodo:** C · **Permiso:** `fiscal.setup`
- **Datos:** proveedor, credenciales (cifradas, no se vuelven a mostrar), números de acceso por sucursal.

## 11. Administración

| ID | Pantalla | Nodo | Permiso | Datos y acciones |
|---|---|---|---|---|
| S01 | Empresa y ubicaciones | C | `admin.org` | Datos fiscales, establecimientos |
| S02 | Usuarios | C | `admin.user` | Alta, desactivar, desbloquear, contraseña, PIN, roles por sucursal |
| S03 | Roles | C | `admin.role` | Combinar permisos; Administrador no se edita |
| S04 | Equipos registrados | S | `admin.device` | Registrar y revocar |
| S05 | Parámetros | C | `admin.settings` | Parámetros editables por el cliente, por alcance; denominaciones |
| S06 | Auditoría | C, S | Rol Administrador | Filtros por fecha, usuario, acción, entidad; antes y después; exportar **(P)** |
| S07 | Sincronización | C (panel), S (estado) | `admin.sync` | Último contacto, cola, errores, excepciones |
| S08 | Licencia y actualizaciones | C, S | `admin.license` | Vigencia, módulos, ventana de actualización por sucursal |
| S09 | Carga inicial | C | `admin.import` | Subir plantillas, validar todo, aplicar; solo si la licencia lo activa |
| S10 | Cajas e impresoras | S | `admin.register` | Cajas, series, impresora por caja y por tableta **(P)**, prueba de impresión |

## 12. Permisos (P)

- **Venta:** sales.sell, sales.presale, sales.quote, sales.history, sales.void*, sales.discount*, sales.return*, sales.return_exception*, sales.over_limit*
- **Caja:** cash.shift, cash.deposit*, cash.withdraw*, cash.drawer*, cash.review, cash.reverse*, expense.cash*, expense.reverse*
- **Clientes:** customer.edit, customer.credit, receivables.payment, receivables.reverse*, receivables.adjust
- **Catálogo:** catalog.edit, catalog.price
- **Inventario:** inventory.view, inventory.policy, inventory.adjust*, inventory.count_manage*, inventory.count, inventory.regularize, transfer.request, transfer.dispatch, transfer.receive, transfer.reconcile
- **Compras:** purchasing.supplier, purchasing.order, purchasing.approve, purchasing.receive, purchasing.direct*, purchasing.branch*, purchasing.view, purchasing.void*, purchasing.pay_cash*, payable.pay, payable.reverse*
- **Contabilidad y fiscal:** accounting.setup, accounting.entry, accounting.close, expense.manage, bank.manage, fiscal.resolve*, fiscal.setup
- **General:** dashboard.view, cost.view, report.sales, report.inventory, report.purchasing, report.receivables
- **Administración:** admin.org, admin.register, admin.user, admin.role, admin.device, admin.settings, admin.sync, admin.license, admin.import

\* admite autorización en el momento y exige motivo.

## 13. Reportes

Operativos y gerenciales: **pantalla, PDF y Excel**. Columnas de costo y margen solo con `cost.view`. En S, solo datos propios y hasta 12 meses; el consolidado está en C. **(P)** Todo reporte indica filtros, usuario, fecha de generación y, en C, última sincronización de cada sucursal.

### Ventas y caja

| ID | Reporte | Filtros | Contenido | Permiso |
|---|---|---|---|---|
| R01 | Ventas | Período, sucursal, caja, cajero, producto, categoría, forma de pago; agrupable | Cantidad, bruto, descuento, anulado, devuelto, neto, IVA | report.sales |
| R02 | Utilidad y margen | Período, sucursal, producto, categoría | Venta neta, costo, utilidad, margen %. En S el costo es provisional y se rotula | report.sales + cost.view |
| R03 | Control | Período, sucursal, usuario, tipo | Anulaciones, reversas, descuentos, devoluciones (marcando las excepcionales), aperturas de gaveta, quién autorizó, motivo | report.sales |
| R04 | Turnos y diferencias de caja | Período, sucursal, caja, cajero | Esperado, contado, diferencia, retiros | cash.review |
| R05 | Antigüedad de saldos | Fecha de corte, cliente | Por vencer y vencido por tramos; sobre límite | report.receivables |
| R06 | Estado de cuenta | Cliente, período | Cargos, abonos, reversas, devoluciones, saldo | report.receivables |
| R07 | Vales | Sucursal, estado | Emitido, usado, saldo, vencimiento | report.receivables |

### Inventario y compras

| ID | Reporte | Filtros | Contenido | Permiso |
|---|---|---|---|---|
| R08 | Existencias | Ubicación, categoría, producto, lote | Cantidad; valorizado con cost.view | report.inventory |
| R09 | Kardex | Producto, ubicación, período | Movimientos y saldo; valorizado con cost.view | report.inventory |
| R10 | Rotación | Período, sucursal, categoría | Más vendidos; sin movimiento | report.inventory |
| R11 | Stock mínimo | Ubicación, categoría | Existencia, mínimo, máximo, sugerido | report.inventory |
| R12 | Próximos a vencer y vencidos | Ubicación, días | Lote, vencimiento, cantidad | report.inventory |
| R13 | Regularización | Ubicación | Negativos, lotes pendientes, recepciones por conciliar | report.inventory |
| R14 | Mercadería en tránsito | Origen, destino | Guía, cantidades, antigüedad | report.inventory |
| R15 | Compras | Período, proveedor, producto, ubicación | Cantidades, costos, impuestos | report.purchasing |
| R16 | Órdenes pendientes | Proveedor, ubicación | Pedido, recibido, pendiente | report.purchasing |
| R17 | Cuentas por pagar | Fecha de corte, proveedor | Facturas, vencimiento, saldo, antigüedad | report.purchasing |
| R18 | Libro de controlados (Farmacia) | Sucursal, período | Fecha, producto, lote, entrada, salida, saldo, documento, receta | report.inventory |

R15 a R17 muestran importes a quien tenga `report.purchasing`; **(P)** `cost.view` no los oculta, porque son el documento mismo.

### Contables y fiscales (C)

Salida en PDF y Excel, con folios correlativos para hojas habilitadas. Sujetos a la revisión del contador (P04).

| ID | Reporte |
|---|---|
| R19 | Libro de compras y servicios recibidos |
| R20 | Libro de ventas y servicios prestados |
| R21 | Libro diario |
| R22 | Libro mayor |
| R23 | Libro de inventarios |
| R24 | Balance de saldos |
| R25 | Balance general |
| R26 | Estado de resultados |
| R27 | Auxiliares: clientes, proveedores, bancos, kardex valorizado |

## 14. Ajustes a otros documentos (aplicados)

Aplicados el 2026-12-07, junto con la excepción de propiedad de datos en el documento 02.

**Documento 04:**

| Cambio | Motivo |
|---|---|
| sales.pending_ticket / pending_ticket_line (type PRESALE, HOLD; code, business_date; receta temporal) **(P)** no se sincroniza | V08, V09 |
| cash.denomination y cash.shift_denomination (shift_id, stage OPEN/CLOSE, qty) | V01, V16 |
| inventory.stock_policy.max_qty | I02, C06 |
| sale_line.price_source: agregar QUOTE | V13 |
| identity.device.printer_id **(P)** | V09 |
| sale_return.is_exception | V11 |
| Referencia al registro revertido (reverses_id) en cash_movement, receivables.entry, payable_entry, expense | Reversas |
| purchase.payer (BRANCH, CENTRAL) y registro de la cesión | C03, C04, C05 |
| inventory.stock_policy: fecha de edición para resolver conflictos | I02 |
| Último período contable cerrado disponible en la sucursal | C04 |
| Autorización (authorized_by) del crédito sobre el límite | V07 |

**Documento 05:** flujos nuevos: cajas e impresoras (sucursal → central), mínimos y máximos (ambos sentidos), último período cerrado (central → sucursales), cesión de pago (sucursal → central), orden de corrección fiscal (central → sucursal).
**Documento 06:** catálogo de permisos (sección 12); crédito sobre el límite, devolución excepcional y reversas como acciones con permiso; auditar reimpresiones.
**Documento 07:** parámetro de denominaciones (reemplazado después por la tabla `cash.denomination`).
**Documento 08:** stock máximo.
**Documento 09:** partida de reversa en el período actual.
**Documento 10:** corrección ordenada desde la central, certificada por la sucursal.

## 15. Pendientes

Ninguno propio de pantallas: P27 a P36 quedaron resueltos en D114 a D124. Siguen los del registro.
