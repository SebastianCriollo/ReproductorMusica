"""
Genera las figuras de la seccion de Audio del informe (docs/img/audio-*.png).
Reproduce en Python los mismos calculos que src/MusicPlayer/Audio/FftAnalyzer.cs.

Uso (desde la raiz del repo):  python docs/scripts/figuras_audio.py
Requiere: numpy, matplotlib
"""
from pathlib import Path

import matplotlib.pyplot as plt
import numpy as np

OUT = Path(__file__).resolve().parent.parent / "img"
OUT.mkdir(exist_ok=True)

# Mismas constantes que FftAnalyzer.cs
N = 2048
SR = 44100
MIN_F, MAX_F = 20.0, 16000.0
MIN_DB, MAX_DB = -70.0, 0.0
BANDS = 32
BIN_HZ = SR / N

plt.rcParams.update({"figure.dpi": 110, "font.size": 10, "axes.grid": True, "grid.alpha": 0.3})
ROJO, NARANJA, GRIS = "#f04040", "#ffaa3c", "#888888"


def hann(n):
    i = np.arange(n)
    return 0.5 * (1 - np.cos(2 * np.pi * i / (n - 1)))


def espectro_db(x, ventana):
    """Igual que el C#: FFT escalada por 1/N, *4, a dB."""
    X = np.fft.fft(x * ventana) / N
    mag = np.abs(X[: N // 2]) * 4
    return 20 * np.log10(mag + 1e-9)


def bin_de(hz):
    return int(np.clip(int(hz / BIN_HZ), 1, N // 2 - 1))


def bordes(b):
    f0 = MIN_F * (MAX_F / MIN_F) ** (b / BANDS)
    f1 = MIN_F * (MAX_F / MIN_F) ** ((b + 1) / BANDS)
    return f0, f1


# ---------- 1) Ventana de Hann y fuga espectral ----------
t = np.arange(N) / SR
# 1000 Hz no cae justo en un bin (1000 / 21.53 = 46.4): es el peor caso de fuga
senal = 0.8 * np.sin(2 * np.pi * 1000 * t)
freqs = np.arange(N // 2) * BIN_HZ

fig, (a1, a2) = plt.subplots(1, 2, figsize=(11, 3.6))
a1.plot(np.ones(N), color=GRIS, label="Rectangular (sin ventana)")
a1.plot(hann(N), color=ROJO, label="Hann")
a1.set_title("Ventana aplicada a las 2048 muestras")
a1.set_xlabel("muestra n"); a1.set_ylabel("w[n]"); a1.legend(loc="lower center")

a2.plot(freqs, espectro_db(senal, np.ones(N)), color=GRIS, label="Rectangular")
a2.plot(freqs, espectro_db(senal, hann(N)), color=ROJO, label="Hann")
a2.axhline(MIN_DB, color="k", ls=":", lw=1)
a2.text(2600, MIN_DB + 2, "piso -70 dB (se ve como 0)", fontsize=8)
a2.set_xlim(0, 3000); a2.set_ylim(-140, 5)
a2.set_title("Seno de 1000 Hz, amplitud 0.8")
a2.set_xlabel("frecuencia (Hz)"); a2.set_ylabel("dB"); a2.legend()
fig.tight_layout(); fig.savefig(OUT / "audio-hann.png"); plt.close(fig)

# ---------- 2) Bandas logaritmicas ----------
fig, ax = plt.subplots(figsize=(11, 3.4))
for b in range(BANDS):
    f0, f1 = bordes(b)
    centro = np.sqrt(f0 * f1)
    color = ROJO if centro < 250 else NARANJA if centro < 4000 else "#4aa0ff"
    k0 = bin_de(f0); k1 = max(k0, bin_de(f1))
    ax.bar(f0, k1 - k0 + 1, width=f1 - f0, align="edge", color=color, edgecolor="white")
ax.set_xscale("log"); ax.set_yscale("log"); ax.set_ylim(0.8, 500)
for f, txt in [(250, "250 Hz"), (4000, "4 kHz")]:
    ax.axvline(f, color="k", ls="--", lw=1); ax.text(f * 1.05, 1.0, txt, fontsize=8)
ax.text(45, 250, "GRAVES", color=ROJO, weight="bold")
ax.text(700, 250, "MEDIOS", color=NARANJA, weight="bold")
ax.text(5000, 250, "AGUDOS", color="#4aa0ff", weight="bold")
ax.set_xlabel("frecuencia (Hz, escala log)"); ax.set_ylabel("bins FFT por banda")
ax.set_title("32 bandas: mismo ancho en escala log, pero cada vez mas bins de la FFT")
fig.tight_layout(); fig.savefig(OUT / "audio-bandas.png"); plt.close(fig)

# ---------- 3) Suavizado temporal (Decay) ----------
frames = np.arange(60)
entrada = np.where((frames >= 5) & (frames < 15), 1.0, 0.0)   # un golpe de bombo que dura 10 frames
fig, ax = plt.subplots(figsize=(8, 3.2))
ax.step(frames, entrada, where="post", color=GRIS, label="nivel de la FFT", lw=2)
for decay, c in [(0.5, NARANJA), (0.85, ROJO), (0.97, "#7850ff")]:
    y, prev = [], 0.0
    for v in entrada:
        prev = max(v, prev * decay)
        y.append(prev)
    ax.step(frames, y, where="post", color=c, label=f"Decay = {decay}")
ax.set_xlabel("frame (~16 ms)"); ax.set_ylabel("valor de la banda")
ax.set_title("Sube de inmediato, baja de forma exponencial")
ax.legend(); fig.tight_layout(); fig.savefig(OUT / "audio-suavizado.png"); plt.close(fig)

print("Figuras en", OUT)
