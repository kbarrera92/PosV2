# 02 — Arquitectura y topología

Estado: **aprobado** (2026-12-07); actualizado con los documentos 11 y 12.

## 1. Principios

- Una sucursal vende aunque no haya conexión con la central.
- Cada dato tiene un solo nodo propietario; así se evitan conflictos de escritura. Única excepción: mínimos y máximos de existencia, editables en central y sucursal (prevalece el cambio más reciente).
- Documentos y movimientos son inmutables: se corrigen con anulaciones o reversas, no con UPDATE/DELETE.
- Un solo producto de software; las diferencias entre clientes son configuración y perfiles.

## 2. Nodos

- **Central:** la bodega donde se centralizan compras, traslados y ajustes. No vende. Consolida, costea y contabiliza.
- **Sucursal:** todo punto que vende. Tiene servidor local en PC con Windows.
- **Instalación de un solo nodo:** con una sola sucursal, su servidor asume también las funciones de central.

El servidor de la central puede estar en la nube/VPS o en un equipo propio (D05). Se distingue entre el **nodo central** (servidor) y la **bodega** (ubicación de inventario): si el nodo está en la nube, la bodega requiere internet para operar.

```mermaid
flowchart TB
  subgraph C[Nodo central]
    CAPI[Aplicación .NET + Worker] --> CDB[(PostgreSQL)]
  end
  subgraph S[Sucursal]
    POS[Cajas y tabletas: web] -->|HTTPS por LAN| SAPI[Aplicación .NET + Worker]
    SAPI --> SDB[(PostgreSQL)]
    SAPI -->|TCP| PRN[Impresora de red + gaveta]
  end
  SAPI -->|HTTPS iniciado por la sucursal| CAPI
```

## 3. Estilo de aplicación

**Monolito modular** en .NET: un mismo despliegue para central y sucursal, con módulos activados según el rol del nodo. Sin microservicios: no se justifican con esta escala y complican la instalación por cliente.

Cada módulo tiene su esquema de PostgreSQL y se comunica con otros solo por contratos y eventos de dominio.

**Transacciones:** el efecto de una operación en venta, inventario, caja, crédito y auditoría se confirma en una sola transacción, mediante llamadas a contratos. Fiscal, contabilidad y sincronización reaccionan a eventos.

| Módulo | Esquema | Central | Sucursal |
|---|---|---|---|
| Organización | org | Sí | Sí (cajas e impresoras propias) |
| Identidad y permisos | identity | Sí | Sí |
| Catálogo y precios | catalog | Maestro | Copia |
| Inventario | inventory | Sí | Sí |
| Compras | purchasing | Sí | Con permiso |
| Ventas y cotizaciones | sales | Consolida | Sí |
| Caja | cash | Consolida | Sí |
| Cuentas por cobrar | receivables | Sí | Sí |
| Contabilidad | accounting | Sí | No (solo gastos de caja y períodos, doc. 04) |
| Fiscal | fiscal | Sí | Sí |
| Reglas y perfiles | rules | Maestro | Copia |
| Farmacia | pharmacy | Consulta | Sí |
| Auditoría | audit | Sí | Sí |
| Sincronización | sync | Sí | Sí |

## 4. Propiedad de datos

| Dato | Propietario | Dirección |
|---|---|---|
| Catálogo, precios, usuarios, perfiles | Central | Central → sucursal |
| Costo promedio | Central | Central → sucursal |
| Períodos contables | Central | Central → sucursal |
| Cajas e impresoras | Sucursal | Sucursal → central |
| Mínimos y máximos | Compartido | Ambas |
| Ventas, caja, cotizaciones | Sucursal que las crea | Sucursal → central |
| Compras locales de sucursal | Sucursal | Sucursal → central |
| Movimientos de inventario | Nodo donde ocurren | Sucursal → central |
| Saldo de crédito del cliente | Central (suma de movimientos) | Central → sucursal |
| Clientes | Central; la sucursal puede crearlos offline y la central unifica duplicados | Ambas |

La existencia y los saldos son proyecciones de los movimientos, no datos que se sincronicen como valor final.

## 5. Sincronización

A nivel de aplicación, no con replicación de base de datos entre nodos.

- **Outbox** transaccional: el cambio de negocio y su evento se guardan en la misma transacción.
- **Inbox** en destino: cada evento se aplica una sola vez (idempotencia).
- La sucursal inicia toda la comunicación (envío y descarga); no necesita puertos abiertos ni IP fija.
- Orden garantizado por secuencia de cada nodo.
- Claves primarias UUIDv7; correlativos visibles por serie (documento 04).

Detalle en el documento 05.

## 6. Flujos que cruzan nodos

**Costeo (D17).** La sucursal registra la venta con el último promedio recibido como costo provisional. La central fija el costo definitivo al procesarla y contabiliza con ese valor, sin recalcular ventas anteriores.

**Traslados.** Solicitado → despachado (en tránsito) → recibido, con diferencias registradas. La existencia sale del origen al despachar y entra al destino al recibir. Pueden ser bodega ↔ sucursal o directos entre sucursales; todos quedan auditados. Los eventos viajan a través del nodo central, no entre sucursales.

**Recepción manual.** Si el destino aún no recibió el despacho:

1. El usuario registra la recepción con el nodo de origen, el número de guía impresa y las líneas físicas.
2. La existencia entra de inmediato; queda marcada como pendiente de conciliar y auditada.
3. Al sincronizar, se empareja por (origen, número de guía). Las diferencias quedan para resolución; no se sobrescribe la recepción.
4. La guía es única por origen: el despacho que llegue después no vuelve a ingresar existencia.

**Ajustes de inventario.** La central y las sucursales pueden registrarlos; requieren permiso y quedan auditados.

**Compra local.** Requiere permiso, queda auditada y entra al promedio cuando la central la procesa. La sucursal no crea proveedores: usa los que recibe de la central.

**Crédito sin conexión.** Se permite con el último saldo conocido más los movimientos locales y queda auditado. Sobre el límite requiere autorización de un usuario con permiso.

## 7. Cliente web y periféricos

- Aplicación web responsiva servida por el servidor de la sucursal; no depende de internet.
- HTTPS también en la LAN, con certificado instalado en cada caja y tableta.
- Impresoras de red; el servidor imprime y abre la gaveta a través de ellas. Sin agente en las cajas.
- Lector de código de barras en modo teclado, también en las tabletas (Bluetooth o USB).
- Báscula fuera de la v1.

## 8. Fallas y recuperación

| Falla | Comportamiento |
|---|---|
| Sin internet o central caída | La sucursal vende; los eventos quedan en cola |
| Servidor de sucursal caído | Las cajas se detienen hasta recuperar |
| Impresora caída | La venta se guarda; se permite reimprimir |

Recuperación configurable por cliente:

- **Básico:** respaldos automáticos fuera del equipo; recuperación en horas.
- **Reserva:** segunda PC con réplica de PostgreSQL; activación en minutos.

## 9. Preparación para FEL

- La venta es independiente del documento fiscal; sin integración, el documento fiscal no se genera.
- Interfaz de certificador con implementación vacía; cada certificador es un adaptador.
- Desde la v1: NIT y nombre del receptor, impuestos por línea, datos de establecimiento por sucursal.
- La certificación va en cola, nunca dentro de la transacción de venta.
