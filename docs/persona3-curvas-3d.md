# Persona 3: Curvas, recorte y geometría 3D

Autor: Edgar Damián Toscano Coro (Damian12T).

Archivos: `src/MusicPlayer/Curves/`, `src/MusicPlayer/Clipping/`, `src/MusicPlayer/Geometry3D/`, `Visualizers/BezierVisualizer.cs` y `Visualizers/WireframeVisualizer.cs`.

---

## 1. Introducción

El reproductor convierte el audio en números (graves, medios, agudos y volumen) y los visualizadores convierten esos números en imágenes. Esta parte del proyecto aporta la geometría que hace posible dos de esos efectos: curvas suaves definidas por pocos puntos, transformaciones en 2D y 3D, proyección en perspectiva y recorte contra el área visible.

Ningún trazo proviene de una función gráfica prediseñada. Cada algoritmo calcula coordenadas, la clase `Line` las une con Bresenham y cada píxel se escribe con `PixelCanvas.SetPixel`.

## 2. Objetivos

- Evaluar curvas de Bézier y B-Spline a partir de sus puntos de control.
- Recortar líneas y polígonos contra una ventana rectangular.
- Implementar a mano las matrices homogéneas 3×3 y 4×4, sin `Matrix3x2` ni `Matrix4x4`.
- Proyectar un modelo 3D de alambre con perspectiva y sin errores cerca de la cámara.
- Sincronizar dos efectos con el audio, respetando los colores elegidos por el usuario.
- Comprobar los algoritmos con resultados calculados a mano.

---

## 3. Fundamentos teóricos

### 3.1 Curvas de Bézier y algoritmo de De Casteljau

Una curva de Bézier de grado $n$ se define con $n+1$ puntos de control. Empieza en el primero, termina en el último y los intermedios la atraen sin que tenga que pasar por ellos. Su forma explícita usa los polinomios de Bernstein:

$$C(t) = \sum_{i=0}^{n} \binom{n}{i} (1-t)^{n-i} t^i P_i, \qquad 0 \le t \le 1$$

La implementación usa **De Casteljau**, que llega al mismo resultado solo con interpolaciones lineales:

$$P_i^{(k)} = (1-t)\,P_i^{(k-1)} + t\,P_{i+1}^{(k-1)}$$

En cada nivel $k$ queda un punto menos. Cuando queda uno solo, ese es $C(t)$.

**Ejemplo a mano.** Con $P_0=(0,0)$, $P_1=(4,8)$, $P_2=(8,0)$ y $t=0.5$:

1. Nivel 1: $(2,4)$ y $(6,4)$.
2. Nivel 2: $(4,4)$, que es el punto de la curva.

La figura muestra los niveles de una cúbica para $t=0.5$: gris (puntos de control), violeta (nivel 1), ámbar (nivel 2) y blanco (punto final).

![Prueba matemática: De Casteljau](capturas/persona3/prueba-bezier.png)

El costo es $O(n^2)$ por punto. En una Bézier mover un punto de control modifica toda la curva.

### 3.2 B-Spline uniforme y Cox-de Boor

Una B-Spline de grado $p$ une varios tramos polinómicos. Cada punto se calcula como:

$$C(u) = \sum_{i=0}^{n-1} N_{i,p}(u)\,P_i$$

Las funciones base se obtienen con la relación de Cox-de Boor sobre un vector de nodos $u_0, u_1, \dots$:

$$N_{i,0}(u) = \begin{cases} 1 & u_i \le u < u_{i+1} \\ 0 & \text{en otro caso} \end{cases}$$

$$N_{i,k}(u) = \frac{u-u_i}{u_{i+k}-u_i} N_{i,k-1}(u) + \frac{u_{i+k+1}-u}{u_{i+k+1}-u_{i+1}} N_{i+1,k-1}(u)$$

Por convención, un cociente con denominador cero vale cero.

Se eligió la variante **uniforme no anclada**, con nodos $0, 1, 2, \dots$, porque el proyecto pide una B-Spline uniforme en la que cada tramo dependa solo de $p+1$ puntos. Esto implica que:

- Se necesitan al menos $p+1$ puntos de control.
- El dominio válido es $[u_p, u_n]$: solo ahí los pesos suman 1.
- La curva no pasa por el primer ni el último punto. En grado 3 empieza en $(P_0 + 4P_1 + P_2)/6$.
- Para cerrarla basta repetir al final los primeros $p$ puntos.

| | Bézier | B-Spline uniforme |
|---|---|---|
| Grado | Número de puntos menos 1 | Se elige, independiente del número de puntos |
| Extremos | Pasa por ellos | No pasa por ellos |
| Mover un punto | Cambia toda la curva | Cambia como máximo $p+1$ tramos |

En la figura, ambas curvas usan los mismos seis puntos. La Bézier (verde) promedia todos y queda casi plana; la B-Spline cúbica (violeta) sigue mejor el polígono.

![Prueba matemática: Bézier y B-Spline](capturas/persona3/prueba-bspline.png)

### 3.3 Recorte de líneas: Cohen-Sutherland

El plano se divide en nueve regiones. Cada extremo recibe un código de 4 bits que indica de qué lados de la ventana está fuera:

| Bit | Valor | Condición (Y de pantalla, hacia abajo) |
|---|---|---|
| Izquierda | 1 | $x < x_{min}$ |
| Derecha | 2 | $x > x_{max}$ |
| Abajo | 4 | $y > y_{max}$ |
| Arriba | 8 | $y < y_{min}$ |

1. Si los dos códigos son 0, el segmento se acepta completo (aceptación trivial).
2. Si el AND de los códigos no es 0, ambos extremos están del mismo lado y se rechaza (rechazo trivial).
3. En otro caso, un extremo exterior se mueve al borde que indica su código y se repite.

La intersección con un borde vertical es $y = y_a + (y_b-y_a)\frac{x_{borde}-x_a}{x_b-x_a}$; con uno horizontal se intercambian los ejes. El denominador no puede ser cero: si los extremos compartieran esa coordenada, estarían del mismo lado y el paso 2 ya los habría rechazado.

![Prueba matemática: recorte de líneas](capturas/persona3/prueba-recorte-lineas.png)

### 3.4 Recorte de polígonos: Sutherland-Hodgman

El polígono se recorta contra un borde a la vez y la salida de cada borde es la entrada del siguiente. Para cada arista, de `previous` a `current`:

| previous | current | Vértices que se agregan |
|---|---|---|
| Dentro | Dentro | `current` |
| Dentro | Fuera | Intersección |
| Fuera | Dentro | Intersección y `current` |
| Fuera | Fuera | Ninguno |

**Limitación conocida:** el resultado es siempre un único polígono. Si un polígono cóncavo queda dividido en varias partes, estas permanecen unidas por aristas que coinciden con el borde de la ventana.

![Prueba matemática: recorte de polígonos](capturas/persona3/prueba-recorte-poligonos.png)

### 3.5 Matrices homogéneas 2D

Una matriz 2×2 puede escalar y rotar, pero no trasladar. Al escribir el punto como $(x, y, 1)$, las tres operaciones se expresan como un producto $p' = M\,p$:

$$T=\begin{bmatrix}1&0&t_x\\0&1&t_y\\0&0&1\end{bmatrix}\quad S=\begin{bmatrix}s_x&0&0\\0&s_y&0\\0&0&1\end{bmatrix}\quad R=\begin{bmatrix}\cos\theta&-\sin\theta&0\\\sin\theta&\cos\theta&0\\0&0&1\end{bmatrix}$$

El producto se calcula fila por columna: $(AB)_{ij}=\sum_k A_{ik}B_{kj}$. No es conmutativo. En $T\,R\,S\,p$ se aplica primero la escala, luego la rotación y por último la traslación.

### 3.6 Matrices homogéneas 3D

Es la misma idea con $(x, y, z, 1)$ y matrices 4×4. Hay una rotación por eje y cada una deja fija su coordenada:

$$R_x:\ \begin{aligned}y'&=y\cos\theta-z\sin\theta\\z'&=y\sin\theta+z\cos\theta\end{aligned}\qquad R_y:\ \begin{aligned}x'&=x\cos\theta+z\sin\theta\\z'&=-x\sin\theta+z\cos\theta\end{aligned}\qquad R_z:\ \begin{aligned}x'&=x\cos\theta-y\sin\theta\\y'&=x\sin\theta+y\cos\theta\end{aligned}$$

La figura muestra el cubo sin girar y girado 35° en X, Y y Z. Las aristas cercanas están en verde y las lejanas en violeta.

![Prueba matemática: rotaciones del cubo](capturas/persona3/prueba-cubo-ejes.png)

### 3.7 Proyección en perspectiva

El ojo está en $(0,0,-d)$, mira hacia $+Z$ y el plano de proyección es $z=0$. Por triángulos semejantes:

$$x' = \frac{x\,d}{z+d}, \qquad y' = \frac{y\,d}{z+d}$$

Después se escala y se centra en la pantalla. La Y cambia de signo porque en pantalla crece hacia abajo:

$$x_p = \frac{W}{2} + x'\cdot zoom, \qquad y_p = \frac{H}{2} - y'\cdot zoom$$

**Ejemplo.** Con $d=4$ y $zoom=200$, un punto con $x=1$ en $z=0$ queda a 200 px del centro. En $z=4$ (el doble de distancia al ojo) queda a 100 px.

Si $z+d \le 0$ el punto está en el ojo o detrás, y la división daría infinito o una imagen invertida. Por eso las aristas se cortan antes con un **plano cercano**.

### 3.8 Modelos de alambre y Bresenham

Un modelo *wireframe* guarda vértices y pares de índices que indican qué vértices se unen. El cubo tiene 8 vértices y 12 aristas. No hay caras ni ocultamiento: se ven todas las aristas.

Una recta 3D se proyecta como una recta 2D, así que basta proyectar los extremos. Bresenham une esos extremos usando solo enteros: un error acumulado decide en cada paso si también se avanza en el otro eje. La clase `Line` ya existía en el proyecto; aquí solo se reutiliza.

---

## 4. Desarrollo e implementación

### 4.1 Relación entre las clases

```mermaid
classDiagram
    Shape <|-- Curve
    Curve <|-- BezierCurve
    Curve <|-- BSplineCurve
    IVisualizer <|.. BezierVisualizer
    IVisualizer <|.. WireframeVisualizer
    Curve ..> Line : dibuja con
    BezierVisualizer *-- BezierCurve
    BezierVisualizer *-- BSplineCurve
    WireframeVisualizer *-- WireframeModel
    WireframeVisualizer *-- Camera
    WireframeModel ..> Matrix4 : transforma
    WireframeModel ..> Camera : proyecta
    WireframeModel ..> ClipWindow : recorta
    WireframeModel ..> Line : dibuja con
```

- **Abstracción y herencia:** `Curve` define `Evaluate()` como abstracto y resuelve el dibujo una sola vez. Cada curva concreta aporta solo su matemática.
- **Polimorfismo:** la interfaz llama a `IVisualizer.Render` sin saber qué efecto está activo.
- **Encapsulamiento:** los códigos de región, las intersecciones y las funciones base son privados.
- **Composición:** el visualizador del cubo reúne un modelo y una cámara; el modelo usa una ventana de recorte y líneas.

### 4.2 `BezierCurve`

`Evaluate()` reparte `Samples` puntos entre $t=0$ y $t=1$. El cálculo ocurre en una copia, de modo que los puntos de control no cambian:

```csharp
ControlPoints.CopyTo(work);   // los puntos de control originales no se tocan
for (int last = work.Length - 1; last > 0; last--)
    for (int i = 0; i < last; i++)
        work[i] = (1 - t) * work[i] + t * work[i + 1];
return work[0];
```

El ciclo externo recorre los niveles; el interno interpola entre vecinos.

### 4.3 `BSplineCurve`

La recursión de Cox-de Boor repite muchas veces las mismas funciones base. Para evitarlo se resuelve por niveles: `basis[i]` pasa de $N_{i,0}$ a $N_{i,1}$ y así hasta $N_{i,p}$.

```csharp
for (int k = 1; k <= Degree; k++)
    for (int i = 0; i + k < basis.Length; i++)
        basis[i] = Ratio(u - knots[i], knots[i + k] - knots[i]) * basis[i]
            + Ratio(knots[i + k + 1] - u, knots[i + k + 1] - knots[i + 1]) * basis[i + 1];
```

`Ratio` devuelve 0 si el denominador es 0. Como los intervalos de grado 0 son semiabiertos, el final del dominio se asigna al último tramo válido; sin ese ajuste el último punto sería $(0,0)$. Si hay menos de `Degree + 1` puntos se devuelve una lista vacía.

### 4.4 `ClipWindow`

`ClipLine` trabaja con copias y solo modifica los extremos si el segmento es visible. Cada extremo cruza como máximo dos bordes, por lo que el ciclo se limita a cuatro recortes y siempre termina.

```csharp
if ((codeP | codeQ) == Inside)   // aceptacion trivial: los dos dentro
{
    a = p;
    b = q;
    return true;
}
if ((codeP & codeQ) != 0) return false;   // rechazo trivial: los dos del mismo lado
```

`ClipPolygon` reutiliza `OutCode` e `Intersect`:

```csharp
if (previousInside != currentInside) AddVertex(output, Intersect(previous, current, edge));
if (currentInside) AddVertex(output, current);
```

Los bordes cuentan como interior. `AddVertex` evita repetir un vértice cuando está justo sobre el borde. Los valores NaN o infinitos se descartan al inicio.

### 4.5 `Matrix3`

Ofrece `Translation`, `Scale`, `Rotation`, el operador `*` y `Transform`. El ángulo va en radianes; un giro positivo lleva $+X$ hacia $+Y$, que en pantalla se ve en sentido horario.

```csharp
// Escalar, luego girar y por último trasladar (se lee de derecha a izquierda)
Matrix3 m = Matrix3.Translation(x, y) * Matrix3.Rotation(angulo) * Matrix3.Scale(sx, sy);

// Girar alrededor de un centro c
Matrix3 g = Matrix3.Translation(c.X, c.Y) * Matrix3.Rotation(angulo) * Matrix3.Translation(-c.X, -c.Y);
```

**Integración con la Persona 2.** `PolygonTransform` compone $T\,R\,S$ con esta misma convención. Al principio detectaba si `Matrix3` estaba disponible y, si no, usaba una fórmula equivalente. En la integración final se retiró esa alternativa, así que ahora siempre usa la ruta matricial.

### 4.6 `Matrix4`

Sigue la misma convención en 4×4, con `RotationX`, `RotationY` y `RotationZ`. La fila inferior es $(0,0,0,1)$, así que $w$ siempre vale 1; la división de perspectiva corresponde a `Camera`.

### 4.7 `Camera`

`Project` aplica las fórmulas de 3.7. La profundidad se limita a `NearPlane` para que nunca se divida para cero. Como el mismo `Zoom` se usa en ambos ejes, el cubo no se deforma al cambiar la proporción de la ventana.

`ClipNear` corta un segmento 3D con el plano cercano: lo descarta si está completamente detrás y, si lo cruza, reemplaza el extremo oculto por el punto de cruce.

### 4.8 `WireframeModel`

`Draw` realiza este recorrido en cada fotograma:

```mermaid
flowchart LR
    A[Vértices originales] --> B[Matrix4.Transform]
    B --> C[Camera.ClipNear]
    C --> D[Camera.Project]
    D --> E[ClipWindow.ClipLine]
    E --> F[Line: Bresenham]
    F --> G[SetPixel]
```

Los vértices transformados se guardan en un arreglo nuevo. Los originales no cambian y el error de redondeo no se acumula. Una segunda versión de `Draw` recibe una función que asigna el color según la profundidad.

### 4.9 `BezierVisualizer` («Curvas animadas»)

- Dos cintas de nueve curvas de Bézier de grado 5 cada una. Sus seis puntos de control oscilan con funciones seno desfasadas.
- La curva central de cada cinta es más gruesa y muestra su polígono de control. Unas cuentas la recorren al avanzar $t$.
- En el centro hay un anillo B-Spline cúbico cerrado, con 15 puntos de control y ecos hacia afuera.

### 4.10 `WireframeVisualizer` («Cubo 3D»)

- El cubo principal primero se escala y luego se rota: `Rotation(0) * Matrix4.Scale(size, size, size)`.
- Un cubo interior gira en sentido contrario y tres ecos tenues se separan con los golpes.
- El suelo y el techo son otro `WireframeModel`. Parte de esa retícula queda detrás de la cámara, por lo que demuestra el plano cercano y el recorte en cada fotograma.

---

## 5. Integración con el audio

| Dato | Curvas animadas | Cubo 3D |
|---|---|---|
| `Bass` | Amplitud de las cintas y radio del anillo | Tamaño del cubo, separación de ecos y empuje del giro |
| `Mid` | Velocidad, separación de hebras y forma del anillo | Velocidad de giro |
| `Treble` | Cuentas, polígono de control y ondulación fina | Cubo interior y tamaño de los nodos |
| `Rms` | Intensidad del color | Intensidad del color |

- **Suavizado.** `SmoothedAudio` acerca cada nivel a su valor nuevo con $1-e^{-r\,dt}$, rápido al subir y lento al bajar. El resultado depende del tiempo y no de los fotogramas por segundo.
- **Golpes.** Se reutiliza `AudioPulseTracker`, de la Persona 2, para detectar ataques de graves sin duplicar ese algoritmo.
- **Silencio y pausa.** El movimiento se detiene de forma gradual y la figura queda visible y atenuada.
- **Colores.** Todos se mezclan a partir de `Primary`, `Secondary` y `Background`. No hay colores fijos.
- **Ajustes.** La sensibilidad y el suavizado del usuario llegan ya aplicados en `AudioFeatures`.

---

## 6. Pruebas y resultados

### 6.1 Comprobaciones automáticas

```powershell
dotnet run --project tests/Curves3DChecks
dotnet run --project tests/RasterChecks
```

`Curves3DChecks` terminó con **109 comprobaciones correctas y 0 fallos**. Usa `AudioFeatures` sintéticos, no audio real.

| Grupo | Qué se comprobó |
|---|---|
| `Matrix3` | Identidad, traslación, escala, giros de 0°, 90° y 180°, producto a mano, orden y uso desde `PolygonTransform` |
| Bézier | Grados 1, 2 y 3 a mano en $t$ = 0, 0.25, 0.5, 0.75 y 1; grado 6 contra Bernstein; puntos repetidos; trazo continuo |
| B-Spline | Pesos 1-4-1 y 1-23-23-1, grados 1 a 5, continuidad, control local, cierre y mínimo de puntos |
| Recorte de líneas | Interior, exterior, horizontal, vertical, diagonal, esquinas, degenerada, NaN y 20 000 segmentos al azar |
| Recorte de polígonos | Convexos, cóncavo, varios límites, áreas calculadas a mano, sentido de giro y vértices en el borde |
| `Matrix4` y `Camera` | Giros por eje, inversa, orden, mitad de tamaño al doble de distancia y puntos detrás del ojo |
| `WireframeModel` | Las 12 aristas, plano cercano, viewport, lienzos mínimos y escalas extremas |
| Visualizadores | Reacción a graves y RMS, reposo, `dt` = 0, colores, tamaños de 1×1 a 1920×1080 y valores no finitos |

`RasterChecks` también pasa e informa `OK: transformaciones con Matrix3.`

**Rendimiento.** En compilación Release y a 1920×1080, el dibujo tardó 0.81 ms por fotograma en las curvas y 0.58 ms en el cubo. Es una medición local de referencia que no incluye el audio ni la interfaz.

### 6.2 Prueba en el reproductor con señal sintética

La señal se genera con `dotnet run --project tests/Curves3DChecks -- --wav archivo.wav` y contiene tramos de graves, medios, agudos, silencio y mezcla. Las siguientes son capturas de la aplicación real.

Cubo entre dos golpes (graves en 21 %) y durante un golpe (graves en 54 %):

![Aplicación: cubo entre golpes](capturas/persona3/app-cubo-valle.png)
![Aplicación: cubo durante un golpe](capturas/persona3/app-cubo-golpe.png)

Curvas animadas con graves y con medios:

![Aplicación: curvas con graves](capturas/persona3/app-curvas-graves.png)
![Aplicación: curvas con medios](capturas/persona3/app-curvas-medios.png)

Otras paletas y pantalla completa:

![Aplicación: curvas con otra paleta](capturas/persona3/app-curvas-paleta.png)
![Aplicación: cubo con otra paleta](capturas/persona3/app-cubo-paleta.png)
![Aplicación: cubo en pantalla completa](capturas/persona3/app-cubo-completa.png)

También se verificó: aparición de ambos efectos en el menú, cambio entre los cinco efectos, pausa (la imagen queda inmóvil) y reanudación, cambio de canción, sensibilidad y suavizado en sus extremos, cambio de tamaño de la ventana, salida de pantalla completa y cierre sin errores.

### 6.3 Prueba con música real

Se reprodujo un MP3 local y se observaron ambos efectos durante algunos segundos, con graves entre 55 % y 80 %. Las cintas ocuparon casi todo el alto del lienzo y el cubo giró y pulsó de forma visible. Fue una revisión visual de una sola canción, no una medición. El archivo no se incluye en el repositorio y por eso las capturas publicadas usan la señal sintética.

---

## 7. Conclusiones

- De Casteljau permite evaluar una Bézier de cualquier grado solo con interpolaciones lineales, y cada nivel puede dibujarse y explicarse.
- La B-Spline separa el grado del número de puntos y ofrece control local, por lo que resultó adecuada para un anillo cerrado con 15 puntos.
- Los códigos de región resuelven los casos simples con operaciones de bits y sirven tanto para líneas como para polígonos.
- Las coordenadas homogéneas permiten combinar traslación, rotación y escala en un solo producto, siempre que se respete el orden.
- En perspectiva, recortar en 2D no es suficiente: las aristas que pasan detrás de la cámara deben cortarse en 3D antes de dividir por la profundidad.
- Separar la matemática, el dibujo y la reacción al audio permitió probar cada parte sin abrir la aplicación.

## 8. Recomendaciones

- **Rendimiento:** ajustar `Samples` según la longitud de la curva si se agregan muchas más curvas por fotograma.
- **Estabilidad:** mantener `NearPlane` mayor que cero y cortar las aristas con `ClipNear` antes de proyectarlas.
- **Precisión:** transformar siempre los vértices originales y guardar solo los ángulos, para no acumular error de redondeo.
- **Recorte:** usar un algoritmo como Weiler-Atherton si se necesita separar un polígono cóncavo en varias partes.
- **Mantenimiento:** ejecutar `Curves3DChecks` y `RasterChecks` antes de cada Pull Request.
- **Animación:** la interfaz entrega un `dt` fijo de 16 ms. Medir el tiempo real entre fotogramas mantendría la velocidad exacta en equipos lentos.
