# Persona 2: Raster y efectos 2D

Autor: Mario Santiago Anrrango Benavides (Mario-Anrrango).

## Alcance y diseño

Implementación en `Raster/` y `Visualizers/`, sin modificar `Core/` ni los algoritmos asignados a otros integrantes. `Circle`, `Ellipse` y `Polygon` heredan de `Shape`; los visualizadores implementan `IVisualizer`. El polígono compone objetos `Line` y el efecto utiliza polimorfismo para dibujar las figuras. Todos los trazos terminan en `PixelCanvas.SetPixel`, sin primitivas gráficas de GDI.

## Círculo por punto medio

En `Circle.Draw`, se inicia en `(0,r)` con decisión `d=1-r`. En cada paso se incrementa X; el signo de la decisión determina si también se reduce Y. Las actualizaciones usan enteros. Se refleja el octante calculado en los ocho puntos simétricos del centro. Radio cero dibuja un píxel; radios negativos no dibujan. Tiempo O(r), memoria auxiliar O(1).

## Elipse por punto medio

En `Ellipse.Draw`, la primera región avanza en X mientras `2*ry²*x < 2*rx²*y`; la segunda avanza reduciendo Y. Se actualiza la decisión incrementalmente y se reflejan cuatro puntos. Se emplea `double` para los productos de radios cuadrados. Se completan las puntas horizontales en elipses muy planas. Un radio cero produce un segmento y ambos radios cero producen un punto. Tiempo O(rx+ry), memoria O(1).

## Polígonos y líneas

`Polygon.Draw` une cada vértice con el siguiente mediante `Line`, incluyendo la arista del último al primero. Se redondean las coordenadas al rasterizar. Una lista vacía no dibuja; un único vértice produce un punto. DDA y Bresenham ya estaban implementados por el proyecto: se reutilizan, no se atribuye su implementación a esta entrega.

## Flood Fill iterativo

`FloodFill.Fill` guarda el color ARGB de la semilla y recorre la región conexa por cuatro vecinos con `Stack<Point>`. Marca cada píxel antes de apilarlo para evitar duplicados. Se detiene en cambios de color y en la intersección del viewport con el lienzo. Una semilla externa o un color de destino igual al original no producen cambios. Tiempo y memoria O(A), siendo A el área visitada. No usa recursión.

El efecto rellena el interior del círculo. Las barras se rellenan con segmentos verticales propios para evitar el costo de una inundación por cada banda y frame.

## Barras del espectro

`SpectrumBarsVisualizer` consume `AudioFeatures.Bands`, sin recalcular la FFT. Cada banda ocupa un intervalo proporcional del ancho; su altura es el 90 % del alto multiplicado por su intensidad. Cero no dibuja barra. Los colores interpolan entre `Primary` y `Secondary`. Se limpia el fondo en cada frame. Se admiten arreglos vacíos, valores fuera de rango y lienzos estrechos. Si hay más bandas que columnas, algunas bandas no son representables a esa resolución.

## Figuras sincronizadas y transformaciones

`AudioShapesVisualizer` dibuja un círculo relleno, una elipse y un hexágono:

| Característica | Respuesta |
|---|---|
| Bass | Radio del círculo y escala del hexágono |
| Mid | Velocidad angular y radio horizontal de la elipse |
| Treble | Mezcla de colores, desplazamiento del centro y radio vertical de la elipse |
| dt | Integra el giro en segundos; limita pausas grandes a 0,1 s |

`PolygonTransform` transforma vértices locales con `T * R * S`: primero escala, después rota y por último traslada. El giro usa radianes. Se reutiliza un hexágono de radio unitario para no acumular errores sobre vértices ya transformados.

**Dependencia de Persona 3:** en la versión inicial, los métodos de `Matrix3` lanzan `NotImplementedException`. Se comprueba su disponibilidad una vez por ejecución. Mientras están pendientes se aplica la fórmula equivalente `x'=sx*x*cos(a)-sy*y*sin(a)+tx`, `y'=sx*x*sin(a)+sy*y*cos(a)+ty`. Al completar y recompilar `Matrix3`, se utiliza automáticamente la composición de matrices. La ruta real de matrices requiere volver a ejecutar las pruebas después de integrar el trabajo de Damian; no se declara verificada mientras esa dependencia esté incompleta.

## Validación reproducible

Desde la raíz:

```powershell
dotnet build src/MusicPlayer
dotnet run --project tests/RasterChecks
```

Las comprobaciones revisan extremos, simetrías, error radial, radios degenerados, cierre del polígono, relleno de 480.000 píxeles, viewport, bandas vacías, colores, tamaños pequeños, reacción al audio y orden de transformaciones. El ejecutable de pruebas enlaza los archivos reales, sin duplicar algoritmos ni depender de paquetes de pruebas externos.

Para regenerar las imágenes de render con audio sintético:

```powershell
dotnet run --project tests/RasterChecks -- --images
```

![Barras con bandas sintéticas](img/raster-espectro.png)

![Figuras con graves, medios y agudos sintéticos](img/raster-figuras.png)

Estas imágenes comprueban el render; no son capturas de reproducción de un MP3. Para la sustentación queda verificar en la aplicación: reproducir MP3/WAV, alternar efectos, cambiar paletas, pausar y redimensionar. En silencio las barras desaparecen y las figuras conservan su geometría base sin giro.
