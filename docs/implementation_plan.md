# Plan de Implementación — BlueSpheresGame (Sonic 3 Special Stage en Unity)

## Objetivo

Crear una adaptación jugable, modular y robusta del **Special Stage (Blue Spheres) de Sonic 3** en Unity **6.7 LTS (`6000.7.1f1`, URP 17.7.0, New Input System 6.7.0)** en `BlueSpheresGame/`.

El juego opera lógicamente sobre una **cuadrícula 2D toroidal sin alturas** donde el personaje avanza sin posibilidad de detenerse, pero se representa en **3D como una gran esfera** con suelo de cuadrícula alterna (blanco + naranja/rojo/verde/azul según nivel) y sprites retro para personaje e ítems.

---

## Decisiones de Diseño

- **Giro clásico en cuadrícula (`90°` con Input Buffering)**: El personaje avanza continuamente por los carriles de la cuadrícula y encola giros de `90°` que se ejecutan exactamente en la siguiente intersección.
- **Física lógica 2D manifestada en 3D**: Los prefabs de Personaje e Ítems viven en el plano lógico `XZ` con `SphereCollider` (`isTrigger = true`; `Rigidbody` cinemático y `center.y` dinámico durante el salto en el personaje) y envoltura continua en `[-0.5, Size - 0.5)` para evitar cortes en los bordes toroidales. Los nodos hijos visuales y el shader del suelo aplican la misma proyección esférica de radio `R`.
- **Sprites retro 16-bit propios**: Generador de Editor que produce sprites PNG de `64×64` con canal alfa limpio para todas las esferas, anillos animados, personaje corriendo/saltando y sombras.
- **UI sin dependencia de TMP Essentials**: Uso de `UnityEngine.UI.Text` con la fuente integrada `LegacyRuntime.ttf` para garantizar renderizado inmediato en proyectos nuevos de Unity 6.

---

## Arquitectura

```mermaid
flowchart TD
    Core["BlueSpheres.Core (C# puro)<br/>GridTypes, BlueSpheresBoard, EnclosureSolver,<br/>SpeedProgression, JumpArcModel, SphericalProjection, StageLayoutParser"]
    Stage["BlueSpheres.Runtime / Stage<br/>StageThemePalette, StageLayoutAsset, SphericalGroundRenderer,<br/>StageCameraRig, StageController + SphericalCheckerboard.shader"]
    Items["BlueSpheres.Runtime / Items<br/>StageItemBase, BlueSphereItem, RedSphereItem, BumperSphereItem, RingItem"]
    Character["BlueSpheres.Runtime / Character<br/>PlayerController, PlayerAnimatorView"]
    UI["BlueSpheres.Runtime / UI<br/>HudView, GameStateOverlay"]
    Editor["BlueSpheres.Editor<br/>SpriteAssetGenerator, ProjectSetupBuilder"]
    Tests["Tests (EditMode & PlayMode)<br/>23 EditMode + 5 PlayMode"]

    Stage --> Core
    Items --> Core
    Character --> Core
    UI --> Core
    Stage --> Items
    Stage --> Character
    Stage --> UI
    Editor --> Stage
    Editor --> Items
    Editor --> Character
    Editor --> UI
    Tests --> Core
    Tests --> Stage
    Tests --> Character
    Tests --> Items
```

### Proyección Esférica (2D Toroidal → Gran Esfera 3D)

Para cada punto a desplazamiento toroidal relativo `(dx, dz)` respecto al personaje en el polo superior de la esfera de radio `R`:

$$d = \sqrt{dx^2 + dz^2}, \qquad \theta = \frac{d}{R}$$

$$\text{curvedX} = \frac{dx}{d}\,(R + y)\sin\theta, \qquad \text{curvedZ} = \frac{dz}{d}\,(R + y)\sin\theta, \qquad \text{curvedY} = (R + y)\cos\theta - R$$

### Algoritmo de Encierro a Anillos (`EnclosureSolver`)

1. Al convertir una esfera azul en roja en `(rx, ry)`, se inspeccionan sus **8 vecinos** (incluidas diagonales, para cubrir cierres sobre una esquina).
2. Por cada componente 8-conectada `B` de esferas azules adyacentes, se verifica que **todos** los 8 vecinos de cada celda de `B` sean `BlueSphere` (en `B`) o `RedSphere` (sin tocar `Empty`, `Ring` ni `Bumper`) y con al menos 8 celdas rojas de contorno en tableros `≥ 3×3`.
3. Si se cumple, todo `B` y el conjunto exacto `BorderRed` (celdas rojas 8-adyacentes a `B`, sin alterar rojas sueltas externas) se convierten en `Ring` y `RemainingBlueSpheres` descuenta `B.Count` automáticamente.

---

## Estructura de Archivos

### Configuración de Paquetes
- `BlueSpheresGame/Packages/manifest.json`: declaración explícita de `com.unity.test-framework` `1.9.0`.

### Capa Core (`BlueSpheresGame/Assets/BlueSpheres/Scripts/Core/`)
- `BlueSpheres.Core.asmdef`
- `GridTypes.cs`
- `EnclosureSolver.cs`
- `BlueSpheresBoard.cs`
- `SpeedProgression.cs`
- `JumpArcModel.cs`
- `SphericalProjection.cs`
- `StageLayoutParser.cs`

### Shader y Capa Runtime (`BlueSpheresGame/Assets/BlueSpheres/`)
- `Shaders/SphericalCheckerboard.shader`
- `Scripts/Runtime/BlueSpheres.Runtime.asmdef`
- **Escenario**: `StageThemePalette.cs`, `StageLayoutAsset.cs`, `SphericalGroundRenderer.cs`, `StageCameraRig.cs`, `StageController.cs`
- **Ítems**: `StageItemBase.cs`, `BlueSphereItem.cs`, `RedSphereItem.cs`, `BumperSphereItem.cs`, `RingItem.cs`
- **Personaje**: `PlayerController.cs`, `PlayerAnimatorView.cs`
- **UI**: `HudView.cs`, `GameStateOverlay.cs`

### Editor, Sprites, Prefabs y Escena
- `Scripts/Editor/BlueSpheres.Editor.asmdef`
- `Scripts/Editor/SpriteAssetGenerator.cs`
- `Scripts/Editor/ProjectSetupBuilder.cs`
- Escena generada: `BlueSpheresGame/Assets/Scenes/TestRoom.unity`

### Tests (`BlueSpheresGame/Assets/BlueSpheres/Tests/`)
- **EditMode**: `BlueSpheresBoardTests.cs`, `EnclosureSolverTests.cs`, `SpeedProgressionTests.cs`, `JumpArcModelTests.cs`, `SphericalProjectionTests.cs`, `StageLayoutParserTests.cs`
- **PlayMode**: `PlayerCollisionAndMovementPlayModeTests.cs`

---

## Plan de Verificación

1. Generación completa por Unity CLI batchmode (`-executeMethod BlueSpheres.Editor.ProjectSetupBuilder.GenerateAllFromBatchmode`).
2. Ejecución de suites `EditMode` y `PlayMode` en Unity Test Framework (`-runTests -testPlatform EditMode` y `-testPlatform PlayMode`).
3. Verificación manual interactiva en `BlueSpheresGame/Assets/Scenes/TestRoom.unity`.
