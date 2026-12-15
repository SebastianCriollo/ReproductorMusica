# Informe técnico: reproductor de música con visualizaciones

```
UNIVERSIDAD DE LAS FUERZAS ARMADAS ESPE
DEPARTAMENTO DE CIENCIAS DE LA COMPUTACIÓN
INGENIERÍA EN SOFTWARE

COMPUTACIÓN GRÁFICA

DreamMusic: reproductor de música con visualizaciones dibujadas
píxel a píxel con algoritmos propios de computación gráfica

Brayan Sebastian Criollo Vega
Mario Santiago Anrrango Benavides
Edgar Damián Toscano Coro

UNIDAD 2
NRC 36867

DOCENTE: Ing. Darío Javier Morales Caiza

Sangolquí, diciembre del 2026
```

## Contenido

1. [Introducción](#1-introducción)
2. [Objetivos](#2-objetivos)
3. [Arquitectura de la solución](#3-arquitectura-de-la-solución)
4. [Desarrollo por integrante](#4-desarrollo-por-integrante)
5. [Integración y resultados](#5-integración-y-resultados)
6. [Trabajo en equipo](#6-trabajo-en-equipo)
7. [Conclusiones](#7-conclusiones)
8. [Recomendaciones](#8-recomendaciones)
9. [Bibliografía](#9-bibliografía)

---

## 1. Introducción

Un reproductor de música suele mostrar la canción como texto: título, artista y tiempo. DreamMusic además la muestra como imagen. Mientras suena, el audio se analiza unas 60 veces por segundo y el resultado (volumen, graves, medios, agudos y 32 bandas de frecuencia) mueve cinco efectos visuales: forma de onda, barras de espectro, figuras sincronizadas, curvas animadas y un cubo 3D.

La regla central del proyecto es que **ningún efecto usa primitivas gráficas prediseñadas**. No se usan `Graphics.DrawLine`, `DrawEllipse`, `FillPolygon` ni las matrices de `System.Numerics`. Cada línea, círculo, curva, recorte y proyección se calcula con los algoritmos vistos en clase, y cada píxel se escribe con `PixelCanvas.SetPixel`. NAudio se usa solo para leer y reproducir el audio y para la FFT.

## 2. Objetivos

### Objetivo general

Desarrollar en C# un reproductor de música con visualizaciones sincronizadas con el audio, implementando con programación orientada a objetos los algoritmos de rasterización, curvas, recorte y transformaciones 2D y 3D de la asignatura.

### Objetivos específicos

- Extraer del audio en tiempo real características útiles para dibujar: forma de onda, RMS, 32 bandas logarítmicas y energía en graves, medios y agudos.
- Rasterizar líneas, círculos y elipses por punto medio, polígonos y rellenos iterativos sobre un framebuffer propio.
- Evaluar curvas de Bézier (De Casteljau) y B-Spline (Cox-de Boor), y recortar líneas (Cohen-Sutherland) y polígonos (Sutherland-Hodgman).
- Implementar a mano matrices homogéneas 3×3 y 4×4 y la proyección en perspectiva de un modelo de alambre.
- Integrar los algoritmos en cinco efectos visuales y una interfaz personalizable.
- Trabajar en equipo con GitHub: ramas, issues asignados y Pull Requests revisados.

## 3. Arquitectura de la solución

```mermaid
flowchart LR
    A[MP3 / WAV] --> B[AudioPlayer<br/>NAudio]
    B --> C[FftAnalyzer<br/>Hann, FFT, bandas]
    C --> D[AudioFeatures]
    D --> E[IVisualizer activo]
    E --> F[Shape, Curve, ClipWindow,<br/>Matrix3/4, Camera]
    F --> G[PixelCanvas.SetPixel]
    G --> H[MainForm<br/>copia a pantalla]
```

El proyecto se organiza en capas que se comunican por dos contratos de `Core/`:

- **`AudioFeatures`** es lo único que los efectos saben del audio. Así las Personas 2 y 3 pudieron trabajar sin conocer NAudio ni la FFT.
- **`IVisualizer`** es lo único que la interfaz sabe de un efecto. Agregar uno nuevo es crear una clase y añadir una línea en `VisualizerRegistry`.

La parte gráfica es una jerarquía de clases, como pide la asignatura:

```
Shape (abstracta) -> Color, Draw(canvas)
 ├── Line         DDA / Bresenham
 ├── Circle       punto medio              Persona 2
 ├── Ellipse      punto medio              Persona 2
 ├── Polygon      compone objetos Line     Persona 2
 └── Curve (abstracta) -> Evaluate()
      ├── BezierCurve                       Persona 3
      └── BSplineCurve                      Persona 3

FloodFill, PolygonTransform                 Persona 2
ClipWindow, Matrix3, Matrix4, Camera,
WireframeModel                              Persona 3
```

| Principio | Dónde se ve |
|---|---|
| Herencia | `Circle`, `Ellipse`, `Polygon`, `Line` y `Curve` heredan de `Shape` |
| Polimorfismo | La interfaz llama `IVisualizer.Render` sin saber qué efecto está activo; un efecto dibuja una `List<Shape>` sin saber qué figura es cada una |
| Encapsulamiento | Cada clase guarda sus datos (centro, radios, vértices, puntos de control) y expone solo lo necesario |
| Composición | `Polygon` y `Curve` se dibujan con objetos `Line`; `WireframeModel` usa `Matrix4`, `Camera` y `ClipWindow` |

## 4. Desarrollo por integrante

Cada integrante documentó en detalle la teoría, el código, las pruebas y las capturas de su parte:

| Sección | Integrante | Contenido |
|---|---|---|
| [Audio e interfaz](persona1-audio-ui.md) | Brayan Sebastian Criollo Vega (SebastianCriollo) | Captura de muestras, RMS, FFT con ventana de Hann, bandas logarítmicas, suavizado, contrato `AudioFeatures`, interfaz, capturas e integración final |
| [Raster y efectos 2D](persona2-raster.md) | Mario Santiago Anrrango Benavides (Mario-Anrrango) | Círculo y elipse por punto medio, polígonos, Flood Fill iterativo, barras de espectro, figuras sincronizadas, transformaciones 2D y detección de golpes |
| [Curvas, recorte y 3D](persona3-curvas-3d.md) | Edgar Damián Toscano Coro (Damian12T) | Bézier, B-Spline, Cohen-Sutherland, Sutherland-Hodgman, `Matrix3`, `Matrix4`, perspectiva, modelo de alambre, curvas animadas y cubo 3D |

Resumen de los algoritmos y dónde se usan:

| Algoritmo | Clase | Efecto que lo usa |
|---|---|---|
| FFT con ventana de Hann | `FftAnalyzer` | Todos, a través de `AudioFeatures` |
| DDA / Bresenham | `Line` | Todos los trazos |
| Círculo y elipse por punto medio | `Circle`, `Ellipse` | Figuras sincronizadas |
| Flood Fill iterativo | `FloodFill` | Núcleo de las figuras sincronizadas |
| Transformaciones 2D homogéneas | `Matrix3`, `PolygonTransform` | Coronas hexagonales de las figuras |
| De Casteljau | `BezierCurve` | Curvas animadas |
| Cox-de Boor | `BSplineCurve` | Anillo de las curvas animadas |
| Cohen-Sutherland | `ClipWindow.ClipLine` | Cubo 3D (aristas contra el lienzo) |
| Sutherland-Hodgman | `ClipWindow.ClipPolygon` | Probado con polígonos convexos y cóncavos |
| Transformaciones 3D y perspectiva | `Matrix4`, `Camera` | Cubo 3D |

## 5. Integración y resultados

### 5.1 Pruebas

| Prueba | Resultado |
|---|---|
| `dotnet build MusicPlayer.slnx` | 0 errores, 0 advertencias |
| `dotnet run --project tests/RasterChecks` | Todas las comprobaciones correctas |
| `dotnet run --project tests/Curves3DChecks` | 109 correctas, 0 fallos |
| Aplicación con 8 MP3 reales | Los 5 efectos responden a la música; cierre con código 0 |

Las pruebas automáticas comparan los algoritmos con valores calculados a mano (por ejemplo, el punto medio de una Bézier cuadrática o el área de un polígono recortado) y con casos límite: radios cero, segmentos degenerados, valores NaN, lienzos de 1×1 y puntos detrás de la cámara.

### 5.2 Los cinco efectos con la misma canción

| Forma de onda | Barras de espectro |
|---|---|
| ![Forma de onda](img/app-onda.jpg) | ![Barras de espectro](img/app-barras.jpg) |
| **Figuras sincronizadas** | **Curvas animadas** |
| ![Figuras sincronizadas](img/app-figuras.jpg) | ![Curvas animadas](img/app-curvas.jpg) |

![Cubo 3D](img/app-cubo.jpg)

### 5.3 Rendimiento

Mediciones locales de referencia, sin contar el audio ni la interfaz:

| Efecto | Resolución | Tiempo por fotograma |
|---|---|---|
| Figuras sincronizadas | 800×440, Release | 7,38 ms |
| Curvas animadas | 1920×1080, Release | 0,81 ms |
| Cubo 3D | 1920×1080, Release | 0,58 ms |

Todos quedan muy por debajo de los 16 ms que permite el temporizador de 60 fps.

## 6. Trabajo en equipo

El repositorio está en [github.com/SebastianCriollo/ReproductorMusica](https://github.com/SebastianCriollo/ReproductorMusica).

1. La Persona 1 creó la estructura de clases con los métodos vacíos (`NotImplementedException`) y los contratos `AudioFeatures` e `IVisualizer`.
2. Cada tarea se registró como un issue asignado (#3 a #21) con su etiqueta de persona.
3. Cada integrante trabajó en su propia rama y entregó Pull Requests pequeños y encadenados: Mario del #22 al #26 y Damián del #28 al #32.
4. Los PR se fusionaron con merge commit para conservar la autoría y el orden de cada entrega.
5. La dependencia entre personas (`PolygonTransform` necesitaba `Matrix3`) se resolvió con una alternativa temporal que se retiró en la integración final.

## 7. Conclusiones

- Separar el audio de la geometría con un contrato pequeño (`AudioFeatures`) permitió que tres personas trabajaran en paralelo y que cada efecto se probara sin abrir la aplicación.
- La ventana de Hann y las bandas logarítmicas son necesarias para que la visualización corresponda a lo que se escucha: sin ellas, una sola nota ilumina todo el espectro y casi todas las barras muestran agudos.
- Los algoritmos de punto medio dibujan círculos y elipses solo con sumas y comparaciones enteras, y la simetría reduce el cálculo a un octante o un cuadrante.
- Las coordenadas homogéneas permiten combinar escala, rotación y traslación en un solo producto, siempre que se respete el orden $T \cdot R \cdot S$.
- En perspectiva no basta con recortar en 2D: las aristas que pasan detrás de la cámara deben cortarse en 3D antes de dividir por la profundidad.
- La programación orientada a objetos hizo que agregar un efecto fuera escribir una clase, y que la interfaz no cambiara al pasar de dos a cinco efectos.

## 8. Recomendaciones

- Medir el tiempo real entre fotogramas en lugar de usar un `dt` fijo de 16 ms, para que la velocidad de los efectos sea la misma en equipos lentos.
- Usar una FFT más grande solo para los graves si se necesita separar las bandas de 20 a 37 Hz, que hoy caen en el mismo bin.
- Ejecutar `RasterChecks` y `Curves3DChecks` antes de cada Pull Request.
- Guardar la biblioteca y los ajustes del usuario en un archivo JSON para conservarlos entre sesiones.

## 9. Bibliografía

Cooley, J. W., & Tukey, J. W. (1965). An algorithm for the machine calculation of complex Fourier series. *Mathematics of Computation, 19*(90), 297–301. https://doi.org/10.1090/S0025-5718-1965-0178586-1

Harris, F. J. (1978). On the use of windows for harmonic analysis with the discrete Fourier transform. *Proceedings of the IEEE, 66*(1), 51–83. https://doi.org/10.1109/PROC.1978.10837

Hearn, D., Baker, M. P., & Carithers, W. R. (2014). *Computer graphics with OpenGL* (4.ª ed.). Pearson.

Hughes, J. F., van Dam, A., McGuire, M., Sklar, D. F., Foley, J. D., Feiner, S. K., & Akeley, K. (2014). *Computer graphics: Principles and practice* (3.ª ed.). Addison-Wesley.

Piegl, L., & Tiller, W. (1997). *The NURBS book* (2.ª ed.). Springer.

Heath, M. (s. f.). *NAudio* [Software]. GitHub. https://github.com/naudio/NAudio

---

| Elaborado por | Revisado por |
|---|---|
| Brayan Sebastian Criollo Vega, Mario Santiago Anrrango Benavides, Edgar Damián Toscano Coro | Ing. Darío Javier Morales Caiza |
