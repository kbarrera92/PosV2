# 03 — Stack

Estado: **aprobado** (2026-12-07).

## Base

| Capa | Elección |
|---|---|
| Runtime | .NET 10 LTS (soporte hasta 2028-11-14) |
| API | ASP.NET Core |
| Base de datos | PostgreSQL 18; la 19 salió el 2026-11-19 y conviene dejarla madurar |
| Interfaz | Blazor WebAssembly servida por el servidor local |
| Componentes UI | MudBlazor |
| Escritura | EF Core + Npgsql, con migraciones |
| Reportes y consultas pesadas | Dapper / SQL |
| Procesos de fondo | BackgroundService dentro del servicio de Windows |
| Impresión | ESC/POS por TCP desde el servidor |
| Logs | Serilog |
| Pruebas | xUnit; integración contra PostgreSQL real |

## Por qué Blazor WebAssembly

- Un solo lenguaje; DTOs, validaciones y cálculo de precios e impuestos se comparten.
- La descarga inicial, su principal desventaja, pesa poco al servirse por LAN y quedar en caché.
- Contras: menos componentes que en React o Angular, y hay que probar el rendimiento en las tabletas más modestas.
- El cálculo en el navegador es solo vista previa: el servidor recalcula y manda.

## Reglas de dependencias

- Preferir licencias permisivas; revisar la licencia antes de agregar una librería (varias populares de .NET pasaron a licencia comercial).

## Despliegue y actualizaciones

- Servicio actualizador independiente de la aplicación; paquetes firmados.
- Se actualiza primero la central; esta acepta sucursales una versión atrás.
- Respaldo previo a migrar; si falla, se restaura la versión anterior.
- Ventana horaria configurable por sucursal.

## Licenciamiento

- Suscripción con licencia firmada digitalmente por el proveedor, verificable sin conexión.
- La central la renueva en línea y la distribuye a las sucursales.
- Período de gracia configurable.
- Vencida la gracia: se bloquean configuración y módulos administrativos; la venta continúa.
