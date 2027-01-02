"""Fails when a private name shows up in a versioned file (P9, P11; escopo-e-aparelhos.md, T7).

The reference games appear in the repository only as JR1 to JR4. The names that must not appear
live only as salted SHA-256 hashes in tools/nomes-privados.sha256, so the list itself never leaks;
the plain list stays outside git (docs/plano/briefings/, local).

Text is split into lowercase words (also at camelCase and at letter/digit borders, so
"SomeGameName2" is "some game name 2"); every run of 1 to 5 words is compared with the hashes.
The report names the file and the line, never the name.

Usage:
    python tools/checar_nomes_privados.py            check every versioned text file (exit 1 on a hit)
    python tools/checar_nomes_privados.py --hash "Name"   print the line to add to the hash file
"""
import hashlib
import pathlib
import re
import subprocess
import sys

SALT = "sunshinehelper-nomes-privados-v1:"
MAX_WORDS = 5
ROOT = pathlib.Path(__file__).resolve().parent.parent
HASH_FILE = ROOT / "tools" / "nomes-privados.sha256"
# Files left out on purpose, one path per line, each with the reason; empty it as soon as it can be.
EXCEPTIONS_FILE = ROOT / "tools" / "nomes-privados-excecoes.txt"
SKIP = re.compile(r"(^|/)node_modules/|\.(png|webp|ico|jpg|jpeg|gif|zip|dll|exe|pdf|sha256)$", re.IGNORECASE)
_CAMEL = re.compile(r"(?<=[a-z])(?=[A-Z])|(?<=[A-Za-z])(?=[0-9])|(?<=[0-9])(?=[A-Za-z])")
_WORD = re.compile(r"[a-z0-9]+")


def words(text):
    return _WORD.findall(_CAMEL.sub(" ", text).lower())


def digest(term_words):
    return hashlib.sha256((SALT + " ".join(term_words)).encode("utf-8")).hexdigest()


def load_hashes(path=HASH_FILE):
    if not path.exists():
        return set()
    return {line.split()[0] for line in path.read_text(encoding="utf-8").splitlines()
            if line.strip() and not line.startswith("#")}


def hits(text, hashes):
    """Yields (line number, short hash) for every forbidden run of words in the text."""
    for number, line in enumerate(text.splitlines(), start=1):
        w = words(line)
        for start in range(len(w)):
            for size in range(1, min(MAX_WORDS, len(w) - start) + 1):
                h = digest(w[start:start + size])
                if h in hashes:
                    yield number, h[:8]


def versioned_files(root=ROOT):
    out = subprocess.run(["git", "-C", str(root), "ls-files", "-z"], capture_output=True, check=True).stdout
    return [f for f in out.decode("utf-8").split("\0") if f and not SKIP.search(f)]


def load_exceptions(path=EXCEPTIONS_FILE):
    if not path.exists():
        return set()
    return {line.split("#")[0].strip() for line in path.read_text(encoding="utf-8").splitlines()} - {""}


def check(root=ROOT, hashes=None, exceptions=None):
    hashes = load_hashes() if hashes is None else hashes
    exceptions = load_exceptions() if exceptions is None else exceptions
    found = []
    for name in versioned_files(root):
        if name in exceptions:
            continue
        try:
            text = (root / name).read_text(encoding="utf-8")
        except (UnicodeDecodeError, FileNotFoundError, IsADirectoryError):
            continue
        found.extend(f"{name}:{n}: nome privado (hash {h})" for n, h in hits(text, hashes))
    return found


def main(argv):
    if len(argv) == 3 and argv[1] == "--hash":
        print(digest(words(argv[2])))
        return 0
    found = check()
    for line in found:
        print(line)
    if found:
        print(f"checar_nomes_privados: {len(found)} ocorrência(s). Troque pelo ID (JR1 a JR4) ou por um nome genérico.")
        return 1
    print("checar_nomes_privados: nenhum nome privado nos arquivos versionados.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
