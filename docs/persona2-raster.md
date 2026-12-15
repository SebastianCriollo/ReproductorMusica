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

`AudioShapesVisualizer` compone un núcleo pequeño relleno, anillos por punto medio, seis coronas hexagonales en contrarrotación, tres órbitas inclinadas con nueve satélites y una constelación tenue. La composición ocupa el ancho del lienzo sin añadir barras ni formas de onda a este efecto. Los halos se calculan sobre píxeles con un buffer reutilizable y se escriben mediante `SetPixel`; no se utilizan filtros gráficos externos.

| Característica | Respuesta |
|---|---|
| Bass y bandas de 40–250 Hz | Bombeo del núcleo y coronas; impactos, aceleración del giro, apertura de órbitas y chispas |
| Mid | Velocidad de contrarrotación y radio horizontal de la elipse |
| Treble | Tamaño de los satélites y radio vertical de la elipse |
| RMS y energía | Mantienen el movimiento visible durante música con medios bajos |
| dt | Integra el giro en segundos; limita pausas grandes a 0,1 s |

`PolygonTransform` transforma vértices locales con `T * R * S`: primero escala, después rota y por último traslada. El giro usa radianes. Se reutiliza un hexágono de radio unitario para no acumular errores sobre vértices ya transformados.

`AudioPulseTracker` toma las bandas de 40–250 Hz e invierte su escala normalizada de −70..0 dB para recuperar contraste de amplitud. Calcula el flujo positivo (aumentos entre frames), lo compara con un umbral adaptado al flujo reciente y limita los disparos a uno cada 180 ms. Usa `Bass` como alternativa si no hay energía en las bandas. La inversión es aproximada si el usuario aplica sensibilidad adicional, pero el umbral relativo sigue adaptándose al nivel. No modifica `FftAnalyzer`, `AudioPlayer`, las barras ni la onda.

La expansión combina contraste respecto a la energía reciente y una envolvente de impacto con ataque rápido y caída corta. Así, una canción con niveles altos y poco variables en dB sigue produciendo bombeo visible. La intensidad también altera momentáneamente la velocidad angular, la apertura de las órbitas y el brillo. No es un detector de BPM: los ataques no representan una transcripción exacta de cada bombo. Un nivel constante no genera golpes repetidos.

Hay como máximo cinco frentes activos, que expiran en 1,2 s. El suavizado y la integración dependen de `dt`, no del número de frames. En silencio el movimiento se amortigua hasta reposo. Las órbitas se discretizan por segmentos `Line`; se conservan círculo y elipse por punto medio y Flood Fill en el núcleo.

**Dependencia de Persona 3:** en la versión inicial, los métodos de `Matrix3` lanzaban `NotImplementedException`. Mientras tanto, `PolygonTransform` comprobaba su disponibilidad una vez por ejecución y aplicaba la fórmula equivalente `x'=sx*x*cos(a)-sy*y*sin(a)+tx`, `y'=sx*x*sin(a)+sy*y*cos(a)+ty`.

**Integración final:** con `Matrix3` implementada por Damian (PR #31), se volvieron a ejecutar `RasterChecks` y `Curves3DChecks` y la ruta matricial dio los mismos resultados (por ejemplo, el vértice `(1,0)` con escala `(2,3)`, giro de 90° y traslación `(10,20)` termina en `(10,22)`). Por eso se retiraron la comprobación y la fórmula temporal: ahora `PolygonTransform` siempre construye `Matrix3.Translation * Matrix3.Rotation * Matrix3.Scale` y transforma cada vértice con ese producto.

## Validación reproducible

Desde la raíz:

```powershell
dotnet build src/MusicPlayer
dotnet run --project tests/RasterChecks
```

Las comprobaciones revisan extremos, simetrías, error radial, radios degenerados, cierre del polígono, relleno de 480.000 píxeles, viewport, bandas vacías, colores, tamaños pequeños, reacción al audio y orden de transformaciones. El ejecutable de pruebas enlaza los archivos reales, sin duplicar algoritmos ni depender de paquetes de pruebas externos.

El rediseño también comprueba movimiento con medios a cero, fotogramas idénticos con `dt=0`, reposo tras silencio y valores no finitos. Verifica ataques de variaciones pequeñas en graves comprimidos a 30/60/120 fps, expansión visible y ausencia de golpes periódicos ante un nivel constante. `dotnet run --project tests/RasterChecks -- --animation` guarda 90 fotogramas PNG en el directorio de salida de pruebas y mide el tiempo de render con audio sintético. La animación ilustrativa `img/raster-orbital.gif` se ensambla con `docs/scripts/animacion_raster.py`; no representa una captura de reproducción real.

Medición local de referencia después del ajuste de graves: 7,38 ms por frame en promedio a 800×440, compilación Release y 90 frames de audio sintético, excluyendo la escritura de PNG. No incluye el audio ni la interfaz. Para probar con optimizaciones: `dotnet run -c Release --project src/MusicPlayer`.

### Repetición con audio real

`tests/AudioReplay` decodifica un archivo de audio o video mediante NAudio y Media Foundation, calcula ventanas mono de 2048 muestras con el `FftAnalyzer` real a 60 fps y compara el detector anterior con el nuevo. No reproduce audio por los parlantes. El archivo fuente no se incluye en el repositorio.

```powershell
dotnet run -c Release --project tests/AudioReplay -- "ruta/al/archivo.mp4"
# Opcional: renderizar seis segundos desde el segundo 6 y guardar un CSV:
dotnet run -c Release --project tests/AudioReplay -- "ruta/al/archivo.mp4" "tests/AudioReplay/bin/frames" 6
```

En la grabación proporcionada para la revisión (20,76 s, 48 kHz, estéreo), el detector anterior dio 22 ataques y el nuevo 81. En la ventana 5,5–10 s dio 1 frente a 19; la envolvente de expansión nueva recorrió 0,127–0,898. Son eventos detectados por el algoritmo, sin etiquetado manual de los bombos: no son una medida de precisión musical. La prueba reproduce la señal grabada a 60 fps, no el temporizador ni la latencia real de la interfaz. La comparación visual con la aplicación ejecutándose sigue siendo la validación final.

![Vista animada con audio sintetico](img/raster-orbital.gif)

Para regenerar las imágenes de render con audio sintético:

```powershell
dotnet run --project tests/RasterChecks -- --images
```

![Barras con bandas sintéticas](img/raster-espectro.png)

![Figuras con graves, medios y agudos sintéticos](img/raster-figuras.png)

Estas imágenes comprueban el render; no son capturas de reproducción de un MP3. En silencio las barras desaparecen y las figuras conservan su geometría base sin giro.

### Prueba en la aplicación con música

En la integración final se reprodujo un MP3 en la aplicación y se alternó entre los cinco efectos. Las barras siguen el espectro de la canción y las figuras laten con los graves:

![Barras de espectro con música real](img/app-barras.jpg)

![Figuras sincronizadas con música real](img/app-figuras.jpg)
