# Sobreviviendo a la Carrera — Plan de Desarrollo

Documento vivo del proyecto. Se actualiza al final de cada fase. Todo el texto
de interfaz y documentación se mantiene en español.

### Pulido de combate, campus y colisiones

- Gioberty estrena ataques propios de redes: **PING MASIVO** (anillo de paquetes
  que se alterna entre oleadas) y **PAQUETES PERDIDOS** (zonas de retardo que
  caen alrededor del jugador). Las etiquetas se configuran por zona con
  `abilityLabels`, sin renombrar las habilidades compartidas.
- Los edificios académicos se alejaron al radio 46 y se redujeron a altura 9
  para que no tapen la arena; palmas y árboles quedaron en el radio 30. Las
  puertas, gradas, bancos y jardineras conservan su posición.
- `GameManager` mantiene un registro de obstáculos persistentes (palmas,
  árboles, braseros, pilares, bancos, jardineras y mobiliario del campus) y
  temporales (props de zona). `ClampCombat` empuja al jugador, enemigos y jefes
  fuera de ellos después de limitar el radio de combate.
- `DemoSmokeTest` comprueba que Gioberty use `PacketStorm`/`LagSpike` y que los
  props registren al menos cinco obstáculos.
- La copia de validación compila sin errores y la carrera completa vuelve a
  terminar en victoria (6 jefes, 206 monedas). El proceso aún sale con código 1
  por la excepción conocida de `UnityEditor.Search.SearchDatabase`.

### Campus UTESA: actualización jugable

- Se recortaron las piezas del campus y las animaciones de los cuatro profesores
  desde las hojas con transparencia de `Assets/Art`. El invitado final conserva
  su diseño provisional.
- Los menús muestran acciones sin números; los atajos de teclado se conservan.
  Créditos incluye los tres integrantes con las matrículas facilitadas.
- Radios de combate: 14,5 unidades en salas y 18,5 en jefes. Iván omite su
  invocación mientras haya esbirros vivos de la anterior.
- La prueba de cinco zonas llegó a victoria y comprobó el bloqueo de
  invocaciones. El proceso registró una excepción de `UnityEditor.Search`
  al inicializar su índice y terminó con código 1.

### Actualización: interfaz y arte jugable

- Las opciones de menú, compras y recompensas aceptan clic y conservan sus atajos.
  La prueba de juego usa el sistema de eventos de Unity para entrar en la sala
  segura y abrir y cerrar las pantallas de profesores y configuración.
- Kyros usa las hojas de reposo, carrera y ataque en ocho direcciones. Los cinco
  arquetipos tienen sprites propios; el enemigo básico recupera el nombre
  «Espectro errante». Los cuatro profesores definidos cuentan con hojas propias
  de siete poses animadas inspiradas en las referencias; el invitado conserva su toga.
- El suelo de las avenidas usa adoquines repetibles y el perímetro incorpora
  árboles de la hoja de entorno. El relieve, las puertas y las colisiones siguen
  en 3D.
- Las entradas llevan rótulos de UTESA. El campus incorpora fachadas marfil con
  cornisas verdes, pasos peatonales, bancos y jardineras. La arena final tiene
  cuatro gradas semicirculares fuera del espacio de combate.

## 1. Visión general

Roguelite de acción 2.5D ambientado en un campus universitario ficticio de UTESA.
El jugador recorre cinco zonas procedurales, derrota profesores-jefe y usa las
monedas obtenidas para comprar mejoras permanentes entre carreras. La cámara es
elevada en tres cuartos (estilo Hades), con entorno 3D generado en tiempo de
ejecución y personajes/placeholders modulares.

### Pilares

- Combate cuerpo a cuerpo ágil: combo de 3 golpes, habilidad especial, esquiva
  con invulnerabilidad y retroalimentación clara (hitstop, números de daño, VFX).
- Campus grande y reconocible en lugar de una arena circular pequeña.
- Progresión doble: permanente (monedas y mejoras entre carreras) y temporal
  (mejoras de carrera que se pierden al morir o ganar).
- Cinco zonas con jefes con identidad propia y un jefe final provisional
  fácilmente reemplazable.
- Persistencia robusta en JSON con versionado, copia de seguridad y cuarentena de
  archivos corruptos.

## 2. Estado actual del proyecto

El proyecto parte de una demo técnica ya funcional (una escena mínima con
`DemoBootstrap` que genera todo en tiempo de ejecución). Se evoluciona sin
reiniciar ni eliminar recursos.

### Completado

- **Base de la demo**: escena generada, bootstrap, cámara, audio sintetizado,
  materiales y utilidades de geometría.
- **Campus grande**: plaza central, avenidas, diagonales, muros perimetrales con
  puertas, edificios académicos y atrezzo por distrito.
- **Jugador**: movimiento libre, combo de 3 golpes, ataque especial, esquiva con
  i-frames, daño, muerte, recogida de monedas y estadísticas centralizadas en
  `PlayerStats`.
- **Combate centralizado**: cajas de daño, retroceso, críticos, i-frames,
  enfriamientos, proyectiles, áreas, números de daño y hitstop ligero.
- **Enemigos**: cinco arquetipos con máquina de estados compartida y definiciones
  de datos (`Estudiante agotado`, `Error de compilación`, `Virus informático`,
  `Firewall`, `Proyecto atrasado`), incluidos élites.
- **Jefes**: controlador con dos fases, habilidades por zona (ráfaga de código,
  onda de presión, ping masivo, paquetes perdidos, invocación de esbirros, zonas
  de peligro), telegrafías y recompensas. El quinto jefe usa `PROFESOR INVITADO`
  como nombre provisional.
- **Zonas**: cinco definiciones (proyectos, redes, ingeniería, programación y
  anfiteatro final). El anfiteatro siempre va al final; las intermedias se
  barajan manteniendo un recorrido lineal válido.
- **Dificultad dinámica**: `DifficultyManager` escala vida, daño, velocidad,
  enemigos extra y probabilidad de élite según tiempo, zona y sala; nunca
  modifica enemigos ya generados.
- **Persistencia**: `SaveData` + `SaveManager` con JSON versionado en
  `Application.persistentDataPath`, escritura atómica, `.bak`, cuarentena
  `.corrupt` y migración automática de las claves `SAC.*` antiguas.
- **Progresión permanente**: siete mejoras (vida, daño, defensa, velocidad,
  impulso, crítico y habilidad) con nivel máximo 5 y coste configurable.
- **Progresión temporal**: catálogo de doce mejoras de carrera, acumulables con
  límites por tipo y reinicio al terminar la carrera.
- **Bucle de carrera**: menú principal, sala segura, tres salas de combate por
  zona, elección de mejora temporal entre salas, jefe, avance de zona y pantalla
  final de derrota/victoria.
- **Recompensas**: los enemigos sueltan monedas que se recogen por proximidad
  (con imán, animación y sonido) y los jefes entregan su botín al morir. Las
  monedas persistentes se conservan al morir y no se duplican.
- **UI**: HUD con vida, monedas, tiempo, zona, salas, cargas de impulso, habilidad
  y barra de jefe; menús de sala segura (estadísticas actuales, tienda, tecla `8`
  para profesores y `9` para configuración), pausa, configuración, créditos y
  selección de mejora temporal (todo en español).
- **Semillas**: cada carrera guarda una semilla que fija el orden de zonas, los
  props y las tiradas de aparición; se registra en consola y se puede reproducir
  con `StartRunFromSafeRoom(int seed)`.
- **Herramientas de editor** bajo `Sobreviviendo a la Carrera/`: Setup Project,
  Generate Test Rooms, Configure Sprites, Create Enemy Prefabs, Create Boss
  Prefabs y Validate Project, todas idempotentes y no destructivas.
- **Validación**: compilación batch, herramientas de proyecto y smoke test del
  flujo completo, incluida una carrera de las cinco zonas hasta la victoria.

### En curso / pendiente

- Integración de los spritesheets definitivos. El proyecto conserva los
  placeholders geométricos porque el arte disponible (Kyros) cubre idle, carrera,
  espada, estocada, giro y daño, pero no el conjunto completo de animaciones ni
  los cinco jefes. La herramienta **Configure Sprites** ya prepara la importación
  (cuadrícula variable, pivote, PPU, filtro Point y sin compresión).
- Pulido visual y de efectos; la lógica y la UI están completas y validadas.
- Ajuste fino de balance (costes, vida y daño) con partidas reales.

## 3. Arquitectura

### Capas

- `Core/`: `GameManager` (bucle de carrera), `DemoBootstrap`, `GameInput`,
  `CameraRig`, `DifficultyManager`, `DifficultySettings`, `MetaProgress`,
  `ZoneDefinition`, materiales, geometría y efectos.
- `Player/`: `PlayerController`, `PlayerStats`, `PlayerVisuals`.
- `Enemies/`: `EnemyController`, `EnemyDefinition`, `EnemyVisuals`,
  `BossController`, `BossVisuals`, proyectiles y zonas de peligro.
- `Combat/`: `Health`, `CharacterFlash`.
- `Progression/`: `TemporaryUpgrade`, catálogo y `RunModifiers`.
- `Save/`: `SaveData`, `SaveManager`.
- `Environment/`: `ArenaBuilder`, `ArenaTheme`, `ArenaProps`.
- `UI/`: `HUD`, `MenuUI`, `UIFactory`.
- `Editor/`: `DemoSceneBuilder`, `DemoSmokeTest` y `ProjectTools` (herramientas
  de proyecto y ventana de importación de sprites).

### Decisiones clave

- Todo se genera en tiempo de ejecución para no depender de prefabs ni de arte
  importado; los placeholders se pueden sustituir sin reescribir la lógica.
- Una única tabla de fórmulas (`PlayerStats`) evita duplicar valores entre
  combate, HUD y tienda.
- La persistencia usa JSON versionado en lugar de `PlayerPrefs`, con migración
  única del perfil antiguo.
- Las mejoras temporales viven en `RunModifiers` y se reinician en cada carrera.
- La dificultad se consulta en el momento de generar cada enemigo.
- El orden de zonas y los props usan una semilla explícita (`RunSeed`) para que
  las pruebas sean reproducibles; el anfiteatro siempre queda al final.
- Los jefes se cuentan al morir (`RecordBossDefeated`) y no se vuelven a sumar al
  cerrar la carrera, evitando duplicaciones en las estadísticas de por vida.

## 4. Fases

### Fase 1 — Análisis y base (completada)

- Revisión de la demo existente y de los recursos disponibles.
- Definición de arquitectura y flujo roguelite.
- Conservación del campus grande y de la cámara tres cuartos.

### Fase 2 — Persistencia y progresión (completada)

- `SaveData` v2 con siete mejoras y estadísticas de por vida.
- `SaveManager` con escritura atómica, respaldo, cuarentena y migración.
- `MetaProgress` como fachada de monedas y mejoras permanentes.
- `PlayerStats`, `TemporaryUpgrade`, catálogo y `RunModifiers`.

### Fase 3 — Enemigos, jefes y dificultad (completada)

- `EnemyDefinition` con cinco arquetipos y sesgo por zona.
- `EnemyController` con estados, élites y escalado por dificultad.
- `BossController` con dos fases, habilidades por zona y telegrafías.
- `DifficultyManager` y `DifficultySettings` configurables.

### Fase 4 — Bucle de carrera y UI (completada)

- `GameManager` con estados de menú, sala segura, juego, jefe, mejora, pausa,
  derrota y victoria.
- Salas de combate con puertas selladas y avance por zona.
- `MenuUI` con menú principal, sala segura (tienda, estadísticas actuales,
  profesores y configuración), pausa, configuración, créditos y elección de
  mejora temporal.
- HUD ampliado con tiempo, zona, salas, impulso dinámico y estadísticas finales.
- Pantallas de derrota y victoria con tiempo, víctimas, jefes, zona y monedas.
- Semilla de carrera reproducible y registro del orden de zonas.

### Fase 5 — Validación (completada)

- Compilación batch de Unity sin errores en esa fase.
- Smoke test del flujo completo, muerte/reinicio, persistencia JSON y carrera
  completa de las cinco zonas hasta la victoria en esa fase.
- `Validate Project` sin errores: 5 zonas, 5 enemigos, 12 mejoras temporales y 7
  permanentes.
- `Setup Project` ejecutado en batch; creó `DifficultySettings` y confirmó que es
  idempotente.
- Actualización de `README.md` y de este plan.

### Fase 6 — Herramientas de editor (completada)

Menú `Sobreviviendo a la Carrera/` con acciones seguras, reutilizables e
idempotentes:

- **Setup Project**: crea/ajusta carpetas, escena, configuración de jugador y
  recursos por defecto sin sobrescribir datos del usuario.
- **Generate Test Rooms**: genera salas de prueba con semilla fija.
- **Configure Sprites**: importa y configura spritesheets (cuadrículas
  variables, pivotes, píxeles por unidad, filtro Point, sin compresión).
- **Create Enemy Prefabs**: crea definiciones `.asset` y prefabs de los cinco
  arquetipos a partir de las definiciones por defecto.
- **Create Boss Prefabs**: crea prefabs provisionales de los cinco jefes.
- **Validate Project**: informa de errores de configuración y recursos faltantes
  sin modificar el proyecto.

### Fase 7 — Cierre (en curso)

- Ajuste de dificultad y economía con partidas reales.
- Prueba manual de la carrera completa de las cinco zonas.
- Revisión de texto en español y créditos.
- Integración opcional de los spritesheets definitivos y pulido visual.
- Limpieza de advertencias no bloqueantes (`FindFirstObjectByType` en el smoke
  test de editor).

## 5. Criterios de aceptación

- El proyecto abre y compila sin errores.
- El menú principal aparece al iniciar.
- La sala segura permite iniciar carrera, comprar mejoras, consultar estadísticas
  y profesores, abrir configuración y volver al menú.
- Una carrera genera un recorrido válido y reproducible con semilla, con el
  anfiteatro final al final.
- El combate, las monedas y las mejoras temporales funcionan.
- Cada zona termina con su profesor-jefe y su recompensa.
- Al morir se vuelve a la sala segura conservando las monedas.
- Las mejoras permanentes se pueden comprar y persisten tras reiniciar.
- Tras superar las cinco zonas aparece la pantalla de graduación/victoria.
- El perfil se guarda en JSON y tolera archivos ausentes o corruptos.
- Las estadísticas de por vida no duplican jefes ni monedas.

## 6. Registro de validación

- **Compilación batch (última copia de validación):** sin `error CS`.
- **Smoke test (`DemoSmokeTest.RunBatch`, última ejecución):** recorre menú, sala
  segura, profesores, configuración, carrera con semilla fija, combate, monedas,
  mejora temporal, jefe, avance de zona, muerte, reinicio y una carrera completa
  de cinco zonas hasta la pantalla de victoria. Confirma la persistencia
  (`1 victoria, 6 jefes, 206 monedas`), que Gioberty usa `PacketStorm`/`LagSpike`
  y que los props registran obstáculos. El proceso termina con código 1 por una
  excepción de `UnityEditor.Search.SearchDatabase` al inicializar el índice del
  editor; no hubo fallos en las comprobaciones del juego.
- **Validate Project:** sin errores. Resultado: 5 zonas, 5 enemigos, 12 mejoras
  temporales y 7 permanentes.
- **Setup Project:** ejecutado en batch; la escena existente no se modificó y se
  creó `Assets/RogueLiteDemo/Resources/DifficultySettings.asset`.
- **Corrección validada:** los jefes se contaban dos veces (al morir y al cerrar
  la carrera). Ahora el smoke test verifica el recuento exacto: 6 jefes tras una
  muerte con 1 jefe y una carrera completa con 5.
- **Recogida de monedas validada:** el smoke test ya no asume una recompensa
  instantánea; espera a que la moneda soltada por el enemigo llegue al jugador,
  comprueba el aumento de monedas y que el JSON se haya escrito. `CoinPickup`
  limita la vida del efecto (1,6 s) y cobra la moneda al morir o al terminar la
  carrera, de modo que nunca se pierde ni se duplica.
- **Validación previa (fase anterior):** smoke test batch con código de salida 0
  y mensaje `[RogueLiteDemo] Smoke test passed.`
