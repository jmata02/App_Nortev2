# Bitácora de desarrollo

Registro de **cada sesión de trabajo** (de una persona o de Claude Code). Sirve para saber qué
se hizo, quién lo hizo, qué decisiones se tomaron y qué falta. También alimenta el Avance 2
("problemas encontrados" y "ajustes desde el primer avance") y la defensa.

- La entrada más reciente va **arriba**, justo debajo de la línea `<!-- ENTRADAS -->`.
- Una entrada por sesión. Si la sesión sigue el mismo día en el mismo módulo, se amplía la misma.
- Claude Code la actualiza antes de terminar y antes de cada commit (los hooks lo verifican).
- `CHANGELOG.md` es otra cosa: resume cada Pull Request.

## Formato

```markdown
### AAAA-MM-DD · <Integrante> · <Módulo> · `<rama>`

**Pedido:** qué se pidió en la sesión, en una o dos líneas.

**Hecho:**
- cambio concreto (archivo o componente y para qué sirve)

**Paradigma evidenciado:** cuál, en qué archivo y método (o "ninguno").

**Decisiones:** decisiones técnicas tomadas y por qué.

**Desvíos del documento:** diferencias con `docs/proyecto/PROPUESTA_AVANCE1.md` (o "ninguno").

**Problemas encontrados:** errores, bloqueos y cómo se resolvieron (o "ninguno").

**Pendiente:** lo que queda para la próxima sesión. Incluir "requiere migración" si aplica.
```

---

<!-- ENTRADAS -->

### 2026-12-07 · Jurgen (con Claude) · Verificación final de `dev` y menú en celulares angostos · `fix/menu-celular-angosto`

**Pedido:** con el PR #16 en `dev`, hacer la última verificación antes de que el grupo pruebe.

**Hecho:**
- `dev` (fd83022): sin marcas de conflicto ni caracteres rotos, `dotnet build` 0/0, migraciones al
  día, 364/364 pruebas, lint 0, build correcto. Las 6 páginas cargan sin errores, sin datos de
  ejemplo, sin "vos" y sin desbordarse; la consola no tiene errores.
- Encontrado: el menú en celular necesitaba 234 px; cabía en 375 px pero quedaba justo en 360 px
  (muy común en Android) y no cabía en 320 px. En `Layout.css`, para pantallas de 400 px o menos,
  se juntaron un poco los íconos y se redujo el margen lateral: ahora caben las seis secciones,
  el contador de alertas y "Salir" desde 320 px. Medido en 320, 335, 360, 375, 390 y 414 px.

**Paradigma evidenciado:** ninguno (presentación).

**Desvíos del documento:** ninguno.

**Problemas encontrados:** el de arriba, corregido.

**Pendiente:** merge de este PR; después el grupo prueba `dev`.

### 2026-12-07 · Jurgen (con Claude) · Revisión detalle por detalle de la web · `fix/detalles-finales`

**Pedido:** con el PR #15 en `dev`, verificar `dev` y revisar cada detalle de la página para que
no queden errores del tipo "₡1 000 que en realidad es ₡999,99".

**Hecho:**
- `dev` (9763692): `dotnet build` 0/0, migraciones al día, 364/364 pruebas, lint 0, build correcto.
- Revisión del código de la web (porcentajes, fechas, formatos) y prueba con una **cuenta nueva y
  vacía** creada desde "Crear cuenta" (después se borró), más todos los formularios enviados vacíos
  o con datos inválidos, y el menú en celular. Se encontró y corrigió:
  1. Dashboard: la variación contra el mes anterior salía con punto ("105.26 %"); ahora con el
     formato de Costa Rica ("105,26 %").
  2. Dashboard vacío: "Ingresos vs gastos" mostraba un eje "₡0k ₡0k ₡0k…"; ahora muestra un aviso
     si no hay ingresos ni gastos en el período. `formatearColonesCorto` muestra completo lo que
     está debajo de mil ("₡500", no "₡1k") y con un decimal arriba de mil.
  3. Crear cuenta: con el correo vacío decía "El correo no tiene un formato válido."; ahora dice
     "Escriba su correo.".
  4. Movimientos: un monto negativo decía "Ingresá un monto con máximo dos decimales."; ahora dice
     "Escriba un monto mayor que cero." y el de decimales tiene su propio mensaje.
  5. La app mezclaba "vos" y "usted". Se dejó todo en **usted**, que es lo que usan el backend,
     Deudas, Presupuestos y los errores de acceso: portada ("Su plata, bajo control…", "Registre
     gastos, controle deudas…"), Dashboard, Movimientos, Metas y un mensaje de `MetaAhorroDA`.
  6. Menú en celular (≤ 520 px): el nombre de la sección activa se cortaba y Metas y Categorías
     quedaban fuera de la pantalla; ahora la activa va solo con su ícono resaltado y caben las
     seis (el nombre sigue en `aria-label` y `title`).
- Revisado y sin problema: fechas (todas en hora local, no se corren de día), mensajes de páginas
  vacías en los 5 módulos, validaciones de Deudas y Presupuestos, ojito de la contraseña.

**Paradigma evidenciado:** ninguno nuevo (presentación y textos).

**Decisiones:** se tocaron textos de módulos de Jessica (Metas, Movimientos) para unificar el
tono de toda la app; no cambia ninguna lógica.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** los seis de arriba, ya corregidos.

**Pendiente:** merge de este PR; después, que el grupo pruebe `dev`.

### 2026-12-07 · Jurgen (con Claude) · Verificación de `dev` tras el PR #13 y formato de montos · `fix/formato-montos`

**Pedido:** con el PR #13 (arreglos finales) en `dev`, verificar que todo lo pedido quedó bien:
tarjetas de los CRUD que no se estiran, nada de datos de ejemplo y el ojito de la contraseña.

**Hecho:**
- Verificación de `dev` (ef7bee0): sin marcas de conflicto ni caracteres rotos, `dotnet build`
  0 avisos / 0 errores, migraciones al día, 364/364 pruebas, lint 0 y `npm run build` correcto.
- En el navegador, con el código de `dev`: el ojito muestra y oculta la contraseña (`text` ↔
  `password`); el Dashboard no tiene aviso ni datos de ejemplo y muestra metas y movimientos
  reales; Deudas con "Editar" abierto (vecinas de 244 px junto a una de 892 px, botones de 35 px) y
  Metas con el historial abierto no se estiran; las 6 páginas caben en celular y la consola no
  tiene errores.
- **Encontrado y corregido:** `formatearColones` quitaba los decimales, así que una meta de
  ₡999,99 se veía "₡1 000 / ₡1 000" en el Dashboard (parecía completa). Ahora muestra hasta dos
  decimales solo cuando el monto los tiene (₡1 000 se ve igual; ₡999,99 ya no se redondea).
  `CifraAnimada` muestra enteros en los pasos intermedios de la animación para que no parpadeen
  decimales; el valor final es el exacto del API.
- El anillo de Metas (`Anillo` en `Indicadores.jsx`) mostraba "99.99%" con punto; ahora usa el
  formato de Costa Rica ("99,99%").
- `CHANGELOG.md`: número del PR #13 en la entrada de arreglos finales.

**Paradigma evidenciado:** ninguno nuevo (presentación).

**Decisiones:** la web solo da formato a lo que manda el API; no calcula dinero.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** el formato de montos sin decimales (corregido arriba).

**Pendiente:** merge de este PR; después, documento final y presentación.

### 2026-12-07 · Jurgen (con Claude) · Arreglos finales de integración · `chore/arreglos-finales`

**Pedido:** con Movimientos (PR #10), Metas (PR #11) y Deudas (PR #9) ya en `dev`, validar `dev` y
hacer los arreglos pendientes para dejar el código listo para el Avance 2.

**Hecho:**
- Validación de `dev` después de los tres merges: sin marcas de conflicto ni caracteres rotos,
  `dotnet build` 0 avisos / 0 errores, `has-pending-model-changes` sin cambios, 282/282 pruebas,
  lint 0 y `npm run build` correcto.
- **Dashboard (mío):** "Progreso de metas" y "Últimos movimientos" ahora usan `listarMetas()` y
  `listarMovimientos()` dentro del mismo `Promise.all` de los reportes. Se muestran las 3 primeras
  metas en curso y los 5 movimientos más recientes; el monto ahorrado y el porcentaje vienen del
  backend. Como ya estaba suscrito a `cambiosFinancieros$`, se recarga solo cuando otro módulo
  publica un cambio. Probado en el navegador con una meta de prueba (₡33 333 de ₡100 000), que
  después se borró.
- Se eliminaron `AvisoVistaPrevia.jsx`, el estilo `.aviso-previa` y `dashboard/datosEjemplo.js`:
  ninguna pantalla usa ya datos de ejemplo.
- `ModuloMovimientos` registra `TimeProvider.System` con `TryAddSingleton`, igual que Reportes,
  Presupuestos y Deudas (antes dependía de que otro módulo lo hubiera registrado).
- Se quitaron los comentarios "VISTA PREVIA / TODO" que ya no eran ciertos en
  `MovimientosPagina.jsx` y `MetasPagina.jsx`.
- Nota que faltaba del PR #10: `FilaMovimiento.jsx` recibió la prop opcional `formato` (por defecto
  `formatearColones`), para que Movimientos muestre decimales; el Dashboard usa el formato por defecto.
- **Revisión contra la propuesta del Avance 1:** están los 5 módulos con API y pantalla, los tipos
  de deuda (tarjeta, préstamo, mensualidad, suscripción, otro) y sus estados (al día, pendiente,
  atrasado), las alertas de presupuesto, las 3 gráficas del Dashboard, `Usuario` con comportamiento,
  versiones fijadas (`global.json`, `.nvmrc`) y la instalación en el README.
- **Prueba de punta a punta contra el API y la web en Docker:** crear, filtrar y editar movimientos;
  monto negativo y categoría de otro tipo → 400; presupuesto al 90,91 % → `CercaDelLimite`; 5 pagos
  simultáneos a una deuda → 1 guardado (201) y 4 rechazados (409), saldo correcto; desactivar y
  reactivar; meta completada con un aporte; los 3 reportes 200; sin token → 401. En la web,
  registrar un gasto desde el formulario cambió el menú de "2 alertas" a "3 alertas" sin recargar
  (reactivo). Las 6 páginas cargan sin errores y ninguna se desborda en celular (375 px). Los
  datos de prueba se borraron después de la base local.
- **Tarjetas que se estiraban (Deudas, Metas, Presupuestos, Categorías):** la rejilla `.tarjetas`
  igualaba la altura de todas las tarjetas de una fila; al abrir "Editar" o un historial en una, las
  vecinas se estiraban, repartían el espacio entre sus filas y los botones se volvían óvalos
  gigantes. Se corrigió en `estilos/global.css` con `align-items: start` en `.tarjetas`,
  `align-content: start` en sus paneles y botones con alto natural. Revisado en el navegador en
  escritorio (1280 px), tableta (768 px) y celular: tarjetas vecinas de 244 px junto a una abierta
  de 873 px y todos los botones de 35 px. Datos de prueba borrados.
- **Botón para ver la contraseña (Autenticación, mío):** en `PantallaAcceso.jsx` el campo de
  contraseña tiene un ojito que cambia el `type` entre `password` y `text` (`esContrasenaVisible`),
  con `aria-label` y `aria-pressed` para lectores de pantalla. Sirve en "Iniciar sesión" y en
  "Crear cuenta". Íconos `ojo` y `ojoTachado` nuevos en `Icono.jsx`; estilos con tokens en
  `Acceso.css`. Probado en el navegador.
- Nota: el Dashboard con "datos de ejemplo" que se ve en `dev` ya está corregido en esta rama
  (ver arriba); llega a `dev` cuando se haga el merge de este PR. No queda ningún otro dato de
  ejemplo en la web (revisado con búsqueda en `web/norte-web/src`).
- `CHANGELOG.md`: números de PR en Movimientos (#10) y Metas (#11), entrada del PR #9 (Deudas) y de
  estos arreglos.
- Pruebas nuevas: `TransaccionFlujoPruebas.cs` y `MetaAhorroFlujoPruebas.cs` (82 casos, con los fakes
  `TransaccionDAFake` y `MetaAhorroDAFake`, sin BD): aislamiento por usuario, filtros por fecha,
  validación de montos (cero, negativos, más de dos decimales), categoría de otro tipo, 404 con id
  ajeno, aportes que se acumulan exactos en `decimal` y redondeo del porcentaje. Total: 364/364.

**Paradigma evidenciado:** reactivo (el Dashboard consume más datos con la misma suscripción) y
funcional (sin cambios).

**Decisiones:** el Dashboard filtra metas completadas y corta las listas (no calcula dinero).

**Desvíos del documento:** ninguno.

**Problemas encontrados:** las pruebas mostraron que una meta de ₡1000 con ₡999,99 ahorrados
  devolvía 100,00 % (redondeo al más cercano) sin estar completada. Con el visto bueno de Jurgen se
  corrigió `MetaAhorro.PorcentajeAvance` (módulo de Jessica): ahora corta hacia abajo con
  `MidpointRounding.ToZero`, así que da 99,99 %. Se ajustaron sus pruebas (66,666 → 66,66 y
  0,005 → 0,00) y se comprobó en vivo contra el API. 364/364.

**Pendiente:** verificación final de `dev` con `/verificar-integracion` después del merge, y
preparar el Avance 2 (`/preparar-entrega avance2`).

### 2026-12-07 · Jurgen (con Claude) · Integrar Metas, Movimientos y `dev` en Deudas; migración · `feature/modulo-deudas`

**Pedido:** dejar el PR de Deudas listo para merge después de los de Movimientos y Metas.

**Hecho:**
- Se trajo `feature/modulo-metas` (que ya incluye Movimientos y `dev`) a la rama de Deudas, para
  que el orden de merge sea Movimientos → Metas → Deudas sin volver a tener conflictos.
- Conflictos solo de documentación: en `docs/BITACORA.md` se conservaron todas las entradas; en
  `docs/EVIDENCIA_PARADIGMAS.md` la tabla quedó con una fila por paradigma (la de concurrente de
  Carlos, la de eventos de Jessica y la de reactivo de Mauricio) y se conservaron las secciones
  Concurrente y Reactivo.
- Migración `20261207171401_DeudasCategoriaYActivacion` (la genera Jurgen, riesgo 5): agrega a
  `deudas` la columna `CategoriaId` (opcional, índice y llave foránea a `categorias` con
  `Restrict`) y `EsActiva` (`true` por defecto, así las deudas que ya existían quedan activas).
- `DeudasPagina.jsx` ahora publica sus cambios con `TIPOS_CAMBIO.DEUDA` y `ACCIONES_CAMBIO`
  en vez de textos escritos a mano (`'deuda-creada'`, `'pago-deuda'`…). Para eso se agregaron a
  `ACCIONES_CAMBIO` en `almacenFinanciero.js` las acciones `PAGADO`, `DESACTIVADO` y `REACTIVADO`.
  Ningún suscriptor filtraba por los textos viejos, así que no cambia el comportamiento.

**Paradigma evidenciado:** reactivo (contrato común de `publicarCambio`) y concurrente (sin cambios).

**Decisiones:** orden de merge en GitHub: Movimientos, Metas y por último Deudas, los tres con base `dev`.

**Desvíos del documento:** ninguno nuevo. Las columnas nuevas de Deudas ya estaban registradas por Carlos.

**Problemas encontrados:** ninguno. Migración aplicada a la base local, `has-pending-model-changes`
sin cambios, 282/282 pruebas, lint 0 avisos, `npm run build` y `dotnet build` sin errores.

**Pendiente:** al hacer merge, cada integrante corre `docker compose run --rm migraciones database update ...`.

### 2026-12-04 · Carlos (con Claude) · Deudas y pagos recurrentes · `feature/modulo-deudas`

#### Segunda parte: categorías, edición, desactivación, historial y filtros

**Pedido:** categoría de gasto en cada deuda, editar deudas (`PUT /api/deudas/{id}`) con
concurrencia optimista, y desactivar/reactivar sin perder historial. Carlos aprobó el plan y el
cambio en `ReporteDA.ContarDeudasActivasAsync` (módulo de Jurgen) para excluir las inactivas.
Después: probar contra PostgreSQL sin generar la migración; historial de pagos por deuda y
filtros de la lista (plan aprobado); revisar que todo el API de Deudas funcione en la web; y
quitar el "Recargue" de los mensajes de 409.

**Hecho:**
- Categoría: `Deuda.CategoriaId` (`Guid?`, setter privado; `Deuda.Crear` la exige),
  `DeudaConfiguracion` con llave foránea nullable a `categorias` y `OnDelete(Restrict)`.
  `DeudaSolicitudDto.CategoriaId` obligatoria; `DeudaRespuestaDto` trae `CategoriaId` y
  `CategoriaNombre` (null = "Sin categoría"). `DeudaFlujo` recibe `ICategoriaDA` y rechaza con 400
  una categoría inexistente o de ingreso; al listar pone los nombres con una sola consulta al
  catálogo. Pruebas: `CategoriasPrueba` (fakes) y 7 casos nuevos en `DeudaPruebas` y
  `DeudaFlujoPruebas`.
- Edición: `Deuda.Editar(..., hoy)` valida igual que `Crear` (reglas comunes en `ValidarDatos`),
  rechaza un total menor que lo pagado en el período (`MontoTotal - MontoPendiente`) y que una
  recurrente quede vencida; recalcula el saldo como total nuevo − pagado y no toca el historial.
  `PUT /api/deudas/{id}` con `DeudaEdicionDto` (incluye `Version`); `DeudaRespuestaDto` ahora
  devuelve `Version`. Concurrencia optimista en dos capas: `DeudaFlujo.ValidarVersion` compara la
  versión que vio la web (409 si la deuda cambió con el formulario abierto) y
  `DeudaDA.GuardarCambiosAsync` guarda con `xmin` (409 si un pago o el cargo automático entra
  entre la lectura y el guardado). `ObtenerParaPagarAsync` pasa a llamarse
  `ObtenerParaModificarAsync`. Pruebas: 5 de la entidad, 5 del Flujo (versión distinta, deuda de
  otro usuario → 404, total menor que lo pagado, categoría de ingreso) y edición contra pago
  simultáneo con `Task.WhenAll` en `DeudaConcurrenciaPruebas` (`DeudaDASimultaneoFake` ganó
  `GuardarCambiosAsync`).
- Desactivar y reactivar: `Deuda.EsActiva` (setter privado) con `Desactivar()` y `Reactivar(hoy)`.
  Una inactiva no admite pagos ni edición (400, `ValidarQueEsteActiva`) y `RenovarHasta` no le
  genera cargos. `Reactivar` de una recurrente vencida avanza el vencimiento mes a mes hasta hoy o
  después **sin** llamar a `RegistrarPago` (no cobra los meses en pausa) y repone el saldo; una no
  recurrente queda como estaba. `POST /api/deudas/{id}/desactivar` y `/reactivar` con
  `VersionSolicitudDto` (409 si la versión no coincide); `GET /api/deudas?activas=false` lista las
  inactivas (por defecto, activas); `DeudaRespuestaDto.EsActiva`. `PagoRecurrenteDA` filtra
  `EsActiva` en `ListarPorRenovarAsync` y `RenovarAsync`. `DeudaConfiguracion`:
  `HasDefaultValue(true).HasSentinel(true)` para que EF sí envíe `false`.
- Con permiso de Carlos (módulo de Jurgen): `ReporteDA.ContarDeudasActivasAsync` excluye las
  inactivas (`&& d.EsActiva`). No tiene prueba unitaria porque `ReporteDA` solo se prueba contra la
  base.
- Pruebas: 10 de la entidad (incluye reactivar tras 4 meses sin pagos automáticos y vencimiento
  que cae hoy), 6 del Flujo (pago a inactiva, 409 por versión, otra persona → 404, filtro
  activas/inactivas) y `GenerarPagosDelDiaAsync_IgnoraLasDeudasInactivas` con el nuevo
  `PagoRecurrenteDAEnMemoriaFake`, que lista a propósito también las inactivas para demostrar que
  la entidad sola no les cobra. Total: 194 pruebas en verde.
- Web: `deudasApi.js` con `listarDeudas(activas)`, `actualizarDeuda`, `desactivarDeuda` y
  `reactivarDeuda` (envían `version`). `FormularioDeuda` sirve para crear y editar: selector de
  categoría con `listarCategorias('Gasto')`; al editar, `cambiosEntre` arma la lista "campo: antes →
  después" y solo el clic en Confirmar llama al API (sin cambios no se envía nada). Nuevo
  `Confirmacion.jsx` para editar, desactivar y reactivar (la de reactivar explica que no se cobran
  los meses en pausa y que, si el nuevo vencimiento es hoy, el cargo llega en menos de una hora).
  `DeudasPagina`: filtros Activas/Inactivas, categoría o "Sin categoría" en cada tarjeta, tarjeta
  inactiva con borde punteado y chip "Inactiva"; ante un error (409 incluido) cierra la acción,
  recarga y muestra el mensaje del API; `publicarCambio` tras editar, desactivar y reactivar.
  Lint (0 advertencias) y build en Docker sin errores.
- Revisión (`revisor`) y correcciones: `Deuda.Editar` rechaza (400) editar una recurrente con
  un vencimiento ya pasado que la tarea todavía no cobró, para no perder ese cargo (vencer hoy sí
  se permite); `EditarAsync` busca la deuda (404) antes de validar la categoría; el comentario de
  `CategoriaId` ya no dice que los pagos la "heredan" (se sabe por su deuda); la tarjeta inactiva
  atenúa solo la barra (el texto conserva el contraste AA); `Confirmacion` usa `useId`,
  `role="group"` y pone el foco en Cancelar; `cambiosEntre` compara la categoría por id; el error
  al cargar categorías ya no se borra al escribir; comentario de `IReporteDA.ContarDeudasActivasAsync`
  actualizado. 196 pruebas en verde; lint y build web sin errores.
- `docs/EVIDENCIA_PARADIGMAS.md` (Concurrente): edición con `Version` + `xmin` y su prueba con
  `Task.WhenAll`.
- Prueba contra PostgreSQL (Docker) sin generar migración (regla de riesgo 5, decidido con
  Carlos): se agregaron a mano, solo en la base local, `CategoriaId uuid NULL` con FK `RESTRICT` e
  índice y `EsActiva boolean NOT NULL DEFAULT true`, y se quitaron al terminar. Las 9 deudas que ya
  existían quedaron activas y sin categoría. Resultados (script con `urllib` + `psql`, todo OK):
  categoría de ingreso o ausente → 400; crear → 201 con `categoriaNombre`; editar → 200 y la
  `version` devuelta cambia (`RETURNING xmin`) y sirve para un segundo PUT sin recargar; versión
  vieja → 409; total menor que lo pagado → 400; total 2000 con 300 pagados → pendiente 1700 e
  historial intacto; deuda inexistente → 404; 5 rondas de edición y pago simultáneos: 4 con un 409
  y una donde el pago entró después de la edición, y en todas saldo = total − suma de pagos;
  desactivar con versión vieja → 409; desactivar → el Dashboard (`ReporteDA.ContarDeudasActivasAsync`)
  baja de 1 a 0 y vuelve a 1 al reactivar; pago y edición a una inactiva → 400; `?activas=false`
  la lista y la lista por defecto no; reactivar una no recurrente la deja igual; reactivar una
  recurrente vencida desde el 2026-08-26 la pasa al 2026-12-26 con saldo completo y **0** pagos;
  editar una recurrente con cargo pendiente → 400. Tarea en segundo plano (al reiniciar el API):
  la recurrente activa vencida el 2026-10-25 recibió 2 pagos automáticos y pasó al 2026-12-25; la
  inactiva con la misma fecha quedó sin pagos y sin cambios.
- Historial de pagos (pedido adicional, plan aprobado por Carlos): `GET /api/deudas/{id}/pagos`
  devuelve `PagoRespuestaDto(Id, Monto, Fecha, EsAutomatico)` del más reciente al más antiguo.
  `DeudaDA.ListarPagosAsync` confirma con `AsNoTracking` que la deuda es del usuario (si no,
  `null` → 404 en `DeudaFlujo.ListarPagosAsync`) y desempata por `Id` los pagos del mismo día
  porque `PagoDeuda` no guarda la hora (el orden es estable, no cronológico dentro del día).
  Funciona con deudas inactivas. Sin cambios al modelo. Pruebas: orden, lista vacía, deuda ajena
  → 404, pago automático contra manual e historial de una inactiva (201 en verde).
- Historial en la web: `listarPagos` en `deudasApi.js`; `HistorialPagos.jsx` con estados de
  cargando, error, "sin pagos" y la lista, con el origen escrito ("Automático" / "Manual").
  Botón "Ver historial" / "Ocultar historial" en cada tarjeta (también inactivas), con
  `aria-expanded` y `aria-controls`; los abiertos se guardan en un `Set` aparte de la acción
  abierta, y el componente se monta con `key={deuda.version}`, así que se recarga solo cuando un
  pago cambia la deuda.
- Filtros de la lista (solo web, sobre lo ya cargado): estado (el `estado` que calcula el API),
  categoría (las de gasto de `listarCategorias('Gasto')` más "Sin categoría") y tipo, combinables
  entre sí y con Activas/Inactivas (`cumpleFiltros` + `useMemo`). Manejadores
  `manejarCambioFiltroLista` (onChange) y `manejarClicLimpiar` (onClick) comentados como paradigma
  orientado a eventos. "Limpiar filtros" y mensaje "Ninguna deuda coincide con los filtros"
  distinto de "no tiene deudas". Los filtros viven en el estado de la página: no se pierden al
  recargar tras pagar, editar o desactivar. Rejilla `auto-fit` (una columna en celular), solo
  tokens. En la vista Inactivas el filtro de estado usa el estado del API aunque la tarjeta diga
  "Inactiva" (opción aprobada en el plan).
- Prueba del historial y los filtros contra PostgreSQL (otra vez con columnas temporales, quitadas
  al terminar) y en el navegador: historial en orden, pagos automáticos de la tarea marcados
  "Automático", deuda de otro usuario o inexistente → 404, sin token → 401, historial de una
  inactiva visible; con el historial abierto, un pago de ₡25 apareció solo en la lista; filtros
  tipo + "Sin categoría", edición con confirmación ("Categoría: Sin categoría → Suscripciones", foco
  en Cancelar) y los filtros se mantuvieron tras guardar; categoría sin coincidencias muestra
  "Ninguna deuda coincide…" y se mantuvo al pasar a Inactivas; vista de celular correcta. Al
  quitar y volver a poner las columnas, la recurrente "Gimnasio" volvió a quedar activa (DEFAULT
  true) y la tarea le registró 2 cargos: efecto de la prueba, no del código.
- Revisión (`revisor`) del historial y los filtros, aplicada: si falla `listarCategorias`, el
  filtro usa las categorías de las deudas cargadas en vez de quedar vacío en silencio;
  `HistorialPagos` sin `aria-live` en el contenedor, con un resumen corto `role="status"` ("3 pagos…")
  y el error aparte; al cambiar entre Activas/Inactivas se cierran los historiales;
  `aria-controls` solo cuando el historial está abierto; comentarios corregidos (`key={deuda.version}`
  recarga ante cualquier cambio de la deuda; el desempate del fake puede diferir del de
  PostgreSQL). 201 pruebas en verde; lint y build web sin errores.
- Revisión de cobertura API → web (`/implementar-modulo Deudas`): los 7 endpoints de
  `DeudasController` tienen su función en `deudasApi.js` y un componente que la usa (`listarDeudas`,
  `crearDeuda`, `actualizarDeuda`, `desactivarDeuda`, `reactivarDeuda`, `listarPagos`,
  `registrarPago`), y los 14 campos de `DeudaRespuestaDto`/`PagoRespuestaDto` se muestran o se
  usan. Prueba en el navegador (columnas temporales, quitadas al terminar) de lo que faltaba:
  crear con validaciones de la web (nombre, categoría) y con categoría visible en la tarjeta;
  409 al confirmar una edición después de un pago hecho desde otra pestaña (aviso del API, lista
  recargada con el saldo nuevo y la edición sin guardar); desactivar (desaparece de Activas, en
  Inactivas solo "Ver historial" y "Reactivar") y reactivar con sus textos de confirmación; pago
  mayor que el saldo → mensaje del API; fecha de pago futura → aviso de la web. Sin huecos: no se
  cambió código.
- Mensajes de 409 de Deudas (`DeudaDA.GuardarPagoAsync`, `DeudaDA.GuardarCambiosAsync`,
  `DeudaFlujo.ValidarVersion`): ya no piden "Recargue", porque la web recarga sola después del
  error; ahora dicen que el cambio no se guardó y que revise los datos actuales. El fragmento de
  `GuardarPagoAsync` en `docs/EVIDENCIA_PARADIGMAS.md` se actualizó igual. El mensaje genérico de
  `ExcepcionesFiltro` (compartido) no se tocó.
- `/evidencia-paradigma Concurrente`: en `docs/EVIDENCIA_PARADIGMAS.md`, la fila de la tabla
  suma `GuardarCambiosAsync` y `DeudaFlujo.ValidarVersion`; la sección agrega un cuarto fragmento
  (versión en el Flujo + `xmin` en el DA al editar), el porqué de las dos capas (la edición dura
  minutos; bloquear la fila frenaría pagos y cargos), los resultados contra PostgreSQL y el
  navegador, y una segunda pregunta probable ("¿para qué comparar la `Version` si ya está
  `xmin`?"). Los cuatro fragmentos se verificaron línea por línea contra el código actual.

**Paradigma evidenciado:**
- Orientado a objetos: `Deuda.Editar`, `Desactivar`, `Reactivar`, `ValidarQueEsteActiva` y
  `ValidarDatos` (`src/Norte.Abstracciones/Modelo/Deudas/Deuda.cs`), con setters privados.
- Concurrente: `DeudaFlujo.ValidarVersion` y `DeudaDA.GuardarCambiosAsync` (versión + `xmin` → 409);
  prueba `EditarAsync_EdicionYPagoSimultaneos_UnoSeGuardaYElOtroTerminaEnConflicto` con
  `Task.WhenAll`; filtro `EsActiva` en `PagoRecurrenteDA`. Registrado en
  `docs/EVIDENCIA_PARADIGMAS.md`.
- Orientado a eventos: `FormularioDeuda.manejarEnvio`/`manejarConfirmar`,
  `Confirmacion.manejarConfirmar`, `DeudasPagina.manejarClicAccion`, `manejarClicHistorial`,
  `manejarCambioFiltroLista` y `manejarClicLimpiar`.
- Reactivo: `publicarCambio` después de editar, desactivar y reactivar (lo escucha el Dashboard).

**Decisiones:** categoría solo de gasto y del catálogo existente; `GET ?activas` (activas por
defecto); concurrencia de la edición en dos capas (versión en el Flujo y `xmin` en el DA);
reactivar no cobra meses en pausa; una recurrente con cargo pendiente no se edita hasta que la
tarea la renueve (decisión ante el hallazgo del `revisor`); migración: probar con columnas
temporales en la base local en vez de generarla (regla de riesgo 5, elegido por Carlos); filtros
solo en la web sobre la lista cargada, y en Inactivas el filtro de estado usa el estado del API;
historial con desempate por `Id` en pagos del mismo día (sin hora en el modelo).

**Desvíos del documento:** categorías en deudas, edición, desactivación, historial de pagos y
filtros de la lista amplían la propuesta del Avance 1 (pedido de Carlos); se avisa al grupo.

**Problemas encontrados:** el `revisor` señaló que editar una recurrente con un cargo pendiente
perdía ese cargo (corregido: 400) y que la opacidad de la tarjeta inactiva bajaba el contraste
(corregido). Al quitar y volver a poner las columnas temporales, una recurrente inactiva quedó
activa por el `DEFAULT true` y la tarea le registró 2 cargos (efecto de la prueba, no del código).
`oxlint` marcó un `setState` dentro de un `useEffect` en `DeudasPagina` (se movió al manejador).

**Pendiente:** **requiere migración** (Jurgen): columna `CategoriaId uuid NULL` en `deudas` con
llave foránea a `categorias` (`ON DELETE RESTRICT`) y columna `EsActiva boolean NOT NULL
DEFAULT true` (que `AddColumn` lleve `defaultValue: true`). Hasta entonces fallan
`/api/deudas`, el Dashboard (`ContarDeudasActivasAsync`) y el ciclo de pagos recurrentes: **no
hacer merge a `dev` sin la migración**. Ya se probó contra PostgreSQL con columnas temporales
y en el navegador (ver Hecho); cuando exista la migración, repetir una prueba corta. Datos de
prueba en la base local: usuarios `prueba.edicion.*` y `prueba.historial.*@norte.test`. Entrada
en `CHANGELOG.md` al cerrar el PR. Pendiente con el grupo: "hoy" UTC en el API y local en la web (ahora afecta también editar y el texto de
reactivar); la categoría todavía no llega a Presupuestos ni a los reportes.

#### Primera parte: pagos recurrentes, prueba del 409 y web

**Pedido:** `GeneradorPagosRecurrentesTarea` (`BackgroundService` + `PeriodicTimer`) y
`ProcesadorPagosRecurrentes` en `Norte.Servicios`, según su README. Después: prueba con
`Task.WhenAll` que mande pagos simultáneos y verifique el 409 (idea de
`AutenticacionConcurrenciaPruebas`). Por último, en la web: página de deudas con datos del API y
formulario de pago (Carlos aprobó incluir también el formulario de nueva deuda). Al cierre:
documentar la evidencia del paradigma concurrente.

**Hecho:**
- `Deuda.RenovarHasta(hoy)`: para deudas recurrentes, por cada vencimiento ya llegado registra un
  pago automático (`EsAutomatico = true`, fecha = vencimiento) por el saldo restante, mueve el
  vencimiento un mes y repone el saldo. No genera pago si ya se pagó a mano; repetirlo el mismo día
  no duplica.
- `IPagoRecurrenteDA` / `Norte.DA/PagoRecurrenteDA.cs`: `ListarPorRenovarAsync(hoy)` y
  `RenovarAsync(id, hoy)`, cada uno con su propio contexto de `IDbContextFactory`; guarda pagos y
  deuda en un solo `SaveChanges` con `xmin`; si el usuario paga en ese instante devuelve 0 y el
  siguiente ciclo reintenta.
- `Norte.Servicios/ProcesadorPagosRecurrentes.cs`: renueva las deudas en paralelo con
  `Task.WhenAll`, con un `SemaphoreSlim` de `MaximoEnParalelo = 8`, y devuelve los pagos generados.
- `Norte.Servicios/GeneradorPagosRecurrentesTarea.cs`: `BackgroundService` con un ciclo al arrancar
  y luego `PeriodicTimer` cada hora; cada ciclo crea su scope, toma "hoy" de `TimeProvider` (UTC),
  registra en el log y atrapa errores para no detener la tarea.
- Registro en `ModuloDeudas.cs` (`AddHostedService`); las pruebas ahora referencian `Norte.Servicios`.
- Pruebas de la tarea (14): 8 de `RenovarHasta` (no recurrente, antes del vencimiento, el día
  del vencimiento, pago parcial, ya pagada, tres períodos atrasados, dos veces el mismo día, fin de
  mes), 5 del procesador con `PagoRecurrenteDAParaleloFake` (suma, sin deudas, paralelismo real,
  tope de 8, cancelación) y 1 de la tarea (hoy en UTC con la noche de Costa Rica, un scope por ciclo,
  un error no la detiene).
- `DeudaFlujo.CrearAsync`: rechaza (400) una deuda recurrente con vencimiento anterior a hoy, para
  que la tarea no genere un pago por cada mes atrasado; vencer hoy se permite. 3 pruebas nuevas
  (recurrente vencida, recurrente que vence hoy, no recurrente vencida se guarda como atrasada);
  156 en total, en verde.
- Ajustes de la revisión: `src/Norte.Servicios/README.md` actualizado (ciclo al arrancar y cada
  hora, procesador en paralelo) y comentario de la clase `Deuda` que ahora menciona `RenovarHasta`.
- `tests/.../Api/DeudasConcurrenciaPruebas.cs`: los pagos simultáneos llegan al `DeudasController`
  real (con `DeudaFlujo` y `DeudaDASimultaneoFake`) con `Task.WhenAll`, y cada excepción pasa por
  `ExcepcionesFiltro`, así que se comprueba el código HTTP: 2 pagos → un 201 y un 409; 5 pagos → un
  201 y cuatro 409; y `DbUpdateConcurrencyException` sin traducir también da 409. La prueba de
  `Flujo/DeudaConcurrenciaPruebas` solo llegaba hasta la `ConflictoException`. Nuevo
  `Fakes/UsuarioActualFake`; el proyecto de pruebas ahora referencia `Norte.Api`. 159 pruebas en
  total, en verde.
- Web (`web/norte-web/src`):
  - `api/deudasApi.js`: `listarDeudas`, `crearDeuda` y `registrarPago`, todo por `clienteHttp.js`.
  - `modulos/deudas/DeudasPagina.jsx`: se quitaron `DEUDAS_EJEMPLO` y el aviso de vista previa;
    carga con `useEffect` (con recarga por `version`), estado vacío y mensaje de error. Cada tarjeta
    muestra estado, tipo, "recurrente", barra de porcentaje pagado, saldo de total y vencimiento.
    Tras un pago reemplaza la tarjeta con la deuda que devuelve el API (la web no calcula el saldo)
    y llama a `publicarCambio`; si el pago falla (400 o 409) recarga la lista.
  - `FormularioPago.jsx` y `FormularioDeuda.jsx`: manejadores `onChange`, `onSubmit` y `onClick`
    con aviso temprano (monto con hasta dos decimales, fecha del pago no futura, recurrente no
    vencida); el mensaje final lo da el API.
  - `fechas.js` (fechas `AAAA-MM-DD` armadas en hora local para que no cambien de día),
    `tiposDeuda.js` (nombres de `TipoDeuda`) y `Deudas.css` (solo variables de `tokens.css`).
  - Ajustes de la revisión: `validaciones.js` (`esMontoValido`, antes duplicado); recarga de la lista
    también tras un pago exitoso, para que una recarga vieja no pise el saldo nuevo; el formulario
    de pago solo se muestra si la deuda tiene saldo; respaldo para un estado desconocido; texto
    "Cargando deudas…" con `aria-busy`; `aria-invalid` del monto solo para errores del monto y
    `aria-describedby` hacia el mensaje en el formulario de nueva deuda; aviso en la web de fecha
    de pago futura (antes solo el `max` del campo); `aria-invalid` y ayuda enlazada en el campo
    fecha; clases genéricas renombradas a `deudas__casilla` y `deudas__acciones` para no chocar
    con otros módulos.
  - `npm run lint` y `npm run build` sin errores ni advertencias (en Docker).
  - Prueba en el navegador con un usuario de prueba local: estado vacío; recurrente con
    vencimiento pasado → aviso; "Streaming" recurrente (Pendiente) y "Prestamo del carro" vencido
    (Atrasado) creados; pago de 60000 sobre saldo de 50000 → mensaje del API; pago de 20000 →
    "₡30 000 de ₡50 000" y barra al 40 %; vista móvil (375 px) correcta.
- `docs/EVIDENCIA_PARADIGMAS.md`: fila y sección "Concurrente (Carlos)" con los cinco puntos del
  enunciado (módulo, problema, tecnología, archivo y método, por qué), tres fragmentos copiados del
  código (`GeneradorPagosRecurrentesTarea.ExecuteAsync`, `ProcesadorPagosRecurrentes.
  GenerarPagosDelDiaAsync` y `DeudaDA.GuardarPagoAsync`; verificados línea por línea contra el
  código actual), cómo se comprobó, frases para la defensa y una pregunta probable con respuesta.
- Verificación en Docker (`docker compose restart api`): suscripción vencida desde el 04/10 → 3
  pagos automáticos (04/10, 04/11, 04/12) y vencimiento 04/01/2027; mensualidad con pago manual de
  3000 que vence hoy → pago automático de 15500; préstamo no recurrente vencido sin tocar
  (Atrasado); segundo arranque → 0 pagos (idempotente).

**Paradigma evidenciado:** concurrente: `GeneradorPagosRecurrentesTarea.ExecuteAsync`
(`BackgroundService` + `PeriodicTimer`), `ProcesadorPagosRecurrentes.GenerarPagosDelDiaAsync`
(`Task.WhenAll` + `SemaphoreSlim`) y `PagoRecurrenteDA` (`IDbContextFactory`, un contexto por tarea,
`xmin`). Orientado a objetos: `Deuda.RenovarHasta`. Orientado a eventos (web):
`FormularioPago.manejarEnvio`/`manejarCambio`, `FormularioDeuda.manejarEnvio`/`manejarCambio` y
`DeudasPagina.manejarClicPagar`. Reactivo (conexión): `DeudasPagina.manejarPagoRegistrado` publica
en `cambiosFinancieros$`. Ojo (señalado por el `revisor`): el único suscriptor hoy es el Dashboard,
que es otra ruta y no está montado a la vez; el `Subject` no guarda el cambio, así que por ahora
nadie lo recibe mientras se está en Deudas (el Dashboard se actualiza al volver porque recarga al
montarse). Para que tenga efecto visible hace falta un suscriptor siempre montado; es de la capa
reactiva (Mauricio) y se debe acordar con él.

**Decisiones:** acordadas con Carlos: al vencer una deuda recurrente se registra un pago automático y
se abre el período siguiente (como un cargo domiciliado); el temporizador corre cada hora más un
ciclo al arrancar, porque el ciclo es idempotente y así detecta el cambio de día en menos de una
hora. "Hoy" es UTC (regla del proyecto): en Costa Rica el cargo aparece desde las 6 p. m. del día
anterior. `PagoRecurrenteDA` no filtra por usuario porque lo ejecuta el sistema, no una solicitud.
Un vencimiento a fin de mes se ajusta con `AddMonths` (31/01 → 28/02 y luego 28/03).
Consecuencia a explicar en la defensa (señalada por el `revisor`): una deuda recurrente nunca llega
a "Atrasado", porque se paga sola al vencer; los tres estados aplican completos a las no
recurrentes, y en las recurrentes "Pendiente" avisa del próximo cargo. Una recurrente creada hoy
con vencimiento de hoy recibe su pago automático en menos de una hora. Carlos decidió rechazar las
recurrentes que se registran ya vencidas (la validación va en el Flujo porque es quien conoce "hoy").

**Desvíos del documento:** ninguno. El pago automático es solo un registro en Norte, no un pago real
(la integración con bancos sigue fuera de alcance). El formulario de nueva deuda en la web, que no
estaba en el pedido, está dentro de la propuesta ("Registrar tarjetas, préstamos…").

**Problemas encontrados:** en el script de verificación, un nombre con tilde enviado por `curl` desde
Git Bash llegó con otra codificación y el API respondió 400; se repitió sin tilde. No es un problema
del API. En `/verificar-integracion` (listo con observaciones) salió que los commits de la rama
tenían como autor "Zick": se configuró `user.name` = "Carlos Huete Carballo" en el repositorio y
se reescribió el autor de los commits locales (aún sin push) con `git rebase --exec "git commit
--amend --no-edit --reset-author"`.
**Autoría de los primeros commits:** los dos primeros commits del repositorio, `f04105f` ("first
commit") y `3afa739` ("Correccion del header del README"), tienen como autor "Zick". Carlos
confirma que "Zick" es su usuario: esos commits son de Carlos Huete Carballo. No se reescriben
porque ya están en `dev` y `main`.

**Pendiente:** decidir con el grupo qué es "hoy" para el usuario: el API usa la fecha UTC y la web
la local, así que en Costa Rica después de las 6 p. m. una recurrente que vence "hoy" pasa la
validación de la web y el API la rechaza, y lo que vence hoy puede verse "Atrasado" unas horas
antes (señalado por el `revisor`); acordar con Mauricio un suscriptor reactivo siempre montado;
mostrar en la web qué pagos fueron automáticos (el DTO aún no trae el historial de
pagos); push de `feature/modulo-deudas` y PR hacia `dev` (revisar que la base sea `dev`);
entrada en `CHANGELOG.md` al cerrar el PR. No requiere migración.

### 2026-12-03 · Carlos (con Claude) · Deudas y pagos recurrentes · `feature/modulo-deudas`

**Pedido:** darle comportamiento a `Deuda`: `RegistrarPago(monto)` y `CalcularEstado(hoy)` que
devuelva `AlDia`, `Pendiente` o `Atrasado`. Después: `IDeudaDA`, `DeudaFlujo` y
`DeudasController` (crear, listar con estado, registrar pago en una sola transacción). Por
último: concurrencia optimista, que dos pagos simultáneos a la misma deuda den 409.

**Hecho:**
- `Modelo/Deudas/Deuda.cs`: setters privados, fábrica `Deuda.Crear(...)` (usuario, nombre, tipo
  válido, monto total > 0 con máximo dos decimales; el saldo empieza igual al total).
  `RegistrarPago(monto, fecha, esAutomatico = false)` valida el monto, rechaza pagos mayores que
  el saldo o sobre una deuda ya pagada, descuenta `MontoPendiente` y agrega el `PagoDeuda` al
  historial. `CalcularEstado(hoy)` con la constante `DiasDeAviso = 7`. `Pagos` se expone como
  `IReadOnlyCollection` sobre la lista privada `_pagos`.
- `Modelo/Deudas/PagoDeuda.cs`: setters privados y fábrica `internal`, para que un pago solo
  nazca desde `Deuda.RegistrarPago`.
- `Norte.DA/Configuraciones/DeudaConfiguracion.cs`: la navegación `Pagos` usa acceso por campo.
- `tests/.../Modelo/DeudaPruebas.cs`: 23 pruebas (112 en total, en verde): creación inválida,
  pago parcial, céntimos (0.10 + 0.20), pago exacto, sobrepago sin efectos, pago sobre deuda
  pagada, y estados en los límites (faltan 8 y 7 días, vence hoy, día siguiente, cambio de año,
  pagada y vencida, pago parcial vencido).
- `Deuda.PorcentajePagado()`: avance de 0 a 100 con dos decimales (AwayFromZero).
- DTOs en `Modelo/Deudas/`: `DeudaSolicitudDto` y `PagoSolicitudDto` (DataAnnotations) y
  `DeudaRespuestaDto` (con `Estado` y `PorcentajePagado` ya calculados).
- `IDeudaDA` / `Norte.DA/DeudaDA.cs`: `ListarAsync` (AsNoTracking, por usuario, ordenado por
  vencimiento), `ObtenerParaPagarAsync` (con seguimiento, para que EF compare el `xmin`),
  `AgregarAsync` y `GuardarPagoAsync`, que abre una transacción explícita, agrega el pago
  explícitamente y guarda el pago y el saldo juntos.
- `IDeudaFlujo` / `Norte.Flujo/DeudaFlujo.cs`: valida montos con `IReglaMontoPositivo`, toma
  "hoy" de `TimeProvider` en UTC, usa hoy si el pago no trae fecha y rechaza fechas futuras.
- `IDeudasController` / `DeudasController` (`[Authorize]`): `POST /api/deudas` (201),
  `GET /api/deudas` (200), `POST /api/deudas/{id}/pagos` (201 con la deuda actualizada; 400,
  404 o 409). Registro en `ModuloDeudas.cs`.
- Pruebas: `Fakes/DeudaDAFake`, `Flujo/DeudaFlujoPruebas` (crear, listar filtrado y ordenado con
  estados, pago parcial y total, fecha pasada, futura y por omisión, deuda de otro usuario o
  inexistente, sobrepago, montos inválidos, "hoy" en UTC con la noche de Costa Rica) y casos de
  `PorcentajePagado`. 136 pruebas en total, en verde.
- `DeudaDA.GuardarPagoAsync`: captura `DbUpdateConcurrencyException` y lanza `ConflictoException`
  con un mensaje propio del módulo (patrón análogo al de `UsuarioDA`, que traduce el correo
  repetido; aquí la excepción es la de concurrencia, no la de clave única).
- `Fakes/DeudaDASimultaneoFake` y `Flujo/DeudaConcurrenciaPruebas`: los pagos se lanzan juntos con
  `Task.WhenAll`; el fake entrega una copia por lectura, espera a que todas lean y simula el
  `WHERE xmin`. Casos: 2 pagos (uno se guarda, el otro 409), 5 pagos (solo uno se guarda) y
  reintento tras el conflicto (se guarda). 139 pruebas en total, en verde.
- Verificación manual contra PostgreSQL (Docker, `docker compose restart api`): usuario y deuda de
  prueba de 1000; 10 pagos simultáneos de 10 con `curl` → 2 respuestas 201 y 8 respuestas 409;
  en la base quedaron 2 filas en `pagos_deuda` (suma 20) y `MontoPendiente` = 980. Ningún pago se
  perdió ni se descontó dos veces.
- Las dos pruebas se complementan: el fake demuestra cómo responde `DeudaFlujo` ante un conflicto
  (no recorre el `catch` real, porque las pruebas no usan BD); la prueba manual demuestra que el
  `xmin` de PostgreSQL y el `catch` de `DeudaDA` producen el 409.

**Paradigma evidenciado:** orientado a objetos, en `Deuda.RegistrarPago` y
`Deuda.CalcularEstado` (encapsulamiento: el saldo solo cambia por un método que protege sus
reglas). Concurrente en `DeudaDA.GuardarPagoAsync`: E/S async, transacción explícita y
concurrencia optimista por `xmin` (un segundo pago simultáneo recibe 409), demostrada con
`Task.WhenAll` en `DeudaConcurrenciaPruebas` y con la prueba manual contra PostgreSQL.

**Decisiones:** regla del estado acordada con Carlos: sin saldo → al día; con saldo y
`hoy > vencimiento` → atrasado; vence en 7 días o menos (incluye el día del vencimiento) →
pendiente; más lejos → al día. `CalcularEstado` recibe `hoy` en lugar de leer el reloj para
poder probarlo. Un monto con más de dos decimales se rechaza en vez de redondearlo (riesgo 3).
Contrato del API acordado con Carlos (riesgo 8). Un pago con fecha futura responde 400 (decisión
de Carlos). El pago responde 201 con la deuda actualizada para que la web no recalcule nada.

**Desvíos del documento:** `RegistrarPago` recibe también la fecha del pago (y si es automático),
porque `PagoDeuda` la necesita; aprobado por Carlos. No cambia el alcance.

**Problemas encontrados:** no se pudo correr `dotnet ef migrations has-pending-model-changes`
porque falta `ConnectionStrings:Norte` en user-secrets. Los cambios no tocan columnas.

El API sí se probó contra PostgreSQL usando el entorno de Docker (`docker-compose.yml`), que
pasa la cadena de conexión por variables de entorno.

**Pendiente:** `GeneradorPagosRecurrentesTarea` y
`ProcesadorPagosRecurrentes`; página web con `deudasApi.js`. No requiere migración (`xmin` ya
está en la migración `Inicial` y en el snapshot).
- Opcional, a acordar con el grupo: constructor `ConflictoException(string, Exception)` en
  `ExcepcionDominio.cs` para no perder la `DbUpdateConcurrencyException` original en la traza.
- Hallazgo del `revisor` para Jurgen: la línea `_contexto.PagosDeuda.Add(pago)` de
  `DeudaDA.GuardarPagoAsync` es la que evita un 409 falso en cada pago. Para no depender de ella,
  conviene `Property(p => p.Id).ValueGeneratedNever()` en `PagoDeudaConfiguracion`; eso cambia el
  snapshot, así que requiere migración y queda a decisión de Jurgen.

### 2026-12-07 · Jurgen (con Claude) · Integrar Movimientos y `dev` en Metas · `feature/modulo-metas`

**Pedido:** GitHub no dejaba hacer merge del PR de Metas por conflictos con `dev` y con Movimientos.

**Hecho:**
- Se trajo `feature/modulo-movimientos` (que ya incluye `dev`) a la rama de Metas, porque Metas se
  creó a partir de Movimientos y el PR de Metas debe entrar después del de Movimientos.
- Conflictos solo de documentación: `CHANGELOG.md` y `docs/BITACORA.md` (se conservaron todas las
  entradas) y `docs/EVIDENCIA_PARADIGMAS.md` (las filas de orientado a objetos y de eventos se
  unieron en una sola fila por paradigma con la evidencia de Movimientos y de Metas).
- `AporteMeta.cs` estaba guardado en Latin-1 y el mensaje mostraba "m�ximo": se guardó en UTF-8.

**Paradigma evidenciado:** ninguno nuevo (integración).

**Decisiones:** orden de merge en GitHub: primero Movimientos, después Metas, ambos con base `dev`.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** ninguno de código; compilación, pruebas, lint y build verificados.

**Pendiente:** pruebas de `MetaAhorroFlujo` (las hace Jurgen en el paso de arreglos finales).

### 2026-12-04 · Jessica Marín Céspedes · Metas de ahorro · `feature/modulo-metas`

**Pedido:** implementar la interfaz web del módulo de Metas de ahorro y su integración con la API.

**Hecho:**
- Implementación del registro, edición y eliminación de metas de ahorro.
- Incorporación del formulario para registrar aportes.
- Visualización del monto ahorrado, monto objetivo y porcentaje de avance.
- Identificación de metas completadas.
- Incorporación del historial de aportes.
- Integración con el almacén reactivo para notificar y recibir cambios financieros.
- Adaptación de la interfaz al diseño Norte tornasol.
- Verificación funcional y compilación del frontend.

**Paradigma evidenciado:** programación orientada a eventos mediante los manejadores onClick, onChange y onSubmit de MetasPagina.jsx.

**Decisiones:** reutilizar los componentes y estilos existentes, mantener los cálculos en el backend y presentar el historial de aportes dentro de cada tarjeta.

**Desvíos del documento:** ninguno identificado.

**Problemas encontrados:** ninguno documentado.

**Pendiente:** revisión e integración del módulo mediante Pull Request.

### 2026-12-04 · Jessica Marín Céspedes · Metas de ahorro · `feature/modulo-metas`

**Pedido:** desarrollar el backend del módulo de Metas de ahorro.

**Hecho:**
- Encapsulamiento de las entidades MetaAhorro y AporteMeta.
- Implementación de los métodos para registrar aportes, calcular el monto ahorrado, el porcentaje de avance y determinar si una meta está completada.
- Creación de DTOs e interfaces.
- Implementación del acceso a datos, flujo de negocio y controlador de Metas.
- Validación de montos y protección contra modificaciones simultáneas mediante concurrencia optimista.
- Ajuste del conteo de metas en curso para el Dashboard.
- Incorporación de 15 casos de prueba para MetaAhorro.

**Paradigma evidenciado:** programación orientada a objetos en MetaAhorro.cs y AporteMeta.cs mediante encapsulamiento, métodos de comportamiento y validaciones.

**Decisiones:** reutilizar la arquitectura existente y realizar los cálculos financieros en el backend. Se permite superar el monto objetivo y se considera completada una meta cuando alcanza o supera dicho monto. Se utilizó Claude como apoyo durante la revisión del codigo.

**Desvíos del documento:** ninguno identificado.

**Problemas encontrados:** ninguno documentado.

**Pendiente:** implementar la interfaz web, comprobar el registro de aportes en PostgreSQL y verificar la integración con el almacén reactivo.

### 2026-12-07 · Jurgen (con Claude) · Integrar `dev` en Movimientos · `feature/modulo-movimientos`

**Pedido:** GitHub no dejaba hacer merge del PR de Movimientos por conflictos.

**Hecho:** se trajo `dev` (PR #8 Presupuestos y PR #12 changelog) a la rama de Jessica. Los
conflictos eran solo de documentación (`CHANGELOG.md` y `docs/BITACORA.md`: las dos ramas
agregaban su entrada arriba); se conservaron todas las entradas. Sin conflictos de código.

**Paradigma evidenciado:** ninguno (integración).

**Decisiones:** Jurgen resolvió los conflictos en la rama de Jessica para no atrasar la entrega.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** ninguno más allá de los conflictos de documentación.

**Pendiente:** pruebas de `TransaccionFlujo` (las hace Jurgen en el paso de arreglos finales).

### 2026-12-04 · Jessica Marín Céspedes · Movimientos · `feature/modulo-movimientos`

**Pedido:** implementar la interfaz del módulo de Movimientos y conectarla con la API.

**Hecho:**
- Creación del servicio de comunicación con la API de Movimientos.
- Implementación del formulario para registrar y editar ingresos y gastos.
- Implementación de la eliminación de movimientos con confirmación.
- Incorporación de filtros por tipo, categoría y rango de fechas.
- Validaciones de los campos del formulario y manejo de mensajes de confirmación y error.
- Integración con el almacén reactivo para publicar los cambios realizados en los movimientos.
- Adaptación de la interfaz al diseño existente de Norte.
- Verificación del registro y edición de movimientos desde la aplicación.
- Ejecución de lint sin errores ni advertencias y compilación de producción exitosa.
- Actualización del CHANGELOG y de la tabla de evidencia de los paradigmas orientado a objetos y orientado a eventos.

**Paradigma evidenciado:** programación orientada a eventos en MovimientosPagina.jsx mediante los manejadores onClick, onChange y onSubmit, que permiten responder a las acciones del usuario.

**Decisiones:** reutilizar los componentes, estilos, cliente HTTP y almacén reactivo existentes. Se utilizó ChatGPT como apoyo durante la implementación y revisión del código.

**Desvíos del documento:** ninguno identificado.

**Problemas encontrados:** advertencia de Vite por el tamaño del archivo JavaScript generado, sin afectar la compilación.

**Pendiente:** completar las verificaciones funcionales restantes y realizar la integración con dev mediante Pull Request.


### 2026-12-04 · Jessica Marín Céspedes · Movimientos · `feature/modulo-movimientos`

**Pedido:** desarrollar el backend del módulo de Movimientos, siguiendo la arquitectura y las reglas establecidas por el equipo.

**Hecho:**
- Configuración del entorno local con Docker y actualización de la rama con los cambios de dev.
- Encapsulamiento de la entidad Transaccion mediante los métodos Crear y Editar.
- Creación de DTOs e interfaces para el módulo.
- Implementación de TransaccionDA y TransaccionFlujo para registrar, consultar, editar y eliminar movimientos.
- Validación de montos, fechas y tipos de categoría.
- Creación de MovimientosController y registro de dependencias en ModuloMovimientos.
- Adaptación de las pruebas existentes de Reportes y Presupuestos al encapsulamiento de Transaccion.
- Incorporación de seis casos de prueba para la entidad Transaccion.
- Verificación de los cuatro endpoints de Movimientos en Swagger.

**Paradigma evidenciado:** programación orientada a objetos en Transaccion.cs mediante encapsulamiento, propiedades con setters privados y métodos que controlan la creación y modificación de la entidad.

**Decisiones:** mantener la arquitectura existente, reutilizar las reglas de negocio del proyecto y filtrar las consultas por el usuario autenticado. Se utilizó ChatGPT como apoyo durante el desarrollo y la revisión del código.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** configuración inicial de Docker y WSL. Se resolvió mediante la instalación de los componentes requeridos.

**Pendiente:** conectar la interfaz de Movimientos con la API, incorporar los manejadores de eventos, integrar la publicación de cambios financieros y realizar las pruebas funcionales.


### 2026-12-04 · Jurgen (con Claude) · Revisión del PR #8 (Presupuestos) y changelog · `chore/changelog-presupuestos`

**Pedido:** validar el PR de Mauricio (`feature/modulo-presupuestos`) con el agente
verificador antes de aprobarlo, y después agregar su entrada al CHANGELOG.

**Hecho:**
- Verificación del PR #8 con `verificador-integracion`: sin bloqueantes; compila sin
  advertencias, 149/149 pruebas, `has-pending-model-changes` sin cambios, lint y build web
  limpios, sin secretos ni archivos prohibidos, reglas de CLAUDE.md cumplidas.
- Prueba en el navegador con la cuenta de prueba local: definir un presupuesto actualiza la
  lista sola; al publicar un gasto con `TIPOS_CAMBIO.GASTO`, la barra pasa a 110 %, el menú
  muestra la alerta y la alerta del Dashboard llega por el flujo reactivo. Los reportes del
  Dashboard siguen funcionando.
- No se encontraron errores, así que no se modificó la rama de Mauricio. Jurgen aprobó e
  integró el PR.
- `CHANGELOG.md`: entradas del PR #7 (pruebas de prioridad alta) y del PR #8 (Presupuestos).

**Paradigma evidenciado:** reactivo (Mauricio) queda funcionando y verificado: es el segundo
paradigma completo para el Avance 2, junto con el funcional.

**Decisiones:** ninguna nueva.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** al probar, un cambio publicado con `tipo: 'Movimiento'` no movió la
lista: es lo esperado, porque el filtro solo deja pasar los `TIPOS_CAMBIO` definidos. Hay que
avisarle a Jessica que use las constantes. Observaciones menores para Mauricio: su nombre en git
("MauricioPrendasRoldanFidelitas") y commits más pequeños.

**Pendiente:** revisar el PR de Carlos (`feature/modulo-deudas`). Datos de prueba locales: un
presupuesto y un gasto de diciembre en la cuenta de prueba (solo en la base de Jurgen).

### 2026-12-01 · Mauricio (con Claude) · Presupuestos y capa reactiva · `feature/modulo-presupuestos`

**Pedido:** construir el módulo Presupuestos de punta a punta (backend, pruebas y web) y
completar la capa reactiva de la web (`almacenFinanciero.js`), que era solo un esqueleto y es
lo más urgente para el Avance 2. Conectar la alerta del Dashboard al flujo de alertas.

**Hecho:**
- `Modelo/Presupuestos/Presupuesto.cs`: setters privados, fábrica `Crear`, `CambiarLimite`
  (límite > 0 y máximo 2 decimales), `PorcentajeUsado` (2 decimales, AwayFromZero),
  `EstaExcedido` y `CalcularEstado`. Nuevo enum `EstadoPresupuesto` (Normal, CercaDelLimite,
  Excedido), calculado, no se guarda.
- DTOs `DefinirPresupuestoSolicitudDto` (DataAnnotations) y `PresupuestoRespuestaDto`;
  interfaces `IPresupuestoDA`, `IPresupuestoFlujo`, `IPresupuestosController`.
- `Norte.DA/PresupuestoDA.cs`: todo filtrado por `UsuarioId`; índice único (23505) y `xmin`
  (`DbUpdateConcurrencyException`) se traducen a `ConflictoException` (409).
- `Norte.Flujo/PresupuestoFlujo.cs`: `ListarDelMesAsync` (3 consultas con `Task.WhenAll`) y
  `DefinirAsync` (crea o cambia el límite; valida monto, que la categoría exista y sea de gasto).
- `Norte.Api/Controllers/PresupuestosController.cs` con `[Authorize]`:
  `GET /api/presupuestos?anio=&mes=` y `PUT /api/presupuestos`. Registro en
  `ModuloPresupuestos.cs` (sin tocar `Program.cs`).
- Pruebas: `Modelo/PresupuestoPruebas.cs`, `Flujo/PresupuestoFlujoPruebas.cs`,
  `Flujo/PresupuestoConcurrenciaPruebas.cs`, fakes `PresupuestoDAFake` y
  `PresupuestoDASimultaneoFake`. 60 pruebas nuevas, 149 en total.
- Web: `api/presupuestosApi.js`; `reactivo/almacenFinanciero.js` con `TIPOS_CAMBIO`,
  `ACCIONES_CAMBIO`, `ESTADOS_PRESUPUESTO`, `cambiosQueAfectanPresupuestos$`,
  `historialCambios$`, `presupuestosDelMes$`, `recargarPresupuestos`, `alertasPresupuesto$`,
  `cantidadAlertas$` y `window.__norte` solo en desarrollo; `PresupuestosPagina.jsx` conectada
  al API y al flujo (sin datos de ejemplo ni `AvisoVistaPrevia`) con formulario
  "Definir presupuesto"; `Presupuestos.css`.
- Dashboard (con permiso de Jurgen): `DashboardPagina.jsx` muestra las alertas reales con
  `useObservable(alertasPresupuesto$)`; se quitó `alertaEjemplo` de `datosEjemplo.js`; estilo
  `.alerta--pendiente` en `Dashboard.css`. La suscripción de Jurgen con `debounceTime` no se tocó.
- Menú compartido: `Layout.jsx`/`Layout.css` con un contador de alertas (`cantidadAlertas$`) y
  `recargarPresupuestos()` al cambiar de página.
- `docs/EVIDENCIA_PARADIGMAS.md`: fila y sección "Reactivo" con módulo, problema, tecnología,
  fragmento de `presupuestosDelMes$`/`alertasPresupuesto$`, la frontera con eventos en
  `manejarEnvio`, la prueba manual y las frases para la defensa.

**Paradigma evidenciado:** reactivo en `web/norte-web/src/reactivo/almacenFinanciero.js`
(`presupuestosDelMes$`: filter, debounceTime, merge, startWith, switchMap, catchError,
shareReplay; `alertasPresupuesto$`: map; `historialCambios$`: scan; `cantidadAlertas$`:
distinctUntilChanged), con suscriptores en `PresupuestosPagina.jsx`, `DashboardPagina.jsx` y
`Layout.jsx`. Frontera con el orientado a eventos en `PresupuestosPagina.jsx` → `manejarEnvio`:
después de guardar llama a `publicarCambio` y NO actualiza su lista a mano. De apoyo: POO en
`Presupuesto.cs`, funcional reutilizado (`ReglaResumenFinanciero.CalcularGastoPorCategoria`) y
concurrente (`Task.WhenAll` en `PresupuestoFlujo.ListarDelMesAsync`, `xmin` en `PresupuestoDA`).

**Decisiones:**
- "Cerca del límite" desde el 80 % (inclusivo, con el porcentaje redondeado que ve el usuario);
  justo el 100 % todavía es CercaDelLimite; Excedido solo si lo gastado supera el límite.
- `PUT /api/presupuestos` crea o actualiza (upsert). Año y mes opcionales y juntos; sin ellos
  el API usa el mes actual en UTC, para que la web no calcule el mes con la hora local.
- Lo gastado se calcula reutilizando `IReporteDA` e `IReglaResumenFinanciero` de Jurgen (avisado).
- El cambio publicado es `{ tipo, accion, categoriaId, fecha? }` **sin monto**: la web no
  calcula dinero, quien escucha vuelve a pedir los números al API. Jessica debe publicar así
  desde Movimientos usando `TIPOS_CAMBIO` y `ACCIONES_CAMBIO`.
- `shareReplay({ refCount: true })` para que al cerrar sesión no quede la lista de otro usuario.
- Si dos solicitudes crean el mismo presupuesto a la vez, la segunda recibe 409 a propósito
  (el índice único la detiene); no se reintenta.
- Se tocaron `DashboardPagina.jsx` y `datosEjemplo.js` (módulo de Jurgen, aprobado por él) y
  `Layout.jsx`/`Layout.css` (compartidos).

**Desvíos del documento:** ninguno. El documento dice "alertar cuando se acerque o supere el
límite" sin dar un número; el 80 % es decisión del integrante.

**Problemas encontrados:**
- El `git` de devkitPro (primero en el PATH) falla con SSL al hablar con GitHub; se usa el de
  `C:\Program Files\Git\cmd`.
- El revisor detectó que, con el menú siempre suscrito, `shareReplay` podía mostrar datos viejos
  al navegar; se resolvió con `recargarPresupuestos()` (merge) al cambiar de página.
- El revisor detectó que la entidad aceptaba límites con 3 decimales; ahora los rechaza.

**Verificación:** `dotnet build` 0/0; 149/149 pruebas en Windows y en Docker;
`has-pending-model-changes` → sin cambios; lint y build de la web limpios en Docker. En el
navegador (usuario de prueba, gastos insertados por SQL porque Movimientos aún no tiene API):
un cambio publicado desde la consola movió la barra de Alimentación de 65,33 % a 85,33 % sin
recargar; 3 cambios seguidos → 1 petición (debounceTime); un ingreso → 0 peticiones (filter);
el formulario crea el presupuesto y la página se entera por el flujo; con el Dashboard abierto
apareció sola la alerta de Salud y el contador del menú pasó de 3 a 4; otra cuenta no ve la
caché de la anterior; navegar trae datos frescos. 4 PUT simultáneos dejaron un solo registro.

**Pendiente:**
- No requiere migración. Sugerencia para Jurgen (opcional, requiere migración): un CHECK
  `MontoLimite > 0` en la tabla `presupuestos`.
- Jessica: publicar `publicarCambio(...)` desde Movimientos al crear, editar o eliminar.
- La capa reactiva se probó a mano (la web no tiene corredor de pruebas); si el grupo aprueba
  vitest, agregar pruebas de RxJS con `TestScheduler`.
- La traducción real de 23505 y `xmin` a 409 no tiene prueba automática (necesita PostgreSQL).
- Los montos se muestran sin céntimos (`formatearColones` es compartido): decidir en grupo.
- Para Jurgen: el signo "−" del balance negativo del Dashboard queda en otra línea.
- Al cerrar el PR: entrada en `CHANGELOG.md`.

### 2026-11-27 · Jurgen (con Claude) · Pruebas de prioridad alta · `chore/pruebas-prioridad-alta`

**Pedido:** agregar las pruebas de prioridad alta que sugirió el agente `pruebas` en la revisión
de `dev`.

**Hecho (31 pruebas nuevas, 89 en total):**
- `Fakes/RelojFijo`: acepta un instante con zona horaria (por ejemplo -06:00, Costa Rica).
- `Fakes/UsuarioDASimultaneoFake`: obliga a que dos registros pregunten "¿existe el correo?"
  antes de guardar (la peor carrera) y se comporta como el índice único (el segundo choca).
- `Fakes/ReporteDAParaleloFake`: ninguna consulta responde hasta que todas se pidieron; si el
  Flujo las pidiera una por una, la prueba falla por tiempo en vez de colgarse.
- `Flujo/ReporteFlujoCasosLimitePruebas`: la noche del 30/11 en Costa Rica ya es diciembre en
  UTC; enero se compara con diciembre del año anterior; filtrado por usuario en gasto por
  categoría y tendencia; tendencia de 1 y 12 meses; mes sin año da 400; el resumen pide sus 3
  consultas a la vez y el gasto por categoría sus 2.
- `Flujo/AutenticacionConcurrenciaPruebas`: dos registros simultáneos con el mismo correo → se
  guarda uno y el otro termina en `ConflictoException` (riesgo 6).
- `Reglas/ReglaResumenFinancieroDineroPruebas`: redondeo de puntos medios positivos y negativos
  (AwayFromZero, con `decimal` exacto), céntimos sin error (0.10 + 0.20 = 0.30), primer y último
  día del mes, mismo mes de otro año, tres porcentajes de 33.33 que suman 99.99 (documentado) y
  que la lista de categorías no cambia.
- `ReglaMontoPositivoPruebas`: límites de céntimos (0.01 sí, 0.001 no, -0.01 no, 10.500 sí).
- `UsuarioPruebas`: fecha sin zona horaria se rechaza, nombre de 2 letras es el mínimo, Ids
  distintos. `PeriodoMensualPruebas`: límites 2000/1 y 2100/12, último día de febrero no
  bisiesto, de un mes de 30 y de diciembre, mismo mes de otro año.
- `CHANGELOG.md`: entrada del PR #6.

**Paradigma evidenciado:** concurrente (de apoyo): las pruebas demuestran que `ReporteFlujo`
pide las consultas en paralelo y que dos registros simultáneos no duplican el usuario.
Funcional: las reglas de dinero se prueban con datos en memoria sin modificar la entrada.

**Decisiones:** las pruebas de concurrencia usan `TaskCompletionSource` con límite de tiempo
(fallan en 5 s en lugar de colgarse). Los valores de dinero en `[Theory]` van como `decimal`
con `TheoryData`, no como `double`.

**Desvíos del documento:** ninguno. No se tocó código de producción.

**Problemas encontrados:** ninguno. La suite se corrió tres veces seguidas (89/89 las tres) para
descartar pruebas inestables.

**Pendiente:** pruebas de prioridad media y baja de la lista (Categorías, nombres de algunas
pruebas viejas). Hallazgo de diseño anotado: `PeriodoMensual.Retroceder` puede salir del rango
2000–2100 sin validar. Borrar las ramas integradas.

### 2026-11-27 · Jurgen (con Claude) · Revisión de `dev`: contraste y accesibilidad · `fix/contraste-accesibilidad`

**Pedido:** correr los agentes de pruebas y revisión sobre `dev` (después del PR #5) y arreglar
los hallazgos importantes.

**Resultado de los agentes:** `verificador-integracion` → LISTO CON OBSERVACIONES (compila sin
advertencias, 58/58 pruebas, sin migraciones pendientes, lint y build limpios, sin secretos;
las 8 ramas de trabajo están integradas y se pueden borrar). `revisor` → sin bloqueantes; los
importantes eran de contraste y accesibilidad del tema claro y el CHANGELOG atrasado. `pruebas`
→ 58/58 y una lista de 22 pruebas que conviene agregar (pendiente).

**Hecho:**
- `tokens.css`: el degradado de marca ya no usa el rosa chicle ni el azul puro; todas sus
  paradas dan 5.0–7.0:1 con texto blanco (antes 3.2:1 en la zona rosa). Nuevas variantes para
  texto: `--color-ingreso-texto` (5.0:1), `--color-alerta-texto` (frambuesa más oscuro, 5.4:1) y
  `--color-pendiente-texto` (5.9:1); los colores base se quedan para barras e íconos.
  `--color-texto-tenue` pasa de 3.0:1 a 4.9:1. Nuevo `--color-borde-campo` para que los campos
  de formulario se vean (≥ 3:1).
- `global.css`: `.ingreso`, `.gasto`, chips, aviso de vista previa y mensajes de error usan las
  variantes de texto; los campos usan el borde nuevo. Se unieron las dos reglas `.boton:hover`.
  `.accion` usa peso 700 (Manrope solo se carga hasta 700).
- Tarjeta del saldo: el texto pequeño en blanco al 100 % y la pastilla de variación con un velo
  oscuro (antes aclaraba el fondo).
- Pantalla de acceso: el atardecer se invirtió (lavanda arriba, rosa fuerte abajo, como un
  horizonte); el lema blanco queda siempre sobre el tono oscuro. Sin animación de fondo ahí.
- Menú en el celular: cada enlace lleva `aria-label` y `title`, porque el texto se oculta.
- Gráficas con `role="img"`; `theme-color` igual a `--color-fondo`; comentario de
  `MiniGrafica` con un token que existe; datos de ejemplo de Deudas con el porcentaje pagado
  correcto (39 % y 60 %, estaban invertidos).
- `CHANGELOG.md`: entradas de los PR #3, #4 y #5 (con los tokens eliminados y su reemplazo).
- Agente `verificador-integracion`: ahora revisa colores escritos a mano también en CSS, tokens
  borrados que se sigan usando y el contraste del texto.

**Paradigma evidenciado:** ninguno (diseño y accesibilidad).

**Decisiones:** colores de significado en dos versiones (base para barras e íconos, `-texto` para
letras). Se acepta `#000` dentro de `mask-image` (solo usa la transparencia) y las copias
documentadas de colores en `favicon.svg` y `theme-color`.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** ninguno nuevo. Aclaración a la entrada anterior: "no queda ningún
color escrito a mano" vale para colores visibles; quedan `#000` en máscaras y las dos copias
documentadas.

**Verificación:** lint y build limpios; contrastes calculados con la fórmula WCAG; en el
navegador, acceso y Dashboard legibles.

**Pendiente:** las 22 pruebas sugeridas por el agente `pruebas` (prioridad alta: "hoy" en UTC,
registros simultáneos, filtrado por usuario en los otros reportes, redondeo de negativos y
céntimos). Pedir que otra persona revise los próximos PR (los #4 y #5 los aprobó Jurgen).
Confirmar si el autor "Zick" de los dos primeros commits es Carlos para anotarlo. Borrar las
ramas integradas cuando Jurgen lo decida.

### 2026-11-27 · Jurgen (con Claude) · Web: tema "Norte tornasol" · `feature/tema-tornasol`

**Pedido:** cambiar los colores de la app porque otro grupo presentó una muy parecida con el
tema oscuro neón. Mantener el estilo de ciudad costera, pero "al revés": que predomine el
blanco, con los colores tornasol (celeste, azul, morado) y el rosado de un control de consola
como referencia, y la palmera del logo en blanco.

**Hecho:**
- `estilos/tokens.css`: paleta nueva clara. Blanco y lavanda de base, tinta índigo para el
  texto, tornasol (celeste → azul → índigo → violeta → morado) y rosa de acento; significados
  más oscuros para leerse sobre blanco (turquesa ingreso, coral gasto, ámbar pendiente).
  Nuevos `--degradado-tornasol`, `--degradado-atardecer`, `--sombra` y `--sombra-suave`.
  Desaparecen `--color-magenta` y `--color-cian`.
- `global.css`, `Layout.css`, `Acceso.css` y `Dashboard.css`: todas las transparencias pasan
  de `rgba()` a `color-mix()` con tokens. Ya no queda ningún color escrito a mano en la web
  (la excepción de `rgba()` que había en `tokens.css` deja de hacer falta).
- Paneles de vidrio blanco con borde tornasol al pasar el mouse; botones, filtros activos,
  menú activo, barras de metas y anillos con el degradado tornasol; tarjeta del saldo tornasol
  con texto blanco (la única tarjeta de color, como el centro del control).
- Pantalla de acceso: escena tornasol animada con un sol de franjas blanco → celeste → rosa →
  violeta y cuadrícula blanca; tarjeta blanca.
- Logo: palmera blanca sobre una insignia tornasol (`Logo.jsx`), también en el favicon.
- Chart.js: paleta tornasol, tooltips claros con texto oscuro y brillo más suave.
- Renombrados `FondoNeon` → `FondoTornasol` y `brilloNeon` → `brilloTornasol`.

**Paradigma evidenciado:** ninguno (diseño visual).

**Decisiones:** se toman los colores y la palmera (motivo genérico); no se usa el logo ni nada
de la marca del videojuego. Tema claro único (`color-scheme: light`).

**Desvíos del documento:** ninguno. Segundo cambio de diseño respecto al prototipo del Avance 1
(mencionarlo en el Avance 2 junto con el anterior).

**Problemas encontrados:** el atributo `stroke` de un SVG no acepta `var(--...)`: la palmera
toma el color por `style`. La rejilla de Chart.js usa la tinta con transparencia en hexadecimal
porque el canvas no entiende `color-mix()`.

**Verificación:** lint y build de la web limpios (Docker). En el navegador: acceso, Dashboard con
datos reales, Presupuestos y Metas se ven con el tema nuevo y sin errores en la consola.

**Ajuste (mismo día): logo y acceso con atardecer rosado.** Jurgen pidió un logo con los
rosados y el degradado de una portada que le gustó (solo como referencia de color y estilo;
no se usa nada de su arte ni de su nombre).
- `tokens.css`: nuevos `--color-rosa-fuerte`, `--color-rosa-chicle`, `--color-rosa-claro`,
  `--color-lavanda`, `--color-pervinca` y `--color-ciruela`. `--degradado-atardecer` pasa a
  rosa fuerte → rosa → lavanda → pervinca (el pervinca enlaza con el tornasol) y se agrega
  `--degradado-sol`.
- Logo estilo sticker: insignia con el atardecer rosado, contorno y sombra ciruela, palmera
  blanca, "NORTE" en Unbounded 900 rosa claro con contorno ciruela (`paint-order`) y
  "finanzas" en turquesa inclinado. Se carga el peso 900 de Unbounded en `index.html`.
- Pantalla de acceso: la escena usa el atardecer rosado, el sol va de blanco a rosa claro y
  celeste, y "bajo control" tiene el mismo estilo del logo. Favicon con la insignia rosada.
- Dentro de la app se mantiene el tornasol (saldo, botones, menú): las dos paletas conviven.

**Ajuste (mismo día): armonía en toda la app.** Jurgen sintió que los botones azules no
combinaban con el logo rosado. Decisión: tres reglas de armonía.
1. **Un solo degradado de marca**: `--degradado-tornasol` pasa a rosa fuerte → rosa chicle →
   violeta → índigo → azul (empieza como el logo y termina como el control). Lo usan botones,
   menú activo, filtros, pestañas, saldo, barras de metas y anillos. `--color-marca` = rosa fuerte.
2. **Estilo sticker repetido**: contorno y sombra sólida ciruela (`--sombra-sticker`) en el botón
   principal, los botones secundarios (blancos con contorno; se llenan con el degradado al pasar
   el mouse), el menú activo, las pestañas, los filtros activos y la tarjeta del saldo. Al
   presionar, el botón baja 2 px ("se hunde").
3. **Todo acompaña**: fondo con un toque rosado (`#faf7fc`) y reflejos rosa, pervinca y lavanda;
   tinta y sombras con tinte violeta; foco y campos en violeta y rosa; cuadrícula del fondo en
   rosa y lavanda; gráficas y categorías en rosa chicle, violeta, pervinca, rosa fuerte y lavanda.
   Los colores con significado no cambian (turquesa, coral, ámbar).

**Ajuste: gastos en frambuesa.** El coral rojo de gastos y alertas no armonizaba con los
rosados. Se cambió `--color-coral` por `--color-frambuesa` (`#d6336c`): un rosado intenso
que combina con la marca, pero distinto del rosa de los botones para que siga leyéndose como
"dinero que sale" o "atención" (además del signo "−" y la flecha hacia abajo). El turquesa de
ingresos no cambia. Los estilos ya no nombran el color, sino su significado (`--color-alerta`).

**Ajuste: sin contorno, con resplandor.** A Jurgen no le gustó el contorno grueso ciruela de los
botones sobre el blanco. Se quitó de los botones, el menú activo, las pestañas, los filtros, la
tarjeta del saldo y la insignia del logo, y se reemplazó por un resplandor suave del color de la
marca (`--brillo-marca`, `--brillo-marca-fuerte` y `--brillo-marca-presionado`, rosa y violeta
difuminados) que se pierde en el blanco. Se eliminaron `--sombra-sticker` y su variante. El
contorno ciruela queda solo en las letras del logo ("NORTE", "finanzas") y en "bajo control".
En el celular se ocultó la barra de desplazamiento gris del menú horizontal. Después, el
resplandor (desplazado 10 px hacia abajo y muy opaco) dejaba una mancha debajo de los botones:
se cambió por un halo centrado, pequeño y tenue (casi sin desplazamiento), también en la
tarjeta del saldo y en los botones secundarios.

**Problemas encontrados (ajuste):** los CSS que git reescribió al cambiar de rama tienen saltos
de línea CRLF; los reemplazos se hicieron con un script que normaliza los saltos de línea.

**Verificación:** lint y build limpios; en el navegador, acceso y Dashboard con la paleta
unificada.

**Pendiente:** PR hacia `dev`. Avisar al grupo del cambio de colores (sus páginas lo heredan solo).

### 2026-11-26 · Jurgen (con Claude) · Agente verificador de integración · `chore/agente-verificador`

**Pedido:** un agente que revise absolutamente todo lo que entra a `main` y a `dev` para no
tener problemas.

**Hecho:**
- `.claude/agents/verificador-integracion.md`: revisa el historial (commits directos, rama al
  día, conflictos con `git merge-tree`, mensajes y autores), archivos prohibidos y secretos,
  bitácora, changelog, migraciones (solo Jurgen), cambios de stack, `Program.cs`, dueños de
  módulos y reglas de código; corre compilación, pruebas, migraciones pendientes, lint y build
  de la web; para `main` agrega lo de una entrega. Da un veredicto LISTO / CON OBSERVACIONES /
  NO LISTO. No modifica nada ni cambia de rama.
- `.claude/skills/verificar-integracion/SKILL.md`: comando `/verificar-integracion [rama|dev|main]`.
- `CLAUDE.md` (tabla de agentes y skills) y `CONTRIBUTING.md` (verificar antes de cada merge).

**Paradigma evidenciado:** ninguno (proceso del repositorio).

**Decisiones:** el agente no cambia de rama: si la rama a verificar no está en la carpeta, solo
hace las revisiones estáticas y lo dice. No se agregó integración continua en GitHub (Actions):
sería otra herramienta fuera del documento; queda como idea a conversar con el grupo.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** al probar el agente sobre `dev`, encontró que el PR #3
(`chore/administracion`) se hizo merge en **`main` en vez de `dev`**: `main` quedó con 2 commits
que `dev` no tiene (CHANGELOG del PR #2 y la sección de la demo). Esta rama sale de
`chore/administracion`, así que su PR hacia `dev` trae ese contenido y las dos ramas quedan
iguales. Se agregó al agente una revisión fija de "`main` adelante de `dev`" y de la base del PR.
El agente también señaló, como ya estaba registrado, que los 5 commits de la configuración
inicial tienen autor "Claude" (incluida la migración `Inicial`, generada en la compu de Jurgen);
no se reescribe la historia de `dev`.

**Pendiente:** PR de esta rama **con base `dev`**. Probar el agente con el primer PR de un
compañero (en una sesión nueva de Claude Code ya aparece como `verificador-integracion`).

### 2026-11-26 · Jurgen (con Claude) · Coordinación · `chore/administracion`

**Pedido:** confirmar que `dev` quedó bien después del PR #2 y avanzar con las tareas de
administración.

**Hecho:**
- Verificación de `dev` (`5351e32`): PR #1 y #2 integrados, `dotnet build` sin errores ni
  advertencias, 58/58 pruebas, sin cambios de modelo pendientes, lint y build de la web limpios,
  API (categorías, inicio de sesión, reportes, 401 sin token) y web funcionando en Docker. Las
  5 ramas de trabajo no tienen commits fuera de `dev`.
- `CHANGELOG.md`: entrada del PR #2 (el commit del changelog del PR #1 entró dentro de ese PR).
- README: sección "Demostración y defensa" con el procedimiento del día anterior y del día de
  la defensa. Tarea de riesgo 10 marcada en `DIVISION_TRABAJO.md`.

**Paradigma evidenciado:** ninguno (coordinación).

**Decisiones:** **riesgo 10 resuelto**: la demostración se hace con ejecución local en Docker en
la compu de Jurgen, con una segunda compu de respaldo; no se usa servidor en internet. Es la
opción de respaldo que ya traía la propuesta; se menciona en el Avance 2 como ajuste.

**Desvíos del documento:** ninguno (la propuesta dejaba el despliegue "pendiente de definir"
con la ejecución local como respaldo).

**Problemas encontrados:** ninguno. No está probado correr la demo sin internet (NuGet con
versiones `10.0.*` y Google Fonts); el README lo advierte.

**Pendiente:** proteger `main` y `dev` en GitHub (lo hace Jurgen desde Settings). Confirmar la
decisión de la demo con el grupo y elegir la compu de respaldo. Borrar las ramas integradas
cuando Jurgen lo decida. Preparar el Avance 2.

### 2026-11-26 · Jurgen (con Claude) · Dashboard y reportes · `feature/modulo-reportes`

**Pedido:** backend de reportes con reglas puras (paradigma funcional) y conectar el Dashboard.

**Hecho:**
- `Modelo/Reportes/`: `PeriodoMensual` (record inmutable que valida año y mes),
  `TotalesFinancieros`, `ResumenFinancieroDto`, `GastoPorCategoriaDto` y `TendenciaMensualDto`.
- `Norte.Reglas/ReglaResumenFinanciero.cs`: `CalcularTotales` (`Where` + `Aggregate`),
  `CalcularGastoPorCategoria` (`Where` + `GroupBy` + `Select`), `CalcularTendencia` y
  `CalcularVariacionPorcentual`, con porcentajes de 2 decimales y redondeo `AwayFromZero`.
- `Norte.DA/ReporteDA.cs` con `IDbContextFactory` (un contexto por consulta) y
  `Norte.Flujo/ReporteFlujo.cs`, que pide las consultas en paralelo con `Task.WhenAll` y recibe
  la fecha con `TimeProvider`.
- `ReportesController` con `[Authorize]`: `GET /api/reportes/resumen`, `/gasto-por-categoria` y
  `/tendencia` (400 si el periodo o los meses no son válidos). `ModuloReportes` registra todo.
- 28 pruebas nuevas (58 en total): totales, redondeo, que la entrada no cambie, gasto por
  categoría, tendencia con meses vacíos y cambio de año, y el Flujo con un reloj fijo.
- Web: `api/reportesApi.js`. El Dashboard trae resumen, gasto por categoría y tendencia del API
  real, con estados de carga, error ("Reintentar") y vacío, y se recarga solo cuando llega un
  cambio por `cambiosFinancieros$`. Metas, alerta y últimos movimientos siguen de ejemplo.
- `docs/EVIDENCIA_PARADIGMAS.md`: sección del paradigma funcional con fragmento y defensa.

**Paradigma evidenciado:** funcional en `Norte.Reglas/ReglaResumenFinanciero.cs`
(`CalcularTotales`, `CalcularGastoPorCategoria`, `CalcularTendencia`). Además, concurrente de
apoyo (`Task.WhenAll` + `IDbContextFactory` en `ReporteFlujo`/`ReporteDA`) y la suscripción
reactiva del Dashboard a `cambiosFinancieros$`.

**Decisiones:** "deudas activas" = `MontoPendiente > 0` y "metas en curso" = `FechaLimite >= hoy`,
contando las tablas sin tocar el código de Carlos y Jessica (confirmar con ellos). Sin año y mes
se usa el mes actual en UTC. La variación es `null` si el balance anterior fue 0.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** se había usado `.Result` después de `Task.WhenAll`; se cambió por
`await` para cumplir CLAUDE.md. No requiere migración.

**Verificación:** `dotnet build` sin errores ni advertencias · 52/52 pruebas · lint y build de la
web limpios · contra la base real con transacciones de prueba locales: resumen 200 (variación
+149,03 %), gasto por categoría ordenado con porcentajes, tendencia con un mes vacío en 0,
periodo inválido 400 y sin token 401 · en el navegador el Dashboard muestra los datos reales y
al publicar en `cambiosFinancieros$` vuelve a pedir los tres reportes.

**Revisión (agente `revisor`) y correcciones:** sin bloqueantes de código. Se agregaron
pruebas de `PeriodoMensual` (año bisiesto, cambio de año, inmutabilidad, rangos), una prueba de
que el Flujo pasa el usuario y el "hoy" del reloj a los conteos, y `CalcularGastoPorCategoria` a
la prueba de que la entrada no cambia (58 pruebas en total). La suscripción del Dashboard usa
`debounceTime(300)` para juntar ráfagas de cambios. Swagger documenta el 401. La etiqueta del
saldo dice "Balance de {mes} (ingresos menos gastos)".

**Pendiente:** commit y PR. No requiere migración. Con Jessica: "metas en curso" hoy también
cuenta metas ya cumplidas; cuando `MetaAhorro` tenga sus aportes calculados, agregar
`suma de aportes < MontoObjetivo`. Con Carlos: confirmar que `MontoPendiente` se actualiza en
cada pago. Con Mauricio: avisar que el Dashboard ya está suscrito a `cambiosFinancieros$`.
Cuando Jessica tenga `movimientosApi`, que publique en `cambiosFinancieros$` al guardar.

### 2026-11-26 · Jurgen (con Claude) · Verificación de `dev` tras el PR #1 · `chore/changelog-pr1`

**Pedido:** verificar que `dev` quedara sin errores después de hacer merge del PR #1.

**Hecho:**
- Verificación de `dev` (`87f5421`): `dotnet build` sin errores ni advertencias, 30/30 pruebas,
  sin cambios de modelo pendientes, migraciones al día, lint y build de la web limpios, API y
  web respondiendo en Docker, sin archivos de `bin/`, `obj/`, `dist/`, `node_modules/` ni `.env`
  en el repositorio.
- `CHANGELOG.md`: entrada del PR #1.
- `docker-compose.yml`: la web pasa `--host 0.0.0.0` también en el comando.

**Paradigma evidenciado:** ninguno (verificación y documentación).

**Decisiones:** ninguna nueva.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** al cambiar de rama, Vite se reinició solo mientras git reescribía los
archivos y quedó escuchando solo dentro del contenedor (la web dejó de abrir en Windows). Se
resolvió reiniciando el contenedor y, para que no se repita, el `--host` va también en el comando.

**Pendiente:** PR de esta rama hacia `dev`. Borrar las ramas ya integradas
(`chore/configuracion-claude-code`, `chore/entorno-docker`, `feature/modulo-autenticacion`).
Proteger `main` y `dev` en GitHub (PR obligatorio). Siguiente módulo de Jurgen: Reportes.

### 2026-11-26 · Jurgen (con Claude) · Web: tema "Norte neón" y acceso · `feature/modulo-autenticacion`

**Pedido:** el profe dijo que el prototipo se veía muy plano. El grupo aprobó un tema nuevo
(nocturno, neón, inspirado en la estética de ciudad costera de los videojuegos, sin usar marcas
ni recursos de ningún juego) y pidió pasarlo al proyecto igual al prototipo aprobado, con la
parte web de Autenticación funcional. A los otros módulos solo se les pone el diseño.

**Hecho:**
- Prototipo visual aprobado por el grupo (artefacto "Norte Neón"), con la palmera como logo.
- `estilos/tokens.css` y `estilos/global.css`: paleta con significado (magenta = marca,
  cian = ingreso / al día, coral = gasto / excedido, ámbar = pendiente), fuentes Unbounded,
  Manrope y JetBrains Mono, fondo de atardecer con grano, paneles de vidrio, chips, barras que se
  llenan, anillo, filtros, campos y la entrada escalonada. Respeta "reducir movimiento".
- Componentes compartidos en `componentes/`: `FondoNeon`, `Logo` (palmera), `Panel`
  (inclinación 3D y luz que sigue al mouse), `CifraAnimada`, `MiniGrafica`,
  `Indicadores` (`Chip`, `BarraProgreso`, `Anillo`), `Icono`, `FilaMovimiento`,
  `AvisoVistaPrevia`, `RutaProtegida`, `graficas.js` (Chart.js con brillo neón) y el
  `Layout` nuevo (menú de vidrio, usuario y botón Salir).
- `api/clienteHttp.js`: `guardarSesion`, `obtenerUsuario`, `cerrarSesion`, `haySesion`
  (revisa el vencimiento). Un 401 con token borra la sesión y manda a `/iniciar-sesion`.
  Muestra los mensajes de validación del API.
- Autenticación (web): `PantallaAcceso` con pestañas para `/iniciar-sesion` y `/registro`,
  conectada a `api/autenticacionApi.js`. Rutas internas protegidas.
- Dashboard (Jurgen) con el diseño completo y datos de ejemplo en `dashboard/datosEjemplo.js`,
  con la forma que tendrán las respuestas de `/api/reportes`.
- Movimientos, Metas (Jessica), Deudas (Carlos) y Presupuestos (Mauricio): **solo diseño**,
  con datos de ejemplo marcados con `AvisoVistaPrevia` y un `TODO` para el responsable. Los
  porcentajes y estados vienen como datos (no se calculan en la web). Categorías con el estilo nuevo.
- `public/favicon.svg` con la palmera. Se borró `EnConstruccion.jsx` (ya no se usa).

**Paradigma evidenciado:** orientado a eventos en `PantallaAcceso.jsx` (`manejarCambio`,
`manejarEnvio`) y `Layout.jsx` (`manejarCerrarSesion`).

**Decisiones:** todo en CSS y JavaScript puro, sin librerías nuevas. Las pantallas de otros
módulos usan datos de ejemplo dentro de su propia página para que cada responsable los cambie
por su API sin tocar el diseño. La lógica de su paradigma (formularios de Jessica, concurrencia de
Carlos, flujo reactivo de Mauricio) queda para cada responsable, con autorización de Jurgen.

**Desvíos del documento:** ninguno en alcance ni stack. Cambia el diseño visual respecto al
prototipo presentado en el Avance 1 (decisión del grupo, para mencionarla en el Avance 2).

**Problemas encontrados:** el lint marcó dos advertencias de React: `new Date()` dentro del
render del Dashboard (se pasó a `useState(() => new Date())`) y un `setState` dentro del efecto
de `CifraAnimada` (ahora, con "reducir movimiento", se muestra el valor directo sin efecto).

**Verificación:** `npm run build` ✔ · `npm run lint` en Docker sin advertencias ✔. En el
navegador contra el API real: `/dashboard` sin sesión redirige a `/iniciar-sesion` ✔ · la
contraseña débil se rechaza antes de enviar ✔ · el registro crea la cuenta y entra al Dashboard ✔
· "Salir" borra la sesión ✔ · contraseña mala muestra "Correo o contraseña incorrectos." ✔ ·
inicio de sesión con el correo en mayúsculas entra ✔ · Dashboard y Presupuestos se ven como el
prototipo en escritorio y en celular, sin errores en la consola ✔. No se probó el 401 con token
vencido porque todavía no hay endpoints con `[Authorize]`.

**Revisión (agente `revisor`) y correcciones:**
- Colores escritos a mano en JS/JSX: ahora salen de `tokens.css` (`var(--color-...)` en estilos
  y `colorToken()` para Chart.js). `datosEjemplo.js` ya no trae colores. Excepción acordada y
  anotada en `tokens.css`: los brillos y sombras de los CSS usan `rgba()` de los mismos colores.
- Un inicio de sesión fallido con un token vencido recargaba la página y ocultaba el error:
  `haySesion()` ahora borra la sesión vencida y registro / inicio de sesión no mandan token
  (`conToken: false`). `guardarToken` dejó de exportarse.
- Las formas de datos de ejemplo de Movimientos, Deudas, Presupuestos y Metas quedan marcadas
  como **propuesta de contrato** a acordar con cada responsable (riesgo 8). Deudas usa montos
  numéricos en vez de texto ya formateado.
- Series del Dashboard movidas a `datosEjemplo.js`; aviso de vista previa unificado.
- `Usuario.Crear` mide el nombre ya recortado (mínimo 2 letras) y tiene su prueba (30/30).
- Las mini gráficas tenían huecos en la línea por la animación del trazo; ahora se revelan con
  `clip-path`.
- No se corrigió (anotado): `Usuario` tiene poco comportamiento propio; la evidencia fuerte de
  OO será `Transaccion`, `Deuda`, `Presupuesto` y `MetaAhorro`. El tiempo de respuesta del inicio
  de sesión puede revelar si un correo existe (fuera del alcance del curso).

**Pendiente:** PR hacia `dev` y entrada en `CHANGELOG.md` al cerrarlo. En el PR, avisar los
archivos compartidos tocados (`ExcepcionDominio.cs`, `ExcepcionesFiltro.cs`, `clienteHttp.js`,
`tokens.css`, `global.css`, `Layout.*`) y las páginas de Jessica, Carlos y Mauricio, que tienen
el diseño con datos de ejemplo.

### 2026-11-24 · Jurgen (con Claude) · Autenticación · `feature/modulo-autenticacion`

**Pedido:** módulo de Autenticación: registro e inicio de sesión con JWT (backend, pruebas y web).

**Hecho (backend y pruebas):**
- `Usuario`: setters privados y fábrica `Crear(...)` que valida nombre, correo, hash y fecha UTC.
- DTOs en `Modelo/Usuarios/`: `RegistroSolicitudDto`, `InicioSesionSolicitudDto` (con
  DataAnnotations), `SesionRespuestaDto` y `TokenGenerado`.
- `CredencialesInvalidasException` (401) en `ExcepcionDominio.cs` y su caso en `ExcepcionesFiltro.cs`.
- Interfaces: `IUsuarioDA`, `IAutenticacionFlujo`, `IHasherContrasena`, `IGeneradorToken`,
  `IReglaContrasenaSegura`, `IReglaCorreoNormalizado`, `IAutenticacionController`.
- `Norte.Reglas`: `ReglaContrasenaSegura` (8+ caracteres, letra, número, sin espacios en los
  bordes) y `ReglaCorreoNormalizado` (trim + minúsculas).
- `UsuarioDA` (convierte la violación del índice único en `ConflictoException`),
  `AutenticacionFlujo`, `HasherContrasena` (PasswordHasher de Identity), `GeneradorTokenJwt`
  (claim `sub` = Id), `AutenticacionController` y `ModuloAutenticacion`.
- Endpoints: `POST /api/autenticacion/registro` (201 con token, 400, 409) y
  `POST /api/autenticacion/inicio-sesion` (200, 400, 401).
- 22 pruebas nuevas: reglas, entidad `Usuario` y `AutenticacionFlujo` con DA, hasher y token falsos.

**Paradigma evidenciado:**
- Funcional: `Norte.Reglas/ReglaContrasenaSegura.cs` → `ObtenerIncumplimientos` (requisitos
  como datos, `Where` + `Select` sin estado).
- Orientado a objetos: `Usuario.Crear` (encapsulamiento con setters privados).

**Decisiones:** credenciales incorrectas → 401 con el mismo mensaje si el correo no existe o la
contraseña es mala (no revela cuentas). El registro devuelve el token (sesión iniciada). Hasher y
generador de token viven en `Norte.Api/Servicios` junto a `UsuarioActual`. En la web, un 401
borrará el token y llevará a `/iniciar-sesion`.

**Desvíos del documento:** menor. La propuesta dice "ASP.NET Core Identity (hash de
contraseñas) + JWT"; se usa solo el `PasswordHasher` de Identity (PBKDF2 con sal) sobre la tabla
`usuarios` existente, sin `AddIdentity`/`UserManager` ni tablas `AspNet*`. Motivo: el documento
pide Identity para el hash, el JWT ya cubre la sesión y el sistema completo agregaría ~7 tablas y
otra migración. Decidido por Jurgen; avisar al grupo y corregirlo en el documento del Avance 2.

**Problemas encontrados:** ninguno. Setters privados en `Usuario` no requieren migración
(`has-pending-model-changes` sin cambios).

**Verificación:** `dotnet build` sin errores · 29/29 pruebas en Docker · en el API real: registro
201, correo repetido 409, contraseña débil 400, correo inválido 400, inicio de sesión 200,
credenciales malas 401; el token trae `sub`, `iss`, `aud` y vence a las 2 h; el hash guardado es
de Identity (`AQAAAAIAAY...`) y no hay tablas `AspNet*`.

**Pendiente:** web (inicio de sesión, registro, rutas protegidas, cerrar sesión, 401 → salir),
revisión con el agente `revisor`, commit y PR. Archivos compartidos tocados (avisar en el PR):
`ExcepcionDominio.cs`, `ExcepcionesFiltro.cs`.

### 2026-11-24 · Jurgen (con Claude) · Entorno de desarrollo en Docker · `chore/entorno-docker`

**Pedido:** que todo el proyecto corra dentro de Docker para que ningún integrante tenga que
desactivar Smart App Control de Windows 11.

**Hecho:**
- `docker-compose.yml`: además de `postgres` (ahora con healthcheck), servicios `api`
  (SDK de .NET 10, `dotnet run` en http://localhost:5147), `migraciones` (`dotnet ef`),
  `pruebas` (`dotnet test`) y `web` (Node 26, Vite en http://localhost:5173). La cadena de
  conexión y la clave JWT llegan por variables de entorno desde `.env`.
- `Directory.Build.props`: dentro de Docker, `bin/` y `obj/` van a un volumen aparte y se
  ignoran los de Windows, para que no choquen con Visual Studio.
- `.config/dotnet-tools.json`: fija `dotnet-ef` 10.0.15 como herramienta local.
- `.env.example`: nueva variable `JWT_CLAVE`.
- `web/norte-web/vite.config.js`: en Docker escucha en `0.0.0.0` y revisa cambios por sondeo.
- `scripts/configurar-entorno.cmd`: ahora solo necesita Git y Docker Desktop; levanta todo,
  aplica migraciones y corre las pruebas en contenedores.
- `.claude/hooks/guardia-bash.mjs`: el aviso de migraciones también reconoce la forma con Docker.
- README: puesta en marcha con Docker.
- **Se aplicó la migración `Inicial`**: 9 tablas creadas y 11 categorías de semilla.

**Paradigma evidenciado:** ninguno (infraestructura).

**Decisiones:** correr API, migraciones, pruebas y web en contenedores en lugar de pedir que
desactiven Smart App Control (al desactivarlo puede que no se pueda volver a activar). Las
variables de entorno reemplazan a user-secrets dentro de Docker; los secretos siguen fuera del
repositorio, en `.env`.

**Desvíos del documento:** ninguno. El documento ya usa Docker Compose para el desarrollo
(riesgo 9); ahora también corre el API y la web. El stack y las versiones no cambian.

**Problemas encontrados:** Smart App Control bloqueaba `Norte.DA.dll` ("An Application Control
policy has blocked this file"), así que no se podían aplicar migraciones ni correr el API, y
también bloqueaba el binario nativo de oxlint (`npm run lint`). En el contenedor:
`dotnet ef` no restaura paquetes por sí mismo (se compila antes) y los `obj/` de Windows se
compilaban dos veces (CS0579), por eso se excluyen.

**Verificación:** `docker compose run --rm migraciones` ✔ · `GET /api/categorias` devuelve las
11 categorías ✔ · Swagger 200 ✔ · `docker compose run --rm pruebas` 7/7 ✔ ·
`npm run lint` y `npm run build` en el contenedor ✔ · `dotnet build` en Windows sigue sin
errores ✔ · `scripts\configurar-entorno.cmd` completo ✔.

**Pendiente:** push de `chore/entorno-docker` y PR hacia `dev` (revisado por otra persona).
Avisar al grupo que corran de nuevo `scripts\configurar-entorno.cmd` y agreguen `JWT_CLAVE`
a su `.env` (el script lo hace solo). Después, módulo de Autenticación.

### 2026-11-24 · Jurgen (con Claude) · Configuración del repositorio · `chore/configuracion-claude-code`

**Pedido:** preparar el repositorio para trabajar con Claude Code apegado al documento del
Avance 1, con agentes y un registro de todo lo que se haga.

**Hecho:**
- `CLAUDE.md` reescrito como contrato: orden de lectura, reglas no negociables, paradigmas,
  responsables, stack, capas, reglas de código, migraciones y uso de agentes.
- `docs/proyecto/`: resumen del enunciado (`REQUISITOS_CURSO.md`), resumen de la propuesta
  (`PROPUESTA_AVANCE1.md`) y el PDF del Avance 1.
- `.claude/agents/`: planificador, backend, frontend, pruebas y revisor.
- `.claude/skills/`: implementar-modulo, registrar-bitacora, evidencia-paradigma y preparar-entrega.
- `.claude/hooks/` + `.claude/settings.json`: contexto al iniciar sesión, guardia de comandos
  (migraciones, push a `main`/`dev`, commits sin bitácora) y verificación de bitácora al terminar.
- `Norte.Api.csproj`: `Microsoft.EntityFrameworkCore.Design` cambiado por
  `Microsoft.EntityFrameworkCore.Tools`, que es el paquete que nombra el documento.

**Paradigma evidenciado:** ninguno (configuración).

**Decisiones:** el paradigma reactivo se implementa con RxJS en la web (el documento decía
"Rx.NET o RxJS"); Rx.NET queda como trabajo a futuro, igual que en el documento.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** el esqueleto no se pudo compilar completo fuera de las máquinas del
grupo (sin acceso a NuGet); hay que validar `dotnet build` en la primera sesión.

**Pendiente:** Jurgen: `dotnet build`, migración `Inicial` y autenticación. Cada integrante:
empezar su módulo con `/implementar-modulo`.

**Actualización (mismo día):** el repositorio oficial pasa a ser `jmata02/App_Nortev2` (el de
Carlos no permitía subir desde Claude). Se agregó `scripts/configurar-entorno.cmd`, que deja el
entorno de Windows listo en un paso, y `.gitattributes` para que los `.cmd` mantengan saltos de
línea CRLF. La configuración entró a `dev` sin Pull Request por pedido de Jurgen (coordinador),
para que todos partan de ella.

**Verificación en la compu de Jurgen (Windows, .NET SDK 10.0.400, Node 24):** el script compiló
la solución por primera vez con NuGet y encontró un error real: `CS8506` en
`ExcepcionesFiltro.cs` (el `switch` no tenía un tipo común); se corrigió declarando
`IActionResult?`. Después compiló sin errores, se generó la migración **`Inicial`**
(`src/Norte.DA/Migrations`, con `numeric(18,2)` y `xmin`) y se instalaron las dependencias de
la web. Se agregó `dotnet test` al script.

**Pendiente:** instalar Docker Desktop en la compu de Jurgen y volver a correr el script para
crear las tablas (`dotnet ef database update`). Node 24 funciona, pero el documento recomienda
Node 26 LTS (`.nvmrc`).

### 2026-11-15 · Jurgen (con Claude) · Esqueleto · `main`

**Pedido:** dividir el trabajo entre los cuatro integrantes y subir el esqueleto a GitHub.

**Hecho:**
- Solución .NET 10 en capas, modelo de los cinco módulos, módulo de referencia Categorías,
  web React + Vite, Docker Compose, README, CONTRIBUTING y `docs/DIVISION_TRABAJO.md`.

**Paradigma evidenciado:** ninguno todavía (solo los lugares preparados para cada uno).

**Decisiones:** se reutilizó la organización en capas del proyecto del cuatrimestre anterior,
cambiando Dapper + SQL Server por EF Core + PostgreSQL para cumplir el documento.

**Desvíos del documento:** ninguno.

**Problemas encontrados:** ninguno.

**Pendiente:** primera migración, autenticación y los cinco módulos.
