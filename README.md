# Pole Elektrostatyczne (Electrostatic Field Simulation)

A high-performance interactive Windows Forms application built with C# and .NET 10.0 that simulates electrostatic fields, potential fields, and charged particle trajectories in real-time.

## ✨ Features

- **Interactive Charges**: Place, remove, and modify positive or negative charges on the canvas dynamically.
- **Potential Field Visualization**: Renders a high-resolution heatmap of the electrostatic potential with multiple themes (Gray, Red, Green, Blue, Full Spectrum).
- **Electric Vector Field**: Displays a vector field representing the direction and magnitude of the electric field forces.
- **Particle Simulation**:
  - Add test particles with adjustable mass and charge.
  - Slingshot-like launch mechanics with interactive drag-and-drop.
  - Smooth trajectory trails with configurable fading effects and damping.
- **Advanced Rendering**:
  - Infinite scaling with sharp zooming and panning operations.
  - Real-time caching of geometric primitives for ultra-smooth GDI+ vector drawing during navigation.
- **Intuitive UI**:
  - Configurable UI with well-organized side panels, dividers, and tooltips.
  - Interactive legend indicating relative potential strengths.
  - Interactive status bar to track calculations (e.g., Draw Potential Field progress).

## 🚀 Getting Started

### Prerequisites

- [**.NET 10.0 SDK**](https://dotnet.microsoft.com/download) or higher

### Build & Run

1. Clone or download the repository.
2. Open the `.slnx` solution file in Visual Studio, or run in the CLI:

```bash
cd "Pole Elektrostatyczne"
dotnet run --project ElectrostaticField
```

## 🎮 How to Use

- **Placing Charges**: Select a charge type (+ or -), adjust the magnitude, and click anywhere on the canvas to place it.
- **Visualizing Potential**: Click **Draw Potential Field** to compute and render the heatmap across the entire canvas.
- **Simulating Particles**: Switch to particle simulation mode, adjust mass/charge, and drag backward to launch a particle like a slingshot. Trails will automatically follow the particle's trajectory affected by the electric field of stationary charges.
- **Navigation**: Use mouse wheel to zoom in/out, and click & drag the background to pan sharp, anti-aliased geometry.

## 🛠️ Technology Stack

- C# language features
- .NET 10.0 Windows Forms (`net10.0-windows`)
- GDI+ rendering with geometry caching (System.Drawing)