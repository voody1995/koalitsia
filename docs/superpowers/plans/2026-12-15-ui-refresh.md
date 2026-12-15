# "אני חי!" UI Refresh Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A new, smooth, per-pixel-alpha heart with a real heartbeat and hover status, plus a modern RTL settings window, without changing nudging behavior.

**Architecture:** New pure logic (heart state, status text, heartbeat curve, save rule) goes in `AniChai.Core` and is unit-tested. WinForms code in `AniChai.App` gets a shared heart renderer, a layered-window presenter for the floating heart, and a small owner-drawn control kit used by a rebuilt settings window.

**Tech Stack:** C# / .NET 8, WinForms (GDI+, `UpdateLayeredWindow`), xUnit, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-15-ui-refresh-design.md`

## Global Constraints

- Windows only, `net8.0-windows`, WinForms, **no new NuGet packages**; output stays one self-contained single-file `AniChai.exe`.
- UI copy is Hebrew, RTL. App name stays `אני חי!`; settings window title stays `אני חי! – הגדרות`.
- Heart colors: active gradient `#FF4D6D` → `#E01E4F`; off `#9AA3AF`; settings background `#F7F8FA`, cards white, accent `#E01E4F`, text `#1F2937`, muted `#6B7280`. Font `Segoe UI`.
- Heart path, in a 100×100 box (use verbatim): `M50,92 C20,70 4,52 4,32 C4,16 16,6 30,6 C40,6 47,12 50,20 C53,12 60,6 70,6 C84,6 96,16 96,32 C96,52 80,70 50,92 Z`.
- Heartbeat cycle: 1.1 s; two beats (strong then 70%), then rest.
- Floating heart window is 64×64 logical px, scaled by `DeviceDpi` (app runs `PerMonitorV2`).
- Nudging, `Schedule`, `SettingsStore`, heart position persistence and click/drag behavior do not change; existing tests keep passing.
- Statuses (exact): `כבוי` · `ממתין לשעות העבודה` · `פעיל · הזזה הבאה בעוד N דק'` · `פעיל · הזזה הבאה בעוד פחות מדקה` · `פעיל`.
- Prerequisite: a .NET 8 SDK. None is installed on this machine; Task 1 Step 1 installs a portable copy into the scratch folder (user-approved download). If it can't be installed, every "Run" step is executed by the GitHub Actions `build` job on a pushed branch instead.
- Do not push or open a PR without asking the user first.

## Review Focus

- Enabled but outside working hours must read `ממתין לשעות העבודה`, not `כבוי` (Task 1 test).
- Timer expiry must flip the state to Off and the text to `כבוי` (Task 1 test).
- Heartbeat curve stays within [0, 1] and is periodic, including negative times (Task 2 tests).
- Working hours on with no day selected must not be saveable (Task 1 rule test; Task 6 disables Save and shows `בחר לפחות יום אחד`).
- Transparent pixels around the heart must let clicks through, and the bitmap must match the window's pixel size at 125/150/200% scaling (Task 4; Windows-only, covered by the Task 7 manual checklist).
- Tray icon must not leak its native icon handle (Task 3).

---

### Task 1: Core status logic

**Files:**
- Modify: `src/AniChai.Core/Controller.cs`
- Create: `src/AniChai.Core/HeartState.cs`, `src/AniChai.Core/StatusFormatter.cs`, `src/AniChai.Core/SettingsRules.cs`
- Test: `tests/AniChai.Core.Tests/StatusTests.cs`

**Interfaces:**
- Produces:
  - `enum HeartState { Off, WaitingForHours, Active }`
  - `Controller.State : HeartState` — `Off` if `!Current.Enabled`; `WaitingForHours` if enabled but `!IsActive`; else `Active`.
  - `Controller.NextNudgeIn : TimeSpan?` — `null` unless `State == Active`; otherwise `max(0, interval − (now − last nudge))`, interval via `Schedule.ClampInterval`.
  - `static string StatusFormatter.Describe(HeartState state, TimeSpan? nextIn)` — exact strings from Global Constraints; minutes are rounded **up**; under one minute → `פחות מדקה`; `Active` with `null` → `פעיל`.
  - `static bool SettingsRules.IsSavable(Settings s)` — `false` only when `s.UseWorkingHours && s.Days.Length == 0`.

- [ ] **Step 1: Install a portable .NET 8 SDK** (user-approved) with the official `dotnet-install.ps1` from `https://dot.net/v1/dotnet-install.ps1` into a folder under the scratchpad (`-Channel 8.0 -InstallDir <folder>`); put it first on `PATH` for the session; verify `dotnet --version` prints `8.`.
- [ ] **Step 2: Write failing tests** in `StatusTests.cs` (own fake clock helper like `ControllerTests.Make`): `State_off_when_disabled`, `State_waiting_when_enabled_outside_hours` (hours 01:00–02:00, clock 10:00), `State_active_when_enabled_in_hours`, `State_off_after_timer_expiry` (timer 30 min, advance 31, `Tick()`), `NextNudgeIn_counts_down` (interval 10: after 3 min → 7 min; after the nudge fires → 10 min), `NextNudgeIn_null_when_not_active`, `Describe_formats_all_states` (`(Active, 6m30s)` → `פעיל · הזזה הבאה בעוד 7 דק'`; `(Active, 20s)` → `פעיל · הזזה הבאה בעוד פחות מדקה`; `(Active, null)` → `פעיל`; `Off` → `כבוי`; `WaitingForHours` → `ממתין לשעות העבודה`), `IsSavable_false_only_when_hours_on_and_no_days`.
- [ ] **Step 3: Run** `dotnet test AniChai.sln` — expected FAIL (types missing).
- [ ] **Step 4: Implement** the four signatures above.
- [ ] **Step 5: Run** `dotnet test AniChai.sln` — expected all tests PASS (old and new).
- [ ] **Step 6: Commit** — `feat(core): heart state, next-nudge countdown, status text, save rule`

### Task 2: Heartbeat curve

**Files:**
- Create: `src/AniChai.Core/Heartbeat.cs`
- Test: `tests/AniChai.Core.Tests/HeartbeatTests.cs`

**Interfaces:**
- Produces: `static class Heartbeat { const double CycleSeconds = 1.1; static double Pulse(double seconds); }` — phase = `seconds / CycleSeconds` wrapped to [0,1) (also for negatives). Beat 1: phase 0.00–0.18, `sin²` bump, peak 1.0 at 0.09. Beat 2: phase 0.22–0.40, peak 0.7 at 0.31. Otherwise 0.

- [ ] **Step 1: Write failing tests:** `Pulse_is_periodic` (`Pulse(t) == Pulse(t + 1.1)` within 1e-9 for t = 0.05, 0.37, −0.4), `Pulse_stays_within_0_and_1` (every 10 ms from −5 s to 5 s), `Pulse_peaks_at_known_phases` (`Pulse(0.09 * 1.1) ≈ 1.0`, `Pulse(0.31 * 1.1) ≈ 0.7`, tolerance 1e-9), `Pulse_rests_late_in_cycle` (phases 0.45, 0.7, 0.99 → exactly 0).
- [ ] **Step 2: Run** `dotnet test AniChai.sln --filter HeartbeatTests` — expected FAIL.
- [ ] **Step 3: Implement** `Heartbeat.Pulse` as specified.
- [ ] **Step 4: Run** `dotnet test AniChai.sln` — expected all PASS.
- [ ] **Step 5: Commit** — `feat(core): two-beat heartbeat curve`

### Task 3: Heart renderer

**Files:**
- Create: `src/AniChai.App/HeartArt.cs`

**Interfaces:**
- Produces:
  - `static GraphicsPath HeartPath(RectangleF box)` — the Global Constraints path scaled into `box`, aspect preserved, centered.
  - `static Bitmap Render(int pixelSize, float scale, bool active)` — square `Format32bppPArgb`, fully transparent background; heart drawn at `scale` of 80% of `pixelSize`, vertically centered; active = gradient fill + soft shadow (draw a black-tinted copy at ¼ resolution offset down ~4% and upscale with `HighQualityBicubic`) + white highlight ellipse (~42% alpha, upper-left lobe); off = `#9AA3AF` flat with a fainter shadow and highlight. `SmoothingMode.AntiAlias`.
  - `static Icon TrayIcon()` — 32 px active heart; clone the icon and `DestroyIcon` the native handle from `GetHicon` so it does not leak.

- [ ] **Step 1: Implement** the three members above (no unit test: GDI+ output; verified in Task 7).
- [ ] **Step 2: Build** — `dotnet build src/AniChai.App/AniChai.App.csproj -c Debug`; expected 0 errors.
- [ ] **Step 3: Commit** — `feat(app): smooth bezier heart renderer`

### Task 4: Layered heart window

**Files:**
- Create: `src/AniChai.App/LayeredWindow.cs`
- Modify: `src/AniChai.App/HeartForm.cs`

**Interfaces:**
- Consumes: `HeartArt.Render`, `HeartArt.TrayIcon`, `Heartbeat.Pulse`, `Controller.State`, `Controller.NextNudgeIn`, `StatusFormatter.Describe`.
- Produces: `static class LayeredWindow { const int ExLayered = 0x80000, ExToolWindow = 0x80; static void Present(Form form, Bitmap premultiplied); }` — `UpdateLayeredWindow` with `ULW_ALPHA`, `AC_SRC_ALPHA`, destination = `form.Location`, size = bitmap size.

- [ ] **Step 1: Implement `LayeredWindow.Present`** (P/Invoke `UpdateLayeredWindow`, `GetDC`, `CreateCompatibleDC`, `SelectObject`, cleaning every handle).
- [ ] **Step 2: Rework `HeartForm`:** `CreateParams.ExStyle |= ExLayered | ExToolWindow`; remove `TransparencyKey`/`BackColor` key and `OnPaint`; `ClientSize = LogicalToDeviceUnits(64)`; frame = `HeartArt.Render(ClientSize.Width, scale, active)` then `LayeredWindow.Present`; active scale = `0.86 + 0.12 * Heartbeat.Pulse(seconds)`, off scale `0.84`, hover multiplies by `1.08`; the 40 ms animation timer runs only while `State == Active` or hovering or for ≤250 ms after a state change, then renders a last frame and stops; re-render on `OnDpiChanged`. Hover tooltip (`ToolTip`) text = `StatusFormatter.Describe(_c.State, _c.NextNudgeIn)`, refreshed on the 1 s tick. Click opens settings, drag moves, persistence — unchanged. `MakeIcon` → `HeartArt.TrayIcon()`. The `new SettingsForm(...)` call stays as it is until Task 6.
- [ ] **Step 3: Build** — `dotnet build src/AniChai.App/AniChai.App.csproj -c Debug`; expected 0 errors.
- [ ] **Step 4: Commit** — `feat(app): per-pixel-alpha heart with heartbeat and hover status`

### Task 5: Settings control kit

**Files:**
- Create: `src/AniChai.App/Ui/Theme.cs`, `src/AniChai.App/Ui/ToggleSwitch.cs`, `src/AniChai.App/Ui/DayChip.cs`, `src/AniChai.App/Ui/Card.cs`, `src/AniChai.App/Ui/FlatButton.cs`

**Interfaces:**
- Produces:
  - `static class Theme` — the Global Constraints colors as `Color` fields, `Font Body` (Segoe UI 10), `Font Title` (Segoe UI Semibold 15), `static GraphicsPath Rounded(Rectangle r, int radius)`.
  - `class ToggleSwitch : Control` — `bool Checked`, `event EventHandler CheckedChanged`; 44×24 logical px pill, knob slides, accent when on; Space/click toggles; focus ring; dimmed when `!Enabled`.
  - `class DayChip : Control` — `bool Checked`, `event EventHandler CheckedChanged`; 34×34 circle showing `Text` (one Hebrew letter); accent fill + white text when on, `#EEF0F3` + muted text when off; Space/click toggles; dimmed when `!Enabled`.
  - `class Card : Panel` — white rounded rect with 1 px `#E5E7EB` border, padding 16, `string Title` drawn as a small muted heading at the top-start.
  - `class FlatButton : Button` — `bool Primary`; primary = accent fill + white text, secondary = white fill + border; hover/pressed shades; owner-drawn rounded rect.
- All controls anti-alias and use `DeviceDpi`-aware sizes (`LogicalToDeviceUnits`).

- [ ] **Step 1: Implement** the five files per the interfaces above.
- [ ] **Step 2: Build** — `dotnet build src/AniChai.App/AniChai.App.csproj -c Debug`; expected 0 errors.
- [ ] **Step 3: Commit** — `feat(app): owner-drawn toggle, day chip, card and button`

### Task 6: Settings window

**Files:**
- Modify: `src/AniChai.App/SettingsForm.cs`, `src/AniChai.App/HeartForm.cs` (the one call site)

**Interfaces:**
- Consumes: Task 5 controls, `HeartArt.Render`, `SettingsRules.IsSavable`.
- Produces: `SettingsForm(Settings s, Action onTest, Func<string> getStatus)` with the existing `event Action<Settings>? Saved`.

- [ ] **Step 1: Rebuild the layout** (RTL, `FixedDialog`, centered, top-most, background `#F7F8FA`, padding 20, client width 400 logical, auto height): header = 40 px heart image (`HeartArt.Render`, active if enabled) + title `אני חי!` + status line from `getStatus()` (refreshed every second while open) + `ToggleSwitch` for enabled. Cards: `תדירות` (`הזז עכבר כל` · number 1–1440 · `דקות`); `שעות וימים` (switch `רק בשעות עבודה`, start `HH:mm`, `עד`, end `HH:mm` with `RightToLeft.No`, seven `DayChip`s א ב ג ד ה ו ש with Sunday rightmost; time pickers and chips are disabled while the switch is off); `טיימר` (switch `כבה אוטומטית בעוד` · number · `דקות`, number disabled while off). Footer: `בדוק עכשיו` (secondary) at the start side, `בטל` (secondary), `שמור` (primary, `AcceptButton`; `בטל` is `CancelButton`).
- [ ] **Step 2: Keep behavior, update the call site:** in `HeartForm.OpenSettings` pass `() => StatusFormatter.Describe(_c.State, _c.NextNudgeIn)` as the third argument. `Collect()` maps controls to `Settings` exactly as today; `שמור` calls `Saved?.Invoke(Collect())` then closes; `בטל`/X closes without `Saved`; `בדוק עכשיו` calls `onTest`.
- [ ] **Step 3: Save rule:** after any change, `שמור` is enabled only when `SettingsRules.IsSavable(Collect())`; when not, show `בחר לפחות יום אחד` in `#D92D20` under the chips.
- [ ] **Step 4: Build and test** — `dotnet build AniChai.sln -c Debug` then `dotnet test AniChai.sln`; expected 0 errors, all tests PASS.
- [ ] **Step 5: Commit** — `feat(app): redesigned settings window`

### Task 7: Verify and hand off

**Files:** none changed unless a check fails.

- [ ] **Step 1: Run** `dotnet test AniChai.sln` and `dotnet publish src/AniChai.App/AniChai.App.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o out`; expected tests PASS and `out/AniChai.exe` exists.
- [ ] **Step 2: Run `out/AniChai.exe`** and check, with screenshots where possible: heart is smooth (no jagged fringe) and beats lub-dub-rest; Off state is grey and still; hover grows it and the tooltip shows the right status; click on the heart opens settings, click on a transparent corner reaches the window behind; drag moves it and the position survives a restart; settings window is not cut off and is readable at 125/150/200% scaling; Save is disabled with the hint when working hours are on and no day is selected; timer expiry turns the heart grey.
- [ ] **Step 3: Fix** anything that fails, re-run Steps 1–2, commit each fix.
- [ ] **Step 4: Ask the user** before pushing branch `ui-refresh` to `github.com/voody1995/koalitsia`; after approval push it and confirm the Actions `build` job is green, then give the user the new `AniChai-exe` artifact link.
