# Treadix — Enterprise Desktop Design System

## 1. Visual Philosophy
Treadix is a high-density, all-day **commercial tire & warehouse ERP desktop application**.
- **Inspired by:** Precision industrial & financial desktop tools (clean gridlines, high information density, calm contrast, unmistakable primary actions, fast keyboard navigation).
- **Explicitly Rejected:** AI-template rounded-card sprawl, glowing gradients, glassmorphism, decorative animations, oversized headers, emoji icons, and web-page layouts disguised as desktop apps.

## 2. Brand & Color Tokens

### Light Theme (Daylight Warehouse / Office)
- `Surface.Canvas`: `#F4F5F7`
- `Surface.Panel`: `#FFFFFF`
- `Surface.Subtle`: `#EBEEF2`
- `Surface.Sidebar`: `#11161D` (dark enterprise rail for clear spatial anchor)
- `Border.Default`: `#D8DEE6`
- `Border.Subtle`: `#E6EAF0`
- `Text.Primary`: `#111827`
- `Text.Secondary`: `#4B5563`
- `Text.Muted`: `#6B7280`
- `Accent.Primary`: `#0D7A5F` (Treadix Emerald — industrial, high contrast)
- `Accent.Hover`: `#0A644E`
- `Accent.Pressed`: `#084F3E`
- `Status.Success`: `#15803D` / `#DCFCE7`
- `Status.Warning`: `#B45309` / `#FEF3C7`
- `Status.Danger`: `#B91C1C` / `#FEE2E2`
- `Status.Info`: `#1D4ED8` / `#DBEAFE`

### Dark Theme (Low-Light Warehouse / Counter)
- `Surface.Canvas`: `#0F1217`
- `Surface.Panel`: `#161B22`
- `Surface.Subtle`: `#1E252E`
- `Surface.Sidebar`: `#0B0E12`
- `Border.Default`: `#2B333E`
- `Border.Subtle`: `#212832`
- `Text.Primary`: `#F1F5F9`
- `Text.Secondary`: `#CBD5E1`
- `Text.Muted`: `#8B98A8`
- `Accent.Primary`: `#10B981`
- `Accent.Hover`: `#34D399`
- `Accent.Pressed`: `#059669`
- `Status.Success`: `#34D399` / `#064E3B`
- `Status.Warning`: `#FBBF24` / `#451A03`
- `Status.Danger`: `#F87171` / `#450A0A`
- `Status.Info`: `#60A5FA` / `#1E3A8A`

### Theme Modes
- `Light`, `Dark`, and `System` (follows Windows `AppsUseLightTheme` registry setting dynamically).

## 3. Typography & Spacing Scale
- **Font Family:** `Segoe UI Variable Text`, `Segoe UI` (UI); `Cascadia Mono`, `Consolas` (SKUs, barcodes, tire sizes, prices, DOT codes).
- **Scale:** Caption `11px`, Body `13px`, Label `12px SemiBold`, Section `14px SemiBold`, Page Title `18px SemiBold`, KPI Value `22px Bold`.
- **Corner Radius:** Sharp/disciplined (`2px` inputs/buttons, `4px` panels/dialogs, `3px` status badges — never pill/balloon cards).
- **Density:** DataGrid row height `32px` (compact, scannable), toolbar height `40px`, sidebar width `220px` (collapsible to `52px` icon rail).

## 4. Iconography & Brand Assets
- Custom **Treadix Vector Logo** (geometric tire-tread hex/ring emblem in XAML `PathGeometry` + multi-size `.ico`).
- Crisp `16x16` monochrome vector `PathGeometry` icons for every navigation module and toolbar action — **zero emoji characters in UI chrome**.

## 5. Responsive & DPI Targets
Verified at `1366×768`, `1920×1080`, `2560×1440`, `3840×2160` and `100%`, `125%`, `150%`, `200%` Windows scaling.
