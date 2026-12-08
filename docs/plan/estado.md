# Estado del proyecto

Última actualización: 2026-12-08.

## Hito actual

H1 Base: **en construcción** ([plan](H01.md)). H0 aceptado y etiquetado `h00` ([plan y cierre](H00.md)).

## Tarea en curso

T4 Auditoría, entrega A (escritura): lista en la rama `h01/auditoria-escritura`, por integrar. Falta la entrega B: particiones mensuales y verificador (`verify-audit`, D173). T0 a T3 integradas.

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
- H5: la purga del outbox debe conservar la fila con el mayor `node_seq`, de ella sale el siguiente.
- T4 entrega B: las funciones nacen con `EXECUTE` para `PUBLIC`; revocarlo y fijar `search_path = audit, pg_temp`.
- T4 entrega B: la función de particiones debe mover las filas que cayeron en `audit.entry_default`.
- T5: implementar `INodeContext` (`Pos.Kernel`) en Org; hasta entonces `IAuditWriter` no se puede resolver en el servidor.
- T7: `IAuditWriter.WriteAsync` va al final de la operación; un texto con el carácter NUL hace fallar el registro, validar la entrada.
- T7: `DbSession` revierte si el resultado es fallo; la auditoría y el contador de un ingreso rechazado deben confirmarse igual.
- H5: `pos_app` puede actualizar todo `audit.anchor`; evaluar limitarlo a `last_hash` y `last_date`.
- H9: si la purga vacía la cadena de un nodo, el escritor reiniciaría en `seq` 1; debe tomar el hash conservado.

## Pendientes abiertos

Los del registro de decisiones: P04, P05, P07, P37, P38, P39, P41, P42, P43 y P44.
