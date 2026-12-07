# Evidencia por paradigma

El enunciado pide, para cada paradigma: en qué módulo se aplica, qué problema resuelve,
qué tecnología usa, qué fragmento de código lo evidencia y por qué fue adecuado.
Si un paradigma no tiene evidencia clara, no cuenta. Cada responsable llena su sección
conforme avanza; esta tabla pasa casi tal cual al documento final.

| Paradigma | Responsable | Módulo | Evidencia en el código | Justificación |
|-----------|-------------|--------|------------------------|---------------|
| Orientado a objetos | Jessica | Movimientos, Metas | `Transaccion.cs` → `Crear` y `Editar`; `MetaAhorro.cs` → `Crear`, `Editar`, `RegistrarAporte`, `MontoAhorrado`, `PorcentajeAvance` y `EstaCompletada`; `AporteMeta.cs` → `Crear` | Encapsula los datos de los movimientos y de las metas, y centraliza sus validaciones en la propia entidad: así se mantiene su integridad y se garantiza la validez de los aportes |
| Funcional | Jurgen | Dashboard y reportes | `Norte.Reglas/ReglaResumenFinanciero.cs` → `CalcularTotales`, `CalcularGastoPorCategoria`, `CalcularTendencia` (`Where`, `GroupBy`, `Select`, `Aggregate`) | Los reportes son transformaciones de una colección de movimientos en resúmenes: con funciones puras salen siempre igual, no alteran los datos y se prueban sin base de datos |
| Concurrente | Carlos | Deudas y pagos recurrentes | `Norte.Servicios/GeneradorPagosRecurrentesTarea.cs` → `ExecuteAsync` (`BackgroundService` + `PeriodicTimer`); `Norte.Servicios/ProcesadorPagosRecurrentes.cs` → `GenerarPagosDelDiaAsync` (`Task.WhenAll` + `SemaphoreSlim`); `Norte.DA/PagoRecurrenteDA.cs` (`IDbContextFactory`, un contexto por tarea); `Norte.DA/DeudaDA.cs` → `GuardarPagoAsync` y `GuardarCambiosAsync` (concurrencia optimista con `xmin` → 409); `Norte.Flujo/DeudaFlujo.cs` → `ValidarVersion` (versión que vio la web → 409) | Los pagos recurrentes deben generarse solos, sin que nadie haga una solicitud, y sin frenar al API; las deudas son independientes, así que se renuevan a la vez; y dos cambios simultáneos a la misma deuda (dos pagos, o una edición y un pago) no pueden pisarse |
| Orientado a eventos | Jessica | Movimientos, Metas (web) | `MovimientosPagina.jsx` → `manejarEnvio`, `manejarCambio`, `manejarEditar` y `manejarEliminar`; `MetasPagina.jsx` → `manejarEnvio`, `manejarEnvioAporte`, `manejarCambio`, `manejarEditar` y `manejarEliminar` | Responde a las acciones del usuario mediante eventos y notifica al almacén reactivo los cambios en movimientos y metas de ahorro |
| Reactivo | Mauricio | Presupuestos (web), con suscriptores en Dashboard y menú | `web/norte-web/src/reactivo/almacenFinanciero.js` → `presupuestosDelMes$` (`filter`, `debounceTime`, `merge`, `startWith`, `switchMap`, `catchError`, `shareReplay`), `alertasPresupuesto$` (`map`), `historialCambios$` (`scan`), `cantidadAlertas$` (`distinctUntilChanged`); consumidos con `useObservable` en `PresupuestosPagina.jsx`, `DashboardPagina.jsx` y `Layout.jsx` | Un gasto tiene consecuencias en varias pantallas que no se conocen entre sí: con un flujo observable, quien publica no sabe quién escucha y cada suscriptor se actualiza solo, sin recargar la página |

## Funcional (Jurgen)

- **Módulo:** Dashboard y reportes. Lo usan los endpoints `GET /api/reportes/resumen`,
  `/gasto-por-categoria` y `/tendencia`, y la página del Dashboard en la web.
- **Problema que resuelve:** convertir la lista de movimientos de un usuario en la información
  que se ve en el Dashboard: total de ingresos y gastos del mes, variación del balance contra el
  mes anterior, gasto por categoría con su porcentaje y la tendencia de los últimos meses.
- **Tecnología:** C# con LINQ y expresiones lambda (`Where`, `GroupBy`, `Select`, `Aggregate`,
  `Sum`), `record` inmutables (`TotalesFinancieros`, `PeriodoMensual`) y la expresión `with`.
- **Archivo y método:** `src/Norte.Reglas/ReglaResumenFinanciero.cs` → `CalcularTotales` y
  `CalcularGastoPorCategoria` (también `CalcularTendencia` y `CalcularVariacionPorcentual`).
- **Fragmento:**

```csharp
public TotalesFinancieros CalcularTotales(IEnumerable<Transaccion> transacciones, PeriodoMensual periodo) =>
    transacciones
        .Where(t => periodo.Contiene(t.Fecha))
        .Aggregate(
            TotalesFinancieros.Vacios,
            (acumulado, t) => t.Tipo == TipoMovimiento.Ingreso
                ? acumulado with { Ingresos = acumulado.Ingresos + t.Monto }
                : acumulado with { Gastos = acumulado.Gastos + t.Monto });

// En CalcularGastoPorCategoria:
var totalesPorCategoria = transacciones
    .Where(t => t.Tipo == TipoMovimiento.Gasto && periodo.Contiene(t.Fecha))
    .GroupBy(t => t.CategoriaId)
    .Select(grupo => (CategoriaId: grupo.Key, Total: grupo.Sum(t => t.Monto)))
    .ToList();
```

- **Por qué este paradigma y no otro:** un reporte es, por naturaleza, una transformación:
  entra una colección de movimientos y sale un resumen. Escribirlo como funciones puras
  (sin estado, sin leer la base ni la hora, sin modificar la entrada) hace que el mismo dato dé
  siempre el mismo resultado, que el cálculo del dinero se pueda probar con datos en memoria
  (28 pruebas de reportes, incluido el redondeo de porcentajes) y que la regla no dependa de EF Core ni del
  API. La parte con efectos (leer la base, en paralelo con `Task.WhenAll`) queda separada en
  `ReporteDA` y `ReporteFlujo`.

**Para la defensa:**
- "La regla de reportes no tiene variables que vayan cambiando: cada paso de LINQ recibe una
  colección y devuelve otra nueva."
- "`Aggregate` es una reducción: parte de unos totales vacíos y por cada movimiento devuelve
  unos totales nuevos con `with`; nunca hacemos `total += monto`."
- "Como la regla es pura, la probamos sin base de datos: le pasamos una lista en memoria y
  comparamos el resultado, y también comprobamos que la lista original no cambió."
- "El Flujo trae los datos en paralelo y la regla solo calcula: los efectos quedan afuera."

**Pregunta probable:** *¿Qué hace que esa función sea "pura"?* Su resultado depende solo de
sus parámetros y no produce efectos: no consulta la base, no lee la hora (la fecha "hoy" se la
pasa el Flujo), no guarda nada y no modifica la colección que recibe. Por eso, con la misma
entrada, siempre devuelve lo mismo.

## Concurrente (Carlos)

- **Módulo:** Deudas y pagos recurrentes. La tarea en segundo plano corre dentro del API desde que
  arranca; la concurrencia optimista protege `POST /api/deudas/{id}/pagos`, la edición
  (`PUT /api/deudas/{id}`) y desactivar/reactivar.
- **Problema que resuelve:** tres situaciones donde varias cosas pasan al mismo tiempo:
  1. Las suscripciones y mensualidades deben registrar su pago y pasar al mes siguiente **solas**
     cuando vencen, aunque nadie esté usando la aplicación.
  2. Al procesarlas, cada deuda es independiente: renovarlas una por una sería lento sin razón.
  3. Si dos pagos a la misma deuda llegan a la vez (dos pestañas, doble clic, la tarea automática
     y el usuario), los dos leerían el mismo saldo y uno borraría el descuento del otro.
  4. Si el usuario edita una deuda con el formulario abierto mientras llega un pago o el cargo
     automático, guardar pisaría ese cambio sin que lo vea.
- **Tecnología:** C# `async`/`await`; ASP.NET Core `BackgroundService` con `PeriodicTimer` y
  `TimeProvider`; `Task.WhenAll` con `SemaphoreSlim` (máximo 8 a la vez); EF Core
  `IDbContextFactory` (un `DbContext` por tarea); concurrencia optimista de PostgreSQL con la
  columna `xmin` (`IsRowVersion`), `DbUpdateConcurrencyException` y transacción explícita.
- **Archivo y método:**
  - `src/Norte.Servicios/GeneradorPagosRecurrentesTarea.cs` → `ExecuteAsync` y `EjecutarCicloAsync`
  - `src/Norte.Servicios/ProcesadorPagosRecurrentes.cs` → `GenerarPagosDelDiaAsync`
  - `src/Norte.DA/PagoRecurrenteDA.cs` → `RenovarAsync`
  - `src/Norte.DA/DeudaDA.cs` → `GuardarPagoAsync` y `GuardarCambiosAsync`
  - `src/Norte.Flujo/DeudaFlujo.cs` → `ValidarVersion` (la `Version` que la web vio al abrir el
    formulario viaja de ida y vuelta en `DeudaRespuestaDto` / `DeudaEdicionDto`)
- **Fragmentos:**

```csharp
// GeneradorPagosRecurrentesTarea.cs: tarea en segundo plano, un ciclo al arrancar y uno cada hora.
protected override async Task ExecuteAsync(CancellationToken detener)
{
    // .NET 10 ya ejecuta ExecuteAsync en segundo plano; se deja explícito, por claridad, que el
    // primer ciclo no retrasa el arranque del API.
    await Task.Yield();
    try
    {
        await EjecutarCicloAsync(detener);

        using var temporizador = new PeriodicTimer(Intervalo, _reloj);
        while (await temporizador.WaitForNextTickAsync(detener))
            await EjecutarCicloAsync(detener);
    }
    catch (OperationCanceledException) when (detener.IsCancellationRequested)
    {
        // El API se está apagando: se sale sin error.
    }
}
```

```csharp
// ProcesadorPagosRecurrentes.cs → GenerarPagosDelDiaAsync: las deudas se renuevan en paralelo.
var deudas = await _pagoRecurrenteDA.ListarPorRenovarAsync(hoy, cancelacion);

// El semáforo deja entrar como máximo MaximoEnParalelo renovaciones al mismo tiempo.
using var cupos = new SemaphoreSlim(MaximoEnParalelo);
var tareas = deudas.Select(async deudaId =>
{
    await cupos.WaitAsync(cancelacion);
    try
    {
        return await _pagoRecurrenteDA.RenovarAsync(deudaId, hoy, cancelacion);
    }
    finally
    {
        cupos.Release();
    }
});

// Todas las renovaciones salen a la vez y se espera a que terminen todas.
var pagosPorDeuda = await Task.WhenAll(tareas);
return pagosPorDeuda.Sum();
```

```csharp
// DeudaDA.cs → GuardarPagoAsync: dos pagos a la vez, solo uno gana.
try
{
    // Concurrencia optimista: el UPDATE lleva "WHERE xmin = <versión leída>". Si otra
    // solicitud pagó primero, el xmin ya cambió, no se actualiza ninguna fila y EF lanza
    // DbUpdateConcurrencyException. La transacción se revierte al salir sin Commit.
    await _contexto.SaveChangesAsync();
    await transaccion.CommitAsync();
}
catch (DbUpdateConcurrencyException)
{
    // Se traduce a una excepción del dominio: el filtro del API responde 409 (riesgo 6).
    throw new ConflictoException(
        "La deuda cambió mientras se registraba el pago (otro pago llegó al mismo tiempo). " +
        "Su pago no se registró: revise el saldo actual e intente de nuevo.");
}
```

```csharp
// DeudaFlujo.cs → ValidarVersion (primera capa): la versión que vio la web debe ser la actual.
private static void ValidarVersion(Deuda deuda, uint? versionVista)
{
    if (versionVista != deuda.Version)
        throw new ConflictoException(
            "La deuda cambió mientras tenía el formulario abierto (llegó un pago o el cargo " +
            "automático). Su cambio no se guardó: revise los datos actuales e intente de nuevo.");
}

// DeudaDA.cs → GuardarCambiosAsync (segunda capa): xmin, para lo que entre antes de guardar.
try
{
    await _contexto.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException)
{
    throw new ConflictoException(
        "La deuda cambió mientras se guardaba (llegó un pago o el cargo automático). " +
        "Su cambio no se guardó: revise los datos actuales e intente de nuevo.");
}
```

- **Por qué este paradigma y no otro:**
  - Los pagos recurrentes dependen del **paso del tiempo**, no de una acción del usuario: ni un
    controller (que solo responde a solicitudes) ni un evento de la web pueden dispararlos. Un
    `BackgroundService` corre en paralelo al API durante toda su vida, y `await` libera el hilo
    mientras espera al temporizador o a la base, así que no le quita capacidad al API.
  - Renovar deudas independientes es trabajo que **no depende entre sí**: con `Task.WhenAll` las
    consultas a PostgreSQL se esperan a la vez en lugar de una tras otra. Como un `DbContext` no
    admite dos operaciones simultáneas, cada tarea abre el suyo con `IDbContextFactory`; el
    semáforo limita cuántas van a la vez para no agotar las conexiones.
  - Para los pagos simultáneos se eligió concurrencia **optimista** y no bloqueos: los choques son
    raros, así que no se bloquea a nadie por adelantado; PostgreSQL detecta el choque con `xmin`
    y el segundo pago recibe 409 con un mensaje claro en vez de corromper el saldo.
  - La edición puede durar minutos (el usuario tiene el formulario abierto), así que no basta con
    `xmin` al guardar: la `Version` viaja a la web y vuelve, y el Flujo la compara antes de tocar
    la deuda. Bloquear la fila mientras el formulario está abierto sería peor: frenaría los pagos y
    el cargo automático.
- **Cómo se comprobó:**
  - `tests/.../Servicios/ProcesadorPagosRecurrentesPruebas.cs`: con un fake que no deja terminar
    ninguna renovación hasta que todas empezaron, prueba que van en paralelo y que nunca pasan de 8.
  - `tests/.../Api/DeudasConcurrenciaPruebas.cs`: pagos lanzados a la vez con `Task.WhenAll` al
    `DeudasController`; uno recibe 201 y los demás 409 (2 y 5 pagos).
  - `tests/.../Flujo/DeudaConcurrenciaPruebas.cs` →
    `EditarAsync_EdicionYPagoSimultaneos_UnoSeGuardaYElOtroTerminaEnConflicto`: edición y pago
    lanzados a la vez con `Task.WhenAll`; solo uno se guarda y el otro recibe 409. La edición con
    una `Version` vieja también da 409 (`DeudaFlujoPruebas`).
  - Contra PostgreSQL (con las columnas `CategoriaId` y `EsActiva` agregadas solo en la base local,
    porque la migración la genera Jurgen): un PUT con versión vieja da 409; la `version` que
    devuelve un PUT sirve para un segundo PUT sin recargar; en 5 rondas de edición y pago lanzados
    a la vez, 4 terminaron con un 409 y en todas el saldo cuadró con la suma de pagos. En el
    navegador, confirmar una edición después de un pago hecho desde otra pestaña mostró el aviso
    del 409 y recargó la lista sin guardar la edición.
  - Contra PostgreSQL en Docker: 10 pagos simultáneos de ₡10 a una deuda de ₡1000 → 2 respuestas
    201 y 8 respuestas 409, 2 pagos guardados y saldo ₡980 (nada perdido ni contado dos veces). Al
    arrancar el API, una suscripción vencida desde octubre generó sola sus 3 pagos automáticos, y un
    segundo arranque no duplicó nada.

**Para la defensa:**
- "La tarea de pagos recurrentes es un `BackgroundService`: corre junto al API desde que arranca y
  cada hora, con un `PeriodicTimer`, revisa qué deudas recurrentes vencieron y les registra el pago
  sola, sin que nadie haga una solicitud."
- "Cada deuda se renueva en su propia tarea y con su propio `DbContext`; `Task.WhenAll` espera a
  que terminen todas, y un semáforo deja pasar máximo ocho a la vez."
- "Si dos pagos a la misma deuda llegan juntos, PostgreSQL compara la versión de la fila (`xmin`):
  el primero se guarda y el segundo recibe 409, así el saldo nunca queda mal."
- "Al editar es igual, en dos capas: la web devuelve la `Version` que vio y, si ya no es la
  actual, el API responde 409; y si algo entra entre la lectura y el guardado, lo detecta `xmin`."
- "Lo probamos con pruebas que lanzan los pagos a la vez con `Task.WhenAll` y también contra la
  base real con diez pagos simultáneos."

**Otra pregunta probable:** *Si ya está `xmin`, ¿para qué comparar la `Version` en el Flujo?*
Porque `xmin` solo protege el instante entre leer y guardar dentro de la misma solicitud. Al
editar, la web leyó la deuda minutos antes; sin comparar la versión que vio, el PUT leería la
deuda nueva (con el pago ya descontado) y la guardaría con los datos viejos del formulario sin
que nadie lo notara.

**Pregunta probable:** *¿Por qué cada tarea crea su propio `DbContext` en vez de usar el del API?*
Porque un `DbContext` no es seguro para usarse desde dos tareas al mismo tiempo: EF Core lanza un
error si se hacen dos operaciones a la vez con el mismo. Además, el `BackgroundService` vive todo el
tiempo (es singleton) y el `DbContext` del API dura solo una solicitud; por eso la tarea crea un
scope nuevo en cada ciclo y `PagoRecurrenteDA` pide un contexto nuevo a `IDbContextFactory` por
cada deuda.

## Reactivo (Mauricio)

- **Módulo:** Presupuestos (web), como capa compartida: la página de Presupuestos, las
  alertas del Dashboard y el contador del menú están suscritos al mismo flujo. Los datos salen
  de `GET /api/presupuestos`.
- **Problema que resuelve:** cuando se registra un gasto o se define un límite, varias partes
  de la interfaz deben actualizarse (las barras de Presupuestos, las alertas del Dashboard, el
  contador del menú) sin recargar la página y sin que el módulo que registró el cambio tenga
  que conocer a cada una. Además: una ráfaga de cambios no debe disparar una petición por cada
  uno, un error del API no debe dejar la pantalla congelada y un usuario no debe ver datos de
  otro.
- **Tecnología:** JavaScript con **RxJS 7**: `Subject` como fuente, operadores `filter`,
  `debounceTime`, `merge`, `startWith`, `switchMap`, `catchError`, `shareReplay`, `map`,
  `scan` y `distinctUntilChanged`; el hook `useObservable` (React 19) conecta cada observable
  con un componente y cancela la suscripción al desmontarse.
- **Archivo y método:** `web/norte-web/src/reactivo/almacenFinanciero.js` →
  `presupuestosDelMes$` y `alertasPresupuesto$` (también `cambiosQueAfectanPresupuestos$`,
  `historialCambios$` y `cantidadAlertas$`). Frontera con el orientado a eventos:
  `web/norte-web/src/modulos/presupuestos/PresupuestosPagina.jsx` → `manejarEnvio`.
- **Fragmento:**

```js
export const presupuestosDelMes$ = merge(
  // debounceTime: una ráfaga de cambios (por ejemplo, 3 gastos seguidos) produce una sola recarga.
  cambiosQueAfectanPresupuestos$.pipe(debounceTime(300)),
  // merge: también recarga cuando alguien lo pide con recargarPresupuestos().
  recargas$,
).pipe(
  // startWith: emite al suscribirse, para hacer la carga inicial sin esperar un cambio.
  startWith(null),
  // switchMap: pide la lista al API; si llega otro cambio antes de que responda, descarta la vieja.
  switchMap(() =>
    from(listarPresupuestos()).pipe(
      map((presupuestos) => ({ presupuestos, error: null, cargando: false })),
      // catchError va DENTRO del switchMap: un error del API no mata el flujo, solo esta carga.
      catchError((error) => of({ presupuestos: [], error: error.message, cargando: false })),
    ),
  ),
  // shareReplay: todos los suscriptores comparten una sola petición y reciben el último valor.
  // refCount: true suelta la caché cuando nadie escucha (al cerrar sesión no queda la del otro usuario).
  shareReplay({ bufferSize: 1, refCount: true }),
)

// Reactivo (map): de la lista del API se derivan las alertas; el estado lo decidió el backend.
export const alertasPresupuesto$ = presupuestosDelMes$.pipe(
  map(({ presupuestos }) => presupuestos.filter((presupuesto) => presupuesto.estado !== ESTADOS_PRESUPUESTO.NORMAL)),
)
```

La frontera entre eventos y reactivo, en `PresupuestosPagina.jsx` → `manejarEnvio`:

```js
      await definirPresupuesto({ categoriaId, montoLimite: Number(montoLimite.trim()) })

      // Frontera eventos → reactivo: aquí termina el evento y empieza la propagación.
      // La página NO actualiza su lista a mano (no hay setPresupuestos): se entera por
      // presupuestosDelMes$, igual que cualquier otro suscriptor. Quien publica no sabe quién escucha.
      publicarCambio({ tipo: TIPOS_CAMBIO.PRESUPUESTO, accion: ACCIONES_CAMBIO.DEFINIDO, categoriaId })
```

- **Por qué este paradigma y no otro:** con solo eventos, el formulario que registra un gasto
  tendría que llamar a mano a cada pantalla afectada (Presupuestos, Dashboard, menú, y luego
  Metas): acoplamiento que crece con cada módulo. Con un flujo reactivo, el módulo publica una
  vez y cada interesado se suscribe; agregar un suscriptor nuevo no cambia a quien publica. Los
  operadores resuelven con una línea problemas de tiempo que a mano serían complicados: juntar
  ráfagas (`debounceTime`), descartar respuestas viejas (`switchMap`), no repetir peticiones
  (`shareReplay`) y sobrevivir a errores (`catchError`). La web sigue sin calcular dinero: el
  flujo solo decide **cuándo** volver a pedir los números al API; el porcentaje y el estado los
  calcula el backend (`Presupuesto.CalcularEstado`).

**Cómo se demostró (prueba manual en el navegador, 2026-12-01):** con gastos insertados en la
base y el atajo de desarrollo `__norte.publicarCambio(...)` (no existe en el build):
1. Un gasto publicado movió la barra de Alimentación de 65,33 % a 85,33 % sin recargar la página.
2. Tres cambios seguidos produjeron **una** sola petición al API (`debounceTime`).
3. Un ingreso llegó al historial (`scan`) pero hizo **cero** peticiones (`filter`).
4. Con el Dashboard abierto apareció sola la alerta de Salud y el contador del menú pasó de 3 a 4.
5. Al cerrar sesión y entrar con otra cuenta, no se vio la lista anterior (`refCount: true`).

**Para la defensa:**
- "El evento del usuario **inicia** la acción: `onSubmit` valida, llama al API y publica un
  cambio. El flujo reactivo **propaga** las consecuencias a quien esté suscrito."
- "La prueba de que son cosas distintas: la propia página que guarda no actualiza su lista; se
  entera por el mismo flujo que el Dashboard y el menú. Quien publica no sabe quién escucha."
- "`debounceTime` junta tres gastos seguidos en una sola recarga; `switchMap` descarta una
  respuesta vieja; `shareReplay` hace que todos compartan una sola petición."
- "La web no calcula dinero: el flujo solo decide cuándo volver a pedir; el estado lo decide la
  entidad `Presupuesto` en el backend."

**Pregunta probable:** *¿Esto no es lo mismo que un `useState` con `onClick`?* No. Un
`useState` con `onClick` es orientado a eventos y local: el componente que recibe el clic
cambia su propio estado. Aquí el cambio sale de un módulo y llega a otros que el emisor no
conoce (Dashboard, menú), pasa por transformaciones en el tiempo (`filter`, `debounceTime`,
`switchMap`) y cualquier componente nuevo puede suscribirse sin tocar a quien publica. Eso es
un flujo de datos observable, no un manejador de evento.


## Orientada a objetos — Jessica

### Módulo de Movimientos

**Archivo:** `src/Norte.Abstracciones/Modelo/Movimientos/Transaccion.cs`

La entidad Transaccion aplica encapsulamiento mediante propiedades con setters privados. Los métodos Crear y Editar permiten controlar la asignación de los datos y validar los montos, fechas, categorías y descripciones antes de modificar el estado del objeto.

### Módulo de Metas de ahorro

**Archivo:** `src/Norte.Abstracciones/Modelo/Metas/MetaAhorro.cs`

```csharp
public AporteMeta RegistrarAporte(decimal monto, DateOnly fecha)
{
    var aporte = AporteMeta.Crear(Id, monto, fecha);

    _aportes.Add(aporte);

    return aporte;
}
```

La entidad MetaAhorro administra su propia colección de aportes y define los comportamientos necesarios para calcular el ahorro acumulado, el porcentaje de avance y determinar si una meta está completada. Esto permite mantener las reglas de negocio dentro de la entidad y proteger sus datos de modificaciones directas.

## Orientada a eventos — Jessica

### Módulo de Movimientos

**Archivo:** `web/norte-web/src/modulos/movimientos/MovimientosPagina.jsx`

Se utilizan los eventos onClick, onChange y onSubmit para responder a las acciones del usuario, como registrar, editar, eliminar y filtrar movimientos.

### Módulo de Metas de ahorro

**Archivo:** `web/norte-web/src/modulos/metas/MetasPagina.jsx`

```jsx
<button
  className="accion metas__aportar"
  type="button"
  onClick={() => manejarAporte(meta)}
  disabled={guardando}
>
  + Aportar
</button>
```
El evento onClick ejecuta el manejador correspondiente para mostrar el formulario de aportes. Los eventos onChange permiten actualizar los datos ingresados y onSubmit ejecuta el proceso de registro.
Después de completar una operación correctamente, se publica un evento en el almacén financiero, permitiendo que los componentes suscritos reciban la notificación y actualicen su información.


## Plantilla por paradigma

### <Paradigma>

- **Módulo:**
- **Problema que resuelve:**
- **Tecnología:**
- **Archivo y método:** `ruta/al/Archivo.cs` → `NombreMetodo`
- **Fragmento:**

```csharp
// pegar aquí las líneas clave (10 a 20 como máximo)
```

- **Por qué este paradigma y no otro:**
