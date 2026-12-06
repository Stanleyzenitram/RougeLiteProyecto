# EL DESCENSO — Demo roguelite (Hades-like)

Demo jugable de combate roguelite en tercera persona con vista isométrica 3/4.
Todo el arte está hecho con **figuras geométricas generadas en tiempo de ejecución**
(cubos, cilindros, conos, octaedros y mallas creadas por código) para que después
puedas sustituirlo por modelos reales sin tocar la lógica de juego.

- **Unity:** 6000.6.0f1
- **Render:** URP 17.6.0
- **Input:** Input System 1.20.0 (solo New Input System)
- **Escena:** `Assets/Scenes/RogueLiteDemo.unity`
- **Código:** `Assets/RogueLiteDemo/`

No se ha hecho ningún commit: el control de versiones queda en tus manos.

![Vista previa de la arena](Docs/preview.png)

---

## Cómo abrir y jugar

1. Abre el proyecto con **Unity 6000.6.0f1**.
2. En el menú superior: **RogueLite ▸ Demo ▸ Open Demo Scene**.
   También puedes abrir directamente `Assets/Scenes/RogueLiteDemo.unity`.
3. Pulsa **Play**.

La escena solo contiene un objeto `DemoBootstrap`. Absolutamente todo lo demás
(arena, jugador, enemigo, HUD, cámara, luces, audio y efectos) se construye en
`Start()` mediante `GameManager`, así que la escena se puede regenerar o borrar
sin miedo.

### Regenerar la escena

- Menú **RogueLite ▸ Demo ▸ Create Demo Scene**.
- O en batchmode:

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
| Atacar (combo de 3) | Clic izquierdo / `J` | Botón Oeste (X / Cuadrado) |
| Esquivar (2 cargas, invulnerable) | `Espacio` / `Shift` | Botón Este / LB |
| Poder: CASTIGO DE ZEUS | `E` / Clic derecho | Botón Norte (Y / Triángulo) / RT |
| Reiniciar partida | `R` | Start / Select |
| Silenciar audio | `M` | — |

El ataque encadena tres golpes (el tercero hace más daño y empuja más).
El dash da invulnerabilidad breve y recarga una carga cada 1,15 s.
El poder golpea en un radio amplio, aturde al enemigo y tiene 7 s de recarga.

---

## Qué incluye la demo

- **Arena procedural:** suelo circular de piedra con vetas, emblema dorado,
  muro segmentado, columnas con cristales, braseros con luz parpadeante,
  obeliscos, rocas y cristales flotantes, anillos y niebla.
- **KYROS (jugador):** armadura marfil/bronce, acentos cian emisivos y capa
  carmesí; espada procedural; animación por código (paso, salto, combo, dash,
  muerte).
- **ESPECTRO ERRANTE (enemigo):** espectro flotante que orbita, telegrafía una
  embestida y se recupera; se tambalea con golpes ligeros y muere fragmentándose.
- **Poder CASTIGO DE ZEUS:** nova de rayos con destello, daño en área y
  aturdimiento.
- **Oleadas infinitas:** `oleada = bajas + 1`; un enemigo vivo a la vez, con vida
  creciente. Cada 3 bajas recuperas 10 de vida.
- **HUD completo:** vida, cargas de dash, recarga del poder, oleada, bajas,
  avisos y pantalla de muerte con reinicio.
- **Cámara:** seguimiento suave, sacudida por trauma, golpe de FOV y cámara de
  muerte.
- **Audio procedural:** todos los SFX se sintetizan al arrancar (sin assets
  externos). `M` silencia.
- **Reinicio in-place:** `R` reinicia la partida sin recargar la escena.

---

## Estructura

```
Assets/RogueLiteDemo/
├─ Editor/
│  ├─ DemoSceneBuilder.cs     Genera/abre la escena y la añade a Build Settings
│  └─ DemoSmokeTest.cs        Prueba automática en Play mode (solo editor)
├─ Resources/Shaders/
│  └─ Glow.shader             Shader aditivo/alfa para acentos emisivos
└─ Scripts/
   ├─ Core/
   │  ├─ DemoBootstrap.cs     Punto de entrada de la escena
   │  ├─ GameManager.cs       Dueño de la partida, oleadas, reinicio, hit-stop
   │  ├─ CameraRig.cs         Seguimiento, shake, FOV y cámara de muerte
   │  ├─ GameInput.cs         Lectura de teclado/ratón/mando
   │  ├─ DemoAudio.cs         SFX sintetizados
   │  ├─ GameFx.cs            Partículas, portales, rayos, daño flotante
   │  ├─ MaterialLibrary.cs   Paleta y fabricación de materiales
   │  ├─ Geo.cs               Primitivas y mallas generadas
   │  └─ ...                  Utilidades (Billboard, SlowSpin, Debris, etc.)
   ├─ Player/
   │  ├─ PlayerController.cs  Movimiento, dash, combo, poder, vida
   │  └─ PlayerVisuals.cs     Construcción y animación del cuerpo geométrico
   ├─ Enemies/
   │  ├─ EnemyController.cs   IA de espectro, embestida, daño y muerte
   │  └─ EnemyVisuals.cs      Cuerpo, capa, brazos y barra de vida
   ├─ Environment/
   │  └─ ArenaBuilder.cs      Construcción completa de la arena
   ├─ Combat/
   │  ├─ Health.cs
   │  └─ CharacterFlash.cs    Flash de material al recibir daño
   └─ UI/
      ├─ UIFactory.cs         Helpers de uGUI
      └─ HUD.cs               HUD y pantallas
```

### Flujo de arranque

```
DemoBootstrap.Start()
└─ GameManager.Create()
   ├─ MaterialLibrary
   ├─ ArenaBuilder.Build()      → suelo, muro, columnas, braseros, luces, niebla
   ├─ DemoAudio.Create()
   ├─ CameraRig.Create()
   ├─ HUD.Create()
   ├─ PlayerController (KYROS)
   └─ primera oleada tras 1,5 s
```

`GameManager` es el punto único de acceso (`GameManager.Instance`) para
materiales, FX, HUD, cámara y audio. El movimiento es por transform (sin
Rigidbody) y se limita al radio de la arena (`GameManager.ArenaRadius`), lo que
hace el control muy predecible.

---

## Sustituir el arte geométrico por arte real

La lógica no depende de las mallas, solo de transforms y de unas pocas APIs.
Para cambiar el aspecto:

1. **Jugador:** reemplaza el contenido de `PlayerVisuals.Construct()` por tus
   modelos (hijos de `visual`) y adapta `Animate()` para mover los pivotes
   existentes (`legL`, `legR`, `armL`, `armR`, `capePivot`, `sword`, etc.).
   Conserva `Bind`, `Flash`, `Die`, `ResetVisual` y el componente
   `CharacterFlash` sobre el objeto visual.
2. **Enemigo:** mismo proceso en `EnemyVisuals.Construct()` / `Animate()`.
   Mantén `HideSpawnRing`, `Flash`, `Die` y `barRoot` si quieres conservar la
   barra de vida flotante.
3. **Arena:** `ArenaBuilder` es independiente; puedes sustituirlo por un prefab
   modelado o ir cambiando bloque a bloque. Solo respeta que el suelo esté a
   `y = 0` y que el área jugable tenga radio `ArenaRadius`.
4. **Materiales:** `MaterialLibrary` centraliza la paleta. Cambia ahí los colores
   y la intensidad emisiva, o asigna tus propios materiales.

Los objetos generados (mallas y materiales) se liberan al salir con
`DemoAssets.DisposeAll()` y `Geo.ReleaseGeneratedMeshes()`.

---

## Ajustes rápidos

| Qué | Dónde |
| --- | --- |
| Velocidad, dash, daño del combo | Constantes al inicio de `PlayerController.cs` |
| Daño/carga del poder | `PowerDamage`, `PowerCooldownMax` en `PlayerController.cs` |
| Vida del jugador | `Health` inicial en `PlayerController.Initialize()` |
| Vida, velocidad e IA del enemigo | Constantes y `ApplyWaveScaling()` en `EnemyController.cs` |
| Tamaño de la arena | `GameManager.ArenaRadius` |
| Número de columnas, muro, props | `ArenaBuilder.cs` |
| Colores y emisión | `MaterialLibrary.cs` |

---

## Validación automática

El proyecto incluye una prueba de humo de editor que abre la escena, entra en
Play, ejecuta dash/ataque/poder, mata al enemigo, mata al jugador, reinicia y
falla si aparece cualquier error o excepción:

- Menú **RogueLite ▸ Demo ▸ Run Smoke Test**.
- O en batchmode:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" `
  -batchmode `
  -projectPath "E:\UTESA\UTESA\VIDEOJUEGOS\JUEGOS\RougeLiteProyecto" `
  -executeMethod RogueLiteDemo.DemoSmokeTest.RunBatch `
  -logFile -
```

La última ejecución terminó con **ExitCode 0** («Smoke test passed»).

---

## Notas

- No se ha creado ningún commit.
- No hay assets externos: mallas, materiales, fuentes y sonidos se generan o se
  cargan de recursos integrados de Unity.
- El HUD usa `LegacyRuntime.ttf` para no depender de TextMeshPro.
- Si cambias la resolución o el aspect ratio, el HUD está anclado y se adapta.
