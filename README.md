# SOBREVIVIENDO A LA CARRERA — Roguelite de acción (Hades-like)

Roguelite de acción 2.5D con vista elevada en tres cuartos, ambientado en un
campus universitario ficticio de **UTESA**, dentro de la carrera de **Ingeniería
en Sistemas Computacionales**. Cruza cinco zonas del campus, derrota a los
profesores que las custodian y completa la carrera. Al morir empiezas una carrera
nueva, pero las monedas y las mejoras permanentes se conservan.

Kyros usa las hojas de reposo, carrera y ataque en ocho direcciones. Los cinco
enemigos tienen siluetas distintas. Iván, Gioberty, Fausto y Santana llevan ropa
y efectos de su asignatura, con poses de movimiento, ataque, daño y derrota.
El profesor invitado conserva su toga. Las fachadas crema, cornisas verdes,
marquesinas doradas y gradas del anfiteatro toman como referencia el campus de UTESA.
Los adoquines y árboles se dibujan con sprites sobre el campus
3D. El arte usado por el juego está en `Assets/RogueLiteDemo/Resources/CampusPixels/`.

Haz clic en las opciones de los menús, las filas de la tienda y las tarjetas
de recompensa. Las opciones no muestran números en pantalla; los atajos de
teclado siguen disponibles como alternativa.

- **Unity:** 6000.6.0f1
- **Render:** URP 17.6.0
- **Input:** Input System (solo New Input System)
- **Escena:** `Assets/Scenes/RogueLiteDemo.unity`
- **Código:** `Assets/RogueLiteDemo/`
- **Plan de desarrollo:** `DEVELOPMENT_PLAN.md`

No se ha hecho ningún commit: el control de versiones queda en tus manos.

---

## Cómo abrir y jugar

1. Abre el proyecto con **Unity 6000.6.0f1**.
2. Menú **RogueLite ▸ Demo ▸ Open Demo Scene** (o abre
   `Assets/Scenes/RogueLiteDemo.unity`).
3. Pulsa **Play**.

La escena solo contiene un objeto `DemoBootstrap`. Todo lo demás (campus,
jugador, enemigos, jefes, cámara, luces, audio, HUD y menús) se construye en
`Start()` mediante `GameManager`.

### Herramientas de proyecto

El menú **Sobreviviendo a la Carrera** agrupa las herramientas de editor:

| Acción | Qué hace |
| --- | --- |
| **Setup Project** | Crea carpetas, escena, ajustes de producto y el recurso `DifficultySettings` si faltan. No sobrescribe recursos existentes. |
| **Generate Test Rooms** | Genera un prefab con marcadores de las tres salas de combate, el jefe y sus puntos de aparición. |
| **Configure Sprites** | Abre una ventana para importar spritesheets con cuadrícula variable, pivote, píxeles por unidad, filtro Point y sin compresión. |
| **Create Enemy Prefabs** | Crea definiciones `.asset` y prefabs provisionales de los cinco enemigos. |
| **Create Boss Prefabs** | Crea prefabs provisionales de los cinco profesores-jefe. |
| **Validate Project** | Comprueba escena, zonas, jefes, enemigos, mejoras y permisos de guardado sin modificar el proyecto. |

También se mantienen los accesos **RogueLite ▸ Demo ▸ Create/Open Demo Scene** y
**RogueLite ▸ Demo ▸ Run Smoke Test**.

### Regenerar la escena

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "E:\UTESA\UTESA\VIDEOJUEGOS\JUEGOS\RougeLiteProyecto" `
  -executeMethod RogueLiteDemo.DemoSceneBuilder.CreateDemoSceneBatch `
  -logFile -
```

---

## Controles

| Acción | Teclado / Ratón | Mando |
| --- | --- | --- |
| Mover | `WASD` / flechas | Stick izquierdo |
| Atacar (combo de 3) | Clic izquierdo / `J` | Botón Oeste |
| Esquivar (invulnerable) | `Espacio` / `Shift` | Botón Este / LB |
| Habilidad especial | `E` / Clic derecho | Botón Norte / RT |
| Pausa | `Esc` / `P` | Start |
| Comprar mejora permanente (atajo; también se puede clicar) | `1` a `7` | — |
| Ver profesores (atajo; también se puede clicar) | `8` | — |
| Configuración (atajo; también se puede clicar) | `9` | — |
| Elegir mejora temporal (atajo; también se puede clicar) | `1`, `2` o `3` | — |
| Confirmar / iniciar carrera | `Enter` / `Espacio` | Sur |
| Volver | `Esc` / `Retroceso` | Este |
| Silenciar audio | `M` | — |

El combo encadena tres golpes (el tercero hace más daño y empuja más). El impulso
otorga invulnerabilidad breve y recarga cargas con el tiempo; algunas mejoras
temporales añaden cargas extra. La habilidad especial golpea en área, aturde y
tiene enfriamiento.

---

## Bucle de juego

1. **Menú principal:** Nueva partida, Continuar (si hay progreso), Configuración,
   Créditos y Salir.
2. **Sala segura:** no hay enemigos. Permite iniciar la carrera, comprar mejoras
   permanentes con clic (atajos `1` a `7`), consultar las estadísticas actuales
   del personaje, ver la información de los cinco profesores, abrir la
   configuración y volver al menú principal.
3. **Carrera:** cada zona tiene tres salas de combate. Las puertas permanecen
   cerradas mientras queden enemigos. Al despejar una sala se ofrece una
   **mejora temporal** entre tres opciones.
4. **Jefe:** tras la tercera sala aparece el profesor de la zona, con dos fases,
   telegrafías y habilidades propias.
5. **Avance:** al derrotar al jefe se elige otra mejora temporal y se pasa a la
   siguiente zona con la vida parcialmente restaurada.
6. **Final:** el anfiteatro siempre es la última zona. Al superarlo aparece la
   pantalla de graduación/victoria.
7. **Derrota:** al morir se muestra el resumen (tiempo, víctimas, jefes, zona y
   monedas) y se vuelve a la sala segura conservando las monedas.

### Zonas y profesores

| Zona | Materia | Jefe | Estilo |
| --- | --- | --- | --- |
| Aulas de Proyectos | Programación II | **Fausto** | Ráfaga de código y zonas de peligro |
| Laboratorio de Redes y Telecomunicaciones | Redes y Ciberseguridad | **Gioberty** | Ping masivo y paquetes perdidos |
| Edificio de Ingeniería | Ingeniería de Software | **Santana** | Invocación de esbirros, onda y zonas de peligro |
| Laboratorio de Programación | Estructura de Datos | **Iván** | Ráfaga, invocación y zonas de peligro |
| Anfiteatro | Seminario Final | **Profesor Invitado** | Jefe final provisional, reemplazable |

El orden de las cuatro zonas intermedias se baraja en cada carrera; el
anfiteatro siempre queda al final. Cada zona recolorea iluminación, niebla,
emblema y ventanas, y reparte props característicos por el campus.

### Semillas de carrera

Cada carrera usa una semilla que determina el orden de las zonas, la
distribución de props y las tiradas de aparición de enemigos. La semilla se
imprime en la consola (`Run N · semilla … · ZONA > ZONA > …`) para poder
reproducir una partida durante las pruebas. Desde código se puede iniciar una
carrera concreta con `GameManager.StartRunFromSafeRoom(int seed)`; la misma
semilla produce el mismo recorrido y el anfiteatro sigue quedando al final.

### Enemigos

- **Espectro errante**: enemigo cuerpo a cuerpo de la demo original.
- **Error de compilación**: atacante a distancia.
- **Virus informático**: rápido y errático.
- **Firewall**: tanque lento y resistente.
- **Proyecto atrasado**: golpeador pesado.

Las variantes **élite** tienen más vida, daño y recompensa. La dificultad escala
con el tiempo de carrera, la zona y la sala, y nunca modifica enemigos ya
generados. Al caer, los enemigos **sueltan monedas** que flotan y giran en el
lugar; cuando el jugador se acerca, vuelan hacia él y se confirman con un aviso
y un sonido. Las monedas se contabilizan una sola vez, se conservan al morir y
nunca se pierden en las transiciones de sala o de zona.

### Mejoras permanentes

Se compran en la sala segura (o tras terminar una carrera) con las teclas `1` a
`7`. Cada una tiene **5 niveles** y un coste creciente (`30 + 30` por nivel):

| Tecla | Mejora | Efecto por nivel |
| --- | --- | --- |
| `1` | Vitalidad | +18 de vida máxima |
| `2` | Ataque | +12 % de daño |
| `3` | Defensa | +6 % de daño reducido |
| `4` | Velocidad | +4,5 % de velocidad |
| `5` | Impulso | -6 % de recarga del impulso |
| `6` | Crítico | +3 % de probabilidad de crítico |
| `7` | Habilidad | +10 % de daño de la habilidad especial |

### Mejoras temporales

Se eligen de tres en tres al despejar salas y al derrotar jefes. Solo duran la
carrera actual: se pierden al morir o al ganar. El catálogo incluye daño,
velocidad de ataque, vida máxima, crítico, daño crítico, habilidad, movimiento,
carga extra de impulso, robo de vida, regeneración, radio de habilidad y monedas.
Cada mejora tiene un límite de acumulaciones configurable.

---

## Persistencia

El perfil se guarda en **JSON versionado** dentro de
`Application.persistentDataPath`:

- Archivo principal: `sobreviviendo_sac.json`.
- Copia de seguridad: `sobreviviendo_sac.json.bak`.
- Archivo corrupto: se mueve a `sobreviviendo_sac.json.corrupt` y se empieza un
  perfil nuevo.
- La escritura es atómica mediante un archivo `.tmp`.

Se guardan monedas, niveles de las siete mejoras, estadísticas de por vida
(carreras, victorias, jefes, bajas, tiempo total, mejor tiempo, zona máxima,
monedas totales) y ajustes (sonido y sacudida de cámara). La primera vez se
importan automáticamente las antiguas claves `SAC.*` de `PlayerPrefs`.

No se guardan referencias a `GameObject` ni a la escena, y no se reanuda una
carrera activa: al reiniciar se empieza desde la sala segura.

---

## Qué incluye

- **Campus amplio:** plaza central con emblema, avenidas, caminos diagonales,
  muro perimetral con cuatro puertas, columnas, braseros, edificios académicos
  alejados del área de combate (radio 46), obeliscos, rocas y cristales
  flotantes (radio jugable de 32 unidades).
- **Colisiones de entorno:** los props de cada zona y los elementos alcanzables
  del campus (palmas, árboles, braseros, pilares, bancos, jardineras, puesto y
  directorio) registran obstáculos; jugador, enemigos y jefes los rodean en
  lugar de atravesarlos.
- **Salas de combate por sector:** tres arenas por zona con puertas selladas
  mientras haya enemigos, marcadores de radio y transiciones con recompensa.
- **Jefes de dos fases:** habilidades data-driven por zona, invocación de
  esbirros, zonas de peligro, ondas y ráfagas, con barra de vida dedicada.
  Gioberty ataca con **ping masivo** (anillo de paquetes) y **paquetes
  perdidos** (zonas de retardo).
- **Jugador completo:** movimiento, combo, habilidad, esquiva con i-frames,
  críticos, retroceso, hitstop ligero, números de daño, regeneración y robo de
  vida según mejoras.
- **Dificultad dinámica:** escala con tiempo, zona y sala; élites configurables.
- **Menús completos en español:** menú principal, sala segura con estadísticas
  actuales e información de los cinco profesores, pausa, configuración,
  créditos, selección de mejora temporal, derrota y victoria.
- **HUD:** vida, cargas de impulso, recarga de habilidad, zona, sala, objetivo,
  monedas, avisos, barra de jefe y estadísticas finales.
- **Cámara:** seguimiento suave, sacudida por trauma, golpe de FOV y cámara de
  muerte, con opción de desactivar la sacudida.
- **Audio procedural:** los SFX se sintetizan al arrancar; `M` silencia.

---

## Estructura

```
Assets/RogueLiteDemo/
├─ Editor/
│  ├─ DemoSceneBuilder.cs     Genera/abre la escena y la añade a Build Settings
│  ├─ DemoSmokeTest.cs        Prueba automática del flujo completo
│  └─ ProjectTools.cs         Herramientas de proyecto y ventana de sprites
├─ Resources/Shaders/
│  └─ Glow.shader             Shader aditivo/alfa para acentos emisivos
└─ Scripts/
   ├─ Core/
   │  ├─ DemoBootstrap.cs     Punto de entrada de la escena
   │  ├─ GameManager.cs       Menús, carrera, salas, jefes, mejoras y final
   │  ├─ MetaProgress.cs      Monedas y mejoras permanentes
   │  ├─ DifficultyManager.cs Escalado por tiempo, zona y sala
   │  ├─ DifficultySettings.cs Recurso opcional de dificultad
   │  ├─ ZoneDefinition.cs    Zonas, jefes, habilidades y orden de carrera
   │  ├─ CameraRig.cs         Seguimiento, shake, FOV y cámara de muerte
   │  ├─ GameInput.cs         Lectura de teclado/ratón/mando
   │  ├─ DemoAudio.cs         SFX sintetizados
   │  ├─ GameFx.cs            Partículas, portales, rayos y números de daño
   │  ├─ MaterialLibrary.cs   Paleta y fabricación de materiales
   │  ├─ Geo.cs               Primitivas y mallas generadas
   │  └─ ...                  Utilidades (Billboard, SlowSpin, Debris, etc.)
   ├─ Player/
   │  ├─ PlayerController.cs  Movimiento, dash, combo, habilidad y vida
   │  ├─ PlayerStats.cs       Tabla única de estadísticas derivadas
   │  └─ PlayerVisuals.cs     Cuerpo geométrico y animación
   ├─ Enemies/
   │  ├─ EnemyDefinition.cs   Cinco arquetipos y selección por zona
   │  ├─ EnemyController.cs   Máquina de estados, élites y ataques
   │  ├─ EnemyVisuals.cs      Cuerpo, capa, brazos y barra de vida
   │  ├─ BossController.cs    IA de dos fases y habilidades por zona
   │  ├─ BossVisuals.cs       Toga, birrete, núcleo y fragmentos orbitales
   │  ├─ BossProjectile.cs    Proyectiles de las ráfagas
   │  ├─ BossZone.cs          Zonas de peligro telegrafiadas
   │  ├─ EnemyProjectile.cs   Proyectiles de enemigos a distancia
   │  └─ Shockwave.cs         Ondas expansivas
   ├─ Combat/
   │  ├─ Health.cs
   │  └─ CharacterFlash.cs    Flash de material al recibir daño
   ├─ Progression/
   │  ├─ TemporaryUpgrade.cs  Catálogo de mejoras de carrera
   │  └─ RunModifiers.cs      Acumulaciones y bonificaciones de la carrera
   ├─ Save/
   │  ├─ SaveData.cs          Esquema serializable versionado
   │  └─ SaveManager.cs       JSON atómico, respaldo y cuarentena
   ├─ Environment/
   │  ├─ ArenaBuilder.cs      Construcción del mapa del campus
   │  ├─ ArenaTheme.cs        Recoloreado de luces, niebla y emblema
   │  └─ ArenaProps.cs        Props procedurales por zona
   └─ UI/
      ├─ UIFactory.cs         Helpers de uGUI
      ├─ MenuUI.cs            Menús, sala segura y mejoras temporales
      └─ HUD.cs               HUD, avisos y resumen de fin de carrera
```

### Flujo de arranque

```
DemoBootstrap.Start()
└─ GameManager.Create()
   ├─ MaterialLibrary
   ├─ ArenaBuilder.Build()      → campus base + ArenaTheme + ArenaProps
   ├─ DemoAudio.Create()
   ├─ CameraRig.Create()
   ├─ HUD.Create()
   ├─ MenuUI.Create()
   ├─ PlayerController (estudiante)
   └─ EnterMainMenu()
      └─ (al iniciar carrera) StartRunFromSafeRoom()
         ├─ ZoneDefinition.CreateRunOrder()   → 5 zonas, anfiteatro al final
         ├─ DifficultyManager.ResetRun()
         └─ BuildZone(0, true) → BeginRoom(0)
```

`GameManager` es el punto único de acceso (`GameManager.Instance`) para
materiales, FX, HUD, cámara, audio, zona actual y objetivos. El movimiento es por
transform (sin Rigidbody) y se limita al radio de la sala o del campus.

---

## Sustituir el arte geométrico por arte real

La lógica no depende de las mallas, solo de transforms y de unas pocas APIs.

1. **Jugador:** reemplaza `PlayerVisuals.Construct()` por tus modelos y adapta
   `Animate()` a los pivotes existentes. Conserva `Bind`, `Flash`, `Die`,
   `ResetVisual` y el componente `CharacterFlash`.
2. **Enemigo:** mismo proceso en `EnemyVisuals.Construct()` / `Animate()`.
   Mantén `HideSpawnRing`, `Flash`, `Die` y `barRoot` si quieres conservar la
   barra de vida flotante.
3. **Jefes:** sustituye `BossVisuals.Construct()` y `Animate()` manteniendo
   `Bind`, `Flash` y `Die`. La IA y los ataques viven en `BossController`.
4. **Arena:** `ArenaBuilder` es independiente; puedes sustituirlo por un prefab
   modelado. Los props están en `ArenaProps`. Respeta el suelo en `y = 0` y el
   radio jugable (`ArenaRadius` / radio de sala).
5. **Sprites:** usa **Sobreviviendo a la Carrera ▸ Configure Sprites** para
   cortar hojas con cuadrícula variable, filtro Point, sin compresión y pivote
   configurable.
6. **Materiales:** `MaterialLibrary` centraliza la paleta y la emisión.

Los objetos generados se liberan al salir con `DemoAssets.DisposeAll()` y
`Geo.ReleaseGeneratedMeshes()`.

---

## Ajustes rápidos

| Qué | Dónde |
| --- | --- |
| Zonas, jefes, colores y estadísticas | `ZoneDefinition.cs` |
| Coste y efecto de las mejoras permanentes | `MetaProgress.cs` |
| Catálogo de mejoras temporales | `TemporaryUpgrade.cs` |
| Fórmulas de estadísticas del jugador | `PlayerStats.cs` |
| Enemigos y arquetipos | `EnemyDefinition.cs` |
| Curva de dificultad | `DifficultySettings` + `DifficultyManager.cs` |
| Salas por zona y transiciones | `GameManager.cs` |
| Vida, daño y patrones de jefes | `BossController` + `ZoneDefinition.All` |
| Tamaño del campus | `GameManager.ArenaRadius` |
| Props de cada zona | `ArenaProps.cs` |
| Colores y emisión base | `MaterialLibrary.cs` |

---

## Validación automática

La prueba de humo abre la escena, entra en Play y recorre:

1. Menú principal visible.
2. Entrada a la sala segura, sin enemigos ni carrera generada.
3. Apertura de la información de profesores y de la configuración.
4. Inicio de carrera fijando una semilla de prueba reproducible.
5. Orden de zonas válido con el anfiteatro al final y reproducible desde la semilla.
6. Combate, dash, combo y habilidad.
7. Muerte de enemigo y monedas.
8. Mejora temporal tras la sala.
9. Segunda sala y aparición del jefe.
10. Muerte del jefe, recompensa y avance de zona.
11. Muerte del jugador y pantalla de derrota.
12. Reinicio en la primera zona conservando monedas.
13. Persistencia y recarga del perfil JSON.
14. Carrera completa por las cinco zonas con sus cinco jefes.
15. Pantalla de graduación/victoria con las estadísticas guardadas.
16. Recuento exacto de jefes sin duplicaciones y monedas conservadas.
17. Uso de las habilidades temáticas de Gioberty (ping masivo y paquetes perdidos).
18. Registro de obstáculos de los props del campus y de la zona.

El perfil JSON se respalda antes de la prueba y se restaura al terminar, de modo
que el progreso manual no se pierde.

- Menú **RogueLite ▸ Demo ▸ Run Smoke Test**.
- O en batchmode:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" `
  -batchmode `
  -projectPath "E:\UTESA\UTESA\VIDEOJUEGOS\JUEGOS\RougeLiteProyecto" `
  -executeMethod RogueLiteDemo.DemoSmokeTest.RunBatch `
  -logFile -
```

Última ejecución validada: la carrera completa de las cinco zonas llegó a la
pantalla de victoria y confirmó la persistencia (`1 victoria, 6 jefes, 206
monedas`), sin fallos en las comprobaciones de Gioberty ni en el registro de
colisiones. El proceso termina con código 1 por una excepción interna de
`UnityEditor.Search.SearchDatabase` al inicializar el índice del editor, ajena a
la lógica del juego. La validación de proyecto (`Sobreviviendo a la Carrera ▸
Validate Project`) termina sin errores: 5 zonas, 5 enemigos, 12 mejoras
temporales y 7 permanentes.

---

## Notas

- No se ha creado ningún commit.
- No hay dependencias externas: mallas, materiales, fuentes y sonidos se generan
  o se cargan de recursos integrados de Unity.
- El perfil se guarda en JSON versionado; `PlayerPrefs` solo se usa para migrar
  el progreso antiguo una vez.
- El HUD usa `LegacyRuntime.ttf` para no depender de TextMeshPro.
- Si cambias la resolución o el aspect ratio, el HUD está anclado y se adapta.
- Los sprites y mallas definitivos se integrarán más adelante; la lógica ya está
  separada de la geometría.
