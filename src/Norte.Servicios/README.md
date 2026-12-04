# Norte.Servicios

Tareas en segundo plano y servicios que no son de un solo módulo.

Aquí va la evidencia principal del **paradigma concurrente** (responsable: Carlos):

- `GeneradorPagosRecurrentesTarea`: un `BackgroundService` que hace un ciclo al arrancar y luego
  uno cada hora con un `PeriodicTimer`, y llama a
  `IProcesadorPagosRecurrentes.GenerarPagosDelDiaAsync`. El ciclo es idempotente (solo procesa lo
  vencido), así que repetirlo no duplica pagos.
- `ProcesadorPagosRecurrentes`: renueva en paralelo (`Task.WhenAll`, máximo 8 a la vez) las deudas
  recurrentes vencidas; cada una con su propio contexto (`PagoRecurrenteDA` + `IDbContextFactory`).
- Como un `BackgroundService` es singleton y el `DbContext` es por solicitud, la tarea
  debe crear un scope (`IServiceScopeFactory.CreateAsyncScope()`) en cada ejecución.
- Se registra en `ModuloDeudas` con `servicios.AddHostedService<GeneradorPagosRecurrentesTarea>()`.
