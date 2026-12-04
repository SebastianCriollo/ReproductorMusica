# Reproductor de musica con visualizaciones (Computacion Grafica)

C# / WinForms / NAudio (solo audio). Todos los graficos se dibujan con algoritmos propios sobre `PixelCanvas`.

## Reparto del equipo (3 integrantes)

| Persona | Rama base | Carpetas | Entrega |
|---|---|---|---|
| **1 - Audio + UI** | `feature/audio-ui` | `Audio/`, `UI/`, `Core/` | FFT, bandas de frecuencia, RMS, graves/medios/agudos en `AudioFeatures`; pulir la interfaz segun Figma (personalizacion de efectos y colores); integracion final |
| **2 - Raster y efectos 2D** | `feature/raster` | `Raster/`, `Visualizers/` (2D) | Punto medio (circulo/elipse), Flood Fill (DDA y Bresenham ya estan); efectos: barras de espectro, circulos/elipses/poligonos sincronizados, transformaciones 2D segun el audio |
| **3 - Curvas, recorte y 3D** | `feature/curves-3d` | `Curves/`, `Clipping/`, `Geometry3D/` | Bezier, B-Spline, Cohen-Sutherland, Sutherland-Hodgman, matrices 2D/3D, perspectiva y wireframe, con sus visualizadores |

**Informe y sustentacion:** cada persona redacta en `docs/` la seccion de sus algoritmos (teoria, codigo, capturas). Todos deben poder explicar todo el proyecto.

Contratos compartidos (no cambiar sin avisar): `Core/PixelCanvas.cs`, `Core/AudioFeatures.cs`, `Core/IVisualizer.cs`.

## Flujo de trabajo en GitHub
1. Nunca se hace push directo a `main`. Cada quien trabaja en su rama `feature/...`.
2. Commits pequenos y frecuentes, con mensajes claros (`raster: implementa Bresenham`).
3. Al terminar una pieza: Pull Request hacia `main`, con al menos 1 revision de un companero.
4. Antes de empezar cada dia: `git pull origin main` y `git rebase main` (o merge) en tu rama.
5. Cada tarea es un Issue asignado a una persona (tablero Projects) -> el historial muestra quien hizo que.
6. Cada integrante debe tener commits con su propio usuario de GitHub (`git config user.name/email`).

## Ejecutar
`dotnet run --project src/MusicPlayer`
