# Reproductor de musica con visualizaciones (Computacion Grafica)

C# / WinForms / NAudio (solo audio). Todos los graficos se dibujan con algoritmos propios sobre `PixelCanvas`.

## Ejecutar
`dotnet run --project src/MusicPlayer`

## Reparto del equipo

| Persona | GitHub | Rama | Carpetas |
|---|---|---|---|
| **1 - Audio + UI** | SebastianCriollo | `feature/audio-ui` | `Audio/`, `UI/`, `Core/` |
| **2 - Raster y efectos 2D** | Mario-Anrrango | `feature/raster` | `Raster/`, `Visualizers/` (2D) |
| **3 - Curvas, recorte y 3D** | Damian12T | `feature/curves-3d` | `Curves/`, `Clipping/`, `Geometry3D/` |

Cada quien escribe en `docs/` la seccion de sus algoritmos (teoria, codigo, capturas). Todos deben poder explicar todo el proyecto.

---

## Reglas para todos

1. **Programacion orientada a objetos** (el profe lo pide de preferencia). Cada figura, curva o matriz es una **clase**, no un metodo estatico suelto. Ya estan creadas: solo hay que llenar los metodos que dicen `TODO` / `NotImplementedException`.
2. **Todo se dibuja con `canvas.SetPixel`.** Prohibido `Graphics.DrawLine`, `DrawEllipse`, `FillPolygon` y similares en los efectos.
3. **No cambiar `Core/` sin avisar** (`PixelCanvas`, `AudioFeatures`, `IVisualizer`): los usan todos.
4. Para un efecto nuevo: copiar `Visualizers/WaveformVisualizer.cs`, cambiarle el nombre y agregar **una linea** en `Visualizers/VisualizerRegistry.cs`. Aparece solo en el menu de efectos.

### Como esta organizado (POO)

```
Shape (abstracta)            -> Color, Draw(canvas)
 ├── Line        (DDA / Bresenham, ya implementada)
 ├── Circle      (punto medio)              Persona 2
 ├── Ellipse     (punto medio)              Persona 2
 ├── Polygon     (une vertices con Line)    Persona 2
 └── Curve (abstracta) -> Evaluate()
      ├── BezierCurve                        Persona 3
      └── BSplineCurve                       Persona 3

FloodFill        (relleno iterativo)        Persona 2
ClipWindow       (Cohen-Sutherland, Sutherland-Hodgman)   Persona 3
Matrix3, Matrix4 (transformaciones 2D y 3D propias)        Persona 3
Camera           (proyeccion en perspectiva)              Persona 3
WireframeModel   (modelo 3D de alambre, trae un Cube())   Persona 3

IVisualizer (interfaz) -> cada efecto es una clase que la implementa
```

- **Herencia:** `Circle`, `Ellipse`, `Polygon`, `Line` y `Curve` heredan de `Shape`.
- **Polimorfismo:** un efecto puede tener una `List<Shape>` y llamar `shape.Draw(canvas)` a todas sin saber cual es cual. Lo mismo hace la interfaz con `IVisualizer.Render`.
- **Encapsulamiento:** cada clase guarda sus datos (centro, radio, vertices...) y expone solo lo necesario.
- **Composicion:** `Polygon` y `Curve` se dibujan usando objetos `Line`.

### Que les llega del audio (`AudioFeatures`)

| Campo | Que es | Rango |
|---|---|---|
| `Bands` | 32 bandas de frecuencia, de graves a agudos | 0..1 |
| `Bass`, `Mid`, `Treble` | energia en graves / medios / agudos | 0..1 |
| `Rms` | volumen general | 0..1 (musica real ~0.1-0.3) |
| `Waveform` | forma de onda (2048 muestras) | -1..1 |

Y en `VisualSettings` los colores que eligio el usuario: `Primary`, `Secondary`, `Background`. Usenlos en vez de colores fijos.

---

## Persona 1 - Audio + UI (SebastianCriollo) ✅

- [x] Reproductor con NAudio (abrir, play/pausa, siguiente, anterior, volumen, barra de progreso)
- [x] FFT con ventana de Hann, 32 bandas logaritmicas, RMS, graves/medios/agudos (`Audio/FftAnalyzer.cs`)
- [x] Interfaz estilo DreamMusic (Figma): biblioteca, buscador, cola "A continuacion", caratulas ID3, paletas y colores personalizados, sensibilidad/suavizado, atajos, pantalla completa
- [x] Informe: `docs/persona1-audio-ui.md`
- [x] Capturas del informe (`docs/img/`: interfaz, paletas y los 5 efectos con musica real)
- [x] Integracion final: PR de las Personas 2 y 3 fusionados, pruebas en verde y todo probado junto (`docs/persona1-audio-ui.md`, seccion 8)

## Persona 2 - Raster y efectos 2D (Mario-Anrrango) ✅

Archivos: `src/MusicPlayer/Raster/` y `src/MusicPlayer/Visualizers/`

- [x] `Circle.Draw()` - circulo por **punto medio** (calcular un octante, reflejar en 8)
- [x] `Ellipse.Draw()` - elipse por **punto medio** (region 1 y region 2, reflejar en 4)
- [x] `Polygon.Draw()` - unir cada vertice con el siguiente usando `Line`
- [x] `FloodFill.Fill()` - relleno **iterativo** con `Stack` o `Queue` (la version recursiva desborda la pila)
- [x] Efecto **barras de espectro** (`SpectrumBarsVisualizer`): una barra por banda de `Bands`
- [x] Efecto de **figuras sincronizadas**: circulos, elipses y poligonos que crecen, giran o cambian de color con `Bass` / `Mid` / `Treble`
- [x] **Integracion final con Matrix3** de la Persona 3: `PolygonTransform` aplica traslacion, escala y rotacion con `Matrix3`; la alternativa temporal se retiro.
- [x] Informe: `docs/persona2-raster.md`

Entregas y dependencias de los cinco PR: `docs/persona2-pull-requests.md`. Comprobaciones: `dotnet run --project tests/RasterChecks`.

Ya implementado para usar: `Line` (DDA y Bresenham), `Polygon.Regular(centro, radio, lados, rotacion, color)`.

## Persona 3 - Curvas, recorte y 3D (Damian12T) ✅

Archivos: `src/MusicPlayer/Curves/`, `Clipping/`, `Geometry3D/`

- [x] `BezierCurve.Evaluate()` - **De Casteljau** o polinomios de **Bernstein**
- [x] `BSplineCurve.Evaluate()` - B-Spline uniforme con **Cox-de Boor**
- [x] `ClipWindow.ClipLine()` - **Cohen-Sutherland** (con `OutCode`)
- [x] `ClipWindow.ClipPolygon()` - **Sutherland-Hodgman**
- [x] `Matrix3` - traslacion, escala, rotacion y multiplicacion **hechas a mano** (2D homogeneas). La Persona 2 las necesita: conviene hacerlas primero
- [x] `Matrix4` - traslacion, escala, rotacion X/Y/Z y multiplicacion (3D homogeneas)
- [x] `Camera.Project()` - **proyeccion en perspectiva**
- [x] `WireframeModel.Draw()` - transformar, proyectar y unir aristas con `Line`
- [x] Efecto **curvas animadas** (`BezierVisualizer`): puntos de control que se mueven con el audio
- [x] Efecto **wireframe 3D** (`WireframeVisualizer`): el cubo gira y pulsa con `Bass`, recortado con `ClipWindow`
- [x] Informe: `docs/persona3-curvas-3d.md`

Comprobaciones: `dotnet run --project tests/Curves3DChecks`.

Ya implementado para usar: `Curve.Draw()` (une los puntos de `Evaluate()` con Bresenham), `Matrix3/4.Identity()`, `WireframeModel.Cube()`.

**Prohibido:** `System.Numerics.Matrix3x2` y `Matrix4x4`. `Vector2` y `Vector3` si se pueden usar (son solo puntos).

---

## Flujo de trabajo en GitHub
1. Nunca se hace push directo a `main`. Cada quien trabaja en su rama `feature/...`.
2. Para empezar: `git clone`, luego `git checkout -b feature/raster` (o `feature/curves-3d`).
3. Commits pequenos y frecuentes, con mensajes claros (`raster: circulo por punto medio`).
4. Al terminar una pieza: Pull Request hacia `main`, con al menos 1 revision de un companero.
5. Antes de empezar cada dia: `git pull origin main` y `git merge main` en tu rama.
6. Cada tarea es un Issue asignado a una persona -> el historial muestra quien hizo que.
7. Cada integrante hace commits con su propio usuario de GitHub (`git config user.name/email`).
