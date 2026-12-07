# 06 — Seguridad y auditoría

Estado: **aprobado** (2026-12-07); actualizado con los documentos 11 y 12.

## 1. Autenticación

- Usuario y contraseña para abrir turno; PIN para cambiar de cajero.
- Turno por caja: el PIN cambia el usuario dentro del mismo turno.
- Turno por cajero: el PIN solo desbloquea al dueño del turno. Para que entre otro cajero en esa caja, se cierra el turno.
- PIN de 6 dígitos; se elige el usuario y luego se digita. Solo funciona desde equipos registrados en la sucursal.
- Contraseña y PIN con el `PasswordHasher` de ASP.NET Core Identity.
- Bloqueo temporal tras varios intentos fallidos y bloqueo de pantalla por inactividad (configurables).
- Sesiones en servidor, revocables, con cookie `HttpOnly`, `Secure`, `SameSite`.

## 2. Roles y permisos

- El catálogo de permisos es fijo y lo define el sistema; cada cliente crea sus roles combinándolos. Los códigos están en el documento 12, sección 12.
- La asignación puede limitarse a una sucursal (`user_role.location_id`).
- Usuarios y roles se administran en la central y se distribuyen.
- El rol **Administrador** es del sistema: no se edita ni se elimina, y siempre debe quedar al menos un usuario activo con él.
- Cada perfil de rubro trae roles de plantilla, editables por el cliente.

**Roles de plantilla:**

| Rol | Permisos |
|---|---|
| Cajero | sales.sell, sales.presale, sales.quote, sales.history, cash.shift, receivables.payment, customer.edit |
| Supervisor | Los de Cajero, más sales.void, sales.discount, sales.return, sales.return_exception, sales.over_limit, cash.deposit, cash.withdraw, cash.drawer, cash.review, cash.reverse, expense.cash, expense.reverse, receivables.reverse, inventory.view, inventory.policy, inventory.adjust, inventory.count_manage, inventory.count, inventory.regularize, transfer.request, transfer.receive, purchasing.view, purchasing.receive, purchasing.direct, purchasing.branch, purchasing.pay_cash, dashboard.view, report.sales, report.inventory |
| Bodeguero | inventory.view, inventory.count, transfer.request, transfer.dispatch, transfer.receive, purchasing.order, purchasing.receive, purchasing.direct, purchasing.view, report.inventory |
| Contador | accounting.setup, accounting.entry, accounting.close, expense.manage, bank.manage, payable.pay, payable.reverse, purchasing.view, cash.review, cost.view, report.sales, report.inventory, report.purchasing, report.receivables |

## 3. Acciones que requieren permiso

| Acción | Origen |
|---|---|
| Anular venta | D61 |
| Descuento manual | D61 |
| Abrir gaveta sin venta | D61 |
| Retirar efectivo | D61 |
| Ingreso de efectivo y gasto desde caja | doc. 12 |
| Devolución | D38 |
| Devolución excepcional (sin plazo o vencido) | D114 |
| Crédito sobre el límite | D123 |
| Ajuste de inventario y toma de inventario | D29, D51 |
| Compra en sucursal o sin orden | D18, D50 |
| Pago a proveedor desde caja | D88 |
| Anular compra | D90 |
| Revertir abonos, pagos a proveedor, gastos y movimientos de caja (un permiso por tipo) | D116, D117 |
| Gestionar documentos fiscales (incluido en Administrador) | D91 |

**Autorización en el momento:** si el usuario no tiene el permiso, uno que sí lo tenga ingresa usuario y PIN en esa misma pantalla. La autorización vale para esa sola operación y queda registrada como `authorized_by`.

## 4. Auditoría

**Se audita toda acción delicada**, requiera o no autorización: las de la sección 3, venta sin existencia, cambio de lote sugerido, crédito sin conexión, reimpresiones, traslados, compras, cambios de precios, mínimos y máximos, catálogo, usuarios, roles y configuración, ingresos y fallos de autenticación, y consultas a la auditoría.

**Registro:** quién, quién autorizó, cuándo, nodo, equipo, acción, entidad, antes, después y motivo. El motivo es obligatorio en las acciones de la sección 3.

**Integridad:**
- Solo inserción; el rol de base de datos de la aplicación no tiene UPDATE ni DELETE.
- El rol de migraciones es distinto y no lo usa la aplicación.
- Hash encadenado por nodo, anclado en la central y verificado periódicamente.
- La auditoría se escribe en la misma transacción que la operación.

**Límite:** quien administre el Windows de la sucursal puede alterar lo aún no sincronizado.

**Acceso:** solo el rol Administrador.

**Retención:** la central conserva un plazo configurable de **12 meses a 4 años**; la sucursal, 12 meses. Al purgar se conserva el hash del último registro eliminado para no romper la cadena. Este plazo no aplica a documentos contables ni fiscales.

## 5. Seguridad de la instalación

- Autoridad certificadora interna por cliente para los certificados de la LAN y de los nodos.
- PostgreSQL escucha solo en la máquina local.
- Operadores sin cuenta de administrador en la PC servidor; disco cifrado.
- Secretos (certificador FEL, llaves) cifrados con ASP.NET Core Data Protection.
- Respaldos cifrados y con restauración probada.

## 6. Soporte del proveedor

No existe usuario de soporte dentro del sistema; el soporte es por acceso remoto al equipo. La auditoría no registra la conexión remota, y lo hecho dentro del sistema queda a nombre del usuario del cliente que se utilice.

## 7. Ajustes al documento 04

- `identity.session`, `identity.device` (equipos registrados), intentos fallidos y bloqueo en `identity.user`.
- `identity.role.is_system`.
- `sales.sale_line`: `price_source` admite MANUAL; `discount_authorized_by`.
- `audit.anchor` (node_id, last_hash, last_date).
