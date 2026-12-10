"""Checks the wiki under docs/wiki: that every link and anchor leads somewhere, that a feature page has the
sections of docs/wiki/page-template.md in the template's order, and, on request, that a page lost no text since a
git ref.

    python3 ci/wiki-check.py                         links everywhere, and the shape of every templated page
    python3 ci/wiki-check.py --page docs/wiki/x.md   the shape of these pages, also one still listed as pending
    python3 ci/wiki-check.py --lost-text REF [page]  what a page said at REF and says nowhere now

Links are read from docs/wiki, README.md, the package READMEs under src/, .claude/skills, docs/plans and CLAUDE.md:
relative ones, `#anchors` (GitHub's rules for a heading's anchor), and links to this repository's own files on
github.com. Other web links are not followed.

ci/wiki-pages.json says which pages keep a shape of their own (`own_shape`, with the reason) and which feature
pages have not been moved to the template yet (`pending`); every other page in docs/wiki is checked against the
template.

`--lost-text` is for a page that was rearranged: text that moved passes, text that is gone is listed. A fenced code
block must be there byte for byte; prose is compared sentence by sentence and table cell by table cell, without
its markup. Headings are not compared, since they are what a rearrangement renames. It exits 1 when something is
listed, so a justified loss is written down where the change is described, not silenced here.

Standard library only: ci/test-all.sh and the release workflow run this with the runner's Python."""
import json
import re
import subprocess
import sys
import urllib.parse
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
WIKI = ROOT / "docs" / "wiki"
DATA = ROOT / "ci" / "wiki-pages.json"
OWN_REPOSITORY = re.compile(r"https://github\.com/jonatansoderberg/Maui\.Spine/(?:blob|tree)/(?:master|main)/(.*)")

# The template's fixed sections. A page opens with the head, in this order, and closes with the tail, in this
# order; what is between them is the page's own task sections. Only Platforms is required.
HEAD = ["Platforms", "Setup"]
TAIL = ["Background", "Reference", "Limits", "Sample", "See also"]
# Earlier names for the fixed sections. One of these as a section of a templated page means it was not moved.
OLD_NAMES = {
    "registration": "Setup", "installation": "Setup",
    "availability": "Platforms", "platform notes": "Platforms or Background", "platform behavior": "Platforms or Background",
    "platform behaviour": "Platforms or Background",
    "properties": "Reference", "property reference": "Reference", "options": "Reference", "key classes": "Reference",
    "how it works": "Background", "implementation notes": "Background", "internals": "Background",
    "known limitations": "Limits", "limitations": "Limits", "not included": "Limits", "not yet": "Limits",
    "not in v1": "Limits", "limits in v1": "Limits", "what is not there": "Limits", "not verified yet": "Limits",
    "related": "See also", "in the showcase": "Sample", "samples": "Sample",
}
# ... and these also with more words after them ("Property reference — Header image", "How it works per platform").
OLD_PREFIXES = ("property reference", "how it works", "known limitations")

FENCE = re.compile(r"^(\s*)(`{3,}|~{3,})")
HEADING = re.compile(r"^(#{1,6})\s+(.*?)\s*#*\s*$")
LINK = re.compile(r"!?\[(?:[^\]\[]|\[[^\]]*\])*\]\(\s*<?([^)\s>]+)>?(?:\s+\"[^\"]*\")?\s*\)")
HTML_ANCHOR = re.compile(r"<a\s+(?:name|id)=\"([^\"]+)\"")


def relative(path):
    return path.relative_to(ROOT).as_posix()


def lines_outside_code(text):
    """(line number, line) for every line that is not inside a fenced code block."""
    fence = None
    for number, line in enumerate(text.splitlines(), 1):
        match = FENCE.match(line)
        if match:
            if fence is None:
                fence = match.group(2)[0] * 3
            elif line.strip().startswith(fence):
                fence = None
            continue
        if fence is None:
            yield number, line


def plain(heading):
    """A heading's text without its inline markup."""
    text = re.sub(r"!?\[([^\]]*)\]\([^)]*\)", r"\1", heading)
    return re.sub(r"[`*]", "", text).strip()


def anchor_of(heading):
    """GitHub's anchor for a heading: lower case, punctuation dropped, a hyphen for every space."""
    return re.sub(r"[^\w\- ]", "", plain(heading).lower()).replace(" ", "-")


def headings(text):
    return [(number, len(match.group(1)), match.group(2))
            for number, line in lines_outside_code(text)
            for match in [HEADING.match(line)] if match]


def anchors(text):
    found, seen = set(), {}
    for _, _, title in headings(text):
        anchor = anchor_of(title)
        count = seen.get(anchor, 0)
        seen[anchor] = count + 1
        found.add(anchor if count == 0 else f"{anchor}-{count}")
    found.update(HTML_ANCHOR.findall(text))
    return found


def link_sources():
    files = sorted(WIKI.glob("*.md")) + [ROOT / "README.md", ROOT / "CLAUDE.md"]
    files += sorted((ROOT / "src").glob("*/README.md")) + sorted((ROOT / "docs" / "plans").glob("*.md"))
    files += sorted((ROOT / ".claude" / "skills").rglob("*.md"))
    return [f for f in files if f.is_file()]


def check_links(files):
    problems, cache = [], {}

    def anchors_in(path):
        if path not in cache:
            cache[path] = anchors(path.read_text(encoding="utf-8"))
        return cache[path]

    for source in files:
        text = source.read_text(encoding="utf-8")
        for number, line in lines_outside_code(text):
            for match in LINK.finditer(re.sub(r"`[^`]*`", "", line)):
                target = match.group(1)
                own = OWN_REPOSITORY.match(target)
                if own:
                    base, target = ROOT, own.group(1)
                elif re.match(r"[a-z][a-z0-9+.-]*:", target, re.I):
                    continue
                else:
                    base = source.parent
                path_part, _, anchor = target.partition("#")
                path_part = urllib.parse.unquote(path_part.split("?")[0])
                destination = (base / path_part).resolve() if path_part else source
                where = f"{relative(source)}:{number}"
                if not destination.exists():
                    problems.append(f"{where}: {match.group(1)} leads to no file")
                elif anchor and destination.suffix == ".md" and destination.is_file():
                    if urllib.parse.unquote(anchor).lower() not in anchors_in(destination):
                        problems.append(f"{where}: no heading for #{anchor} in {relative(destination)}")
    return problems


def sections(text):
    """The page's level-two sections: (line number, title, whether anything but blank lines follows the heading)."""
    found = []
    all_lines = text.splitlines()
    marks = headings(text)
    for index, (number, level, title) in enumerate(marks):
        end = marks[index + 1][0] - 1 if index + 1 < len(marks) else len(all_lines)
        body = any(line.strip() for line in all_lines[number:end])
        deeper = index + 1 < len(marks) and marks[index + 1][1] > level
        found.append((number, level, plain(title), body or deeper))
    return found


def check_shape(page):
    problems = []
    where = relative(page)
    found = sections(page.read_text(encoding="utf-8"))
    for number, _, title, has_content in found:
        if not has_content:
            problems.append(f"{where}:{number}: the section \"{title}\" is empty; leave out a section the page has nothing for")
    titles = [title for _, level, title, _ in found if level == 2]
    for title in titles:
        old = OLD_NAMES.get(title.lower()) or next(
            (OLD_NAMES[name] for name in OLD_PREFIXES if title.lower().startswith(name + " ")), None)
        if old and title not in HEAD + TAIL:
            problems.append(f"{where}: the section \"{title}\" belongs under {old}")
    if not titles or titles[0] != "Platforms":
        problems.append(f"{where}: the first section is not Platforms")
    head = [title for title in titles if title in HEAD]
    if titles[:len(head)] != [title for title in HEAD if title in head]:
        problems.append(f"{where}: {' and '.join(HEAD)} come first, in that order")
    tail = [title for title in titles if title in TAIL]
    if tail and titles[-len(tail):] != [title for title in TAIL if title in tail]:
        problems.append(f"{where}: {', '.join(TAIL)} come last, in that order (found: {', '.join(tail)})")
    for title in set(titles):
        if title in HEAD + TAIL and titles.count(title) > 1:
            problems.append(f"{where}: more than one section \"{title}\"")
    return problems


def without_markup(line):
    line = re.sub(r"^\s*(?:>\s*)*(?:[-*+]\s+|\d+[.)]\s+)?", "", line)
    line = re.sub(r"!?\[((?:[^\]\[]|\[[^\]]*\])*)\]\([^)]*\)", r"\1", line)
    return re.sub(r"[*_`]", "", line)


def squeeze(text):
    return re.sub(r"\s+", " ", text).strip()


def code_blocks(text):
    blocks, current, fence = [], None, None
    for line in text.splitlines():
        match = FENCE.match(line)
        if current is None and match:
            current, fence = [line.strip()], match.group(2)[0] * 3
        elif current is not None:
            current.append(line)
            if line.strip().startswith(fence) and line.strip().strip(fence[0]) == "":
                blocks.append("\n".join(current))
                current = None
    return blocks


def prose_units(text):
    """The page's prose in the pieces that must survive: sentences of each paragraph, and the cells of each table row."""
    units, paragraph = [], []

    def flush():
        if paragraph:
            joined = squeeze(" ".join(paragraph))
            units.extend(piece for piece in re.split(r"(?<=[.!?])\s+(?=[A-Z0-9(\"'])", joined) if piece)
            paragraph.clear()

    for _, line in lines_outside_code(text):
        stripped = line.strip()
        if not stripped or HEADING.match(line) or re.fullmatch(r"(?:-{3,}|\*{3,}|_{3,})", stripped):
            flush()
        elif stripped.startswith("|"):
            flush()
            if not re.fullmatch(r"[|\s:-]+", stripped):
                units.extend(cell for cell in (squeeze(without_markup(c)) for c in stripped.strip("|").split("|")) if cell)
        else:
            if re.match(r"\s*(?:[-*+]|\d+[.)])\s+", line):
                flush()
            paragraph.append(without_markup(line))
    flush()
    return units


def everything(text):
    """The whole page as one line of prose, for finding a unit wherever it went."""
    parts = []
    for _, line in lines_outside_code(text):
        match = HEADING.match(line)
        line = match.group(2) if match else line
        parts.append(without_markup(line.replace("|", " ")))
    return squeeze(" ".join(parts))


def lost_text(ref, pages):
    lost = 0
    for page in pages:
        name = relative(page)
        shown = subprocess.run(["git", "show", f"{ref}:{name}"], cwd=ROOT, capture_output=True, text=True)
        if shown.returncode != 0:
            print(f"{name}: not in {ref} (a new page)")
            continue
        old, new = shown.stdout, page.read_text(encoding="utf-8")
        new_blocks = {squeeze_block(block) for block in code_blocks(new)}
        haystack = everything(new)
        missing = [("code", block) for block in code_blocks(old) if squeeze_block(block) not in new_blocks]
        missing += [("text", unit) for unit in prose_units(old) if squeeze(unit.replace("|", " ")) not in haystack]
        for kind, piece in missing:
            first = piece.strip().splitlines()
            shown_piece = first[0] if kind == "text" else " ⏎ ".join(first[:3])
            print(f"{name}: {kind} gone: {shown_piece[:150]}")
        lost += len(missing)
    print(f"{lost} piece(s) of text gone" if lost else "nothing lost")
    return lost


def squeeze_block(block):
    """A code block without the indentation of the list it may sit in; every other byte counts."""
    block_lines = block.splitlines()
    indent = min((len(line) - len(line.lstrip()) for line in block_lines[1:] if line.strip()), default=0)
    return "\n".join([block_lines[0].strip()] + [line[indent:] for line in block_lines[1:]])


def main():
    arguments = sys.argv[1:]
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    data = json.loads(DATA.read_text(encoding="utf-8"))
    pages = sorted(WIKI.glob("*.md"))
    names = {page.name for page in pages}
    listed = set(data["own_shape"]) | set(data["pending"])
    problems = [f"ci/wiki-pages.json: {name} is not a page in docs/wiki" for name in sorted(listed - names)]
    problems += [f"ci/wiki-pages.json: {name} is both own_shape and pending"
                 for name in sorted(set(data["own_shape"]) & set(data["pending"]))]

    if arguments[:1] == ["--lost-text"]:
        if len(arguments) < 2:
            sys.exit("usage: wiki-check.py --lost-text REF [page ...]")
        chosen = [Path(a).resolve() for a in arguments[2:]] or [p for p in pages if p.name not in listed]
        sys.exit(1 if lost_text(arguments[1], chosen) else 0)

    if arguments[:1] == ["--page"]:
        chosen = [Path(a).resolve() for a in arguments[1:]]
        for page in chosen:
            problems += check_shape(page)
        problems += check_links(chosen)
    else:
        for page in pages:
            if page.name not in listed:
                problems += check_shape(page)
        problems += check_links(link_sources())

    for problem in problems:
        print(problem)
    templated = len(names - listed)
    if problems:
        print(f"{len(problems)} problem(s)")
    elif arguments[:1] == ["--page"]:
        print(f"ok: {len(arguments) - 1} page(s) follow the template and their links resolve")
    else:
        print(f"wiki: links and anchors resolve; {templated} page(s) follow the template, "
              f"{len(data['pending'])} pending, {len(data['own_shape'])} with a shape of their own")
    sys.exit(1 if problems else 0)


if __name__ == "__main__":
    main()
