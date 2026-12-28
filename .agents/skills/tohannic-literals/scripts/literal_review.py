"""Heuristic review queue for C# literals. This is not a compiler or enforcement rule."""
import argparse
from pathlib import Path
import re

TOKEN = re.compile(
    r'(?P<skip>//[^\n]*|/\*.*?\*/|\'(?:\\.|[^\'\\])*\')'
    r'|(?P<string>\$*""".*?"""|(?:\$?@|@\$)"(?:""|[^"])*"|\$?"(?:\\.|[^"\\\n])*")'
    r'|(?P<number>(?<![\w.])(?:0[xX][\dA-Fa-f_]+|0[bB][01_]+|'
    r'(?:\d[\d_]*(?:\.\d[\d_]*)?|\.\d+)(?:[eE][+-]?[\d_]+)?)[fFdDmMuUlL]*\b)', re.S)
API = re.compile(r"(?:GetComponent|Find|Load|CompareTag|NameToLayer|GetMask|StringToHash|"
                 r"PropertyToID|SetTrigger|SetFloat|Play|LoadScene|GetAxis|PlayerPrefs\.\w+)\s*\([^;]*$")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="One .cs file or a module directory")
    parser.add_argument("--include-declarations", action="store_true")
    args = parser.parse_args()
    files = ([args.source] if args.source.is_file() and args.source.suffix == ".cs"
             else sorted(args.source.rglob("*.cs")))
    if not files:
        parser.error("No C# files found")
    for path in files:
        code = path.read_text(encoding="utf-8-sig")
        line, offset = 1, 0
        for match in TOKEN.finditer(code):
            line += code.count("\n", offset, match.start())
            offset = match.start()
            if match.lastgroup == "skip":
                continue
            prefix = code[code.rfind("\n", 0, offset) + 1:offset]
            if not args.include_declarations and re.search(r"\b(?:const|readonly)\b", prefix):
                continue
            value = match.group()
            if match.lastgroup == "number" and value in {"0", "1", "0f", "1f"}:
                continue
            if match.lastgroup == "string":
                # Keep text, SQL, credentials and interpolations out of reports.
                value = "<binding?>" if API.search(prefix) else "<string>"
            print(f"{path}:{line} {match.lastgroup} {value}")


if __name__ == "__main__":
    main()
