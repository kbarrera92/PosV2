---
paths:
  - "tests/**"
---

# Pruebas

Niveles y cobertura: `docs/diseno/11-claude-md-y-plan.md` §8.

- Integración contra PostgreSQL 18 real (Testcontainers); sin proveedores en memoria ni SQLite.
- Nombres: `Método_Escenario_Resultado`, en inglés. Ejemplo: `RoundLineTotal_AmountWithCents_RoundsUpToTenCents`. Clase: `<Tipo>Tests`.
- Datos siempre sintéticos: nunca datos del cliente ni de pacientes.
- Sin dependencias de orden: cada prueba prepara lo que usa y no depende de otra.
- Prueba primero en cálculo de precio, IVA, costo, existencias, permisos y sincronización.
- Rutas con `Path.Combine` y mayúsculas exactas: CI también corre en Linux.
