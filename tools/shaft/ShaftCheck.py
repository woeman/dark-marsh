#!/usr/bin/env python3
"""Compile-check Dark Marsh Unity C# scripts against Unity 6000.7.1f1 + HDRP + InputSystem without opening Unity."""
import argparse
import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
PROJECT = REPO / "unity"

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument(
    "--editor",
    default="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents",
    type=Path,
    help="Unity editor Contents/Data directory",
)
parser.add_argument(
    "--work",
    type=Path,
    default=Path(tempfile.gettempdir()) / "dark-marsh-shaft-unity-check",
)
args = parser.parse_args()

EDITOR = args.editor.expanduser()


def find_one(pattern):
    hits = sorted(EDITOR.rglob(pattern))
    if not hits:
        sys.exit(f"Could not find {pattern} under {EDITOR}")
    return hits[0]


DOTNET = find_one("DotNetSdk/dotnet*")
CSC = find_one("bincore/csc.dll")
PACKAGES = find_one("BuiltInPackages")
NETSTANDARD_DIR = find_one("NetStandard")
ENGINE_DIR = find_one("Managed/UnityEngine")
ENGINE = sorted(p for p in ENGINE_DIR.glob("Unity*.dll"))
NETSTANDARD = sorted(NETSTANDARD_DIR.rglob("*.dll"))

VERSION = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().split()[1]
MAJOR, MINOR = (int(n) for n in VERSION.split(".")[:2])

BASE_DEFINES = {
    "UNITY_5_3_OR_NEWER",
    "UNITY_6000",
    f"UNITY_{MAJOR}_{MINOR}",
    "UNITY_64",
    "UNITY_STANDALONE",
    "UNITY_STANDALONE_OSX",
    "ENABLE_INPUT_SYSTEM",
    "NET_STANDARD",
    "NET_STANDARD_2_1",
    "CSHARP_7_3_OR_NEWER",
}
BASE_DEFINES |= {f"UNITY_{y}_{r}_OR_NEWER" for y in range(2017, 2024) for r in range(1, 5)}
BASE_DEFINES |= {f"UNITY_6000_{r}_OR_NEWER" for r in range(MINOR + 1)}

args.work.mkdir(parents=True, exist_ok=True)


def load_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def nearest_asmdef(path, roots):
    for parent in path.parents:
        if parent in roots:
            return roots[parent]
    return None


package_versions, asmdefs, folder_owner, guid_name = {}, {}, {}, {}
for package in sorted(PACKAGES.iterdir()):
    manifest = package / "package.json"
    if not manifest.exists():
        continue
    package_versions[package.name] = load_json(manifest)["version"]
    for asmdef in package.rglob("*.asmdef"):
        data = load_json(asmdef)
        asmdefs[data["name"]] = (asmdef.parent, data)
        folder_owner[asmdef.parent] = data["name"]
        meta = Path(str(asmdef) + ".meta")
        if meta.exists():
            m = re.search(r"guid: (\w+)", meta.read_text())
            if m:
                guid_name[m.group(1)] = data["name"]
    for asmref in package.rglob("*.asmref"):
        folder_owner[asmref.parent] = load_json(asmref)["reference"]

ALIASES = {"Unity.ugui": "UnityEngine.UI"}


def resolve(reference):
    reference = ALIASES.get(reference, reference)
    return guid_name.get(reference[5:], reference) if reference.startswith("GUID:") else reference


folder_owner = {folder: resolve(name) for folder, name in folder_owner.items()}


def compile_dll(name, sources, references, defines, unsafe=False, quiet=True):
    out = args.work / f"{name}.dll"
    response = args.work / f"{name}.rsp"
    lines = [
        "-target:library",
        "-nologo",
        "-nostdlib+",
        "-langversion:9.0",
        "-deterministic",
        f'-out:"{out}"',
        f"-define:{';'.join(sorted(defines))}",
    ]
    lines += ["-unsafe+"] if unsafe else []
    lines += ["-warn:0"] if quiet else ["-nowarn:0169,0649"]
    lines += [f'-r:"{r}"' for r in references] + [f'"{s}"' for s in sources]
    response.write_text("\n".join(lines))
    result = subprocess.run([str(DOTNET), str(CSC), "-noconfig", f"@{response}"], capture_output=True, text=True)
    return out, result.returncode, result.stdout.strip()


built = {}


def build(name):
    if name in built:
        return built[name]
    cached = args.work / f"{name}.dll"
    if cached.exists() and cached.stat().st_size > 0:
        built[name] = cached
        return cached
    built[name] = None
    if name not in asmdefs:
        return None
    folder, data = asmdefs[name]
    references = [r for r in (build(resolve(ref)) for ref in data.get("references", [])) if r]
    defines = set(BASE_DEFINES)
    for rule in data.get("versionDefines", []):
        if rule["name"] == "Unity" or rule["name"] in package_versions:
            defines.add(rule["define"])
    if any(not c.startswith("!") and c not in defines for c in data.get("defineConstraints", [])):
        return None
    roots = [f for f, owner in folder_owner.items() if owner == name]
    sources = {
        s
        for root in roots
        for s in root.rglob("*.cs")
        if nearest_asmdef(s, folder_owner) == name and not any("~" in part for part in s.parts)
    }
    if not sources:
        return None
    precompiled = [
        p
        for package in {folder.relative_to(PACKAGES).parts[0]}
        for p in (PACKAGES / package).rglob("*.dll")
        if "~" not in str(p) and p.name in data.get("precompiledReferences", [])
    ]
    out, code, log = compile_dll(
        name,
        sorted(sources),
        ENGINE + NETSTANDARD + references + precompiled,
        defines,
        data.get("allowUnsafeCode", False),
    )
    if code:
        (args.work / f"{name}.log").write_text(log)
        first = log.splitlines()[0][:220] if log else "unknown error"
        print(f"  could not build {name}: {len(log.splitlines())} messages, first: {first}")
        return None
    built[name] = out
    return out


ROOTS = ["Unity.RenderPipelines.HighDefinition.Runtime", "Unity.InputSystem"]
for root in ROOTS:
    if not build(root):
        sys.exit(f"{root} did not compile. Logs in {args.work}")

# Collect every compiled package dll in work dir (cached or freshly built)
packages = sorted(
    p for p in args.work.glob("*.dll")
    if not p.name.startswith("Assembly-CSharp")
)

scripts = sorted((PROJECT / "Assets").rglob("*.cs"))
runtime = [s for s in scripts if "Editor" not in s.parts]
editor = [s for s in scripts if "Editor" in s.parts]
references = ENGINE + NETSTANDARD + packages
ENGINE_ONLY = [r for r in references if not r.name.startswith("UnityEditor")]

checks = [
    ("player scripts", "Assembly-CSharp.player", runtime, ENGINE_ONLY, BASE_DEFINES),
    ("editor play-mode scripts", "Assembly-CSharp", runtime, references, BASE_DEFINES | {"UNITY_EDITOR"}),
    ("editor tools", "Assembly-CSharp-Editor", editor, references + [args.work / "Assembly-CSharp.dll"], BASE_DEFINES | {"UNITY_EDITOR"}),
]
errors = 0
for label, name, sources, refs, defines in checks:
    _, code, log = compile_dll(name, sources, refs, defines, quiet=False)
    print(f"{'ok  ' if code == 0 else 'FAIL'}  {label}: {len(sources)} files")
    if log:
        print(log.replace(str(REPO) + "/", ""))
    errors += code != 0
print("All project scripts compile." if not errors else "Compile errors found.")
sys.exit(1 if errors else 0)
