---
paths:
  - "src/Client/**"
---

# Interfaz

Detalle: `docs/diseno/12-pantallas-y-reportes.md`.

- Cada pantalla sigue su ficha del doc 12 (nodo, permiso, datos, acciones, validaciones). Si falta algo en la ficha, preguntar.
- Componentes MudBlazor.
- Textos en archivos de recursos; interfaz en español, código en inglés.
- El cliente solo previsualiza; el servidor valida y calcula.
- Costos y márgenes visibles solo con `cost.view`.
- Venta pensada para teclado y lector; el táctil es secundario.
- El foco vuelve siempre al campo de lectura.
- Atajos de venta (doc 12 §2): F2 buscar, F3 cantidad, F4 cliente, F6 descuento, F7 lote, F8 espera, F9 recuperar, F10 cobrar, Supr quitar línea, Esc cerrar panel. No usar F5, F11 ni F12.
- Al entregar un cambio de UI: explicar la decisión en dos líneas y dar pasos para probarlo a mano.
