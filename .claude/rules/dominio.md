---
paths:
  - "src/Modules/**"
  - "src/Shared/**"
---

# Dominio

Detalle: `docs/diseno/04-modelo-de-datos.md` y `docs/diseno/06-seguridad-y-auditoria.md`.

## Inmutabilidad y reversas
- Documentos y movimientos no se actualizan ni se borran: anular o corregir inserta otro registro.
- Reversa: registro nuevo con `reverses_id` único (una sola vez y por el importe completo), en el nodo de origen, con fecha de hoy en el turno o período actual (D116).
- Cada tipo de reversa tiene su propio permiso (D117).

## Redondeo (doc 04 §3)
- Total de línea = precio unitario × cantidad, hacia arriba al múltiplo de Q0.10. El ticket es la suma de las líneas.
- IVA y neto salen del total ya redondeado, con redondeo normal a 2 decimales.
- Costos, compras y abonos no se redondean hacia arriba.
- Siempre `decimal`, nunca `double` ni `float`.

## Permisos y auditoría por acción
- Los permisos se validan en el servidor. El catálogo es fijo: doc 12 §12.
- Solo en los permisos marcados con `*` en doc 12 §12: quien no lo tiene puede pedir que otro autorice con usuario y PIN para esa sola operación; se guarda `authorized_by` y el motivo es obligatorio (doc 06 §3).
- Se audita toda acción delicada (doc 06 §4), en la misma transacción que la operación.
