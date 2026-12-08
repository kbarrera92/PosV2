# 04 — Modelo de datos

Estado: **aprobado**; consolidado con los documentos 05 a 12 (2026-12-07). Modelo lógico para PostgreSQL 18.

## 1. Convenciones

- `snake_case`; un esquema por módulo: org, identity, catalog, inventory, purchasing, sales, cash, receivables, accounting, fiscal, rules, audit, sync, pharmacy.
- PK `id uuid` con `uuidv7()`. Excepción: `inventory.lot` (ver 5).
- `timestamptz` para instantes; `business_date date` (fecha en la zona horaria de la empresa, D167) para reportes y particiones.
- Importes `numeric(18,2)`; precios y costos unitarios `numeric(18,6)`; cantidades `numeric(18,4)`.
- Estados como `text` con `CHECK`.
- Maestros: `created_at/by`, `updated_at/by`, `is_active`; concurrencia optimista con `xmin`; no se borran.
- Documentos: inmutables; anular o corregir es insertar otro registro.
- Reversas: registro nuevo con `reverses_id` (único: se revierte una sola vez y por el importe completo), en el nodo de origen.
- Tablas sincronizadas: `origin_node_id`.
- FK solo hacia catálogos y maestros; entre módulos transaccionales, referencia por id.
- Mismo esquema y migraciones en central y sucursal.

## 2. org e identity

| Tabla | Columnas clave |
|---|---|
| org.company | nit, name, time_zone (IANA), tax_regime (GENERAL, PEQUENO), currency_code, profile_id, fiscal_mode (NONE, FEL), accounting_enabled |
| org.node | code, role (CENTRAL, BRANCH, SINGLE) |
| org.location | node_id, code, name, type (WAREHOUSE, STORE), fiscal_establishment_code |
| org.register | location_id, code, printer_id |
| org.printer | location_id, host, port, has_drawer |
| org.document_series | location_id, doc_type, series, next_number |
| org.license | payload, signature, valid_until, received_at |
| identity.user | username, password_hash, pin_hash, full_name, failed_attempts, locked_until |
| identity.role / permission / role_permission | role.is_system; permission.code |
| identity.user_role | user_id, role_id, location_id (null = todas) |
| identity.device | location_id, name, key_hash, registered_by, revoked_at, printer_id |
| identity.session | user_id, device_id, location_id, created_at, last_seen_at, expires_at, revoked_at |

- El PIN permite cambiar de cajero (turno por caja), desbloquear el turno propio y que un usuario con permiso autorice en la caja de otro (`authorized_by`). Solo desde equipos registrados.
- El catálogo de permisos es fijo (documento 12, sección 12); el rol Administrador (`is_system`) no se edita ni se elimina.
- Cajas e impresoras se administran en la sucursal y suben a la central.
- `device.printer_id` indica dónde imprime una tableta.
- **Correlativos:** las ventas usan una serie por caja. Los documentos que no salen de una caja (guías, órdenes de compra, cotizaciones, vales, partidas) usan una serie por ubicación y tipo, sin depender de la central.

## 3. catalog (maestro en central)

| Tabla | Columnas clave |
|---|---|
| category | parent_id, name |
| unit | code, name, decimals |
| tax_rate | code, rate, kind (TAXED, EXEMPT), valid_from |
| product | sku, name, type (GOOD, SERVICE, KIT), category_id, base_unit_id, tax_rate_id, tracks_lot, is_controlled, return_days (null = sin devolución), block_without_stock (null = hereda de la categoría), dosage_form (lista controlada), attributes jsonb |
| presentation | product_id, unit_id, name, factor (a unidad base), is_sale, is_purchase |
| barcode | presentation_id, code único |
| component | parent_product_id, presentation_id, qty (combos) |
| price | presentation_id, location_id (null = general), min_qty, amount (IVA incluido), valid_during tstzrange |
| promotion | name, kind (PERCENT, AMOUNT), value, valid_during |
| promotion_product | promotion_id, product_id, presentation_id (obligatorio en AMOUNT; null en PERCENT) |
| promotion_location | promotion_id, location_id (sin filas = todas) |
| active_ingredient | name |
| product_ingredient | product_id, ingredient_id, strength, strength_unit |

- `type = KIT` es el **Combo** en pantalla; kit y combo son un solo concepto.
- `price` usa una restricción de exclusión (`btree_gist`) para impedir vigencias traslapadas.
- La unidad base es la mínima que se vende. Con movimientos registrados, ni ella ni el factor de una presentación se editan.
- Los componentes de un combo tienen la misma tasa de IVA que el combo.

**Resolución de precio:**
1. Cantidad: se suman las líneas de la misma presentación en el ticket. Cada presentación cuenta aparte.
2. Precio base: el de la sucursal; si no hay, el general.
3. Candidatos: precio por cantidad alcanzado y cada promoción vigente aplicada sobre el precio base (por porcentaje, a todas las presentaciones del producto; por monto, solo a las presentaciones elegidas; nunca bajo cero). En una línea de cotización vigente con la cantidad sin cambios, también el precio cotizado.
4. Gana el menor. No se acumulan.

Al agregar o quitar una línea se recalculan las de la misma presentación. Un descuento manual se calcula sobre el precio base, reemplaza al precio resuelto y se mantiene aunque cambie la cantidad.

**Redondeo de venta:**
- Total de línea = (precio unitario × cantidad) redondeado **hacia arriba** al múltiplo de Q0.10. El total del ticket es la suma de las líneas.
- IVA y neto salen del total ya redondeado, con redondeo normal a 2 decimales: `iva = total × tasa / (1 + tasa)`, `neto = total − iva`.
- Costos, compras y abonos no se redondean hacia arriba.
- `discount_total` de la línea = total al precio base (con el mismo redondeo) − total.
- El importe de una devolución parcial de línea está por definir (antes de construir devoluciones).

**IVA:** el precio es final. Se desglosa por línea con la tasa del producto. En Pequeño Contribuyente no se desglosa.

## 4. Terceros

| Tabla | Columnas clave |
|---|---|
| sales.customer | tax_id, name, address, email, credit_limit, credit_days, merged_into_id |
| purchasing.supplier | tax_id, name, contact, credit_days |

`tax_id` de cliente no es único: la central unifica duplicados con `merged_into_id` sin reescribir documentos.

## 5. inventory

| Tabla | Columnas clave |
|---|---|
| lot | product_id, lot_code, expiry_date |
| movement | business_date, occurred_at, location_id, product_id, lot_id (null = pendiente), type, qty (con signo, unidad base), provisional_unit_cost, source_type, source_id, source_line_id, user_id |
| stock | PK (location_id, product_id), qty (puede ser negativa) |
| stock_lot | location_id, product_id, lot_id, qty |
| stock_policy | location_id, product_id, min_qty, max_qty, updated_at, updated_by |
| remote_stock | location_id, product_id, qty, as_of (existencias de otras sucursales, sin bodega) |
| opening_balance | location_id, product_id, lot_id, qty, as_of_date (saldo previo a la purga) |
| product_cost | product_id, avg_cost, company_qty, updated_at |
| movement_cost | movement_id, unit_cost, assigned_at (solo central) |
| cost_history | product_id, movement_id, qty_before, avg_before, avg_after |
| adjustment / adjustment_line | location_id, reason, authorized_by, count_id / product, lot, qty |
| stock_count | location_id, status (OPEN, REVIEW, APPLIED, CANCELLED), scope, started_by, applied_by |
| stock_count_line | count_id, product_id, lot_id, expected_qty, counted_qty, counted_at, counted_by |
| transfer_request / request_line | origin_location_id, dest_location_id, requested_by / product, presentation, qty |
| transfer / transfer_line | request_id (opcional), origin_location_id, dest_location_id, guide_number / product, presentation, lot, qty |
| transfer_receipt / receipt_line | origin_location_id, guide_number, transfer_id (null si es manual), reconciliation_status / product, lot, qty |

**Tipos de movimiento:** OPENING, PURCHASE, PURCHASE_VOID, SALE, SALE_VOID, RETURN, DISCARD, ADJUSTMENT, TRANSFER_OUT, TRANSFER_IN, LOT_ASSIGN. Signo, costo y efecto en el promedio: documento 08.

- `movement` es el kardex: solo inserción. `stock` y `stock_lot` son proyecciones actualizadas en la misma transacción y reconstruibles (desde `opening_balance` donde hubo purga).
- `lot.id` es un UUIDv5 de (producto, lote, vencimiento): dos nodos sin conexión generan el mismo lote.
- El costo definitivo va en `movement_cost`, sin modificar el movimiento.
- Lote pendiente: se regulariza con dos movimientos LOT_ASSIGN, en el sentido que corresponda. Pendiente negativo (vendido sin lote): + sin lote, − lote real. Pendiente positivo (existencia inicial sin lote): − sin lote, + lote real.
- El traslado pertenece al origen y la recepción al destino. La existencia entra solo por la recepción, así un despacho que llegue tarde no duplica. Único (origin_location_id, guide_number).
- La solicitud de traslado no mueve existencia.
- Lo que está en tránsito sigue contando en `company_qty`.
- Si `company_qty` ≤ 0 al entrar una compra, el promedio pasa a ser el costo de esa compra (validar con contador).
- `stock_policy` se edita en central y sucursal: prevalece el `updated_at` más reciente. `max_qty` ≥ `min_qty`.

**Toma de inventario.** Periódica, por un usuario con permiso.
- Se sigue vendiendo durante el conteo.
- Conteo ciego: quien cuenta no ve la existencia esperada.
- `expected_qty` es la existencia en el instante `counted_at` de cada línea, así las ventas posteriores no distorsionan la diferencia.
- Al aplicarla, las diferencias (contado − esperado) generan un ajuste auditado.

## 6. purchasing

| Tabla | Columnas clave |
|---|---|
| purchase_order | location_id, supplier_id, number, status (DRAFT, PENDING_APPROVAL, ISSUED, PARTIAL, COMPLETED, CANCELLED), expected_date, approved_by |
| purchase_order_line | order_id, product_id, presentation_id, qty, expected_unit_cost |
| purchase | order_id (opcional), location_id, supplier_id, doc_series, doc_number, doc_date, terms (CASH, CREDIT), payer (BRANCH, CENTRAL), totals, authorized_by |
| purchase_line | order_line_id, product_id, presentation_id, factor, qty, unit_cost, tax_rate, lot_code, expiry_date |
| purchase_void | purchase_id, reason, authorized_by |
| payer_change | purchase_id, changed_by, changed_at (cesión del pago a la central) |
| payable_entry | supplier_id, location_id, type (CHARGE, PAYMENT, ADJUSTMENT), amount, due_date, payment_method (CASH, CHECK, TRANSFER; solo en pagos), reference, bank_name, source, reverses_id |
| payable_allocation | payment_entry_id, charge_entry_id, amount |

- Aprobación de órdenes configurable.
- Se admiten recepciones parciales.
- Una compra sin orden requiere permiso.
- Anular una compra requiere permiso propio y motivo. No hay límite de tiempo, pero se bloquea si el período contable está cerrado o hay pagos aplicados (primero se revierten).
- La orden no afecta existencias, costo ni cuentas por pagar; solo la compra recibida.
- La orden es editable en borrador; emitida, solo cambia de estado.
- El costo excluye IVA en régimen general y lo incluye en Pequeño Contribuyente (validar con contador).
- Bonificaciones: línea con costo 0. Fletes: gasto, no costo.
- Al pagar a un proveedor se eligen las facturas; cada aplicación indica su importe. Las aplicaciones de un pago revertido dejan de contar.
- Sin contabilidad activa, el pago guarda forma, número y banco como texto; no usa cuentas bancarias.
- Una compra local a crédito indica quién la paga. La sucursal paga desde caja solo las suyas; la central no las paga mientras sigan asignadas a la sucursal.
- El pago solo se cede de sucursal a central (`payer_change`), nunca al revés. El pagador vigente es CENTRAL si existe la cesión; la compra no se edita.

## 7. sales

| Tabla | Columnas clave |
|---|---|
| pending_ticket | business_date, location_id, type (PRESALE, HOLD), code, customer, created_by, created_at |
| pending_ticket_line | ticket_id, product_id, presentation_id, qty, receta temporal |
| quote / quote_line | location, customer, valid_until, líneas con precio ofrecido |
| sale | business_date, location_id, register_id, shift_id, series, number, customer_id, customer_tax_id, customer_name, net_total, tax_total, discount_total, total, sold_at, user_id |
| sale_line | line_no, product_id, presentation_id, factor, qty, base_unit_price, unit_price, price_source (BASE, QUANTITY, PROMOTION, MANUAL, QUOTE), promotion_id, discount_authorized_by, tax_rate, net, tax, total, provisional_unit_cost, return_days |
| sale_payment | method (CASH, CARD, CREDIT, STORE_CREDIT), amount, reference |
| sale_void | sale, reason, authorized_by |
| sale_return | sale, location_id, shift_id, reason, authorized_by, is_exception |
| return_line | sale_line, qty, amount, disposition (RESTOCK, DISCARD) |
| return_settlement | return_id, method (CASH, STORE_CREDIT, DEBT_REDUCTION), amount |
| store_credit | location_id, code único, customer_id (opcional), issued_amount, expires_at, return_id |
| store_credit_movement | store_credit_id, amount con signo, source |
| document_number | (register_id, doc_type, series, number) único; document_id |

- Pendientes (preventa y en espera): no se sincronizan, no reservan existencia, se descartan al terminar el día y los precios se recalculan al recuperarlos.
- Las líneas guardan copia de precio, factor, tasa y plazo: cambios en el catálogo no alteran la historia.
- Una serie por caja.
- Devolución: misma sucursal, cantidad devuelta acumulada ≤ vendida, dentro de `return_days`. Los combos se devuelven completos.
- Devolución excepcional (`is_exception`): con permiso propio, admite productos sin plazo o con plazo vencido, sobre ventas de hasta 12 meses.
- Quien autoriza decide el destino. DISCARD genera la entrada por devolución y una salida por descarte, para que ambas queden en el kardex.
- Venta al crédito: la devolución descuenta la deuda; si excede el saldo total del cliente, quien autoriza decide entre efectivo o vale. La suma de `return_settlement` es el total devuelto.
- Vale: uso parcial permitido; usable solo en la sucursal emisora; el plazo de vencimiento lo configura cada empresa. Saldo = emitido + movimientos.

## 8. cash

| Tabla | Columnas clave |
|---|---|
| shift | register_id, mode (PER_CASHIER, PER_REGISTER), opened_by, opened_at, opening_amount, closed_by, closed_at |
| cash_movement | shift_id, type (SALE, RETURN, DEPOSIT, WITHDRAWAL, EXPENSE, SUPPLIER_PAYMENT, CREDIT_PAYMENT), method, amount, source, authorized_by, reverses_id |
| shift_count | shift_id, method, expected, counted |
| denomination | currency_code, value, is_active |
| shift_denomination | shift_id, stage (OPEN, CLOSE), denomination_id, qty |

- Índices únicos parciales con `closed_at IS NULL`: un turno abierto por caja y, en modo por cajero, uno por usuario.
- En modo por cajero, solo el dueño opera su turno; para que entre otro cajero en esa caja se cierra el turno.
- El efectivo se cuenta por denominación en apertura y cierre. El cierre es ciego.
- Una reversa de caja se registra en el turno actual.

## 9. receivables

| Tabla | Columnas clave |
|---|---|
| entry | customer_id, location_id, type (CHARGE, PAYMENT, RETURN, ADJUSTMENT), amount, due_date, over_limit, authorized_by, source, reverses_id |
| allocation | payment_entry_id, charge_entry_id, amount |
| balance | customer_id, amount, included_up_to_seq (proyección) |

- La sucursal registra el abono; la central lo aplica a los cargos, del más antiguo al más reciente.
- Las aplicaciones de un abono revertido dejan de contar.
- Un cargo sobre el límite requiere autorización (`authorized_by`).
- Saldo en sucursal = saldo de la central + movimientos locales con secuencia posterior a `included_up_to_seq`.

## 10. accounting

Solo en central o nodo único, salvo `expense` y `expense_category`, que existen en sucursal para los gastos pagados desde caja, y `period`, que la sucursal recibe como copia de solo lectura.

| Tabla | Columnas clave |
|---|---|
| account | code, name, type, parent_id, is_postable |
| account_role | role, account_id |
| period | year, month, status (OPEN, CLOSED) |
| journal_entry | business_date, number, kind (AUTO, MANUAL, REVERSAL), source_type, source_id |
| journal_line | account_id, debit, credit, location_id |
| posting_rule | event_type, líneas plantilla (por función de cuenta) |
| posted_source | (source_type, source_id) único |
| expense_category | name, account_id (null mientras la contabilidad esté apagada) |
| expense | supplier_id, doc, doc_date, category_id, net, tax, payment_method, location_id, shift_id (si sale de caja), authorized_by, reverses_id |
| bank_account | bank, number, account_id |
| bank_transaction | bank_account_id, type, date, amount, reference, source |
| reconciliation / reconciliation_item | bank_account_id, period, statement_balance / transaction_id |
| inventory_valuation | period_id, location_id, product_id, qty, unit_cost |

La partida cuadrada se garantiza con un trigger de restricción diferido. Detalle en el documento 09.

## 11. fiscal

| Tabla | Columnas clave |
|---|---|
| document | source_type, source_id, doc_type, status (PENDING, CONTINGENCY, CERTIFIED, REJECTED, VOIDED), sat_status (UNKNOWN, ACCEPTED, REJECTED), provider_code, authorization_uuid, series, number, access_number, original_document_id, contingency_reason, contingency_at, payload jsonb, xml, attempts |
| external_reference | source_type, source_id, series, number, issued_on |
| provider_config | provider_code, settings cifrados (se distribuyen a cada sucursal) |
| access_number_range | location_id, from, to, next |

Detalle en el documento 10.

## 12. pharmacy, rules, audit, sync

| Tabla | Columnas clave |
|---|---|
| pharmacy.prescription | sale_line_id, business_date, number, doctor_name, doctor_license, patient_name, issued_on, retained |
| rules.profile / setting_definition / profile_setting | key, type, default, editable_by (VENDOR, CLIENT) |
| rules.setting_value | key, scope (COMPANY, LOCATION, CATEGORY), scope_id, value jsonb |
| audit.entry | business_date, occurred_at, node_id, seq, user_id, authorized_by, action, entity_type, entity_id, before jsonb, after jsonb, reason, device, prev_hash, hash |
| audit.anchor | node_id, last_hash, last_date |
| sync.outbox | local_id identity, event_id, node_seq, target_node_id (null = todos), aggregate_type, aggregate_id, event_type, schema_version, occurred_at, payload jsonb, sent_at, xact_id |
| sync.inbox | event_id PK, origin_node_id, origin_seq, applied_at, error |
| sync.peer_cursor | peer_node_id, last_seq |

- Auditoría solo inserción (sin UPDATE/DELETE para el rol de la aplicación), con hash encadenado por nodo. La central ancla el último hash de cada sucursal.
- `node_seq` lo asigna un único despachador sobre filas ya confirmadas, para que no se salten eventos (D170).

## 13. Rendimiento

**Particionado mensual** por `business_date`: sale, sale_line, sale_payment, inventory.movement, audit.entry, journal_line. La PK incluye `business_date` y las referencias la llevan. La unicidad de correlativos vive en tablas sin particionar.

Volumen máximo en central: unos 11 millones de ventas al año.

**Índices principales:**

| Consulta | Índice |
|---|---|
| Escaneo | barcode(code) |
| Búsqueda por nombre | GIN `pg_trgm` sobre product.name y active_ingredient.name |
| Equivalentes | product_ingredient(ingredient_id, product_id) |
| Kardex | movement(location_id, product_id, occurred_at) |
| Ventas por sucursal | sale(location_id, business_date) |
| Historial de cliente | sale(customer_id, business_date) parcial |
| Pendientes de envío | outbox(local_id) parcial `sent_at IS NULL` |
| Vencimientos | lot(expiry_date) |

**Concurrencia:** existencias con `qty = qty + delta`, bloqueando en orden de product_id para evitar interbloqueos.

## 14. Relaciones centrales

```mermaid
erDiagram
  PRODUCT ||--o{ PRESENTATION : tiene
  PRESENTATION ||--o{ PRICE : tiene
  PRODUCT ||--o{ LOT : tiene
  PRODUCT ||--o{ MOVEMENT : genera
  LOCATION ||--o{ MOVEMENT : registra
  PURCHASE_ORDER ||--o{ PURCHASE : recibe
  TRANSFER_REQUEST ||--o{ TRANSFER : atiende
  STOCK_COUNT ||--o| ADJUSTMENT : genera
  SALE ||--|{ SALE_LINE : contiene
  SALE ||--|{ SALE_PAYMENT : cobra
  SALE ||--o{ SALE_RETURN : admite
  SALE_RETURN ||--|{ RETURN_SETTLEMENT : liquida
  SALE_LINE }o--|| PRESENTATION : vende
  SHIFT ||--o{ SALE : agrupa
```
