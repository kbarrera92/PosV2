# Estado del proyecto

Última actualización: 2026-12-07.

## Hito actual

H1 Base: **en construcción** ([plan](H01.md)). H0 aceptado y etiquetado `h00` ([plan y cierre](H00.md)).

## Tarea en curso

T3 Outbox: lista en la rama `h01/outbox`, por integrar. T0 a T2 integradas. Siguiente: T4 Auditoría.

## Acciones del usuario

- En paralelo (documento 11 §12): agendar al contador, pedir régimen y copia de la base, listar equipos e impresoras.

## Preguntas abiertas de H1

En [H01.md](H01.md): dos antes de T7 y una antes de T9.

Antes de T4: los privilegios de `pos_app` se declaran por esquema. Con `audit` de solo inserción, `audit.anchor` no se podría actualizar al anclar en H5. ¿`anchor` es de solo inserción o admite `UPDATE`?

## A vigilar en H1

- Al crear el primer módulo, comprobar que queda en `src/Modules/<Modulo>/`: la prueba de arquitectura solo revisa esa carpeta.
- T3 y T4: `IOutbox` e `IAuditWriter` deben fallar si no hay transacción abierta.
- Migraciones: `dotnet tool restore` y `dotnet ef migrations add <Nombre> --project src/Modules/<Modulo>/Pos.<Modulo>`; cada módulo lleva su fábrica de diseño.
- T5 y T9: llamar a `IOutbox.AddAsync` después de guardar el cambio, para que dos eventos del mismo agregado queden en orden.
- H5: el envío va por `node_seq`, no por `local_id` (D170); la recuperación de un nodo (documento 05 §8) no podrá reinsertar `node_seq` con `pos_app` sin cambiar el disparador.
- H5: la purga del outbox debe conservar la fila con el mayor `node_seq`, de ella sale el siguiente.
- T4: las funciones nacen con `EXECUTE` para `PUBLIC`; revocarlo y fijar `search_path = audit, pg_temp`.

## Pendientes abiertos

Los del registro de decisiones: P04, P05, P07, P37, P38, P39, P41, P42, P43 y P44.
