"""Estimate GPU texture payload with integer mip dimensions and block rounding."""
import argparse
import json

FORMATS = {"r8": (1, 1, 1), "rg8": (1, 1, 2), "rgba32": (1, 1, 4),
           "rgba-half": (1, 1, 8), "etc2-rgba8": (4, 4, 16)}
FORMATS.update({f"astc-{size}x{size}": (size, size, 16) for size in (4, 5, 6, 8, 10, 12)})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("format", choices=FORMATS)
    parser.add_argument("width", type=int)
    parser.add_argument("height", type=int)
    kind = parser.add_mutually_exclusive_group()
    kind.add_argument("--depth", type=int, default=1, help="3D volume, depth halves with mips")
    kind.add_argument("--layers", type=int, default=1, help="2D array, fixed number of slices")
    parser.add_argument("--mips", action="store_true", help="Full chain down to 1x1[x1]")
    args = parser.parse_args()
    x, y, z = args.width, args.height, args.depth
    if min(x, y, z, args.layers) < 1:
        parser.error("All dimensions must be positive integers")
    bw, bh, size = FORMATS[args.format]
    if z > 1 and bw != 1:
        parser.error("Block formats here model 2D only. Use a confirmed raw volume format.")
    levels = []
    while True:
        payload = ((x + bw - 1) // bw) * ((y + bh - 1) // bh) * z * args.layers * size
        levels.append(payload)
        if not args.mips or x == y == z == 1:
            break
        x, y, z = max(1, x // 2), max(1, y // 2), max(1, z // 2)
    print(json.dumps({"format": args.format, "bytes_per_level": levels,
                      "bytes": sum(levels), "MiB": round(sum(levels) / 1048576, 5)}, indent=2))


if __name__ == "__main__":
    main()
