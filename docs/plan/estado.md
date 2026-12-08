# Estado del proyecto

Última actualización: 2026-12-08.

## Hito actual

H1 Base: **en construcción** ([plan](H01.md)). H0 aceptado y etiquetado `h00` ([plan y cierre](H00.md)).

## Tarea en curso

T4 Auditoría, entrega B (particiones, verificador y disparador de cadena): lista en la rama `h01/auditoria-verificacion`, por integrar. T0 a T3 y la entrega A integradas. Siguiente: T5 Org.

## Acciones del usuario

- En paralelo (documento 11 §12): agendar al contador, pedir régimen y copia de la base, listar equipos e impresoras.

## Preguntas abiertas de H1

En [H01.md](H01.md): dos antes de T7 y una antes de T9.

## A vigilar en H1

- Al crear el primer módulo, comprobar que queda en `src/Modules/<Modulo>/`: la prueba de arquitectura solo revisa esa carpeta.
- T3 y T4: `IOutbox` e `IAuditWriter` deben fallar si no hay transacción abierta.
- Migraciones: `dotnet tool restore` y `dotnet ef migrations add <Nombre> --project src/Modules/<Modulo>/Pos.<Modulo>`; cada módulo lleva su fábrica de diseño.
- T5 y T9: llamar a `IOutbox.AddAsync` después de guardar el cambio, para que dos eventos del mismo agregado queden en orden.
- H5: el envío va por `node_seq`, no por `local_id` (D170); la recuperación de un nodo (documento 05 §8) no podrá reinsertar `node_seq` con `pos_app` sin cambiar el disparador.
- H5: la central no podrá insertar auditoría de una sucursal fuera de orden de `seq` (D174).
- H5: quien tenga la contraseña de `pos_app` puede agregar al final de la cadena un registro válido; solo el ancla en la central lo detecta.
- El verificador recorre toda la auditoría en cada arranque y a diario; medir con volumen real y, si pesa, verificar desde el último registro comprobado.
- H5 o antes: crear particiones bloquea `audit.entry` mientras mueve filas de `entry_default`; es instantáneo salvo que el servidor haya estado apagado más de dos meses.
- H5: la purga del outbox debe conservar la fila con el mayor `node_seq`, de ella sale el siguiente.
- T5: implementar `INodeContext` (`Pos.Kernel`) en Org; hasta entonces `IAuditWriter` no se puede resolver en el servidor.
- T7: `IAuditWriter.WriteAsync` va al final de la operación; un texto con el carácter NUL hace fallar el registro, validar la entrada.
- T7: `DbSession` revierte si el resultado es fallo; la auditoría y el contador de un ingreso rechazado deben confirmarse igual.
- H5: `pos_app` puede actualizar todo `audit.anchor`; evaluar limitarlo a `last_hash` y `last_date`.
- H9: si la purga vacía la cadena de un nodo, el escritor reiniciaría en `seq` 1; debe tomar el hash conservado. El disparador (D174) y el verificador también suponen que la cadena empieza en `seq` 1: la purga debe cambiarlos.

## Pendientes abiertos

Los del registro de decisiones: P04, P05, P07, P37, P38, P39, P41, P42, P43 y P44.
