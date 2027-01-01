import json
import html
import argparse
from pathlib import Path
from openpyxl import load_workbook


def convert_spat_excel(input_file, output_file):

    workbook = load_workbook(input_file, data_only=True)
    sheet = workbook.active

    # Find the header row.
    header_row = None
    column_map = {}

    required_columns = [
        "Channel name",
        "Position X",
        "Position Y",
        "Position Z",
        "Yaw",
        "Pitch"
    ]

    for row_index, row in enumerate(
        sheet.iter_rows(values_only=True), start=1
    ):
        values = [str(value).strip() if value is not None else "" for value in row]

        if all(column in values for column in required_columns):
            header_row = row_index

            for column in required_columns:
                column_map[column] = values.index(column) + 1

            break

    if header_row is None:
        raise ValueError("Could not find the required SPAT Excel columns.")

    speakers = []

    # Read speaker data below the header.
    for row_index in range(header_row + 1, sheet.max_row + 1):

        name = sheet.cell(
            row=row_index,
            column=column_map["Channel name"]
        ).value

        if name is None or str(name).strip() == "":
            continue

        name = html.unescape(str(name).strip())

        try:
            x = float(sheet.cell(row_index, column_map["Position X"]).value)
            y = float(sheet.cell(row_index, column_map["Position Y"]).value)
            z = float(sheet.cell(row_index, column_map["Position Z"]).value)
            yaw = float(sheet.cell(row_index, column_map["Yaw"]).value)
            pitch = float(sheet.cell(row_index, column_map["Pitch"]).value)

        except (TypeError, ValueError):
            raise ValueError(
                f"Invalid or missing numeric data for speaker: {name}"
            )

        speaker_id = len(speakers) + 1

        speakers.append({
            "id": speaker_id,
            "channel": speaker_id,
            "name": name,
            "position": {
                "x": x,
                "y": y,
                "z": z
            },
            "yaw": yaw,
            "pitch": pitch
        })

    if not speakers:
        raise ValueError("No speaker entries were found in the Excel file.")

    configuration = {
        "roomName": "TUHH_Thesis_Room",
        "coordinateSystem": "SPAT",
        "coordinateUnit": "metres",
        "speakers": speakers
    }

    output_file.parent.mkdir(parents=True, exist_ok=True)

    with open(output_file, "w", encoding="utf-8") as file:
        json.dump(configuration, file, indent=4, ensure_ascii=False)

    print(f"\nSuccessfully converted {len(speakers)} speakers.")
    print(f"Output: {output_file}")

    for speaker in speakers:
        print(
            f"SPK {speaker['id']:02d}: {speaker['name']} "
            f"| Position: {speaker['position']} "
            f"| Yaw: {speaker['yaw']} "
            f"| Pitch: {speaker['pitch']}"
        )


if __name__ == "__main__":

    project_root = Path(__file__).resolve().parent.parent

    parser = argparse.ArgumentParser(
        description="Convert a SPAT speaker Excel export into Unity JSON."
    )

    parser.add_argument(
        "--input",
        default=project_root / "Assets" / "Config" / "T_TSp1.xlsx",
        type=Path
    )

    parser.add_argument(
        "--output",
        default=project_root / "Assets" / "Config" / "room_config.json",
        type=Path
    )

    args = parser.parse_args()

    convert_spat_excel(args.input, args.output)