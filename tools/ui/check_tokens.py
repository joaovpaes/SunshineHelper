#!/usr/bin/env python3
"""L1 token checks of the Sunrise DS (UX1, ADR 0048; skill sunrise-ds, references/testes-ui.md).

1. No new visual literal in XAML/C# under src/ (existing ones are listed in the baseline).
2. tokens.json and its derivatives (tokens.css, Colors.*.xaml, Metrics.xaml) are in sync.
3. WCAG AA contrast of the token text/background pairs in both themes.
4. Spacing in multiples of 4 and radii on the scale.

Usage: python tools/ui/check_tokens.py [--update-baseline]
"""
import json
import re
import sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOKENS = ROOT / ".claude/skills/sunrise-ds/tokens"
BASELINE = Path(__file__).with_name("literals-baseline.json")
# Dictionaries that define the values; every other XAML or C# file may only use keys.
DEFINITIONS = {"Colors.Dark.xaml", "Colors.Light.xaml", "Metrics.xaml"}
RADII = {1, 2, 3, 4, 999}

# ---------- 1. literals ----------

SIZE_PROPS = (
    "Margin|Padding|Width|Height|MinWidth|MinHeight|MaxWidth|MaxHeight|FontSize|CornerRadius|"
    "BorderThickness|StrokeThickness|LineHeight|RadiusX|RadiusY|BlurRadius|ShadowDepth"
)
OTHER_PROPS = "FontFamily|Duration|BeginTime"
COLOR_PROPS = "Foreground|Background|BorderBrush|Fill|Stroke|Color"
NOT_A_COLOR = {"Transparent"}

XAML_PATTERNS = [
    ("color", re.compile(r'"(#(?:[0-9A-Fa-f]{3,4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8}))"|>(#[0-9A-Fa-f]{6,8})<')),
    ("color", re.compile(rf'\b(?:{COLOR_PROPS})="([A-Z][A-Za-z]+)"')),
    ("size", re.compile(rf'\b((?:{SIZE_PROPS})="-?[\d.][\d., -]*")')),
    ("size", re.compile(rf'(Property="(?:{SIZE_PROPS})"\s+Value="-?[\d.][\d., -]*")')),
    ("font-or-duration", re.compile(rf'(?<![\w.])((?:{OTHER_PROPS})="[^"{{]+")')),
    ("font-or-duration", re.compile(rf'(Property="(?:{OTHER_PROPS})"\s+Value="[^"{{]+")')),
]

CSHARP_PATTERNS = [
    ("color", re.compile(r'"(#(?:[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8}))"')),
    ("color", re.compile(r"\b(Color\.From(?:Rgb|Argb)\([^)]*\d[^)]*\))")),
    ("color", re.compile(r"\b((?:Colors|Brushes)\.(?!Transparent\b)[A-Z]\w+)")),
    ("size", re.compile(r"\b(new (?:Thickness|CornerRadius)\([\d., -]+\))")),
    ("size", re.compile(rf"\b((?:{SIZE_PROPS}) = -?\d+(?:\.\d+)?)(?=\s*[,;}}\r\n]|\s*$)")),
    ("font-or-duration", re.compile(r'\b(new (?:FontFamily|Duration)\([^;]*?["\d][^;)]*\)+)')),
    ("font-or-duration", re.compile(r"Animation\b.*?\b(TimeSpan\.From\w+\([\d.]+\))")),
]


def is_zero(text):
    """Zero is the absence of a value, not a design decision."""
    value = re.split(r'Value=|=', text)[-1]
    numbers = re.findall(r"\d+(?:\.\d+)?", value)
    return bool(numbers) and all(float(n) == 0 for n in numbers)


def find_literals(path_name, text):
    """Returns [(line, kind, snippet)] for one file."""
    is_xaml = path_name.endswith(".xaml")
    patterns = XAML_PATTERNS if is_xaml else CSHARP_PATTERNS
    if is_xaml:
        # Keep the line count while dropping comments.
        text = re.sub(r"<!--.*?-->", lambda m: "\n" * m.group(0).count("\n"), text, flags=re.S)
    found = []
    for number, line in enumerate(text.split("\n"), 1):
        if not is_xaml and line.lstrip().startswith("//"):
            continue
        for kind, pattern in patterns:
            for match in pattern.finditer(line):
                snippet = next(g for g in match.groups() if g)
                if snippet in NOT_A_COLOR or (kind == "size" and is_zero(snippet)):
                    continue
                found.append((number, kind, snippet))
    return found


def scan_sources(root):
    result = {}
    for path in sorted(root.joinpath("src").rglob("*")):
        if path.suffix not in (".xaml", ".cs") or {"bin", "obj"} & set(path.parts):
            continue
        if path.name in DEFINITIONS and path.parent.name == "Themes":
            continue
        found = find_literals(path.name, path.read_text(encoding="utf-8-sig"))
        if found:
            result[path.relative_to(root).as_posix()] = found
    return result


def baseline_of(scan):
    return {
        name: dict(sorted(Counter(f"{kind} · {snippet}" for _, kind, snippet in found).items()))
        for name, found in scan.items()
    }


def new_literals(scan, baseline):
    errors = []
    for name, found in scan.items():
        allowed = Counter(baseline.get(name, {}))
        counted = Counter(f"{kind} · {snippet}" for _, kind, snippet in found)
        for key, count in counted.items():
            if count > allowed[key]:
                lines = [str(n) for n, kind, snippet in found if f"{kind} · {snippet}" == key]
                errors.append(f"{name}:{lines[-1]} · literal visual novo: {key} (use uma chave do tema)")
    return errors


# ---------- 2. derivatives in sync ----------

def kebab(name):
    return re.sub(r"(?<=[a-z])(?=[A-Z])", "-", name).lower()


def rgba(value):
    """#RRGGBB, #AARRGGBB (WPF order) or CSS rgba() to (r, g, b, a) with a in 0..1."""
    value = value.strip()
    if value.startswith("#"):
        digits = value[1:]
        if len(digits) == 3:
            digits = "".join(c * 2 for c in digits)
        alpha = 1.0
        if len(digits) == 8:
            alpha, digits = int(digits[:2], 16) / 255, digits[2:]
        return tuple(int(digits[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)
    parts = [float(p) for p in re.findall(r"[\d.]+", value)]
    return (int(parts[0]), int(parts[1]), int(parts[2]), parts[3] if len(parts) > 3 else 1.0)


def same_color(a, b):
    x, y = rgba(a), rgba(b)
    return x[:3] == y[:3] and abs(x[3] - y[3]) < 0.01


def css_block(css, selector):
    start = css.index("{", css.index(selector))
    return dict(re.findall(r"(--[\w-]+):\s*([^;]+);", css[start:css.index("}", start)]))


def xaml_values(text):
    return {key: value.strip() for key, value in re.findall(r'x:Key="([^"]+)"[^>]*>([^<]+)<', text)}


def xaml_millis(text):
    """A XAML Duration (h:m:s with a fraction) in whole milliseconds."""
    hours, minutes, seconds = text.strip().split(":")
    return round((int(hours) * 3600 + int(minutes) * 60 + float(seconds)) * 1000)


def check_sync(tokens, css, dark_xaml, light_xaml, metrics_xaml):
    errors = []

    def expect(where, name, actual, wanted, equal=lambda a, b: a == b):
        if actual is None:
            errors.append(f"{where} · falta {name}")
        elif not equal(actual, wanted):
            errors.append(f"{where} · {name} = {actual.strip()}, tokens.json diz {wanted}")

    themes = {
        "dark": (css_block(css, ':root, [data-theme="dark"]'), xaml_values(dark_xaml), "Colors.Dark.xaml"),
        "light": (css_block(css, '\n[data-theme="light"]'), xaml_values(light_xaml), "Colors.Light.xaml"),
    }
    root = css_block(css, "\n:root {")
    pad = tokens["color"].get("pad", {})
    for theme, (variables, keys, file) in themes.items():
        for name, token in tokens["color"][theme].items():
            variable = "--color-" + kebab(name)
            expect(f"tokens.css ({theme})", variable, variables.get(variable), token["$value"], same_color)
            expect(file, "Color." + name, keys.get("Color." + name), token["$value"], same_color)
        for name, token in pad.items():
            key = "Color.Pad." + name
            expect(file, key, keys.get(key), token["$value"], same_color)
    for name, token in pad.items():
        variable = "--pad-" + name.lower()
        expect("tokens.css", variable, root.get(variable), token["$value"], same_color)

    metrics = xaml_values(metrics_xaml)
    number = lambda text: float(re.match(r"\s*([\d.]+)", text).group(1))
    same_number = lambda a, b: number(a) == number(b)
    radius_css = {"XSmall": "xs", "Small": "sm", "Medium": "md", "Large": "lg", "XLarge": "xl", "Pill": "pill"}
    for name, token in tokens["space"].items():
        expect("tokens.css", f"--space-{name}", root.get(f"--space-{name}"), token["$value"], same_number)
        expect("Metrics.xaml", f"Space.{name}", metrics.get(f"Space.{name}"), token["$value"], same_number)
    for name, token in tokens["radius"].items():
        variable = f"--radius-{radius_css.get(name, name.lower())}"
        expect("tokens.css", variable, root.get(variable), token["$value"], same_number)
        expect("Metrics.xaml", f"Radius.{name}", metrics.get(f"Radius.{name}"), token["$value"], same_number)
    for name, token in tokens["fontSize"].items():
        variable = ("--tv-" + name[3:].lower()) if name.startswith("TV.") else "--text-" + name.lower()
        size = re.search(r"([\d.]+)px/", root.get(variable, ""))
        expect("tokens.css", variable, size and size.group(1), token["$value"], same_number)
        expect("Metrics.xaml", f"FontSize.{name}", metrics.get(f"FontSize.{name}"), token["$value"], same_number)
    motion_css = {"Response": "--motion-fast", "Panel": "--motion-base", "Screen": "--motion-slow"}
    for name, token in tokens["motion"].items():
        millis = int(number(token["$value"]))
        variable = motion_css.get(name, "--motion-" + name.lower())
        expect("tokens.css", variable, root.get(variable), token["$value"], same_number)
        expect("Metrics.xaml", f"Motion.{name}", metrics.get(f"Motion.{name}"), millis, lambda a, b: xaml_millis(a) == b)
    for name, token in tokens.get("opacity", {}).items():
        expect("tokens.css", f"--opacity-{kebab(name)}", root.get(f"--opacity-{kebab(name)}"), str(token["$value"]), same_number)
        expect("Metrics.xaml", f"Opacity.{name}", metrics.get(f"Opacity.{name}"), str(token["$value"]), same_number)
    expect("tokens.css", "--focus-width", root.get("--focus-width"), tokens["focus"]["width"]["$value"], same_number)
    expect("Metrics.xaml", "Focus.Width", metrics.get("Focus.Width"), tokens["focus"]["width"]["$value"], same_number)
    scale = str(tokens["focus"]["scale"]["$value"])
    expect("tokens.css", "--focus-scale", root.get("--focus-scale"), scale, same_number)
    expect("Metrics.xaml", "Focus.Scale", metrics.get("Focus.Scale"), scale, same_number)
    return errors


# ---------- 3. contrast ----------

SURFACES = ("Bg", "Surface", "SurfaceRaised", "SurfaceOverlay")
TEXTS = ("Text", "TextDim", "TextMute", "AccentText", "Info", "Ok", "Warn", "Danger", "Frozen")
TINTED = (
    ("AccentText", "AccentTint"), ("Text", "AccentTint"), ("Info", "InfoTint"), ("Ok", "OkTint"),
    ("Warn", "WarnTint"), ("Danger", "DangerTint"), ("Frozen", "FrozenTint"),
    # Callout text.
    ("Text", "InfoTint"), ("TextDim", "InfoTint"), ("Text", "WarnTint"), ("TextDim", "WarnTint"),
)
SOLID = (("OnAccent", "Accent"), ("OnAccent", "AccentHover"), ("OnWarn", "Warn"))
GRAPHIC = ("ControlStroke", "Focus")
# Defects of the design system itself that the author accepts (none since E18o fixed Info and Danger on the
# dark theme; was PR #180, docs/progresso/problemas.log). The value is the measured ratio: getting worse fails, and so does an
# entry that is no longer needed. Never add one without the author's decision.
KNOWN_CONTRAST = {}


def over(top, bottom):
    alpha = top[3]
    return tuple(top[i] * alpha + bottom[i] * (1 - alpha) for i in range(3)) + (1.0,)


def luminance(color):
    channel = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (channel(v / 255) for v in color[:3])
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def contrast(a, b):
    high, low = sorted((luminance(a), luminance(b)), reverse=True)
    return (high + 0.05) / (low + 0.05)


def check_contrast(tokens):
    errors = []
    pad = {name: rgba(t["$value"]) for name, t in tokens["color"].get("pad", {}).items()}
    for theme in ("dark", "light"):
        colors = {name: rgba(t["$value"]) for name, t in tokens["color"][theme].items()}
        surfaces = {name: over(colors[name], colors["Bg"]) for name in SURFACES}

        def need(foreground, background_name, background, minimum):
            ratio = contrast(over(colors[foreground], background), background)
            known = KNOWN_CONTRAST.get((theme, foreground, background_name))
            if known and ratio >= minimum:
                errors.append(f"check_tokens.py ({theme}) · exceção sem uso: {foreground} sobre {background_name}")
            elif ratio < minimum and not (known and ratio >= known - 0.005):
                errors.append(
                    f"tokens.json ({theme}) · {foreground} sobre {background_name}: "
                    f"{ratio:.2f}:1, mínimo {minimum}:1")

        for surface_name, surface in surfaces.items():
            for text in TEXTS:
                need(text, surface_name, surface, 4.5)
            for graphic in GRAPHIC:
                need(graphic, surface_name, surface, 3.0)
            for text, tint in TINTED:
                need(text, f"{tint} em {surface_name}", over(colors[tint], surface), 4.5)
        for text, background in SOLID:
            need(text, background, colors[background], 4.5)
    if "Face" in pad:
        for name, color in pad.items():
            if name != "Face" and contrast(color, pad["Face"]) < 4.5:
                errors.append(f"tokens.json (pad) · {name} sobre Face: {contrast(color, pad['Face']):.2f}:1")
    return errors


# ---------- 4. grid ----------

def check_grid(tokens):
    errors = []
    for name, token in tokens["space"].items():
        if float(token["$value"].rstrip("px")) % 4:
            errors.append(f"tokens.json · space.{name} = {token['$value']} não é múltiplo de 4")
    for name, token in tokens["radius"].items():
        if float(token["$value"].rstrip("px")) not in RADII:
            errors.append(f"tokens.json · radius.{name} = {token['$value']} fora da escala")
    return errors


def main(argv):
    # Windows consoles default to a legacy code page.
    sys.stdout.reconfigure(encoding="utf-8")
    scan = scan_sources(ROOT)
    if "--update-baseline" in argv:
        BASELINE.write_text(
            json.dumps(baseline_of(scan), ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
        print(f"Linha de base gravada: {sum(map(len, scan.values()))} literais em {len(scan)} arquivos.")
        return 0

    read = lambda name: (TOKENS / name).read_text(encoding="utf-8")
    tokens = json.loads(read("tokens.json"))
    checks = {
        "literais": new_literals(scan, json.loads(BASELINE.read_text(encoding="utf-8"))),
        "sincronia": check_sync(
            tokens, read("tokens.css"), read("Colors.Dark.xaml"), read("Colors.Light.xaml"), read("Metrics.xaml")),
        "contraste": check_contrast(tokens),
        "grade": check_grid(tokens),
    }
    for name, errors in checks.items():
        accepted = f" ({len(KNOWN_CONTRAST)} exceções conhecidas)" if name == "contraste" and KNOWN_CONTRAST else ""
        print(f"L1 tokens · {name}: {'OK' if not errors else f'{len(errors)} problema(s)'}{accepted}")
        for error in errors:
            print(f"::error::{error}")
    return 1 if any(checks.values()) else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
