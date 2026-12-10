"""Writes the package tables and the dependency graph in docs/wiki/packages.md and README.md from the project
files under src/, so they cannot drift from what is built.

    python3 ci/package-tables.py            rewrite the generated parts in place
    python3 ci/package-tables.py --check    change nothing; exit 1 and say what differs when a part is out of date

A generated part sits between <!-- generated:name --> and <!-- /generated:name -->; edit nothing there by hand.
What a project file cannot say is hand-written in ci/packages.json and merged in: a package's group, what it is
(for the wiki and, shorter, for the README), a note on its dependencies, on its line in the graph and on what
each of its target frameworks holds, and what the main package's own dependencies are for. The order of the
entries there is the order of the rows. A project without an entry, or an entry without a project, fails both
modes, so a new package gets its texts written before it is listed.

Standard library only: the release workflow runs this with the runner's Python."""
import difflib
import json
import re
import sys
from pathlib import Path
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parent.parent
DATA = ROOT / "ci" / "packages.json"
PREFIX = "Plugin.Maui.Spine"
MAUI = "$(SpineMauiTargetFrameworks)"
PLATFORMS = {"android": "Android", "ios": "iOS", "maccatalyst": "Mac Catalyst", "windows": "Windows"}
PLATFORM_CONDITION = re.compile(r"GetTargetPlatformIdentifier\('\$\(TargetFramework\)'\)\)\s*(==|!=)\s*'(\w+)'")
PLAIN_CONDITION = re.compile(r"'\$\(TargetFramework\)'\s*(==|!=)\s*'net10\.0'")


def fail(message):
    sys.exit(f"error: {message}")


def when(condition):
    """A reference's MSBuild condition in words; empty for a reference every build has."""
    if not condition:
        return ""
    match = PLATFORM_CONDITION.search(condition)
    if match and match.group(2) in PLATFORMS:
        return ("on " if match.group(1) == "==" else "except on ") + PLATFORMS[match.group(2)]
    match = PLAIN_CONDITION.search(condition)
    if match:
        return "in the `net10.0` build" if match.group(1) == "==" else "in the MAUI builds"
    return f"when `{condition}`"


def private(reference):
    """True for a reference that does not become a dependency of the package."""
    def value(name):
        child = reference.find(name)
        return (reference.get(name) or (child.text if child is not None else "") or "").strip().lower()
    return value("PrivateAssets") == "all" or value("ReferenceOutputAssembly") == "false"


def read_project(path):
    root = ElementTree.fromstring(re.sub(r'\sxmlns="[^"]+"', "", path.read_text(encoding="utf-8-sig"), count=1))

    def last(name):
        values = [e.text.strip() for e in root.iter(name) if e.text]
        return values[-1] if values else ""

    frameworks = [f for f in (last("TargetFrameworks") or last("TargetFramework")).split(";") if f]
    references = []
    for group in root.iter("ItemGroup"):
        for item in group:
            if item.tag not in ("ProjectReference", "PackageReference", "FrameworkReference") or private(item):
                continue
            name = item.get("Include")
            if not name:
                continue
            if item.tag == "ProjectReference":
                name = Path(name.replace("\\", "/")).stem
            condition = " and ".join(c for c in (group.get("Condition"), item.get("Condition")) if c)
            references.append({"kind": item.tag[:-len("Reference")].lower(), "name": name, "when": when(condition)})

    return {
        "name": path.stem,
        "packable": last("IsPackable").lower() != "false",
        "tool": last("PackAsTool").lower() == "true",
        "template": last("PackageType").lower() == "template",
        "maui": MAUI in frameworks,
        "plain": [f for f in frameworks if f != MAUI],
        "references": references,
    }


def code(name):
    """A Spine package as the tables write it: the main package in full, the others by their suffix."""
    return f"`{name}`" if name == PREFIX else f"`{name[len(PREFIX):]}`"


def short(name):
    return name[len(PREFIX) + 1:] or "Spine"


def grouped(references, text):
    """References as 'a, b; on Android c': those every build has first, then each condition in turn."""
    groups = {}
    for reference in references:
        groups.setdefault(reference["when"], []).append(reference)
    order = sorted(groups, key=lambda condition: condition != "")
    kinds = {"project": 0, "package": 1, "framework": 2}
    parts = []
    for condition in order:
        names = ", ".join(text(r) for r in sorted(groups[condition], key=lambda r: kinds[r["kind"]]))
        parts.append(f"{condition} {names}" if condition else names)
    return "; ".join(parts)


def depends_on(project, entry, implied):
    references = [r for r in project["references"] if r["name"] not in implied]
    names = {"project": lambda r: code(r["name"]), "package": lambda r: r["name"], "framework": lambda r: f"the {r['name']} framework"}
    cell = grouped(references, lambda r: names[r["kind"]](r)) or "—"
    return f"{cell} ({entry['depends']})" if entry.get("depends") else cell


def packages_table(projects, data):
    lines = ["| Group | Package | What it is | Depends on |", "|---|---|---|---|"]
    for entry in data["packages"]:
        project = projects[entry["package"]]
        lines.append(f"| {entry['group']} | `{entry['package']}` | {entry['what']} | {depends_on(project, entry, data['implied'])} |")
    return lines


def graph(projects, data):
    rows = []
    for entry in data["packages"]:
        references = [r for r in projects[entry["package"]]["references"] if r["kind"] == "project"]
        line = short(entry["package"])
        if references:
            line += " ──► " + grouped(references, lambda r: short(r["name"])).replace("`", "")
        elif not entry.get("graph"):
            line += " (no other Spine package)"
        rows.append(f"{line} ({entry['graph']})" if entry.get("graph") else line)
    return ["```"] + rows + ["```"]


def frameworks_table(projects, data):
    four = "`net10.0-android`, `net10.0-ios`, `net10.0-maccatalyst`, `net10.0-windows10.0.19041.0`"
    lines = ["| Package | Frameworks |", "|---|---|"]
    together = {}
    for entry in data["packages"]:
        project = projects[entry["package"]]
        notes = entry.get("frameworks", {})
        plain = ", ".join(f"`{f}`" for f in project["plain"])
        if project["template"]:
            key = "None: a template package"
        elif project["tool"]:
            key = f"{plain}, as a .NET tool"
        elif project["maui"] and project["plain"]:
            key = f"{plain} and the four MAUI frameworks"
        elif project["maui"]:
            key = four
        else:
            key = plain
        if notes:
            # A package with something to say about its frameworks has a row of its own.
            text = notes.get("text")
            if not text:
                plain_note = f" ({notes['plain']})" if notes.get("plain") else ""
                maui_note = f" ({notes['maui']})" if notes.get("maui") else ""
                text = f"{plain}{plain_note} and the four MAUI frameworks{maui_note}" if project["maui"] else f"{key}{plain_note}"
            lines.append(f"| `{entry['package']}` | {text} |")
        else:
            together.setdefault(key, []).append(f"`{entry['package']}`")
    for key, names in together.items():
        lines.append(f"| {', '.join(names)} | {key} |")
    return lines


def readme_table(projects, data):
    lines = ["| Group | Package | What it is |", "|---|---|---|"]
    for entry in data["packages"]:
        lines.append(f"| {entry['group']} | `{entry['package']}` | {entry.get('readme') or entry['what']} |")
    return lines


def readme_dependencies(projects, data):
    purposes = data["purposes"]
    rows = {}
    for reference in projects[PREFIX]["references"]:
        if reference["name"] in data["implied"]:
            continue
        if reference["name"] not in purposes:
            fail(f"{DATA.name} has no purpose for {reference['name']}, which {PREFIX} depends on (\"purposes\")")
        rows.setdefault(purposes[reference["name"]], []).append(f"`{reference['name']}`")
    lines = ["| Package | Purpose |", "|---|---|"]
    for purpose, names in rows.items():
        lines.append(f"| {', '.join(names)} | {purpose} |")
    return lines


PARTS = {
    "docs/wiki/packages.md": {"packages": packages_table, "graph": graph, "frameworks": frameworks_table},
    "README.md": {"packages": readme_table, "dependencies": readme_dependencies},
}


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    check = "--check" in sys.argv[1:]
    unknown = [a for a in sys.argv[1:] if a != "--check"]
    if unknown:
        fail(f"unknown argument {unknown[0]} (--check)")

    data = json.loads(DATA.read_text(encoding="utf-8"))
    projects = {p["name"]: p for p in (read_project(path) for path in sorted(ROOT.glob("src/*/*.csproj"))) if p["packable"]}
    listed = [entry["package"] for entry in data["packages"]]
    missing = [name for name in projects if name not in listed]
    gone = [name for name in listed if name not in projects]
    if missing:
        fail(f"{DATA.name} has no entry for {', '.join(missing)}: write its group and what it is")
    if gone:
        fail(f"{DATA.name} lists {', '.join(gone)}, which is not a package project under src/")

    stale = []
    for file, parts in PARTS.items():
        path = ROOT / file
        before = path.read_text(encoding="utf-8")
        after = before
        for name, build in parts.items():
            pattern = re.compile(rf"(<!-- generated:{name}\b[^>]*-->\n).*?(<!-- /generated:{name} -->)", re.DOTALL)
            if len(pattern.findall(after)) != 1:
                fail(f"{file} needs exactly one <!-- generated:{name} --> … <!-- /generated:{name} --> pair")
            # A blank line on each side, so every Markdown renderer takes the table as a table.
            body = "\n" + "\n".join(build(projects, data)) + "\n\n"
            after = pattern.sub(lambda match: match.group(1) + body + match.group(2), after)
        if after == before:
            continue
        stale.append(file)
        if check:
            diff = difflib.unified_diff(before.splitlines(), after.splitlines(), file, f"{file} (from the project files)", lineterm="", n=0)
            print("\n".join(line if len(line) < 400 else line[:400] + " …" for line in diff))
        else:
            with open(path, "w", encoding="utf-8", newline="\n") as file_out:
                file_out.write(after)
            print(f"wrote {file}")

    if check and stale:
        fail(f"out of date against the project files: {', '.join(stale)}; run python3 ci/package-tables.py and commit the result")
    if not stale:
        print(f"package tables: {len(listed)} packages, up to date")


if __name__ == "__main__":
    main()
