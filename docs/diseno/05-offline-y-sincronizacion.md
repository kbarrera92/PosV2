# 05 — Offline y sincronización

Estado: **aprobado** (2026-12-07); actualizado con los documentos 11 y 12.

## 1. Alcance del modo offline

El offline es **sucursal ↔ central**. Las cajas siempre dependen del servidor de su sucursal. Sin conexión, la sucursal opera con normalidad; lo que cambia es la antigüedad de los datos que vienen de la central.

## 2. Principio rector

La central **nunca rechaza un hecho** ya ocurrido en una sucursal (venta, abono, recepción). Las anomalías de negocio se registran como excepciones para revisión. Solo un fallo técnico detiene el flujo de ese nodo y genera alerta.

## 3. Protocolo

- HTTPS iniciado por la sucursal, con un certificado de cliente por nodo.
- Con conexión, envío casi inmediato y descarga cada pocos segundos; intervalos configurables.
- Lotes comprimidos; reintentos con espera creciente.

**Sobre del evento:** event_id, origin_node_id, node_seq, event_type, aggregate_type, aggregate_id, schema_version, occurred_at, payload.

**Subida:** outbox → el despachador asigna `node_seq` → envío por lote → la central aplica en orden y de forma idempotente → confirma el último `node_seq`.

**Bajada:** la sucursal pide los eventos posteriores a su cursor, dirigidos a todos o a ella.

## 4. Flujo de datos

| Dato | Sentido | Nota |
|---|---|---|
| Empresa, ubicaciones, catálogo, precios, promociones, proveedores, categorías de gasto, usuarios, roles, perfiles, parámetros, licencia | Central → sucursales | Se aplica al sincronizar |
| Costo promedio | Central → sucursales | Provisional para ventas |
| Clientes y saldos | Ambos / central → sucursales | |
| Ventas, anulaciones, devoluciones, vales, cotizaciones, caja, abonos, ajustes, conteos, reversas | Sucursal → central | |
| Gastos de caja, recetas, documentos fiscales, referencias de factura externa, auditoría | Sucursal → central | |
| Compras y órdenes | Nodo que las crea → central | |
| Lotes | Nodo que los crea → central → sucursales | Mismo id en todos |
| Cesión del pago de una compra | Sucursal → central | |
| Cajas, impresoras y equipos registrados | Sucursal → central | |
| Mínimos y máximos | Ambos sentidos | Dirigidos |
| Períodos contables | Central → sucursales | Para bloquear anulaciones de compra |
| Configuración del certificador y números de acceso | Central → sucursal | Dirigido; solo en modo FEL |
| Orden de corrección fiscal | Central → sucursal | Dirigida; certifica la sucursal |
| Traslados y recepciones | Origen ↔ destino vía central | Dirigidos |
| Existencias de otras sucursales | Central → sucursales | Sin la bodega |

Los pendientes de cobro (preventas y tickets en espera) no se sincronizan.

**Precios.** Un cambio entra en vigor al llegar. Las promociones respetan además su vigencia. Las líneas se recalculan hasta el momento de cobrar. En una cotización vigente aplica el menor entre el precio cotizado y el actual (documento 04).

**Existencias de otras sucursales:** se muestra la última conocida con la hora del dato. La central publica solo los cambios. La bodega no se muestra.

## 5. Saldo de crédito

La central envía el saldo de cada cliente e indica hasta qué `node_seq` de la sucursal ya está incluido.

`saldo en sucursal = saldo de la central + movimientos locales aún no incluidos`

Así no se cuentan dos veces. Con este saldo total se decide el excedente de una devolución al crédito y el sobregiro.

## 6. Conflictos y excepciones

| Caso | Resolución |
|---|---|
| Cliente duplicado | La central unifica con `merged_into_id` |
| Mismo lote creado en dos nodos | Mismo UUIDv5; no hay conflicto |
| Crédito sobre el límite | Se autoriza en la sucursal; la central lo acepta, lo marca y lo reporta |
| Abonos mayores que la deuda | Queda saldo a favor del cliente en cuentas por cobrar |
| Mínimos y máximos editados en ambos nodos | Prevalece la edición más reciente; la anterior queda en auditoría |
| Anulación de compra de un período que la sucursal aún no sabía cerrado | Se acepta y se contabiliza en el primer período abierto (documento 09) |
| Recepción manual con diferencias | Cola de conciliación |
| Existencia negativa o lote pendiente | Reporte de regularización |
| Usuario desactivado | Surte efecto al sincronizar; hasta entonces puede operar |

## 7. Retención en sucursal

La sucursal conserva **12 meses** de historial de ventas, kardex y auditoría. Un nodo único no purga historial de negocio; su auditoría sigue el plazo del documento 06.

- Solo se purgan meses cuyos eventos la central ya confirmó.
- Nunca se purgan maestros, deudas abiertas, vales vigentes ni documentos fiscales pendientes.
- Antes de purgar el kardex se guarda un saldo de apertura por producto y lote.
- La devolución excepcional alcanza ventas de hasta 12 meses en toda instalación, incluido el nodo único.

## 8. Alta y recuperación de un nodo

**Alta:** registrar nodo y certificado → descargar copia inicial de maestros y existencias → continuar por eventos desde el cursor. El detalle va en el documento 13.

**Restauración desde respaldo:** el respaldo está atrasado respecto a lo ya enviado. El nodo arranca en modo recuperación, descarga de la central sus propios eventos posteriores, los aplica y restablece secuencias y correlativos antes de vender. Se pierde lo que no llegó a sincronizarse.

## 9. Operación

- Indicador en pantalla: conectado, pendientes y hora de la última sincronización.
- Panel en central: último contacto, cola y errores por sucursal; alerta tras un tiempo configurable.
- Relojes sincronizados por NTP; la central guarda además la hora de recepción y avisa de desfases.
- Cambios de eventos solo aditivos entre versiones contiguas.

## 10. Catálogo de eventos

Un evento por hecho de negocio, con el agregado completo. Los movimientos de inventario y de caja que genera un documento viajan **dentro** del evento del documento. Cada módulo define sus eventos en su `.Contracts`.

| Origen | Eventos |
|---|---|
| Central | company, location, user, role, category, unit, tax_rate, product, price, promotion, ingredient, supplier, expense_category, profile, setting, license, product_cost, customer_balance, remote_stock, accounting_period, fiscal_config, fiscal_correction_order |
| Sucursal | register, printer, device, sale, sale_void, sale_return, quote, shift_opened, shift_closed, cash_movement, receivable_entry, expense, prescription, fiscal_document, external_reference, audit_batch |
| Cualquiera | customer, lot, stock_policy, adjustment, stock_count, transfer_request, transfer, transfer_receipt, purchase_order, purchase, purchase_void, payer_change, payable_entry |

- La receta puede viajar dentro del evento `sale`.
- Los vales viajan dentro de `sale_return` y `sale`.
