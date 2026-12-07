# Evidencia por paradigma

El enunciado pide, para cada paradigma: en qué módulo se aplica, qué problema resuelve,
qué tecnología usa, qué fragmento de código lo evidencia y por qué fue adecuado.
Si un paradigma no tiene evidencia clara, no cuenta. Cada responsable llena su sección
conforme avanza; esta tabla pasa casi tal cual al documento final.

| Paradigma | Responsable | Módulo | Evidencia en el código | Justificación |
|-----------|-------------|--------|------------------------|---------------|
| Orientado a objetos | Jessica | Movimientos, Metas | `Transaccion.cs` → `Crear` y `Editar`; `MetaAhorro.cs` → `Crear`, `Editar`, `RegistrarAporte`, `MontoAhorrado`, `PorcentajeAvance` y `EstaCompletada`; `AporteMeta.cs` → `Crear` | Encapsula los datos de los movimientos y de las metas, y centraliza sus validaciones en la propia entidad: así se mantiene su integridad y se garantiza la validez de los aportes |
| Funcional | Jurgen | Dashboard y reportes | `Norte.Reglas/ReglaResumenFinanciero.cs` → `CalcularTotales`, `CalcularGastoPorCategoria`, `CalcularTendencia` (`Where`, `GroupBy`, `Select`, `Aggregate`) | Los reportes son transformaciones de una colección de movimientos en resúmenes: con funciones puras salen siempre igual, no alteran los datos y se prueban sin base de datos |
| Concurrente | Carlos | Deudas y pagos recurrentes | | |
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
