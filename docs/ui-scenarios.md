# UI scenarios for Screen Checker

A single reference for driving the real window (read it before building any UI scenario from scratch). Everything needed to drive the real WPF window without rebuilding the tooling: the simulator, the state files, a tested Python driver (section 4), the control map and ready recipes. Verified on Windows 11, display scale 125 %, Screen Checker 1.5.x.

## 1. Prerequisites

- Windows, Python 3.11+ with `pip install pywinauto pillow pywin32`. Run Python as `python` (not `python3`); print Russian text with `PYTHONIOENCODING=utf-8`.
- The **Debug** build: the analyzer simulator exists only in the Debug configuration. Build with MSBuild (`dotnet build` fails on the COM reference) from **PowerShell** (a path with a space breaks MSBuild from bash):

```powershell
$ms = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe | Select-Object -First 1
& $ms "<repo>\Screen Checker.sln" /p:Configuration=Debug /v:q /nologo 2>&1 | Where-Object { $_ -match ' error |Build FAILED' }
```

- Run it from a **sandbox copy** of `Screen Checker\bin\Debug\net8.0-windows` (set `SCT_SANDBOX`), so that `data`, `results`, `analyzers.json` and `appsettings.json` of a real installation are never touched. `reset_state()` of the driver deletes them in the sandbox. Refresh the copy after each build, never overwrite the state files and the `config`, `apps` folders:

```powershell
$o = "<repo>\Screen Checker\bin\Debug\net8.0-windows"; $d = "<sandbox>"
"Screen Checker.exe","Screen Checker.dll","Screen Checker.pdb","Screen Checker.deps.json","Screen Checker.runtimeconfig.json" | % { Copy-Item "$o\$_" $d -Force }
foreach ($l in "ru","zh-Hans") { Copy-Item "$o\$l\*.dll" "$d\$l" -Force }
```

- The sandbox needs `config\device_configs\*.yaml` (the specifications shown in the configuration menu), `config\configuration_example.yaml`, `config\report_template.html`, and `Report Generator.exe` / `Nextcloud CLI.exe` next to the exe (the specification check, the report and the upload run these). On the author's machine a ready sandbox is `C:\Users\Pavel\Desktop\SCT_Manual\sandbox` with the synthetic strict configuration `SIM_ALL_CHECKS` (the last item of the root menu; every check is on with the limits of a real specification: the `ok` batch passes, `retry` gives two remarks, at the red and the black point, which is what shots of remarks and attempts need) and the TV configuration `SDF-50UQM8000MBAC_CH28` (CH28 submenu, first item).

## 2. Launch flags (Debug only)

```
"Screen Checker.exe" --simulate[=ca410|ca310] [--scenario=ok|retry|fail|reject|uniformity] [--probe-sn=NUMBER] [--channel-name=NAME] [--ui-scale=0.5..4]
```

| Scenario | Behaviour |
|---|---|
| `ok` | values of a real TV batch (white 340-365 cd/m², contrast ≈ 5000-7000) |
| `retry` | white, black and red are bad at the first attempt and better at every repeat (shows amber/red remarks and the attempts 1/3 → 3/3) |
| `fail` | the same points stay bad |
| `reject` | the first attempt of every point is refused by the validation (luminance 1.0 cd/m²), the repeat is good (shows the reject dialog) |
| `uniformity` | the top right point is too dim at the first attempt, brighter at every repeat |

The simulator connects, calibrates and measures with the delays, statuses and events of the real analyzer and writes `appsettings.json`, `analyzers.json` and `data` like the real one. The point being measured is read from the measurement button that is in the measuring state. `--ui-scale` overrides the interface size setting.

## 3. State files (next to the exe)

- `appsettings.json`: `{"languageCultureCode": "ru|en|zh-Hans", "measurementSpeed": "Slow", "syncMode": "Universal", "theme": "Dark|Light|System", "interfaceScale": null|1.25|1.5|1.75|2}`. Written before the start, read at the start (the language is applied at once).
- `analyzers.json`: registry of the last confirmed channel per probe: `[{"ProbeSN": "12345678", "Model": "CA410", "LastChannel": 5, "LastSeenUtc": "2026-11-01T08:00:00Z"}]`. At the start the channel of the probe with the newest `LastSeenUtc` is applied; at the zero calibration a registry channel that differs from the one set on the analyzer opens the "Channel mismatch" dialog.
  - **Reproducing the dialog:** two entries, probe `12345678` channel 5 with an old `LastSeenUtc`, probe `87654321` channel 2 with a newer one (the simulator reports probe `12345678`, the newer record makes channel 2 the active one), `App(..., fresh=False)`, then click the calibration button and wait for the dialog (`dialog(a, timeout=12)`). Buttons: "Keep current channel 2 and save it as the last used" / "Set the last saved channel 5"; closing the dialog cancels the calibration.
- `data\<serial>.json` (saved measurements), `results`, `report_archive`, `uploaded_reports`, `test_reports`: emptied by `reset_state()`.

## 4. The driver

Save as `sct_ui.py` in a scratch folder (not in the repo) and `from sct_ui import *`. Environment: `SCT_SANDBOX` (the build copy), `SCT_OUT` (folder of shots, default `ui_out`), `SCT_LANG` (`ru`|`en`|`zh-Hans`, picks the language of the interface and so the titles of the controls), `SCT_STAGE=1` (work on a clean virtual desktop without desktop icons, for presentable captures; closed on exit).

```python
"""UI driver for Screen Checker scenarios: launches the Debug build with the analyzer simulator, finds controls, takes shots, records GIFs."""
import atexit, ctypes, ctypes.wintypes, json, os, subprocess, threading, time
from pathlib import Path

ctypes.windll.shcore.SetProcessDpiAwareness(2)      # before pywinauto: coordinates are physical pixels
import win32gui
from PIL import Image, ImageChops, ImageGrab
from pywinauto import Application, Desktop, mouse, keyboard

# Folder with the Debug build (or a copy of it). reset_state() wipes its data, never point it to a real installation.
SANDBOX = Path(os.environ.get("SCT_SANDBOX", r"C:\Users\Pavel\source\repos\Creosell\sct-screen-checker\Screen Checker\bin\Debug\net8.0-windows"))
EXE = SANDBOX / "Screen Checker.exe"
OUT = Path(os.environ.get("SCT_OUT", "ui_out"))      # shots and GIFs are written here
LANG = os.environ.get("SCT_LANG", "en")              # ru | en | zh-Hans: language of the interface (control titles depend on it)
STAGE = os.environ.get("SCT_STAGE", "0") == "1"      # 1: work on a clean virtual desktop without desktop icons
OUT.mkdir(exist_ok=True)


def settings(**kw):
    """Merges values into appsettings.json of the sandbox (languageCultureCode, theme, interfaceScale, measurementSpeed, syncMode)."""
    p = SANDBOX / "appsettings.json"
    s = json.loads(p.read_text(encoding="utf-8")) if p.exists() else {}
    s.update(kw)
    p.write_text(json.dumps(s), encoding="utf-8")


def reset_state():
    """Default settings and an empty analyzer registry, measurement data and reports."""
    (SANDBOX / "appsettings.json").write_text(json.dumps({"languageCultureCode": LANG, "measurementSpeed": "Slow", "syncMode": "Universal", "theme": "Dark", "interfaceScale": None}), encoding="utf-8")
    (SANDBOX / "analyzers.json").unlink(missing_ok=True)
    for d in ("data", "results", "report_archive", "uploaded_reports", "test_reports"):
        p = SANDBOX / d
        if p.exists():
            for f in p.rglob("*"):
                if f.is_file():
                    f.unlink()


def write_registry(entries):
    """Writes analyzers.json: [{"ProbeSN": "12345678", "Model": "CA410", "LastChannel": 5, "LastSeenUtc": "2026-11-01T08:00:00Z"}, ...]."""
    (SANDBOX / "analyzers.json").write_text(json.dumps(entries), encoding="utf-8")


# ---- virtual desktop (only for clean captures)
_vd = False


def _keys(*vks):
    u = ctypes.windll.user32
    for v in vks: u.keybd_event(v, 0, 0, 0)
    for v in reversed(vks): u.keybd_event(v, 0, 2, 0)


def _hide_icons(hide):
    """Toggles the desktop icons (shell command 0x7402) when their state differs from the wanted one."""
    u = ctypes.windll.user32
    view = u.FindWindowExW(u.FindWindowW("Progman", None), 0, "SHELLDLL_DefView", None)
    if not view:
        def cb(h, _):
            nonlocal view
            v = u.FindWindowExW(h, 0, "SHELLDLL_DefView", None)
            if v: view = v
            return True
        win32gui.EnumWindows(cb, None)
    if bool(u.IsWindowVisible(u.FindWindowExW(view, 0, "SysListView32", None))) == hide:
        u.SendMessageW(view, 0x111, 0x7402, 0)


def stage_on():
    """Creates a virtual desktop (Win+Ctrl+D) and hides the icons, so only the application is on the screen."""
    global _vd
    if STAGE and not _vd:
        _keys(0x5B, 0x11, 0x44); time.sleep(1.5)
        _hide_icons(True); time.sleep(.8)
        _vd = True


def stage_off():
    """Closes the virtual desktop (Win+Ctrl+F4) and brings the icons back."""
    global _vd
    if _vd:
        _hide_icons(False); time.sleep(.5)
        _keys(0x5B, 0x11, 0x73); time.sleep(1.0)
        _vd = False


def kill():
    """Stops every running instance and waits until it is gone: a leftover instance (single-instance mutex) makes the next start fail."""
    subprocess.run(["taskkill", "/F", "/IM", "Screen Checker.exe"], capture_output=True)
    for _ in range(20):
        if b"Screen Checker.exe" not in subprocess.run(["tasklist"], capture_output=True).stdout:
            break
        time.sleep(.5)
    time.sleep(1.5)


atexit.register(lambda: (kill(), stage_off()))


def work_area():
    """Work area of the primary monitor (without the taskbar) in physical pixels."""
    r = ctypes.wintypes.RECT()
    ctypes.windll.user32.SystemParametersInfoW(0x30, 0, ctypes.byref(r), 0)
    return (r.left, r.top, r.right, r.bottom)


def pause(t=1.0):
    time.sleep(t)


class App:
    """A running Screen Checker with the simulated analyzer."""

    def __init__(self, scenario="ok", model="ca410", extra=(), fresh=True):
        """scenario: ok | retry | fail | reject | uniformity; model: ca410 | ca310; extra: more flags, e.g. ("--probe-sn=12345678", "--ui-scale=1.5"); fresh: reset_state() first."""
        kill()
        stage_on()
        if fresh:
            reset_state()
        self.proc = subprocess.Popen([str(EXE), f"--simulate={model}", f"--scenario={scenario}", *extra], cwd=SANDBOX)
        time.sleep(4)
        self.app = Application(backend="uia").connect(process=self.proc.pid)
        self.win = self.app.top_window()
        self.hwnd = self.win.handle
        win32gui.SetWindowPos(self.hwnd, -1, 0, 0, 0, 0, 0x13)  # topmost, no move/size/activate

    # ---- geometry
    def place(self, x=60, y=40):
        win32gui.MoveWindow(self.hwnd, x, y, *self.size(), True)

    def size(self):
        l, t, r, b = win32gui.GetWindowRect(self.hwnd)
        return r - l, b - t

    def front(self):
        try:
            win32gui.SetForegroundWindow(self.hwnd)
        except Exception:
            pass
        time.sleep(.3)

    def rel(self, l, t, r, b):
        """Window-relative box (px) to screen coordinates."""
        wl, wt, _, _ = win32gui.GetWindowRect(self.hwnd)
        return (wl + l, wt + t, wl + r, wt + b)

    # ---- controls
    def ctl(self, **kw):
        """Control by UIA properties, e.g. ctl(auto_id="SerialNumberTextBox") or ctl(title="Save", control_type="Button")."""
        return self.win.child_window(**kw).wrapper_object()

    def text(self, title):
        return self.ctl(title=title, control_type="Text")

    def btn(self, title):
        return self.ctl(title=title, control_type="Button")

    def click(self, w):
        r = w.rectangle()
        mouse.click(coords=((r.left + r.right) // 2, (r.top + r.bottom) // 2))

    def move_to(self, w):
        r = w.rectangle()
        mouse.move(coords=((r.left + r.right) // 2, (r.top + r.bottom) // 2))

    def hover(self, x, y, wait=1.8):
        """Points at a screen position the way a tooltip needs it: two moves, then the pause the tooltip takes to appear."""
        mouse.move(coords=(x - 5, y + 4)); time.sleep(.2); mouse.move(coords=(x, y)); time.sleep(wait)

    # ---- capture
    def shot(self, name, box=None, cursor=False):
        """Saves OUT/<name>.png; box: screen (l, t, r, b), the whole window when omitted."""
        self.front()
        box = box or win32gui.GetWindowRect(self.hwnd)
        img = ImageGrab.grab(bbox=box, all_screens=True)
        if cursor:
            draw_cursor(img, box)
        out = OUT / f"{name}.png"
        img.save(out)
        return out

    def rshot(self, name, l, t, r, b, cursor=False):
        return self.shot(name, box=self.rel(l, t, r, b), cursor=cursor)

    def rrecord(self, name, l, t, r, b, fps=10, scale=1.0):
        """`with a.rrecord("name", *REGION): <actions>` writes OUT/<name>.gif."""
        return Recorder(name, self.rel(l, t, r, b), fps, scale)

    def close(self):
        kill()
        stage_off()


def draw_cursor(img, box):
    """Draws an arrow cursor onto a captured frame when the pointer is inside the box."""
    from PIL import ImageDraw
    x, y = win32gui.GetCursorPos()
    cx, cy = x - box[0], y - box[1]
    if not (0 <= cx < img.width and 0 <= cy < img.height):
        return img
    pts = [(0, 0), (0, 17), (4, 13), (8, 21), (11, 20), (7, 12), (12, 12)]
    ImageDraw.Draw(img).polygon([(cx + px * 1.3, cy + py * 1.3) for px, py in pts], fill=(255, 255, 255), outline=(0, 0, 0))
    return img


class Recorder:
    """Records a screen region in a background thread; one shared palette (no colour shimmer), durations from the real capture times."""

    def __init__(self, name, box, fps=10, scale=1.0):
        self.name, self.box, self.fps, self.scale = name, box, fps, scale
        self.frames, self._stop = [], threading.Event()

    def __enter__(self):
        self._t = threading.Thread(target=self._run, daemon=True)
        self._t.start()
        return self

    def _run(self):
        dt = 1 / self.fps
        while not self._stop.is_set():
            t0 = time.time()
            self.frames.append((t0, draw_cursor(ImageGrab.grab(bbox=self.box, all_screens=True), self.box)))
            time.sleep(max(0, dt - (time.time() - t0)))

    def __exit__(self, *a):
        self._stop.set()
        self._t.join()
        self.save()

    def save(self, hold_last=800):
        if not self.frames:
            return
        ts = [t for t, _ in self.frames]
        fr = [f for _, f in self.frames]
        if self.scale != 1.0:
            fr = [f.resize((int(f.width * self.scale), int(f.height * self.scale)), Image.LANCZOS) for f in fr]
        durs = [max(20, int((ts[i + 1] - ts[i]) * 1000)) for i in range(len(ts) - 1)] + [hold_last]
        sample = fr[::max(1, len(fr) // 12)]
        sheet = Image.new("RGB", (fr[0].width, fr[0].height * len(sample)))
        for k, f in enumerate(sample):
            sheet.paste(f, (0, k * fr[0].height))
        pal = sheet.quantize(colors=256, method=Image.MEDIANCUT, dither=Image.NONE)
        q = [f.quantize(palette=pal, dither=Image.NONE) for f in fr]
        out = OUT / f"{self.name}.gif"
        q[0].save(out, save_all=True, append_images=q[1:], duration=durs, loop=0, optimize=False, disposal=1)
        print(f"{out.name}: {len(fr)} frames, {out.stat().st_size // 1024} KB")


# Regions of the 1100x600 window at 125% display scale (1375x750 px), window-relative (l, t, r, b).
WINDOW = (0, 0, 1375, 750)
NAV = (0, 38, 200, 160)          # page switch
TITLE = (1230, 0, 1375, 38)      # window buttons
CAL = (225, 55, 660, 172)        # zero calibration button + analyzer card
CFG = (225, 170, 665, 330)       # configuration, serial number, TV flag
GRID = (750, 58, 1355, 290)      # point buttons
RES = (225, 335, 750, 660)       # Results / Log tabs
SPEC = (755, 332, 1348, 658)     # Specification panel
BOT = (225, 662, 1348, 715)      # bottom buttons
SETTINGS = (200, 38, 1375, 520)  # settings page


def dialog(a, title=None, timeout=6):
    """Waits for a dialog (an owned window, a child of the main window in UIA) and returns it; None on timeout."""
    end = time.time() + timeout
    while time.time() < end:
        for w in a.win.children(control_type="Window"):
            if title is None or w.window_text() == title:
                return w
        for w in Desktop(backend="uia").windows(process=a.proc.pid):
            if w.handle != a.hwnd and (title is None or w.window_text() == title):
                return w
        time.sleep(.2)
    return None


def dlg_click(a, dlg, title):
    """Clicks the button of a dialog by its text."""
    for b in dlg.descendants(control_type="Button"):
        if b.window_text() == title:
            a.click(b); return
    raise LookupError(title)


def setup(a, calibrate="Zero Calibration", config_index=-1, sn="SN123456"):
    """Brings the app to 'calibrated, configuration chosen, serial number applied'.

    calibrate: title of the calibration button in the language of the interface (None to skip);
    config_index: item of the root configuration menu, -1 = the last one; sn: serial number (None to skip)."""
    a.place(); a.front()
    if calibrate:
        a.click(a.btn(calibrate)); pause(3.2)
    if config_index is not None:
        a.click(a.ctl(auto_id="DeviceConfigurationButton")); pause(.8)
        a.click(a.win.descendants(control_type="MenuItem")[config_index]); pause(.8)
    if sn:
        a.click(a.ctl(auto_id="SerialNumberTextBox")); keyboard.send_keys(sn + "{ENTER}"); pause(.8)


def pick_config(a, index, region=None, timeout=5.0, settle=0.4):
    """Opens the configuration menu and clicks its item `index` (-1 = the last one).

    With `region` (window-relative l, t, r, b, e.g. SPEC) it also times the redraw of that region and returns (first, settled):
    seconds from the click to the first changed frame and to the last change after which the region stayed still for `settle` s
    ((None, None) when nothing changed within `timeout`). The click is a raw mouse_event (pywinauto waits 90 ms after a click),
    the grab loop runs flat out, so the resolution is one grab, about 30-50 ms."""
    a.click(a.ctl(auto_id="DeviceConfigurationButton")); pause(.8)
    item = a.win.descendants(control_type="MenuItem")[index]
    if region is None:
        a.click(item); pause(.8)
        return None
    box = a.rel(*region)
    r = item.rectangle()
    u = ctypes.windll.user32
    u.SetCursorPos((r.left + r.right) // 2, (r.top + r.bottom) // 2)
    prev = ImageGrab.grab(bbox=box, all_screens=True)
    first = last = None
    t0 = time.perf_counter()
    u.mouse_event(2, 0, 0, 0, 0); u.mouse_event(4, 0, 0, 0, 0)   # left down, left up
    while (now := time.perf_counter() - t0) < timeout:
        frame = ImageGrab.grab(bbox=box, all_screens=True)
        if ImageChops.difference(frame, prev).getbbox():
            first = now if first is None else first
            last = now
        elif last is not None and now - last >= settle:
            break
        prev = frame
    pause(.5)
    return (first, last)
```

Smoke test (about 20 s):

```python
from sct_ui import *
a = App("ok")
setup(a, calibrate="Zero Calibration")           # titles depend on SCT_LANG, see section 5
a.rshot("before", *GRID)
with a.rrecord("measure", *GRID, fps=8):
    a.click(a.btn("5. Center")); pause(7)
a.rshot("after", *RES)
a.close()
```

## 5. Control map

Controls are found by UIA: `auto_id` where one exists, otherwise by the visible title and `control_type`.

| Control | How |
|---|---|
| Zero calibration | `a.btn("Zero Calibration")` (ru "Калибровка нуля") |
| Configuration menu | `a.ctl(auto_id="DeviceConfigurationButton")`; menu items: `a.win.descendants(control_type="MenuItem")` (top level first; after pointing at a folder its submenu items are appended to the list, so `all_items[len(top):]` are the submenu) |
| Serial number | `a.ctl(auto_id="SerialNumberTextBox")`, then `keyboard.send_keys("SN123456{ENTER}")` (a space needs `with_spaces=True`; allowed: Latin letters and digits, an invalid serial opens an error dialog) |
| TV flag | `a.win.descendants(control_type="CheckBox")[0]` |
| Point buttons | `a.btn("<title>")`: "1. Top left", "2. Top center", "3. Top right", "4. Middle left", "5. Center", "6. Middle right", "7. Bottom left", "8. Bottom center", "9. Bottom right", "R. Red", "G. Green", "B. Blue", "W. White" (only with the TV flag), "0. Black". Russian: "1. Верхняя левая", "2. Верхняя центр.", "3. Верхняя правая", "4. Средняя левая", "5. Центральная", "6. Средняя правая", "7. Нижняя левая", "8. Нижняя центр.", "9. Нижняя правая", "R. Красная", "G. Зелёная", "B. Синяя", "W. Белая", "0. Чёрная" |
| Pages / tabs | `a.text("Settings")` (ru "Настройки"), `a.text("Measurement")`; tabs `a.text("Results")` / `a.text("Log")` (ru "Результаты" / "Журнал") |
| Bottom buttons | "Save results", "Clear results", "Create report", "Upload reports" (ru "Сохранить", "Очистить", "Создать отчёт", "Выгрузить"); the upload button shows a counter "Upload reports (1)" after a report |
| Window buttons | `a.ctl(auto_id="MaximizeRestoreImage")`, `a.ctl(auto_id="CloseImage")` |
| Settings page | `a.win.descendants(control_type="ComboBox")[:5]` = language, theme, interface size, speed, sync; open one with a click, choose with `{HOME}` + `{DOWN}`*n + `{ENTER}`; buttons "Save" / "Reset to default" |
| Dialogs | `d = dialog(a, timeout=6)`, then `dlg_click(a, d, "OK")`; a dialog is an owned window, so UIA lists it among the children of the main window |

Other languages: every title is a resource key. English/Russian/Chinese texts are in `Screen Checker\Resources\StringResources[.ru|.zh-Hans].xaml` (point buttons, tabs, bottom buttons) and `Resources[.ru|.zh-Hans].resx` (dialog texts and titles, e.g. `Warning`, `Err`, `ChannelMismatchTitle`); read them instead of typing literals.

## 6. Timings (simulator, speed Slow)

| Action | Wait |
|---|---|
| Start of the process | 4 s before connecting to the window |
| Zero calibration | 3.2-4 s to the "calibrated" card, 5.5 s to also see the button feedback end |
| One measurement | 6.5-7.5 s while it is recorded (the button goes through "measuring", then green or red); 1 s between clicks is enough for preparation that is not shown |
| Dialog after a rejected measurement | `dialog(a, timeout=12)` |
| Specification check after a measurement | ≈ 0.35 s, in the background |
| Redraw of the Specification panel after choosing another configuration | ≈ 0.12 s with the generator server, ≈ 0.5 s with a generator without it (a process per check), see the recipe in section 7 |
| A tooltip | two small mouse moves, then 1.8 s (`a.hover(x, y)`) |
| Feedback animation of the bottom buttons | ≈ 4 s |

## 7. Recipes

**All points** (13, with the TV flag 14): `for title in point_titles: a.click(a.btn(title)); pause(1)` (the titles of section 5, in the language of the interface; the next click is accepted after about a second, wait 6.5 s only when the measurement itself is recorded).

**Badge tooltip of a point** (remarks need `retry` and a configuration with bounds): measure "5. Center", then `r = btn.rectangle(); a.hover(r.right - 4, r.top + 3)` and `a.shot("tip", box=a.rel(560, 58, 1375, 330), cursor=True)`.

**Tooltip of a Specification row:** point at the row text in the SPEC region (rows are not UIA controls; take the coordinates from a shot) and use `a.hover`. Rows of the Results table have no tooltip.

**Attempts 1/3 → 3/3:** scenario `retry`, click the same point three times, 7 s apart, record `RES` or `GRID`.

**Reject dialog:** scenario `reject`, `setup(a)`, click a point, `d = dialog(a, timeout=12)`; the first rejection shows a warning "Repeat the measurement", the second rejection of the same point asks "Save anyway?". The expected coordinates of the check come from the typical values of the chosen specification (sRGB when there is none), the tolerance is 0.15, the luminance must be above 5 cd/m² (below 5 for the black point).

**Save / clear / report:** `Save results` asks once when something is not fine (a yes/no question), then `Create report` runs `Report Generator.exe` (≈ 4 s), after it the upload button shows the counter. The HTML report is opened in a browser: Edge headless `msedge --headless=new --disable-gpu --hide-scrollbars --user-data-dir=%TEMP%\edge_ud --window-size=1400,6500 --screenshot=<png> file:///<report.html>`.

**Refresh latency of the Specification panel** (is the Report Generator server alive?): choosing a configuration runs a specification check at once, so the time from the click on a menu item to the redraw of `SPEC` is the answer of the generator. Calibrate, apply the serial number, measure the center point (before any configuration is chosen, so the checks carry a measured value), choose one configuration (not timed), then switch back and forth between two root-level configurations whose values differ (the last two items of the root menu; a folder item only opens a submenu, and two identical configurations redraw nothing):

```python
from sct_ui import *
a = App("ok")
setup(a, config_index=None)                  # calibration and serial number
a.click(a.btn("5. Center")); pause(8)        # the center point, measured before any configuration is chosen
pick_config(a, -1)                           # first choice, not timed
for idx in [-2, -1, -2, -1, -2, -1]:
    first, settled = pick_config(a, idx, SPEC)
    print(idx, "no change" if first is None else f"{first * 1000:.0f} ms")
a.close()
```

Measured on 1 Dec 2026 (Debug build 1.5.1, generator 1.5.4 from source, `--evaluate-server`): 116-120 ms for all six switches; the generator of 26 Nov (1.5.2, no server mode, a process per check) gave 480-580 ms. Whether the server is used is also visible in the trace `logspp_*.log`: the `ISpecEvaluationService.EvaluateAsync` lines carry the time of the call (a call is two lines: the start and the `completed` one); a choice makes one request; a second one only when the configuration states no `IsTV` and the check box was checked (the box is cleared and the check is asked again with the flag of the box). The `Report Generator.exe` of a sandbox is a launcher, the code is in `apps
eport_generator` (`main.py` of the generator repository is its `__main__.py`, `src` is `src`): the build copy command of section 1 does not refresh it, and `local_versions.json` may name a newer version than the files hold, so check `--evaluate-server` stays alive (`APP_VERSION` in `__main__.py`).

**Language / theme / interface size live:** go to the settings page, open the combo box and pick; the whole interface changes at once; record `WINDOW` with `scale=0.5` to keep the GIF small.

**Closing with unsaved results:** click `CloseImage`, a question dialog appears.

## 8. Capture conventions

- Regions (`WINDOW`, `NAV`, `TITLE`, `CAL`, `CFG`, `GRID`, `RES`, `SPEC`, `BOT`, `SETTINGS` in the driver) are window-relative pixels of the 1375x750 window placed at (60, 40); change them when the window or the display scale differs. Keep a margin: the analyzer card reaches y ≈ 157, the configuration menu y ≈ 830, a dialog must be inside the frame completely.
- A GIF shows only the aspect, not the preparation: do the preparation before `with a.rrecord(...)`. Move the cursor away at the end (`mouse.move`). A GIF is saved with one shared palette and the real frame times (Pillow merges identical frames, so the frame count in the file is smaller).
- Work on a clean desktop (`SCT_STAGE=1`): no chat, no icons, no foreign windows; the taskbar pins have to be removed by the user.
- Screenshots go to `SCT_OUT`; naming and the catalogue of the manual shots live outside the repo (`C:\Users\Pavel\Desktop\SCT_Manual\capture_manifest.md`, scripts `tools\cap*.py`, GIF/video pipeline `tools\add_progress.py`, `tools\make_video.py`).

## 9. Pitfalls

- **A leftover instance** (single-instance mutex) makes the next start crash or connect to the old window: `App()` calls `kill()` and waits; do not start the exe by hand in parallel.
- **DPI:** `SetProcessDpiAwareness(2)` must run before pywinauto is imported, otherwise the coordinates of controls and of `ImageGrab` differ.
- **Dialogs are not top-level:** search `a.win.children(control_type="Window")`, not the desktop.
- **Language of titles:** with `SCT_LANG=ru` the titles are Russian; a wrong literal raises `ElementNotFoundError`.
- **Clicks need the window in front and not covered:** `a.front()` before shots; the window is `TOPMOST` after `App()`.
- **Point buttons are enabled only after the calibration, with a serial number applied;** a configuration is not required for the buttons, but without one the specification panel stays empty.
- **Never close all virtual desktops or kill all processes broadly** to clean up; `a.close()` and the exit hook close only this app and its own desktop.
- A shot is not proof of a behaviour: look at it (a tooltip that is not in the frame, a hover that did not happen).
