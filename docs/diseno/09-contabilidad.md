# 09 — Contabilidad

Estado: **aprobado por el usuario, pendiente de revisión por un contador** (prevista antes de febrero de 2027); actualizado con los documentos 11 y 12.

## 1. Alcance

- Partida doble en el nodo central (o nodo único).
- Catálogo de cuentas: plantilla editable.
- Partidas automáticas y manuales; gastos; bancos con conciliación manual.
- Cierres mensual y anual.
- En clientes Pequeño Contribuyente, la contabilidad completa puede desactivarse y queda el libro de compras y ventas.
- Si la contabilidad se activa cuando el cliente ya opera, parte de saldos de apertura, sin generar partidas hacia atrás.
- Fuera de v1: planilla, activos fijos y depreciaciones (partidas manuales); importación de estados de cuenta.

## 2. Libros y reportes

- Código de Comercio, art. 368: inventarios, diario, mayor y estados financieros.
- Ley del IVA, art. 37: compras y servicios recibidos, ventas y servicios prestados.
- Balance de saldos, balance general, estado de resultados y auxiliares (clientes, proveedores, bancos, kardex valorizado).
- Exportables a PDF y Excel, con folios correlativos para impresión en hojas habilitadas.

## 3. Cuentas por función

Las reglas no apuntan a códigos fijos sino a **funciones** que cada cliente asigna a sus cuentas:

caja, efectivo en tránsito, bancos, tarjetas por liquidar, comisiones de tarjeta, retenciones de tarjeta, clientes, anticipos de clientes, vales emitidos, inventario, IVA crédito, IVA débito, proveedores, ventas gravadas, ventas exentas, devoluciones sobre ventas, costo de ventas, mermas y ajustes, sobrantes y faltantes de caja, gastos (por categoría), capital y resultados.

## 4. Partidas automáticas

| Evento | Debe | Haber |
|---|---|---|
| Ventas de un turno | Caja, tarjetas, clientes, vales usados | Ventas gravadas y exentas, IVA débito |
| Costo de ese turno | Costo de ventas | Inventario |
| Devolución | Devoluciones, IVA débito | Caja, vales o clientes |
| Reingreso / descarte | Inventario / mermas | Costo de ventas |
| Compra | Inventario, IVA crédito | Proveedores o caja |
| Pago a proveedor | Proveedores | Bancos o caja |
| Abono de cliente | Caja o bancos | Clientes |
| Gasto | Gasto, IVA crédito | Caja, bancos o proveedores |
| Ajuste de inventario | Mermas (o inventario) | Inventario (o mermas) |
| Retiro de caja para depósito | Efectivo en tránsito | Caja |
| Depósito | Bancos | Efectivo en tránsito |
| Liquidación de tarjetas | Bancos, comisiones, retenciones | Tarjetas por liquidar |
| Diferencia al cerrar turno | Faltante (o caja) | Caja (o sobrante) |
| Reversa de abono, pago, gasto o movimiento de caja | Haber de la partida original | Debe de la partida original |

Faltan por definir con el contador: anulación de compra, ingreso de efectivo a caja, ajustes de saldo de clientes y proveedores, y carga inicial.

- La partida de ventas se genera cuando la central recibe el cierre del turno, con el costo definitivo y el detalle consultable.
- Las demás operaciones generan partida individual.
- Los traslados no generan partida: es la misma empresa.
- En Pequeño Contribuyente no se separa IVA crédito ni débito.
- Una partida no se edita: se revierte.
- La reversa de una operación se contabiliza con su fecha, en el período actual, sin tocar el período original.
- `posted_source` impide contabilizar dos veces el mismo hecho.

## 5. Gastos

Proveedor, documento, fecha, categoría (ligada a una cuenta cuando la contabilidad está activa), importe, IVA, forma de pago y ubicación.

Se registran en la central; en sucursal solo los pagados desde caja, con permiso. Se corrigen con una reversa.

## 6. Bancos

- Cuentas bancarias; depósitos, pagos, transferencias y cargos.
- Conciliación manual: se marcan los movimientos que aparecen en el estado de cuenta y se compara el saldo.

## 7. Cierres

- **Mensual:** bloquea el período; reapertura con permiso y auditada.
- Antes de cerrar, el sistema exige que todas las sucursales hayan sincronizado hasta el fin del período. Si aun así llega algo tardío, se contabiliza en el primer período abierto conservando su fecha de origen.
- Las compras de un período cerrado no se anulan. La central envía a las sucursales el estado de los períodos.
- Al cerrar se guarda la valuación del inventario para el libro de inventarios.
- **Anual:** partida de cierre automática y apertura del siguiente ejercicio.

## 8. Tablas nuevas (ajuste al documento 04)

| Tabla | Columnas clave |
|---|---|
| accounting.account_role | role, account_id |
| accounting.expense_category | name, account_id |
| accounting.expense | supplier_id, doc, doc_date, category_id, net, tax, payment_method, location_id |
| accounting.bank_account | bank, number, account_id |
| accounting.bank_transaction | bank_account_id, type, date, amount, reference, source |
| accounting.reconciliation / reconciliation_item | bank_account_id, period, statement_balance / transaction_id |
| accounting.inventory_valuation | period_id, location_id, product_id, qty, unit_cost |

## 9. Preguntas para el contador

1. ¿Es válido el promedio ponderado recalculado en cada compra, procesado en orden de llegada y sin recálculo retroactivo?
2. Con existencia cero o negativa, ¿la siguiente compra puede fijar el promedio? ¿Cómo se ajusta la diferencia ya vendida?
3. ¿El IVA queda fuera del costo en régimen general y dentro en Pequeño Contribuyente?
4. ¿Es aceptable una partida de ventas resumida por turno?
5. ¿Qué plantilla de catálogo de cuentas recomienda?
6. ¿Las partidas de la sección 4 son correctas? ¿Cómo se tratan las retenciones de las tarjetas?
7. ¿Las devoluciones reingresan al costo original de la venta?
8. ¿Cómo debe tratarse la mercadería descartada o vencida para efectos fiscales?
9. ¿Qué formato y habilitación requieren los libros impresos?
10. ¿Qué cambia para un cliente Pequeño Contribuyente?
11. Los faltantes de inventario (ajustes y conteos), ¿generan IVA o algún documento?
12. ¿Qué tipos de documento FEL necesitan las ventas al crédito y los Pequeños Contribuyentes, incluidas sus devoluciones?
13. ¿Qué partidas corresponden a la anulación de compra, el ingreso de efectivo a caja, los ajustes de saldo de clientes y proveedores y la carga inicial?
14. El total de cada línea de venta se redondea hacia arriba a Q0.10 y el IVA se calcula sobre ese total. ¿Es correcto?
15. Si la contabilidad se activa después de que el cliente ya opera, ¿basta con partir de saldos de apertura?
