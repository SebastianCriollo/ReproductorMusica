# Entregas de Mario-Anrrango

Cinco PR con incrementos funcionales. No fusionar sin la revisión de un compañero exigida por README.

| Orden | Rama | Base inicial | Contenido |
|---|---|---|---|
| 1 | `codex/raster-01-punto-medio` | `main` | Círculo, elipse y comprobaciones |
| 2 | `codex/raster-02-poligonos-relleno` | `codex/raster-01-punto-medio` | Polígono cerrado, Flood Fill y comprobaciones |
| 3 | `codex/raster-03-espectro` | `codex/raster-02-poligonos-relleno` | Barras FFT, registro y comprobaciones |
| 4 | `codex/raster-04-figuras-audio` | `codex/raster-03-espectro` | Figuras reactivas, relleno y comprobaciones |
| 5 | `codex/raster-05-transformaciones-informe` | `codex/raster-04-figuras-audio` | Transformaciones, integración pendiente de Matrix3 e informe |

Las ramas usan el prefijo del entorno de trabajo `codex/` y corresponden al alcance `feature/raster` del reparto. Se encadenan para que cada diff contenga solo su incremento. Todos los commits conservan el usuario y correo configurados por Mario. La asociación de autoría en GitHub requiere que ese correo esté vinculado a su cuenta.

Tras fusionar el PR 1, cambiar la base del PR 2 a `main`; repetir en orden. No borrar ramas anteriores hasta actualizar la base del siguiente PR. Evitar squash o rebase de los PR predecesores mientras existan ramas dependientes, porque pueden reaparecer cambios ya revisados. Usar merge commits para conservar la cadena. Los PR posteriores parten como borrador para señalar sus dependencias.

**Estado final:** los cinco PR se fusionaron en `main` (#22 a #26). La integración con `Matrix3` quedó validada tras el PR #31 de la Persona 3, y la fórmula temporal se retiró en la integración final.

Las cinco entregas representan trabajo distinto; cinco commits locales no equivalen por sí solos a cinco PR publicados. Cada PR necesita revisión de un compañero. El informe identifica las limitaciones que quedan para la integración grupal.
