# 07 — Reglas de negocio y perfiles por rubro

Estado: **aprobado** (2026-12-07); actualizado con los documentos 11 y 12.

## 1. Mecanismo

Sin motor de reglas libre: las reglas están programadas y se activan o parametrizan.

- **Perfil:** conjunto de módulos activos, valores por defecto y roles de plantilla. Uno por empresa.
- **Parámetro:** clave tipada, con valor por defecto y alcances permitidos.
- **Precedencia:** producto (solo donde exista) → categoría → sucursal → empresa → perfil → valor del sistema.
- Cada parámetro indica quién lo edita: PROVEEDOR o CLIENTE. Como no hay usuario de soporte dentro del sistema, los del proveedor y los módulos activos viajan en la licencia firmada.
- Los documentos guardan el resultado de la regla (precio, plazo, tasa); cambiar un parámetro no altera la historia.
- Las reglas de rubro se implementan como validaciones enchufables en puntos fijos (agregar línea, cobrar, recibir, despachar). El núcleo no pregunta por el rubro.

## 2. Parámetros generales

| Clave | Alcance | Edita | Referencia |
|---|---|---|---|
| cash.shift_mode | empresa, sucursal | Cliente | D45 |
| purchasing.order_requires_approval | empresa | Cliente | D50 |
| sales.store_credit_validity_days | empresa | Cliente | D48 |
| inventory.block_without_stock | categoría, producto | Cliente | D12, D68 |
| inventory.expiry_alert_days | empresa, categoría | Cliente | D67 |
| inventory.block_expired_sale | empresa, categoría | Cliente | D67 |
| security.lockout, security.idle_lock | empresa | Cliente | doc. 06 |
| audit.retention_months | empresa (12 a 48) | Cliente | D62 |
| sync.intervals | empresa | Proveedor | doc. 05 |
| sync.alert_after | empresa | Cliente | doc. 05 |
| fiscal.receiver_id_threshold | empresa | Proveedor | doc. 10 |
| fiscal.void_deadline | empresa | Proveedor | doc. 10 |
| license.grace_days | proveedor | Proveedor | D37 |

- Las denominaciones de efectivo no son un parámetro: son la tabla `cash.denomination`, que se administra en S05.
- **Venta sin existencia:** permitida por defecto. El cliente puede bloquearla por categoría o producto (permiso `catalog.edit`, auditado); el valor del producto prevalece sobre el de la categoría. En Farmacia los controlados quedan bloqueados siempre.

## 3. Reglas comunes de venta

- Precio: mejor entre precio por cantidad y promoción (doc. 04).
- Redondeo: total de línea hacia arriba al múltiplo de Q0.10 (doc. 04).
- Descuento manual: se calcula sobre el precio base y **reemplaza** la promoción o el precio por cantidad; requiere permiso. Se aplica por línea y se mantiene aunque cambie la cantidad.
- Cotización vigente: por línea, el menor entre el precio cotizado y el actual; si cambia la cantidad, la línea usa el actual. Vencida: precios actuales con aviso.
- Crédito sobre el límite: requiere autorización, también sin conexión con la central.

## 4. Perfiles v1

| Perfil | Activa | Valores por defecto |
|---|---|---|
| Comercio general | Núcleo | Sin lotes |
| Farmacia | Lotes, módulo farmacia | Lotes, bloqueo de vencidos y de controlados sin existencia |
| Ferretería | Fraccionados, combos | Unidades con decimales |
| Depósito / almacén | Presentaciones, precio por cantidad | Venta por caja o fardo |

Ferretería y depósito no tienen reglas propias en v1: solo difieren en configuración.

## 5. Farmacia

### Receta de controlados
- Al vender un producto `is_controlled` se capturan médico y paciente.
- Es obligatorio para cobrar e incluye número de receta, colegiado del médico, fecha y si se retuvo.
- En preventa puede capturarse en la tableta o en la caja.
- Los estupefacientes requieren el recetario oficial autorizado por el MSPAS.
- Un controlado no se vende sin existencia.

### Libro de controlados
Reporte por sucursal y período: fecha, producto, lote, entrada, salida, saldo, documento y receta. Se genera del kardex, sin captura aparte.

### Vencimientos
- Alerta con anticipación configurable.
- No se vende un lote vencido; el cajero tampoco puede elegirlo.
- El lote vencido sí puede trasladarse, ajustarse o descartarse.
- Limitación: con lote pendiente (venta sin existencia o existencia inicial sin lote) no hay vencimiento que validar.

### Principio activo
- Búsqueda por principio activo.
- Equivalentes: mismos principios, concentraciones y forma farmacéutica; se muestran con precio y existencia.
- Es solo informativo: la sustitución la decide el dependiente.

## 6. Tablas nuevas (ajuste al documento 04)

| Tabla | Columnas clave |
|---|---|
| catalog.active_ingredient | name |
| catalog.product_ingredient | product_id, ingredient_id, strength, strength_unit |
| catalog.product.dosage_form | texto controlado |
| pharmacy.prescription | sale_line (con business_date), number, doctor_name, doctor_license, patient_name, issued_on, retained |

## 7. Pendiente de revisión

- Normativa 22-2001 del MSPAS (control de estupefacientes y psicotrópicos), antes de construir el módulo. Incluye si el producto debe distinguir estupefacientes de psicotrópicos (hoy solo `is_controlled`).
