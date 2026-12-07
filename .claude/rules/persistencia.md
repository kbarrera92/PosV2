---
paths:
  - "**/Persistence/**"
  - "**/Migrations/**"
---

# Persistencia

Detalle: `docs/diseno/04-modelo-de-datos.md` §1 y §13.

## Convenciones
- `snake_case`; un esquema por módulo. Un `DbContext` por módulo, compartiendo conexión y transacción en cada operación.
- PK `id uuid` con `uuidv7()`. Excepción: `inventory.lot` (UUIDv5).
- `timestamptz` para instantes; `business_date date` para reportes y particiones.
- Importes `numeric(18,2)`; precios y costos unitarios `numeric(18,6)`; cantidades `numeric(18,4)`.
- Estados como `text` con `CHECK`.
- Maestros: `created_at/by`, `updated_at/by`, `is_active`; concurrencia optimista con `xmin`; no se borran.
- Tablas sincronizadas: `origin_node_id`.
- FK solo hacia catálogos y maestros; entre módulos transaccionales, referencia por id.
- Mismo esquema y migraciones en central y sucursal.
- Existencias con `qty = qty + delta`, bloqueando en orden de `product_id`.

## Particiones
- Mensuales por `business_date`: sale, sale_line, sale_payment, inventory.movement, audit.entry, journal_line.
- La PK incluye `business_date` y las referencias la llevan. La unicidad de correlativos va en tablas sin particionar.

## Migraciones
- Por módulo, en orden fijo.
- Solo cambios aditivos entre versiones contiguas.
- Nunca editar una migración ya integrada: se crea otra.
- La migración y su código van en el mismo PR.
