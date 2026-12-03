"""
Static checks that stand in for a compiler while no .NET SDK is available.
They cannot prove the code compiles; they catch the typical slips: unbalanced brackets, references to members
or error codes that do not exist, unknown namespaces, wrong InlineData arity, Arabic letter variants in Persian text, ...
"""
import re, sys, pathlib, collections
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else pathlib.Path(__file__).resolve().parents[1]
cs_files = sorted(p for p in ROOT.rglob("*.cs") if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix())
failures = []

def report(ok, name, detail=""):
    print(("PASS  " if ok else "FAIL  ") + name + (("\n      " + detail.replace("\n", "\n      ")) if detail and not ok else ""))
    if not ok:
        failures.append(name)

# ---------------------------------------------------------------- scanner
def strip_code(src):
    """Removes comments, string and char literals (interpolation-aware). Keeps newlines."""
    out, i, n = [], 0, len(src)
    def skip_regular_string(i, interpolated):
        # i points at the opening quote
        i += 1
        while i < n:
            c = src[i]
            if c == "\\":
                i += 2; continue
            if c == '"':
                return i + 1
            if interpolated and c == "{":
                if src[i + 1:i + 2] == "{":
                    i += 2; continue
                depth = 1; i += 1
                while i < n and depth:
                    if src[i] == '"':
                        i = skip_regular_string(i, False); continue
                    if src[i] == "{": depth += 1
                    elif src[i] == "}": depth -= 1
                    i += 1
                continue
            i += 1
        return i
    while i < n:
        c = src[i]
        nxt = src[i + 1:i + 2]
        if c == "/" and nxt == "/":
            while i < n and src[i] != "\n": i += 1
        elif c == "/" and nxt == "*":
            j = src.find("*/", i + 2); j = n if j < 0 else j + 2
            out.append("\n" * src[i:j].count("\n")); i = j
        elif c == "@" and nxt == '"':
            i += 2
            while i < n:
                if src[i] == '"':
                    if src[i + 1:i + 2] == '"': i += 2; continue
                    i += 1; break
                i += 1
            out.append('""')
        elif c == "$" and nxt == '"':
            j = skip_regular_string(i + 1, True)
            out.append('""' + "\n" * src[i:j].count("\n")); i = j
        elif c == '"':
            j = skip_regular_string(i, False)
            out.append('""' + "\n" * src[i:j].count("\n")); i = j
        elif c == "'":
            j = i + 1
            while j < n and src[j] != "'":
                j += 2 if src[j] == "\\" else 1
            out.append("''"); i = j + 1
        else:
            out.append(c); i += 1
    return "".join(out)

stripped = {p: strip_code(p.read_text(encoding="utf-8")) for p in cs_files}

# ---------------------------------------------------------------- 1. brackets
bad = []
for p, code in stripped.items():
    for o, c in ("{}", "()", "[]"):
        if code.count(o) != code.count(c):
            bad.append("%s: %s%s %d/%d" % (p.relative_to(ROOT), o, c, code.count(o), code.count(c)))
report(not bad, "balanced {} () [] in %d C# files" % len(cs_files), "\n".join(bad))

# ---------------------------------------------------------------- 2. declarations & usings
decl_re = re.compile(r"\b(?:class|struct|interface|enum|record)\s+(?:struct\s+|class\s+)?([A-Z]\w*)")
types = collections.defaultdict(list)
namespaces = set()
for p, code in stripped.items():
    for m in decl_re.finditer(code):
        types[m.group(1)].append(p)
    for m in re.finditer(r"^\s*namespace\s+([\w.]+)", code, re.M):
        namespaces.add(m.group(1))
bad = []
for p, code in stripped.items():
    for m in re.finditer(r"^\s*using\s+(?:static\s+)?(AccountingERP[\w.]*)\s*;", code, re.M):
        if m.group(1) not in namespaces:
            bad.append("%s: using %s" % (p.relative_to(ROOT), m.group(1)))
report(not bad, "every 'using AccountingERP.*' names a declared namespace (%d namespaces)" % len(namespaces), "\n".join(bad))

# ---------------------------------------------------------------- 3. Type.Member references
ident_re = re.compile(r"\b[A-Za-z_]\w*\b")
idents = {T: set().union(*[set(ident_re.findall(stripped[f])) for f in files]) for T, files in types.items()}
usage_re = re.compile(r"(?<![\w.])([A-Z]\w*)\.([A-Za-z_]\w*)")
bad = []
checked = 0
for p, code in stripped.items():
    for m in usage_re.finditer(code):
        T, member = m.group(1), m.group(2)
        if T in idents:
            checked += 1
            if member not in idents[T]:
                bad.append("%s: %s.%s" % (p.relative_to(ROOT), T, member))
report(not bad, "%d 'Type.Member' references resolve to members declared in the type's file" % checked, "\n".join(sorted(set(bad))))

# ---------------------------------------------------------------- 4. error codes
codes_src = (ROOT / "src/AccountingERP.Domain/Common/ErrorCodes.cs").read_text(encoding="utf-8")
declared = set(re.findall(r"public const string (\w+) =", codes_src))
used = set()
for p, code in stripped.items():
    used |= set(re.findall(r"\bErrorCodes\.(\w+)", code))
missing = used - declared
report(not missing, "all %d ErrorCodes.* usages exist (%d codes declared)" % (len(used), len(declared)), ", ".join(sorted(missing)))
msgs_src = (ROOT / "src/AccountingERP.Application/Localization/FaMessages.cs").read_text(encoding="utf-8")
templated = set(re.findall(r"\[ErrorCodes\.(\w+)\]\s*=", msgs_src))
report(declared == templated, "every error code has exactly one Persian message", "no message: %s\nunknown: %s" % (sorted(declared - templated), sorted(templated - declared)))
unused = declared - used
report(not unused, "every declared error code is raised somewhere or translated", ", ".join(sorted(unused)))

# placeholders used in messages must be supplied by the code that raises that error
placeholder_args = {}
for m in re.finditer(r"\[ErrorCodes\.(\w+)\]\s*=\s*\"((?:[^\"\\]|\\.)*)\"", msgs_src):
    placeholder_args[m.group(1)] = set(re.findall(r"\{(\w+)\}", m.group(2)))
bad = []
for p, code in stripped.items():
    pass
raw_all = {p: p.read_text(encoding="utf-8") for p in cs_files if "/src/" in p.as_posix()}
for code_name, needed in placeholder_args.items():
    if not needed:
        continue
    supplied_any = False
    for p, raw in raw_all.items():
        for m in re.finditer(r"new DomainException\(\s*ErrorCodes\.%s\b(.*?)\);" % code_name, raw, re.S):
            supplied_any = True
            args = set(re.findall(r'\("(\w+)"\s*,', m.group(1)))
            if not needed <= args:
                bad.append("%s in %s: needs %s, passes %s" % (code_name, p.name, sorted(needed), sorted(args)))
    if not supplied_any:
        bad.append("%s has placeholders %s but is never raised with new DomainException(...)" % (code_name, sorted(needed)))
report(not bad, "every placeholder in a Persian message is supplied where the error is raised", "\n".join(bad))

# ---------------------------------------------------------------- 5. text hygiene
all_text = [p for p in ROOT.rglob("*") if p.is_file() and p.suffix in {".cs", ".xaml", ".md", ".yml", ".csproj", ".props", ".sql", ".ps1", ".json", ".manifest"}
            and "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()]
arabic = {"\u064A": "ARABIC YEH", "\u0643": "ARABIC KAF", "\u0649": "ALEF MAKSURA", "\u0640": "TATWEEL"}
bad = []
for p in all_text:
    t = p.read_text(encoding="utf-8")
    for ch, name in arabic.items():
        if ch in t:
            bad.append("%s contains %s" % (p.relative_to(ROOT), name))
report(not bad, "no Arabic letter variants in %d text files (Persian text uses U+06CC / U+06A9)" % len(all_text), "\n".join(bad))

bad = []
for p in all_text:
    if "/src/" in p.as_posix() or "/tests/" in p.as_posix():
        t = p.read_text(encoding="utf-8")
        for word in ("TODO", "FIXME", "NotImplementedException", "Coming Soon", "HACK"):
            if word in t:
                bad.append("%s contains %s" % (p.relative_to(ROOT), word))
report(not bad, "no TODO / FIXME / NotImplementedException / Coming Soon in src and tests", "\n".join(bad))

bad = []
for p in cs_files:
    for no, line in enumerate(p.read_text(encoding="utf-8").splitlines(), 1):
        if re.search(r"\b(double|float)\b", strip_code(line)) and "/src/" in p.as_posix():
            bad.append("%s:%d %s" % (p.relative_to(ROOT), no, line.strip()))
report(not bad, "no floating point types in production code (money is decimal)", "\n".join(bad))

# ---------------------------------------------------------------- 6. xml / project structure
bad = []
for p in ROOT.rglob("*"):
    if p.suffix in {".csproj", ".props", ".xaml", ".manifest"} and "/obj/" not in p.as_posix():
        try:
            ET.parse(p)
        except ET.ParseError as e:
            bad.append("%s: %s" % (p.relative_to(ROOT), e))
report(not bad, "csproj / props / xaml / manifest files are well-formed XML", "\n".join(bad))

bad = []
for p in ROOT.rglob("*.csproj"):
    for m in re.finditer(r'<ProjectReference Include="([^"]+)"', p.read_text(encoding="utf-8")):
        if not (p.parent / m.group(1).replace("\\", "/")).resolve().exists():
            bad.append("%s -> %s" % (p.relative_to(ROOT), m.group(1)))
    for m in re.finditer(r'<EmbeddedResource Include="([^"]+)"', p.read_text(encoding="utf-8")):
        if not (p.parent / m.group(1).replace("\\", "/")).resolve().exists():
            bad.append("%s -> %s" % (p.relative_to(ROOT), m.group(1)))
sln = (ROOT / "AccountingERP.sln").read_text(encoding="utf-8")
for m in re.finditer(r'"([^"]+\.csproj)"', sln):
    if not (ROOT / m.group(1).replace("\\", "/")).exists():
        bad.append("sln -> " + m.group(1))
report(not bad, "ProjectReference / EmbeddedResource / .sln paths exist", "\n".join(bad))

central = set(re.findall(r'<PackageVersion Include="([^"]+)"', (ROOT / "Directory.Packages.props").read_text(encoding="utf-8")))
referenced = set()
for p in ROOT.rglob("*.csproj"):
    referenced |= set(re.findall(r'<PackageReference Include="([^"]+)"', p.read_text(encoding="utf-8")))
    if re.search(r'<PackageReference[^>]*Version=', p.read_text(encoding="utf-8")):
        failures.append("inline package version in " + p.name)
report(referenced <= central, "every PackageReference has a central version (%d packages)" % len(referenced), str(sorted(referenced - central)))

# ---------------------------------------------------------------- 7. XAML (every file under the WPF project)
wpf_dir = ROOT / "src" / "AccountingERP.Presentation.Wpf"
xaml_files = sorted(p for p in wpf_dir.rglob("*.xaml") if "/obj/" not in p.as_posix())
app_xaml_text = (wpf_dir / "App.xaml").read_text(encoding="utf-8")
app_keys = set(re.findall(r'x:Key="(\w+)"', app_xaml_text))
vm_sources = [p for p in cs_files if p.is_relative_to(wpf_dir) and ("/ViewModels/" in p.as_posix() or "/Mvvm/" in p.as_posix() or p.name == "MainViewModel.cs")]
vm_idents = set()
for p in vm_sources:
    vm_idents |= set(re.findall(r"\b[A-Za-z_]\w*\b", stripped[p]))
view_classes = set()
problems = []
for xaml in xaml_files:
    text = xaml.read_text(encoding="utf-8")
    rel = xaml.relative_to(ROOT).as_posix()
    cls = re.search(r'x:Class="([\w.]+)"', text)
    if cls:
        short = cls.group(1).split(".")[-1]
        view_classes.add(short)
        code_path = xaml.parent / (xaml.name + ".cs")
        if not code_path.exists():
            problems.append("%s: missing code-behind %s" % (rel, code_path.name))
        else:
            code = code_path.read_text(encoding="utf-8")
            if not re.search(r"partial class %s\b" % short, code):
                problems.append("%s: code-behind has no 'partial class %s'" % (rel, short))
            for handler in re.findall(r'(?:Click|Checked|Unchecked|SelectionChanged|Loaded)="(\w+)"', text):
                if not re.search(r"void %s\(" % handler, code):
                    problems.append("%s: handler %s is missing in code-behind" % (rel, handler))
    local_keys = set(re.findall(r'x:Key="(\w+)"', text))
    for key in re.findall(r"(?:StaticResource|DynamicResource)\s+(\w+)", text):
        if key not in app_keys and key not in local_keys:
            problems.append("%s: resource %s is not defined" % (rel, key))
    for path in re.findall(r"\{Binding\s+(?:Path=)?([A-Za-z_][\w.]*)", text):
        root_name = path[len("DataContext."):].split(".")[0] if path.startswith("DataContext.") else path.split(".")[0]
        if root_name != "DataContext" and root_name not in vm_idents:
            problems.append("%s: binding path '%s' matches no view model member" % (rel, path))
used_views = set()
for xaml in xaml_files:
    used_views |= set(re.findall(r"<views:(\w+)", xaml.read_text(encoding="utf-8")))
for name in sorted(used_views - view_classes):
    problems.append("views:%s is used but no XAML declares it" % name)
for name in re.findall(r"\{x:Type vm:(\w+)\}", app_xaml_text):
    if not re.search(r"\bclass %s\b" % name, "\n".join(stripped[p] for p in vm_sources)):
        problems.append("App.xaml: view model %s does not exist" % name)
dialog_vms = sorted(set(re.findall(r"class (\w+) : DialogViewModelBase", "\n".join(stripped[p] for p in vm_sources))))
dialog_service = (wpf_dir / "Services" / "DialogService.cs").read_text(encoding="utf-8")
for name in dialog_vms:
    if not re.search(r"\b%s\s*=>" % name, dialog_service):
        problems.append("DialogService has no window for %s" % name)
report(not problems, "XAML: code-behind, handlers, resources, bindings, view models and dialog windows all line up (%d XAML files)" % len(xaml_files), "\n".join(problems))
report("StartupUri" not in app_xaml_text, "App.xaml has no StartupUri (startup is code-driven)")

# ---------------------------------------------------------------- 7b. WPF implicit usings
# The WPF SDK does NOT add System.IO, System.Threading or System.Net.Http as implicit usings
# (they clash with WPF types such as System.Windows.Shapes.Path). The first CI build failed on exactly this.
wpf_needs = {
    "System.IO": ("Path", "File", "Directory", "FileInfo", "DirectoryInfo", "StreamReader", "StreamWriter", "FileStream", "MemoryStream"),
    "System.Threading": ("CancellationToken", "CancellationTokenSource", "SemaphoreSlim", "Interlocked", "Thread"),
    "System.Net.Http": ("HttpClient",),
}
bad = []
wpf_files = [p for p in cs_files if "/src/AccountingERP.Presentation.Wpf/" in p.as_posix()]
for p in wpf_files:
    raw = p.read_text(encoding="utf-8")
    code = stripped[p]
    for namespace, names in wpf_needs.items():
        has_using = re.search(r"^\s*using\s+%s\s*;" % re.escape(namespace), raw, re.M) is not None
        for name in names:
            if re.search(r"(?<![\w.])%s\b" % name, code) and not has_using:
                bad.append("%s uses %s but has no 'using %s;'" % (p.relative_to(ROOT), name, namespace))
report(not bad, "WPF files import System.IO / System.Threading / System.Net.Http explicitly where they use them (%d files)" % len(wpf_files), "\n".join(sorted(set(bad))))

# ---------------------------------------------------------------- 8. tests
facts = theories = 0
arity_bad = []
for p in cs_files:
    if "/tests/" not in p.as_posix():
        continue
    code = stripped[p]
    raw = p.read_text(encoding="utf-8")
    facts += len(re.findall(r"\[Fact\]", code))
    theories += len(re.findall(r"\[Theory\]", code))
    for m in re.finditer(r"\[Theory\]((?:\s*\[InlineData\((?:.|\n)*?\)\]\s*)+)\s*public\s+(?:async\s+Task|void)\s+(\w+)\(([^)]*)\)", raw):
        params = [x for x in m.group(3).split(",") if x.strip()]
        for d in re.finditer(r"\[InlineData\(((?:.|\n)*?)\)\]", m.group(1)):
            depth, count, instr, esc = 0, 1, False, False
            body = d.group(1)
            for ch in body:
                if instr:
                    if esc: esc = False
                    elif ch == "\\": esc = True
                    elif ch == '"': instr = False
                    continue
                if ch == '"': instr = True
                elif ch in "([{": depth += 1
                elif ch in ")]}": depth -= 1
                elif ch == "," and depth == 0: count += 1
            if count != len(params):
                arity_bad.append("%s.%s: InlineData has %d values, method has %d parameters" % (p.name, m.group(2), count, len(params)))
report(not arity_bad, "InlineData arity matches the method parameters in every [Theory]", "\n".join(arity_bad))
no_data = []
for p in cs_files:
    if "/tests/" in p.as_posix():
        for m in re.finditer(r"\[Theory\]\s*(?!\s*\[InlineData)", p.read_text(encoding="utf-8")):
            no_data.append(p.name)
report(not no_data, "every [Theory] has InlineData", str(no_data))
asserts = collections.Counter()
for p in cs_files:
    if "/tests/" in p.as_posix():
        asserts.update(re.findall(r"\bAssert\.(\w+)", stripped[p]))
print("INFO  tests: %d [Fact] + %d [Theory]; Assert APIs used: %s" % (facts, theories, ", ".join("%s(%d)" % kv for kv in sorted(asserts.items()))))

print()
print("FAILED CHECKS: %d -> %s" % (len(failures), failures) if failures else "ALL STATIC CHECKS PASSED")
sys.exit(1 if failures else 0)
