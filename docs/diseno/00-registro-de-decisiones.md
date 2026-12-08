# POS para PYMES — Registro de decisiones

Última actualización: 2026-12-07. Alcance del proyecto: solo diseño (sin código).

## Decisiones confirmadas

| ID | Tema | Decisión |
|----|------|----------|
| D01 | Mercado | Guatemala primero; preparado para otros países |
| D02 | Rubros | Farmacias, depósitos, almacenes, ferreterías y similares; productos y servicios |
| D03 | Entrega | Instalación por cliente (no multiempresa compartida) |
| D04 | Topología | Servidor local por sucursal. Con una sola sucursal no se requiere central |
| D05 | Servidor central (2+ sucursales) | El cliente elige: nube/VPS o equipo en casa matriz |
| D06 | Stack | C#/.NET, PostgreSQL, cliente web responsivo (PC y tabletas) |
| D07 | Escala máxima | 15 sucursales, 5 cajas por sucursal, 10 000 productos, 2 000 ventas/día por sucursal |
| D08 | Inventario v1 | Lotes y vencimientos, unidades y fraccionados, combos, kits y servicios (kit y combo unificados en D132) |
| D09 | Módulos v1 | Ventas, caja, inventario, compras y proveedores, traslados, cotizaciones, cuentas por cobrar, contabilidad completa |
| D10 | Reglas por rubro | Perfiles definidos por el proveedor del sistema (activan funciones y parámetros) |
| D11 | FEL | Dejar el sistema lo más preparado posible. La integración se hace cuando el cliente la confirme y entregue los datos de conexión de su certificador. No debe romper arquitectura ni diseño |
| D12 | Existencia 0 | Se permite vender y queda auditado. Excepciones: D68 y el bloqueo configurable de D127 |
| D13 | Costeo | Solo promedio ponderado en v1; kardex preparado para agregar PEPS |
| D14 | Ámbito del costo | Se calcula en la central, un costo por empresa |
| D15 | Compras y abastecimiento | Si hay central o bodega, las compras se registran ahí y se traslada a las sucursales |
| D16 | Orden de documentos | Aprobado el mapa de documentos |
| D17 | Costo sin conexión | La sucursal usa el último costo recibido como provisional; la central fija el definitivo al procesar, sin recálculo retroactivo |
| D18 | Compras en sucursal | Permitidas con permiso |
| D19 | Servidor de sucursal | PC con Windows |
| D20 | Crédito sin conexión con la central | Se permite y queda auditado |
| D21 | Periféricos v1 | Impresora de tickets de red, gaveta a través de la impresora, lector de código de barras |
| D22 | Concepto de central | Bodega que centraliza compras, traslados y ajustes. Todo punto que vende es sucursal |
| D23 | Recuperación ante fallas | Nivel configurable por cliente |
| D24 | Arquitectura | Monolito modular .NET, mismo despliegue para central y sucursal |
| D25 | Sincronización | A nivel de aplicación (outbox/inbox), sin replicación de BD entre nodos |
| D26 | Clientes offline | La sucursal puede crearlos; la central unifica duplicados |
| D27 | Seguridad en LAN | HTTPS con certificado en cada caja y tableta |
| D28 | Bodega con central en la nube | Aceptado que dependa de internet |
| D29 | Ajustes en sucursal | Permitidos solo a usuarios con permiso; auditados |
| D30 | Traslados | Se permiten directos entre sucursales; auditados |
| D31 | Recepción sin despacho sincronizado | Recepción manual permitida, con conciliación posterior |
| D32 | Actualizaciones | Automáticas y programadas |
| D33 | Licenciamiento | Suscripción |
| D34 | Alcance adicional v1 | Promociones, precios y devoluciones (precisado en D39 y D40) |
| D35 | Tarjeta | Se registra la forma de pago para cuadre; sin integración con POS bancario |
| D36 | Stack y alcance | Aprobados los documentos 01 y 03 (Blazor WebAssembly) |
| D37 | Suscripción vencida | Tras la gracia se bloquean configuración y módulos administrativos; la venta continúa |
| D38 | Devoluciones | Solo en la sucursal de la venta; efectivo o saldo a favor; plazo por producto; autoriza un usuario con permiso |
| D39 | Promociones v1 | Porcentaje o monto, con vigencia |
| D40 | Precios | Por sucursal, por presentación y por cantidad. Sin listas por cliente |
| D41 | Impuestos | Precio con IVA incluido; tasa por producto (permite exentos); régimen General o Pequeño Contribuyente por empresa |
| D42 | Concurrencia de precios | Aplica solo el mejor para el cliente; no se acumulan |
| D43 | Lotes en venta | FEFO sugerido; el cajero puede cambiarlo y queda auditado |
| D44 | Saldo a favor | Solo en la sucursal que lo emitió |
| D45 | Turnos de caja | Configurable: por cajero o por caja |
| D46 | Producto devuelto | Quien autoriza decide si regresa a inventario o se descarta |
| D47 | Devolución de venta al crédito | Se descuenta de la deuda; si la excede, quien autoriza decide entre efectivo o vale |
| D48 | Vales | Con código; vencimiento configurable por empresa; uso parcial permitido |
| D49 | Promociones y cantidad | Promoción por producto, limitable por sucursal; el precio por cantidad suma por presentación (cada una cuenta aparte). La promoción por monto se precisa en D131 |
| D50 | Órdenes de compra | En v1; aprobación configurable, recepciones parciales, compra sin orden con permiso |
| D51 | Toma de inventario | Periódica, por usuario con permiso; se sigue vendiendo; conteo ciego |
| D52 | Modelo de datos | Aprobado: FK solo a maestros, una serie por caja, abonos aplicados en central del cargo más antiguo al más reciente |
| D53 | Costo (a validar con contador) | Con existencia ≤ 0 la compra fija el promedio; IVA fuera del costo en régimen general, dentro en Pequeño Contribuyente |
| D54 | Excedente en devolución al crédito | Se mide contra el saldo total del cliente |
| D55 | Existencias visibles | Cada sucursal consulta las de otras sucursales (no la bodega) |
| D56 | Cambio de precios | Aplica al sincronizar |
| D57 | Historial en sucursal | 12 meses; la central conserva todo |
| D58 | Offline y sincronización | Documento 05 aprobado |
| D59 | Ingreso a caja | Usuario y contraseña al abrir turno; PIN para cambiar de cajero (precisado en D126) |
| D60 | Roles | Cada cliente puede crear los suyos |
| D61 | Permisos especiales | Anular ventas, descuentos manuales, abrir gaveta sin venta, retirar efectivo; toda acción delicada se audita |
| D62 | Auditoría | La consulta el rol administrador; retención de 12 meses a 4 años |
| D63 | Descuento manual | Sobre el precio base; reemplaza la promoción |
| D64 | Soporte del proveedor | Solo acceso remoto al equipo; sin usuario propio en el sistema |
| D65 | Perfiles v1 | Farmacia, ferretería, depósito/almacén, comercio general |
| D66 | Farmacia: recetas y controlados | Datos de receta (médico y paciente) y libro de controlados |
| D67 | Farmacia: vencimientos y búsqueda | Alertas, bloqueo de venta de vencidos; búsqueda y equivalentes por principio activo |
| D68 | Controlados sin existencia | El perfil Farmacia bloquea su venta |
| D69 | Seguridad y reglas | Aprobados los documentos 06 y 07 |
| D70 | Inventario y costeo | Documento 08 aprobado |
| D71 | Devoluciones a proveedor | Fuera de v1 |
| D72 | Fletes y gastos de compra | Se registran como gasto |
| D73 | Carga inicial | Servicio con costo adicional, con plantillas Excel del proveedor |
| D74 | Stock mínimo | En v1, con alertas |
| D75 | Ferretería y depósito | Sin reglas propias por ahora |
| D76 | Catálogo y partidas | Plantilla editable; ventas resumidas por turno; partida individual para lo demás |
| D77 | Gastos y bancos | Módulo sencillo de gastos; bancos con conciliación manual; sin importar estados de cuenta |
| D78 | Fuera de v1 | Planilla y activos fijos (partidas manuales) |
| D79 | Cierres | Mensual con bloqueo y reapertura auditada; anual automático |
| D80 | Revisión contable | El usuario contactará a un contador para el documento 09 |
| D81 | Contabilidad | Aprobadas las propuestas del documento 09, sujetas al contador |
| D82 | Pequeño Contribuyente | La contabilidad completa puede desactivarse |
| D83 | Sin FEL | Comprobante "No es factura" y campo opcional para la factura externa |
| D84 | Certificación FEL | La hace cada sucursal directamente; credenciales cifradas en cada una |
| D85 | Anulación fuera de plazo | Se bloquea y se ofrece nota de crédito |
| D86 | Factura en contingencia | Anulación o nota de crédito esperan la certificación; devolución y reembolso en el momento |
| D87 | Pantallas y reportes | Se trabajan en un chat aparte |
| D88 | Pago a proveedor desde caja | Permitido en sucursal, con permiso |
| D89 | Pagos a proveedor | Se eligen las facturas que se pagan |
| D90 | Anulación de compras | Permiso propio, motivo obligatorio |
| D91 | Rechazo de SAT | Permiso "gestionar documentos fiscales", incluido en Administrador |
| D92 | Documento de pantallas | Una ficha por pantalla |
| D93 | Pantalla de venta | Orientada a teclado y lector |
| D94 | Tabletas | Preventa (cobra la caja), toma de inventario, recepciones, consulta de precio y stock |
| D95 | Impresos adicionales | Cotización en carta/PDF, orden de compra en PDF, guía de traslado en carta |
| D96 | Pendientes de cobro | Tickets en espera visibles en la sucursal; junto con las preventas se descartan al terminar el día; no reservan existencia |
| D97 | Recuperar preventa | Ticket con código; además hay lista |
| D98 | Receta en preventa | Se captura en tableta o en caja; completa para cobrar |
| D99 | Anulación de venta | Solo con el turno de la venta abierto |
| D100 | Cierre de turno | Ciego |
| D101 | Conteo de efectivo | Por denominación, en apertura y cierre |
| D102 | Reimpresión | Libre y auditada, marcada como copia |
| D103 | Cotización vencida | Se convierte con precios actuales y aviso |
| D104 | Alcance del pago desde caja | Solo compras registradas en esa sucursal (precisa D88) |
| D105 | Límite para anular compras | Sin límite de tiempo, salvo período cerrado o pagos aplicados (precisa D90) |
| D106 | Recepciones | Cantidades esperadas visibles en órdenes y traslados |
| D107 | Mantenimiento de precios | Solo producto por producto en v1 |
| D108 | Alertas | Solo dentro del sistema |
| D109 | Inicio del administrador | Tablero con ventas, margen, alertas y estado de sucursales |
| D110 | Reportes de ventas y caja | Ventas por dimensión, utilidad y margen, control, cobranza |
| D111 | Reportes de inventario y compras | Existencias y kardex, rotación, compras, sugerido de compra (hasta un máximo por producto y ubicación) |
| D112 | Costos y márgenes | Visibles con un permiso propio |
| D113 | Formatos de reportes | Pantalla, PDF y Excel |
| D114 | Devolución excepcional | Con permiso propio, para productos sin plazo o con plazo vencido; sale del turno actual (precisa D38; tope en D135) |
| D115 | Quién paga una compra local a crédito | Se define al comprar (sucursal o central); solo la sucursal puede cederla a la central (precisa D104) |
| D116 | Reversas | Abonos, pagos a proveedor, gastos y movimientos de caja se revierten sin límite de plazo, registrando la reversa hoy en el turno o período actual |
| D117 | Permisos de reversa | Uno por tipo |
| D118 | Compras de período cerrado | No se anulan; la central envía a las sucursales el último período cerrado |
| D119 | Cotización vigente | Aplica el menor entre cotizado y actual; si cambia la cantidad, la línea usa el precio actual |
| D120 | Sugerido de compra | Descuenta órdenes pendientes y tránsito; genera orden de compra en bodega o nodo único y solicitud de traslado en sucursal con bodega |
| D121 | Lectura en tabletas | Lector externo |
| D122 | Cajas, impresoras, mínimos y máximos | Cajas e impresoras se administran en la sucursal; mínimos y máximos en ambos nodos, prevalece el cambio más reciente |
| D123 | Crédito sobre el límite | Requiere autorización con permiso propio, también sin conexión (precisa D20) |
| D124 | Corrección fiscal desde la central | La central envía la orden y certifica la sucursal |
| D125 | Pantallas y reportes | Aprobado el documento 12, incluidas sus propuestas; ajustes aplicados a los documentos 02 y 04 a 10 |
| D126 | Turno por cajero | El PIN solo desbloquea al dueño; para que entre otro cajero se cierra el turno |
| D127 | Venta sin existencia | El cliente puede bloquearla por categoría o producto; prevalece el producto |
| D128 | Modelo y módulos | Denominaciones solo en tabla; `org` y `pharmacy` son módulos; faltantes contables pasan a preguntas del contador |
| D129 | Transacciones y diseño pendiente | Venta, inventario, caja, crédito y auditoría en una transacción; fiscal, contabilidad y sync por eventos. Lado del proveedor e instalación se diseñan antes del hito que los usa (documento 13) |
| D130 | Redondeo | Total de línea hacia arriba al múltiplo de Q0.10 |
| D131 | Promoción por monto | Por presentación; la de porcentaje sigue por producto |
| D132 | Kit y combo | Un solo concepto, "Combo" en pantalla |
| D133 | Correlativos sin caja | Serie por ubicación y tipo de documento |
| D134 | Proveedores | La sucursal no los crea (intencional) |
| D135 | Tope de devolución excepcional | 12 meses en toda instalación |
| D136 | Equipo y trabajo | Una persona, 2 h de lunes a sábado; Claude Code en terminal sobre Windows (entorno precisado en D161); plan aprobado antes de cada tarea |
| D137 | Git y CI | GitHub y GitHub Actions; Claude Code solo hace commits locales; el usuario hace push y PR; ramas cortas y Conventional Commits |
| D138 | Documentos y solución | Copia en `docs/diseno/` como fuente de verdad; monorepo, un proyecto por módulo más contratos |
| D139 | Idioma | Código en inglés; interfaz, documentos y commits en español; textos en recursos |
| D140 | Instrucciones | CLAUDE.md raíz corto, reglas por ruta, documentos citados sin importar |
| D141 | Orden y aceptación | Primero un nodo único que venda de punta a punta, con outbox desde el inicio; pruebas automáticas más lista manual |
| D142 | Cliente piloto | Farmacia con 7 sucursales y bodega, 1 caja por sucursal, central en nube/VPS; factura por fuera; hay acceso a su base actual |
| D143 | Entrega | Mayo 2027 es el piloto; el resto de la v1 después. Todas las ubicaciones juntas; si hay atraso se mueve la fecha |
| D144 | Alcance del piloto | Incluye controlados, compras y gastos locales, licencias y actualización automática, reportes gerenciales. Fuera: crédito, contabilidad, órdenes, cotizaciones, promociones, devoluciones y vales, toma de inventario, preventa, tickets en espera, FEL |
| D145 | Dependencias externas | Contabilidad al final; FEL preparado (precisado en D149); farmacia sin receta ni libro hasta revisar la normativa, que hacen el usuario y Claude |
| D146 | PDF | QuestPDF Community |
| D147 | Pago a proveedores en el piloto | Entran C05 y R17; sin cuentas bancarias: forma de pago, número y banco como texto |
| D148 | Categorías de gasto | Sin cuenta mientras la contabilidad esté apagada; se administran en la central con `expense.manage` (K07) y se distribuyen |
| D149 | Certificador simulado | Después del piloto; el piloto lleva interfaz y adaptador vacío |
| D150 | Existencias iniciales | Se migran de la base actual; sin conteo previo |
| D151 | Lotes en la migración | Lo que no traiga lote confiable entra pendiente y se asigna después; la asignación de lote funciona en ambos sentidos |
| D152 | Solución y librerías | Aprobadas: estructura, un DbContext por módulo, ClosedXML, xUnit, Testcontainers, bUnit, Playwright, ESC/POS propio |
| D153 | Claude Code | Aprobados el CLAUDE.md, las reglas por ruta y los permisos del proyecto |
| D154 | Hitos y rendimiento | Aprobados los hitos, el control del 31-03-2027, el ciclo de tarea y las metas de rendimiento |
| D155 | Arranque de contabilidad | Saldos de apertura, sin contabilizar hacia atrás |
| D156 | Catálogo de eventos | Aprobado; los movimientos viajan dentro del evento del documento |
| D157 | Roles de plantilla | Aprobados, con compra sin orden para Bodeguero y compras locales y pago desde caja para Supervisor |
| D158 | Parámetros | Aprobado quién edita cada uno |
| D159 | Detalles del modelo | `org.document_series`; promoción nunca bajo cero; descuento = total a precio base redondeado menos total |
| D160 | Plan de construcción | Documento 11 aprobado |
| D161 | Entorno de desarrollo | Windows nativo, sin trabajar en WSL; Docker Desktop para PostgreSQL y pruebas |
| D162 | Permisos de Claude Code | Se deniegan además `git merge`, `git commit --amend` y la lectura de `.env` por consola (amplía D153) |
| D163 | Arranque de una instalación | El comando `Pos.Server setup` crea empresa, nodo `SINGLE`, una ubicación y el primer Administrador; la contraseña se digita por consola, nunca como argumento. El documento 13 lo adopta o lo reemplaza |
| D164 | Parámetros de seguridad en H1 | `security.lockout` y `security.idle_lock` usan valores fijos del sistema hasta construir el módulo rules: bloqueo de 15 minutos tras 5 intentos fallidos y expiración tras 10 minutos de inactividad |
| D165 | Migraciones y roles de base de datos | El comando `Pos.Server migrate` aplica las migraciones con el rol propietario y crea el rol `pos_app`, sin UPDATE ni DELETE en auditoría. El servidor usa `pos_app` y no migra |
| D166 | Ubicación de la sesión | En un equipo registrado, la del equipo. Sin registrar, la única del nodo; si hay varias, el usuario elige al ingresar entre las que sus roles permiten |
| D167 | Fecha de negocio | `business_date` es la fecha en la zona horaria de la empresa (`org.company.time_zone`, identificador IANA, p. ej. `America/Guatemala`); el mismo criterio en todos los nodos |
| D168 | Persistencia compartida | El DbContext base, la conexión y transacción compartidas y el migrador viven en `src/Shared/Pos.Persistence`; `Pos.Kernel` queda sin dependencias de base de datos |
| D169 | Secretos de desarrollo | `Pos.Server` toma la conexión de las variables `POS_PG_*` y `POS_APP_PASSWORD`; en Development carga además el `.env` de la raíz, sin pisar las ya definidas. La instalación la define el documento 13 |
| D170 | Numeración del outbox | `sync.outbox` guarda además `xact_id`, la transacción que escribió la fila. El despachador numera en orden de `local_id` solo filas cuyas transacciones anteriores ya terminaron, y se detiene en la primera que no lo cumple. Los eventos de un mismo agregado quedan en orden; una fila aún sin confirmar de una transacción más nueva no frena a las ajenas, así que el envío va por `node_seq`, no por `local_id`. Una transacción larga en el servidor de base de datos retrasa la numeración, no las ventas. `pos_app` no borra en `sync` y un disparador le impide fijar `node_seq`, `sent_at` o `xact_id` al insertar y solo deja poner `node_seq` una vez y marcar `sent_at` |
| D171 | Privilegios del ancla de auditoría | `audit.anchor` admite `UPDATE` para `pos_app`, sin DELETE; `audit.entry` sigue siendo de solo inserción (precisa D165) |
| D172 | Columnas de la auditoría | `audit.entry` lleva `seq`, posición del registro en la cadena de su nodo; `device` es el id de `identity.device`; `user_id` y `device` admiten nulo (un ingreso fallido puede no tener usuario) |
| D173 | Verificación de la cadena | El comando `Pos.Server verify-audit` la verifica a pedido y una corrida diaria deja el error en el registro del servidor |
| D174 | Guarda de la cadena en la base | Un disparador rechaza todo registro de `audit.entry` que no continúe la cadena de su nodo (`seq` siguiente y `prev_hash` igual al último hash), y toda inserción con aislamiento más estricto que `read committed`. El contenido lo comprueba el verificador |

## Pendientes

- P04 Revisión del contador (antes de febrero 2027): documento 09 (incluye sus preguntas) y D53.
- P05 Antes de integrar FEL: revisar la Documentación Técnica FEL vigente.
- P07 Revisar Normativa 22-2001 del MSPAS antes de construir el módulo de farmacia (usuario con Claude).
- P37 Régimen de IVA del cliente piloto.
- P38 Motor, esquema y calidad de la base actual del cliente (incluye si trae lotes y vencimientos).
- P39 Equipos, impresoras e internet de cada local del piloto.
- P41 Documento 13: instalación, operación y lado del proveedor (antes de H5 y H9).
- P42 Importe de una devolución parcial con redondeo (antes de construir devoluciones).
- P43 Nombre del producto (el documento 11 usa `Pos`).
- P44 Confirmar con QuestPDF las condiciones para un producto instalado en el cliente.

Resueltos: P21 (D125), P26 (D104), P27 (D114), P28 (D115), P29 (D118), P30 (D116, D117), P31 (D119), P32 (D120), P33 (D121), P34 (D122), P35 (D123), P36 (D124), P40 (D147 a D160).

## Referencias normativas

- Decreto 10-2012, art. 41: métodos de valuación (costo de producción, PEPS, promedio ponderado, precio histórico); cambiar de método requiere autorización previa de SAT.
- Ley del IVA, art. 7 numeral 15: exención de medicamentos genéricos.
- Ley del IVA, art. 37: libros de compras y ventas.
- Código de Comercio, art. 368: libros contables.
- Acuerdo de Directorio SAT 13-2018 y Resolución SAT-DSI-1793-2026: régimen FEL.
- Acuerdo Gubernativo 712-99 y Normativa 22-2001 (MSPAS): control de estupefacientes y psicotrópicos.

## Mapa de documentos

1. Visión y alcance (aprobado)
2. Arquitectura y topología (aprobado)
3. Stack (aprobado)
4. Modelo de datos (aprobado y consolidado)
5. Offline y sincronización (aprobado)
6. Seguridad y auditoría (aprobado)
7. Reglas de negocio y perfiles por rubro (aprobado)
8. Inventario y costeo (aprobado)
9. Contabilidad (aprobado, en revisión contable)
10. Fiscal (aprobado)
11. CLAUDE.md y plan de construcción (aprobado)
12. Pantallas y reportes (aprobado)
13. Instalación y operación (pendiente)
