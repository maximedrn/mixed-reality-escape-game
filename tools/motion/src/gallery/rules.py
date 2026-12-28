"""Consignes de jeu validées et repères de contrôle pour la galerie."""

from pathlib import Path
from tomllib import loads

from src.utils import animation as motion

WORKSHEET_ROWS: int = 33
HEADER_ROWS: int = 2
FIRST_ACTION: int = 3
DESCRIPTION_COLUMN: int = 5


def load_labels(
    file: Path, params: dict[str, float]
) -> dict[str, dict[str, str]]:
    """Read the display order and interpolate measurements in French."""
    labels = loads(file.read_text(encoding="utf-8"))
    fields = {"title", "target", "feet", "hands", "movement"}
    distance = params["lid_side"] * params["prefab_scale"] * 100
    for name, row in labels.items():
        if set(row) != fields or not all(
            isinstance(v, str) for v in row.values()
        ):
            raise ValueError(f"{file} — invalid caption for {name}")
        row["movement"] = row["movement"].format(
            distance=f"{distance:.1f}".replace(".", ","),
            phase=f"{params['release'] * 100:g}".replace(".", ","),
            cou=f"{params['neck_height']:.2f}".replace(".", ","),
        )
    return labels


if __name__ == "__main__":
    import json
    import sys
    from copy import copy

    from openpyxl import Workbook, load_workbook
    from openpyxl.styles import Alignment, Font, PatternFill

    review, gallery, direction = map(Path, sys.argv[1:])
    labels = load_labels(gallery, loads(direction.read_text(encoding="utf-8")))
    RULES = {
        name: (row["feet"], row["hands"], row["movement"])
        for name, row in labels.items()
    }
    path = review / "Contraintes-Monstre.xlsx"
    book = load_workbook(path) if path.exists() else Workbook()
    name = "Direction validée"
    notes = (
        {row[0].value: row[4].value for row in book[name].iter_rows(min_row=3)}
        if name in book.sheetnames
        else {}
    )
    index = "Repères vidéo"
    marks = (
        {
            row[0].value: row[4].value
            for row in book[index].iter_rows(min_row=3)
        }
        if index in book.sheetnames
        else {}
    )
    book = Workbook()
    sheet = book.active
    sheet.title = name
    sheet.sheet_view.showGridLines = False
    sheet.freeze_panes = "B3"
    sheet.merge_cells("A1:E1")
    sheet["A1"] = (
        "TOHANNIC    /    Direction du monstre      •      Appuis, "
        "transitions et interactions. Les directions sont celles du monstre."
    )
    sheet.append(
        [
            "Animation",
            "Appuis",
            "Bras et main",
            "Direction et interaction",
            "Correction à apporter",
        ]
    )
    for key, rule in RULES.items():
        sheet.append([key, *rule, notes.get(key)])
    for col, w in zip("ABCDE", (28, 27, 34, 61, 38), strict=True):
        sheet.column_dimensions[col].width = w
    for i, row in enumerate(sheet.rows, 1):
        sheet.row_dimensions[i].height = 37 if i < FIRST_ACTION else 61
        for cell in row:
            cell.alignment = Alignment(
                wrap_text=True, vertical="center", indent=1
            )
            cell.fill = PatternFill(
                "solid",
                fgColor=(
                    "15252D"
                    if i < FIRST_ACTION
                    else "FFEFCC"
                    if cell.column == DESCRIPTION_COLUMN
                    else ("E5EFF2" if i % 2 else "FAFAFC")
                ),
            )
            cell.font = Font(
                name="Calibri",
                size=12,
                bold=i < FIRST_ACTION or cell.column == 1,
                color="FFD997" if i < FIRST_ACTION else "172931",
            )
    sheet.auto_filter.ref = "A2:E" + str(sheet.max_row)
    book.active = 0
    catalogue = json.loads(
        (review / "galerie/catalogue.json").read_text(encoding="utf-8")
    )
    chapter = book.create_sheet(index)
    chapter.sheet_view.showGridLines = False
    chapter.freeze_panes = "B3"
    chapter.merge_cells("A1:E1")
    chapter["A1"] = (
        "TOHANNIC    /    Film complet     •     31 gestes uniques, "
        "de Blender à Unity"
    )
    chapter.append(
        [
            "Identifiant dans la galerie",
            "Début dans le film",
            "Durée",
            "Capture d'origine",
            "Remarque et numéro d'image",
        ]
    )
    for clip in catalogue["chapters"]:
        chapter.append(
            [
                clip["id"],
                clip["seconds"] / 86400,
                clip["frames"] / clip["fps"] / 86400,
                (
                    "Appuis de walk_1"
                    if clip.get("reference") == motion.GAIT_SOURCE
                    else clip.get(
                        "derived_action", clip.get("capture", "Modèle du jeu")
                    )
                ),
                marks.get(clip["id"]),
            ]
        )
    for column, width in zip("ABCDE", (42, 23, 21, 34, 57), strict=True):
        chapter.column_dimensions[column].width = width
    for i, row in enumerate(chapter.rows, 1):
        chapter.row_dimensions[i].height = 30
        for cell in row:
            src = sheet.cell(i if i <= HEADER_ROWS else 3 + i % 2, cell.column)
            cell.fill = copy(src.fill)
            cell.font = copy(src.font)
            cell.alignment = copy(src.alignment)
            if i > HEADER_ROWS and cell.column in (2, 3):
                cell.number_format = "[mm]:ss.00"
    chapter.auto_filter.ref = "A2:E" + str(chapter.max_row)
    book.save(path)
    result = load_workbook(path)
    assert result[name].max_row == len(RULES) + 2
    assert result[index].max_row == WORKSHEET_ROWS
