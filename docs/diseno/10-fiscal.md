# 10 — Fiscal (punto de extensión FEL)

Estado: **aprobado** (2026-12-07); actualizado con el documento 12. La integración se construye cuando un cliente la confirme.

## 1. Aislamiento

- El módulo `fiscal` reacciona a eventos (venta completada, devolución, anulación). Ventas no conoce certificadores.
- La certificación ocurre fuera de la transacción de venta.
- Modo por empresa: **NINGUNO** o **FEL**.

## 2. Modo sin FEL (v1)

- Se imprime un comprobante interno marcado **"No es factura"**.
- Campo opcional para anotar serie, número y fecha de la factura emitida por fuera (`fiscal.external_reference`), usado en el libro de ventas.
- Se capturan desde el inicio: NIT o CF y nombre del receptor, tasa e IVA por línea, bien o servicio, unidad y código de establecimiento.

## 3. Contrato del certificador

Cada certificador es un adaptador con estas operaciones: validar configuración, certificar, anular, consultar estado y, si lo ofrece, consultar NIT. Se admite más de un adaptador instalado.

## 4. Flujo de emisión

1. Se confirma la venta.
2. La **sucursal** llama directamente al certificador, con un tiempo de espera corto; no depende de la central.
3. Si certifica, imprime con la autorización.
4. Si no, imprime en **contingencia** con número de acceso y encola reintentos.
5. El XML certificado y el estado se sincronizan a la central.

- Las credenciales del certificador se guardan cifradas en cada sucursal.
- Cada contingencia guarda hora, motivo y error como justificación.
- Los números de acceso se asignan por sucursal sin traslaparse.

## 5. Estados

- Documento: PENDING, CONTINGENCY, CERTIFIED, REJECTED, VOIDED.
- Aceptación de SAT, aparte: UNKNOWN, ACCEPTED, REJECTED. La resolución SAT-DSI-1793-2026 condiciona la validez a esa aceptación.
- Un rechazo genera alerta y flujo de corrección; la venta no se modifica.
- La alerta la atiende quien tenga el permiso **gestionar documentos fiscales** (incluido en Administrador), desde la sucursal o la central.
- Siempre certifica la sucursal: desde la central se envía una orden de corrección que se ejecuta al sincronizar.

## 6. Reglas

- Venta a consumidor final: desde Q2,500.00 exigir identificación del receptor (parámetro, no valor fijo).
- Devolución → nota de crédito que referencia la factura.
- Anulación → anulación del DTE. El plazo es un parámetro; SAT publica el mes de emisión y como máximo hasta el vencimiento de la declaración de IVA. Fuera de plazo, el sistema la bloquea y ofrece nota de crédito; una anulación extemporánea se gestiona ante SAT, fuera del sistema.
- Si el documento original sigue en contingencia, la nota o anulación espera a que se certifique. La devolución física y el reembolso se hacen en el momento.
- Cotizaciones, vales, traslados y comprobantes internos no generan DTE.

## 7. Conservación

La central guarda el XML y nunca lo purga antes del plazo legal (general de 4 años, con ampliaciones). La sucursal puede purgar a los 12 meses lo ya sincronizado.

## 8. Tablas (ajuste al documento 04)

- `fiscal.document`: agregar sat_status, xml, original_document_id, contingency_reason, contingency_at.
- `fiscal.external_reference`: source_type, source_id, series, number, issued_on.

## 9. Antes de integrar un certificador

- Datos de conexión de pruebas y producción, y firma electrónica del cliente.
- Afiliación IVA, frases y códigos de establecimiento.
- Revisar la Documentación Técnica FEL vigente en el portal de SAT: reglas y validaciones, contingencia, números de acceso y plazos.
