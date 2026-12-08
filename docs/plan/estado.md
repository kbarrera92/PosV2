# Estado del proyecto

Última actualización: 2026-12-07.

## Hito actual

H1 Base: **en construcción** ([plan](H01.md)). H0 aceptado y etiquetado `h00` ([plan y cierre](H00.md)).

## Tarea en curso

T2 Persistencia base: lista en la rama `h01/persistencia`, por integrar. T0 y T1 integradas. Siguiente: T3 Outbox.

## Acciones del usuario

- En paralelo (documento 11 §12): agendar al contador, pedir régimen y copia de la base, listar equipos e impresoras.

## Preguntas abiertas de H1

En [H01.md](H01.md): dos antes de T7 y una antes de T9.

Antes de T4: los privilegios de `pos_app` se declaran por esquema. Con `audit` de solo inserción, `audit.anchor` no se podría actualizar al anclar en H5. ¿`anchor` es de solo inserción o admite `UPDATE`?

## A vigilar en H1

- Al crear el primer módulo, comprobar que queda en `src/Modules/<Modulo>/`: la prueba de arquitectura solo revisa esa carpeta.
- T3 y T4: `IOutbox` e `IAuditWriter` deben fallar si no hay transacción abierta.
- T3: agregar `Microsoft.EntityFrameworkCore.Design` y `dotnet-ef` con la primera migración; el constructor de cada contexto recibe solo las opciones.
- T4: las funciones nacen con `EXECUTE` para `PUBLIC`; revocarlo y fijar `search_path = audit, pg_temp`.

## Pendientes abiertos

Los del registro de decisiones: P04, P05, P07, P37, P38, P39, P41, P42, P43 y P44.
