# Walkthrough — BlueSpheresGame (Sonic 3 Special Stage)

## Cambios Realizados

Se ha implementado completamente el proyecto **BlueSpheresGame** en **Unity 6.7 LTS (`6000.7.1f1`, URP 17.7.0, New Input System)** respetando todas las reglas solicitadas y separando estrictamente la lógica de dominio, el escenario, los ítems, el personaje y la UI mediante Assembly Definitions.

### Capas de Código
- **Core (`BlueSpheres.Core`)**: lógica pura C# (`noEngineReferences: true`) con aritmética toroidal (`GridTypes.cs`), tablero y reglas (`BlueSpheresBoard.cs`), detección toroidal de encierros a anillos (`EnclosureSolver.cs`), rampa de velocidad hasta `150%` y retroceso por bumper (`SpeedProgression.cs`), arco de salto calibrado para 2 esferas (`JumpArcModel.cs`), proyección esférica (`SphericalProjection.cs`) y parser ASCII (`StageLayoutParser.cs`).
- **Escenario**: shader URP curvo `SphericalCheckerboard.shader`, paletas de 4 temas (`Orange`, `Red`, `Green`, `Blue`) en `StageThemePalette.cs`, `SphericalGroundRenderer.cs`, `StageCameraRig.cs` y `StageController.cs`.
- **Ítems**: `StageItemBase.cs` y las 4 subclases (`BlueSphereItem`, `RedSphereItem`, `BumperSphereItem`, `RingItem`) con `SphereCollider` trigger en el plano lógico XZ y proyección visual esférica + sombra.
- **Personaje**: `PlayerController.cs` y `PlayerAnimatorView.cs`.
- **UI**: `HudView.cs` y `GameStateOverlay.cs`.
- **Editor**: `SpriteAssetGenerator.cs` y `ProjectSetupBuilder.cs` (menú `BlueSpheres/Generate All Assets & TestRoom`).

### Assets Nativos Generados en Unity
- **14 Sprites PNG retro 64×64** en `BlueSpheresGame/Assets/BlueSpheres/Art/Sprites/`: `BlueSphere.png`, `RedSphere.png`, `BumperSphere.png`, `Ring_0..3.png`, `Runner_Run_0..3.png`, `Runner_Jump_0..1.png` y `Shadow.png`.
- **Material**: `BlueSpheresGame/Assets/BlueSpheres/Materials/SphericalGroundMat.mat`.
- **7 Prefabs** en `BlueSpheresGame/Assets/BlueSpheres/Prefabs/`: `Player.prefab`, `BlueSphere.prefab`, `RedSphere.prefab`, `BumperSphere.prefab`, `Ring.prefab`, `SphericalGround.prefab` y `HUDCanvas.prefab`.
- **Layout y Escena de Pruebas**: `BlueSpheresGame/Assets/BlueSpheres/Data/TestRoomLayout.asset` y `BlueSpheresGame/Assets/Scenes/TestRoom.unity` (registrada como escena principal en `EditorBuildSettings`).

---

## Resultados de Validación

| Paso | Comando / Runner | Resultado |
|---|---|---|
| Compilación de los 5 `.asmdef` + generación de assets | Unity `6000.7.1f1` `-batchmode -executeMethod BlueSpheres.Editor.ProjectSetupBuilder.GenerateAllFromBatchmode` | **Éxito (`ExitCode: 0`)** — 0 errores de compilación ni de shaders |
| **Tests EditMode** | Unity Test Framework (`-runTests -testPlatform EditMode`) | **23 / 23 Passed** (`0 failed`, `0 skipped`) |
| **Tests PlayMode** | Unity Test Framework (`-runTests -testPlatform PlayMode`) | **5 / 5 Passed** (`0 failed`, `0 skipped`) |

### Detalle de Cobertura Verificada
- **EditMode (23)**: conversión azul → roja y decremento, derrota en roja, victoria al llegar a 0, colección de anillos y puntos, bumper intacto, envoltura toroidal, encierros `3×3`, cierre por esquina diagonal, `4×4`, interior hueco (sin falso positivo), roja externa intacta, encierro cruzando borde toroidal, victoria mediante encierro, rampa de velocidad `100% → 150%` con clamp, retroceso/recuperación de bumper, salto sobre 2 esferas exactas e imposibilidad de saltar 3, bloqueo de doble salto en aire, invariante geométrica de esfera 3D, delta toroidal mínimo, validación de `TestRoom` y paletas de 4 colores.
- **PlayMode (5)**: avance continuo + colisión trigger azul → roja sin muerte inmediata, derrota al tocar roja, salto limpio superando 2 rojas consecutivas, rebote hacia atrás y recuperación con bumper, giro encolado de `90°` exacto en intersección.

---

## Guía Rápida de Prueba Manual en `TestRoom.unity`

1. Abrir `BlueSpheresGame/Assets/Scenes/TestRoom.unity` en Unity Editor y pulsar **Play**.
2. Controles:
   - **`A` / `D` o `←` / `→`**: encolar giro de `90°` en la siguiente intersección.
   - **`Espacio`**: saltar (cuadrándolo justo antes de las 2 rojas consecutivas las supera frontalmente).
   - **`1` / `2` / `3` / `4`**: alternar el tema del suelo esférico (**Naranja / Rojo / Verde / Azul**).
   - **`R`**: reiniciar la escena en cualquier momento.
