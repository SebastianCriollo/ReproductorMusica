# Persona 1: Audio + Interfaz

Esta sección explica cómo el reproductor convierte el sonido en números que los visualizadores pueden dibujar (forma de onda, bandas de frecuencia, RMS, graves/medios/agudos) y cómo está construida la interfaz.

Archivos: `src/MusicPlayer/Audio/` (`AudioPlayer.cs`, `FftAnalyzer.cs`, `TrackInfo.cs`), `src/MusicPlayer/UI/`, y el contrato `Core/AudioFeatures.cs`.

---

## 1. Visión general del flujo

```mermaid
flowchart LR
    A[Archivo MP3/WAV] --> B[AudioFileReader<br/>NAudio]
    B --> C[TapProvider<br/>copia las muestras]
    C --> D[WaveOut<br/>parlantes]
    C --> E[Buffer circular<br/>2048 muestras mono]
    E -->|cada 16 ms| F[GetFeatures]
    F --> G[RMS]
    F --> H[FftAnalyzer<br/>Hann → FFT → dB → bandas → suavizado]
    G --> I[AudioFeatures]
    H --> I
    I --> J[Visualizador activo<br/>dibuja en PixelCanvas]
    I --> K[Medidores de la UI]
```

Hay dos hilos trabajando a la vez:

- **Hilo de audio** (NAudio): pide muestras al archivo y las envía a la tarjeta de sonido. En el camino, `TapProvider` guarda una copia.
- **Hilo de la interfaz** (un `Timer` de 16 ms, unos 60 fps): toma una foto del buffer, la analiza y dibuja un frame.

---

## 2. Captura de muestras: `TapProvider`

`TapProvider` implementa `ISampleProvider` y se coloca entre el lector y la salida de audio. No modifica el sonido; solo lo observa.

1. **Mezcla a mono.** Si el archivo es estéreo, cada par (izquierda, derecha) se promedia: `m = (L + R) / 2`. Para visualizar no hace falta separar canales.
2. **Buffer circular de 2048 posiciones.** Cada muestra nueva se escribe en `_ring[_pos]` y `_pos = (_pos + 1) % 2048`. Así siempre se tienen las últimas 2048 muestras, unos 46 ms de audio a 44.1 kHz, sin crear memoria nueva.
3. **Sincronización.** El hilo de audio escribe y el de la UI lee, así que ambos usan `lock`. `Snapshot()` copia el buffer en orden cronológico, empezando por la muestra más vieja.

```csharp
lock (_lock)
    for (int i = 0; i + ch <= n; i += ch)
    {
        float m = 0;
        for (int c = 0; c < ch; c++) m += buffer[offset + i + c];
        _ring[_pos] = m / ch;
        _pos = (_pos + 1) % Size;
    }
```

Cuando la canción está en pausa, el snapshot se llena de ceros para que la visualización se apague en lugar de quedarse congelada.

---

## 3. RMS (volumen percibido)

El RMS (*root mean square*) mide la energía promedio de la señal:

$$\text{RMS} = \sqrt{\frac{1}{N}\sum_{i=0}^{N-1} x_i^2}$$

con $N = 2048$ y $x_i \in [-1, 1]$. Es mejor indicador de "qué tan fuerte suena" que el pico máximo, porque un solo pico aislado casi no lo afecta.

En música real el RMS suele estar entre 0.1 y 0.3, así que el medidor de la interfaz lo multiplica por 3 para usar toda la barra.

---

## 4. Análisis de frecuencias: `FftAnalyzer`

### 4.1 Por qué la FFT

La forma de onda dice *cuánto* se mueve el parlante, pero no *qué notas* suenan. La Transformada Discreta de Fourier descompone la señal en frecuencias:

$$X[k] = \sum_{n=0}^{N-1} x[n]\, e^{-i 2\pi k n / N}, \qquad k = 0, \dots, N-1$$

Cada $X[k]$ (un *bin*) corresponde a la frecuencia $f_k = k \cdot \frac{f_s}{N}$. Con $f_s = 44100$ Hz y $N = 2048$, la **resolución es 21.53 Hz por bin**.

La FFT (algoritmo de Cooley–Tukey) calcula lo mismo en $O(N \log N)$ en vez de $O(N^2)$: con $N = 2048$ son unas 22 500 operaciones en lugar de unos 4 millones, lo que permite hacerlo 60 veces por segundo. Usamos `NAudio.Dsp.FastFourierTransform`, permitido por el enunciado. Por eso $N$ es potencia de 2 ($2^{11}$).

**Compromiso del tamaño:** un $N$ mayor da más resolución en frecuencia pero más retraso (la ventana dura más) y menos reacción a los golpes. 2048 (46 ms) es un punto medio común en visualizadores.

### 4.2 Paso 1: ventana de Hann

La FFT supone que el bloque de 2048 muestras se repite infinitamente. Si la onda no encaja exacto, los bordes del bloque generan un salto y la energía de una frecuencia se "derrama" a todas las demás (**fuga espectral**). Para evitarlo, cada muestra se multiplica por la ventana de Hann, que lleva los bordes suavemente a cero:

$$w[n] = 0.5\left(1 - \cos\frac{2\pi n}{N-1}\right)$$

![Ventana de Hann y fuga espectral](img/audio-hann.png)

En la figura, un seno de 1000 Hz (que no cae justo en un bin) sin ventana deja energía por encima de −50 dB en todo el rango mostrado. Con Hann cae por debajo de −70 dB, nuestro piso, a unos 200 Hz del pico. En la práctica, cada nota ilumina solo sus bandas y no todo el visualizador.

### 4.3 Paso 2: FFT y magnitud en decibeles

```csharp
FastFourierTransform.FFT(true, M, _buffer);       // M = 11 → 2^11 = 2048
...
float mag = MathF.Sqrt(re * re + im * im) * 4f;
float db  = 20f * MathF.Log10(mag + 1e-9f);
level[k]  = Math.Clamp((db - MinDb) / (MaxDb - MinDb), 0f, 1f);   // -70..0 dB → 0..1
```

- Solo se usan los bins $1 \dots N/2 - 1$. La segunda mitad es el espejo de la primera (la señal es real) y el bin 0 es el nivel de continua, que no es sonido.
- **Factor ×4:** NAudio ya divide entre $N$. Un seno de amplitud $A$ reparte su energía en dos bins (frecuencia positiva y negativa), lo que da $A/2$, y la ventana de Hann reduce la ganancia a la mitad, lo que da $A/4$. Multiplicar por 4 hace que un seno a volumen máximo marque 0 dB.
- **Decibeles:** el oído percibe el volumen de forma logarítmica. En escala lineal las bandas débiles serían invisibles; en dB, el rango −70…0 dB se reparte de forma pareja en la barra 0…1.
- El `+ 1e-9` evita calcular `log(0)`.

### 4.4 Paso 3: bandas logarítmicas

El oído también percibe la **altura** de forma logarítmica: de 100 a 200 Hz hay una octava, y de 5000 a 5100 Hz casi no se nota diferencia. Si se repartieran los 1023 bins en barras iguales, casi todo el visualizador mostraría agudos.

Por eso el rango 20 Hz–16 kHz se divide en 32 bandas con la misma proporción entre sus bordes:

$$f_b = f_{\min}\left(\frac{f_{\max}}{f_{\min}}\right)^{b/B}, \qquad b = 0, \dots, B$$

Cada banda se queda con el **máximo** de los bins que cubre (no el promedio), para que una nota fuerte se vea aunque esté rodeada de bins débiles.

![Bins por banda](img/audio-bandas.png)

| Banda | Rango (Hz) | Bins FFT | Grupo |
|---|---|---|---|
| 0 | 20 – 25 | 1 | Graves |
| 5 | 57 – 70 | 2–3 | Graves |
| 11 | 199 – 245 | 9–11 | Graves |
| 12 | 245 – 302 | 11–14 | Medios |
| 18 | 859 – 1059 | 39–49 | Medios |
| 24 | 3008 – 3707 | 139–172 | Medios |
| 25 | 3707 – 4569 | 172–212 | Agudos |
| 31 | 12 984 – 16 000 | 602–743 | Agudos |

**Limitación conocida:** como la resolución es 21.5 Hz, las bandas 0, 1 y 2 (20–37 Hz) caen en el mismo bin y siempre muestran el mismo valor. Se podría mejorar con una FFT de 4096 u 8192 solo para los graves, a cambio de más retraso. Para el objetivo visual del proyecto no fue necesario.

### 4.5 Paso 4: suavizado temporal

Si cada frame mostrara el valor crudo, las barras temblarían. Se aplica una caída exponencial:

$$\text{banda}_t = \max\left(\text{nuevo}_t,\ \text{banda}_{t-1} \cdot \text{Decay}\right)$$

- Cuando el sonido **sube**, la barra salta de inmediato, así que los golpes se sienten.
- Cuando **baja**, la barra cae poco a poco en lugar de desaparecer.

![Suavizado](img/audio-suavizado.png)

`Decay` se controla con el deslizador **Suavizado** de la interfaz (0.5 = nervioso, 0.97 = muy suave; por defecto 0.85).

### 4.6 Graves, medios y agudos

Son el promedio de las bandas cuya frecuencia central cae en cada rango:

| Valor | Rango | Qué suele sonar ahí |
|---|---|---|
| `Bass` | 20 – 250 Hz | bombo, bajo |
| `Mid` | 250 – 4000 Hz | voz, guitarras, piano |
| `Treble` | 4000 – 16 000 Hz | platillos, hi-hat, "s" de la voz |

Los visualizadores los usan como "palancas" simples: por ejemplo, escalar una figura con `Bass` o rotarla con `Mid`.

### 4.7 Sensibilidad

El deslizador **Sensibilidad** aplica una ganancia $k \in [0.5, 2.5]$ (1.0 por defecto) a todas las características, recortando a 0…1. Sirve para canciones grabadas muy bajas o muy comprimidas.

---

## 5. Contrato con los visualizadores

Todo lo anterior se entrega en un solo objeto, para que las Personas 2 y 3 no tengan que saber nada de audio:

```csharp
public sealed class AudioFeatures
{
    public float[] Waveform { get; init; }   // 2048 muestras, -1..1
    public float[] Bands    { get; init; }   // 32 bandas, 0..1
    public float   Rms      { get; init; }   // 0..1
    public float   Bass, Mid, Treble;        // 0..1
}
```

Cada efecto implementa `IVisualizer.Render(canvas, audio, settings, dt)` y se registra en `VisualizerRegistry`. El bucle de la interfaz llama al efecto activo unas 60 veces por segundo y copia el `PixelCanvas` a pantalla con `LockBits`, que copia todo el arreglo de píxeles de una vez en lugar de pintar píxel por píxel con GDI.

---

## 6. Interfaz

Basada en el diseño de Figma "DreamMusic" (`docs/figma/diseno-referencia.png`), en tres columnas y una barra de reproducción abajo:

| Zona | Contenido |
|---|---|
| Izquierda | Biblioteca (abrir, limpiar), lista de efectos, pantalla completa, ajustes de audio (sensibilidad, suavizado) |
| Centro | Buscador, visualizador, divisor arrastrable, lista de canciones |
| Derecha | Medidores de graves/medios/agudos/RMS, paletas y colores personalizados, cola "A continuación" |
| Abajo, de lado a lado | Canción actual con carátula; detener, anterior, reproducir/pausa, siguiente y pantalla completa; barra de progreso (máximo 720 px de ancho); volumen |

**Divisor arrastrable.** El visualizador y la lista se reparten el alto en porcentaje (55 % / 45 % al inicio). `SplitGrip` es una franja de 12 px entre los dos: al arrastrarla se recalcula el porcentaje, y ninguna de las dos partes baja de 110 px. Con doble clic vuelve al reparto inicial.

**Controles propios.** Los controles estándar de WinForms no se parecían al diseño, así que se hicieron controles propios: `SliderBar`, `LevelMeter`, `SearchBox`, `TrackList`, `UpNextList` y `GradientPanel`. Son elementos de interfaz; **las visualizaciones** sí respetan la regla del enunciado y se dibujan píxel a píxel con los algoritmos del equipo sobre `PixelCanvas`.

**Personalización.** Hay 6 paletas predefinidas (Dream, Neon, Océano, Synth, Fuego, Mono) y tres botones para elegir libremente el color primario, el secundario y el fondo con `ColorDialog`. Los colores viajan a los efectos en `VisualSettings`. Toda la interfaz sigue al color principal: `Theme.Apply` toma su matiz (H del modelo HSL) y genera los demás tonos (fondo degradado, lista, buscador, barra inferior, barras deslizantes, medidores) fijando la luminosidad de cada uno. Con la paleta Dream salen los rojos originales del Figma; si el color es gris (Mono), la interfaz queda en grises, y si es muy oscuro, el acento se aclara para que se lea sobre el fondo.

**Metadatos.** `TrackInfo` lee con TagLibSharp las etiquetas ID3 del MP3: título, artista, álbum y la carátula incrustada (frame APIC). Si no hay etiquetas, usa el nombre del archivo y una carátula por defecto.

**Otras funciones:**

- Arrastrar archivos a la ventana.
- Búsqueda en vivo por título, artista o álbum; Enter reproduce el primer resultado.
- Pantalla completa (F11): el visualizador se dibuja a media resolución para mantener la fluidez.
- Atajos de teclado: Espacio (play/pausa), ←/→ (±5 s), ↑/↓ (volumen), N/P (siguiente/anterior), F11/Esc.
- "Anterior" reinicia la canción si ya pasaron más de 3 s, y si no, va a la canción anterior.

---

## 7. Capturas

Todas las capturas son de la aplicación real reproduciendo archivos MP3 locales, que no se incluyen en el repositorio.

### 7.1 Vista principal

Paleta Dream (la del diseño de Figma) con el efecto «Forma de onda». Se ven las tres columnas, la carátula y las etiquetas ID3 sobre el visualizador, los medidores de graves, medios, agudos y RMS, y la cola «A continuación».

![Vista principal con la paleta Dream](img/ui-dream.jpg)

### 7.2 Paletas: la interfaz sigue al color principal

`Theme.Apply` toma el matiz del color principal y regenera fondo, lista, barras y medidores. Con Mono, que no tiene matiz, todo queda en grises.

| Neon | Synth | Mono |
|---|---|---|
| ![Paleta Neon](img/ui-neon.jpg) | ![Paleta Synth](img/ui-synth.jpg) | ![Paleta Mono](img/ui-mono.jpg) |

### 7.3 Divisor arrastrable

Con la paleta Océano y el divisor llevado hacia arriba, la lista de canciones gana espacio y el visualizador se reduce a una franja. El efecto se sigue dibujando al nuevo tamaño.

![Divisor arrastrado con la paleta Océano](img/ui-divisor.jpg)

### 7.4 Los cinco efectos con la misma canción

Capturas tomadas seguidas, entre los segundos 55 y 67 de la canción. Los medidores de la derecha muestran los valores de `AudioFeatures` que recibe cada efecto en ese instante.

| Forma de onda (Persona 1) | Barras de espectro (Persona 2) |
|---|---|
| ![Forma de onda](img/app-onda.jpg) | ![Barras de espectro](img/app-barras.jpg) |
| **Figuras sincronizadas (Persona 2)** | **Curvas animadas (Persona 3)** |
| ![Figuras sincronizadas](img/app-figuras.jpg) | ![Curvas animadas](img/app-curvas.jpg) |

**Cubo 3D (Persona 3)**

![Cubo 3D](img/app-cubo.jpg)

---

## 8. Integración final

Una vez fusionados los Pull Requests #22 a #32, se probó todo junto sobre `main`:

| Prueba | Resultado |
|---|---|
| `dotnet build MusicPlayer.slnx` | 0 errores, 0 advertencias |
| `dotnet run --project tests/RasterChecks` | Todas las comprobaciones correctas |
| `dotnet run --project tests/Curves3DChecks` | 109 correctas, 0 fallos |
| Abrir 8 MP3 por línea de comandos | Se cargan con sus etiquetas y carátulas, y empieza la primera |
| Cambiar entre los 5 efectos durante la reproducción | Todos responden a la música (capturas de 7.4) |
| Cerrar la aplicación | Termina con código 0 |

**Cambio de integración.** Mientras la Persona 3 no tenía lista `Matrix3`, `PolygonTransform` (Persona 2) comprobaba al iniciar si la clase funcionaba y, si no, usaba una fórmula equivalente. Con `Matrix3` ya implementada se quitaron esa comprobación y la fórmula temporal, así que las figuras se transforman siempre con el producto $T \cdot R \cdot S$ de matrices propias. Las dos baterías de pruebas siguen pasando sin cambios en sus resultados.

---

## 9. Cómo regenerar las figuras

```
python docs/scripts/figuras_audio.py
```

El script replica en Python los mismos cálculos de `FftAnalyzer.cs` (mismas constantes), así que las figuras corresponden al código real.
