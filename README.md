# Reproductor de musica con visualizaciones (Computacion Grafica)

C# / WinForms / NAudio (solo audio). Todos los graficos se dibujan con algoritmos propios sobre `PixelCanvas`.

## Reparto del equipo

| Persona | Rama base | Carpetas | Entrega |
|---|---|---|---|
| **A - Audio** | `feature/audio` | `Audio/` | Cargar MP3/WAV, play/pausa/stop/volumen, FFT, bandas, RMS, `AudioFeatures` |
| **B - Raster** | `feature/raster` | `Raster/`, visualizadores 2D | DDA, Bresenham, punto medio (circulo/elipse), Flood Fill, efectos: barras de espectro, circulos/elipses/poligonos |
| **C - Curvas/3D** | `feature/curves-3d` | `Curves/`, `Clipping/`, `Geometry3D/` | Bezier, B-Spline, Cohen-Sutherland, Sutherland-Hodgman, transformaciones 2D/3D, perspectiva, wireframe |
| **D - UI/Informe** | `feature/ui` | `UI/`, `Core/`, `docs/` | Interfaz segun Figma, seleccion de efectos y colores, integracion, informe y sustentacion |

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
