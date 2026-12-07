---
paths:
  - "src/Modules/Sync/**"
  - "**/Events/**"
---

# Sincronización

Detalle: `docs/diseno/05-offline-y-sincronizacion.md`.

## Sobre del evento (§3)
`event_id`, `origin_node_id`, `node_seq`, `event_type`, `aggregate_type`, `aggregate_id`, `schema_version`, `occurred_at`, `payload`.

## Reglas
- El evento se escribe en el outbox en la misma transacción que el cambio.
- `node_seq` lo asigna un único despachador sobre filas ya confirmadas.
- El destino aplica en orden y de forma idempotente (inbox): cada evento una sola vez.
- La sucursal inicia toda la comunicación.
- La central nunca rechaza un hecho ya ocurrido en una sucursal; las anomalías se registran como excepciones (§2).

## Versión de esquema
- Cada evento lleva `schema_version`. Los cambios son solo aditivos entre versiones contiguas.

## Catálogo (§10)
- Un evento por hecho de negocio, con el agregado completo.
- Los movimientos de inventario y caja viajan dentro del evento del documento.
- Cada módulo define sus eventos en su `.Contracts`.
- Antes de crear un evento, verificar que está en la tabla de §10; si no, preguntar.
