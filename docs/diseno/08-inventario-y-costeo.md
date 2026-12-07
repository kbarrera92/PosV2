# 08 — Inventario y costeo

Estado: **aprobado** (2026-12-07); actualizado con los documentos 11 y 12. El costeo requiere validación de un contador.

## 1. Unidades

- El kardex siempre registra en la unidad base del producto; la presentación y su factor se copian al documento.
- La unidad base es la mínima que se vende o fracciona.
- Con movimientos registrados, ni la unidad base ni el factor de una presentación se editan; se crea otra presentación.

## 2. Movimientos

| Tipo | Signo | Costo | ¿Cambia el promedio? |
|---|---|---|---|
| OPENING (carga inicial) | + | capturado | Sí |
| PURCHASE | + | de la compra | Sí |
| PURCHASE_VOID | − | de la compra original | Sí |
| SALE | − | promedio | No |
| SALE_VOID, RETURN | + | costo definitivo de la venta | Sí |
| DISCARD | − | promedio | No |
| ADJUSTMENT | ± | promedio | No |
| TRANSFER_OUT / TRANSFER_IN | − / + | promedio | No |
| LOT_ASSIGN | + y − | sin efecto neto | No |

## 3. Costo promedio ponderado

Un costo por producto para toda la empresa, calculado en el nodo central.

- Entrada con `qty_prev` > 0: `nuevo = (qty_prev × prom_prev + qty_in × costo_in) / (qty_prev + qty_in)`.
- Con `qty_prev` ≤ 0: `nuevo = costo_in`.
- Salida con costo propio (PURCHASE_VOID): `nuevo = (qty_prev × prom_prev − qty × costo) / (qty_prev − qty)`; si el resultado de cantidad o valor no es positivo, se conserva el promedio.
- La central procesa en serie por producto (bloqueo de `product_cost`), en orden de llegada y sin recálculo retroactivo.
- Costo por unidad base = costo de la presentación / factor; 6 decimales.
- Bonificaciones del proveedor (por ejemplo 10 + 1) entran como línea con costo 0 y reducen el promedio.
- Fletes y gastos de compra se registran como gasto; no entran al costo.

## 4. Lotes

- Sugerencia FEFO entre lotes no vencidos con existencia; una línea puede repartirse en varios lotes.
- Sin lote suficiente, el resto queda **pendiente** (salvo producto bloqueado sin existencia).
- La existencia inicial sin lote o vencimiento confiable entra como pendiente.
- La regularización de lotes pendientes, negativos o positivos, requiere permiso y queda auditada.

## 5. Combos y servicios

Kit y combo son un solo concepto (tipo `KIT`, **Combo** en pantalla).

- No tienen existencia propia: al vender se descuentan los componentes.
- Costo = suma de componentes. Disponible = mínimo de (existencia del componente / cantidad requerida).
- Todos los componentes deben tener la misma tasa de IVA que el combo.
- Se devuelven completos.
- Los servicios no generan movimientos.

## 6. Traslados

Solicitud → despacho → recepción.

- La solicitud no mueve existencia.
- La bodega puede despachar sin solicitud previa.
- En la recepción las cantidades despachadas son visibles.
- Si lo recibido difiere de lo despachado, queda una diferencia pendiente que alguien con permiso resuelve con un ajuste en origen o destino.
- Reporte de mercadería en tránsito con antigüedad.

## 7. Stock mínimo, máximo y sugerido

- Mínimo y máximo por producto y ubicación (`inventory.stock_policy`: location_id, product_id, min_qty, max_qty).
- Se editan en central o sucursal; prevalece el cambio más reciente.
- Alerta cuando la existencia queda en el mínimo o por debajo.
- Sugerido, para productos en el mínimo o por debajo: `máximo − existencia − pendiente en órdenes − en tránsito hacia la ubicación`, nunca negativo y editable.
- En bodega o nodo único genera una orden de compra; en sucursal con bodega, una solicitud de traslado.

## 8. Carga inicial (servicio adicional)

- Importación desde Excel de productos, existencias y saldos, con plantillas definidas por el proveedor; se ofrece con costo adicional y se activa en la licencia.
- Valida todo el archivo antes de aplicar; si hay errores, no carga nada y los reporta.
- Las existencias entran como movimientos OPENING y los saldos como documentos de apertura, auditados.

## 9. Otras reglas

- Las cotizaciones y los pendientes de cobro no reservan existencia.
- Reportes de regularización: existencias negativas, lotes pendientes, recepciones por conciliar y próximos a vencer.
- No hay devoluciones a proveedor en v1. La mercadería que salga se registra con un ajuste y, si el proveedor reconoce un crédito, con un ajuste en cuentas por pagar.
