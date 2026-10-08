import argparse
import csv
import json
import sqlite3
from pathlib import Path


def parse_bool(value):
    if value is None or value == "":
        return None

    if isinstance(value, bool):
        return int(value)

    text = str(value).strip().lower()

    if text in {"true", "1", "yes"}:
        return 1

    if text in {"false", "0", "no"}:
        return 0

    raise ValueError(
        f"boolに変換できません: {value}"
    )


def parse_int(value):
    if value is None or value == "":
        return None

    return int(value)


def parse_float(value):
    if value is None or value == "":
        return None

    return float(value)


def get_room_group_id(
    cursor,
    experiment_name,
    room_name,
):
    cursor.execute(
        """
        SELECT rg.room_group_id
        FROM room_groups AS rg

        INNER JOIN experiments AS e
            ON e.experiment_id =
               rg.experiment_id

        WHERE e.experiment_name = ?
          AND rg.room_name = ?
        """,
        (
            experiment_name,
            room_name,
        ),
    )

    row = cursor.fetchone()

    if row is None:
        raise RuntimeError(
            "room_groupが見つかりません。\n"
            f"Experiment: {experiment_name}\n"
            f"Room: {room_name}"
        )

    return row[0]


def get_layout_map(
    cursor,
    room_group_id,
):
    cursor.execute(
        """
        SELECT
            layout_id,
            file_name
        FROM layouts
        WHERE room_group_id = ?
        """,
        (room_group_id,),
    )

    return {
        file_name: layout_id
        for layout_id, file_name
        in cursor.fetchall()
    }


def require_layout_id(
    layout_map,
    file_name,
):
    if file_name not in layout_map:
        raise RuntimeError(
            "DBに対応するLayoutがありません: "
            + file_name
        )

    return layout_map[file_name]


def create_evaluation_run(
    cursor,
    room_group_id,
    run_info,
):
    cursor.execute(
        """
        INSERT INTO evaluation_runs (
            room_group_id,
            evaluator_name,
            json_glob,
            oob_threshold,
            round_decimals,
            pixels_per_meter,
            max_raster_side,
            include_lamps
        )
        VALUES (?, ?, ?, ?, ?, ?, ?, ?)
        """,
        (
            room_group_id,

            run_info[
                "evaluator_name"
            ],

            run_info[
                "json_glob"
            ],

            run_info[
                "oob_threshold"
            ],

            run_info[
                "round_decimals"
            ],

            run_info[
                "pixels_per_meter"
            ],

            run_info[
                "max_raster_side"
            ],

            int(
                run_info[
                    "include_lamps"
                ]
            ),
        ),
    )

    return cursor.lastrowid


def import_layout_evaluations(
    cursor,
    export_dir,
    evaluation_run_id,
    layout_map,
):
    path = (
        export_dir
        / "layout_evaluations.csv"
    )

    count = 0

    with path.open(
        "r",
        encoding="utf-8-sig",
        newline="",
    ) as file:
        reader = csv.DictReader(file)

        for row in reader:
            layout_id = require_layout_id(
                layout_map,
                row["file"],
            )

            cursor.execute(
                """
                INSERT INTO layout_evaluations (
                    evaluation_run_id,
                    layout_id,
                    arch_geometry_hash,
                    same_architecture_as_reference,
                    furniture_hash,
                    floor_count,
                    floor_area_m2,
                    floor_bounds_width_m,
                    floor_bounds_height_m,
                    floor_element_count,
                    wall_element_count,
                    door_hole_count,
                    window_hole_count,
                    invalid_wall_count,
                    invalid_hole_count,
                    floor_wall_boundary_match,
                    architecture_internal_consistent,
                    evaluated_furniture_count,
                    oob_failed_object_count,
                    scene_oob_area_ratio,
                    max_object_oob_ratio,
                    scene_oob_pass,
                    footprint_sum_area_m2,
                    furniture_union_area_m2,
                    furniture_inside_floor_area_m2,
                    furniture_outside_floor_area_m2,
                    furniture_overlap_area_m2,
                    occupancy_ratio
                )
                VALUES (
                    ?, ?, ?, ?, ?, ?, ?, ?, ?, ?,
                    ?, ?, ?, ?, ?, ?, ?, ?, ?, ?,
                    ?, ?, ?, ?, ?, ?, ?, ?
                )
                """,
                (
                    evaluation_run_id,
                    layout_id,

                    row[
                        "arch_geometry_hash"
                    ],

                    parse_bool(
                        row[
                            "same_architecture_as_reference"
                        ]
                    ),

                    row[
                        "furniture_hash"
                    ],

                    parse_int(
                        row["floor_count"]
                    ),

                    parse_float(
                        row["floor_area_m2"]
                    ),

                    parse_float(
                        row[
                            "floor_bounds_width_m"
                        ]
                    ),

                    parse_float(
                        row[
                            "floor_bounds_height_m"
                        ]
                    ),

                    parse_int(
                        row[
                            "floor_element_count"
                        ]
                    ),

                    parse_int(
                        row[
                            "wall_element_count"
                        ]
                    ),

                    parse_int(
                        row[
                            "door_hole_count"
                        ]
                    ),

                    parse_int(
                        row[
                            "window_hole_count"
                        ]
                    ),

                    parse_int(
                        row[
                            "invalid_wall_count"
                        ]
                    ),

                    parse_int(
                        row[
                            "invalid_hole_count"
                        ]
                    ),

                    parse_bool(
                        row[
                            "floor_wall_boundary_match"
                        ]
                    ),

                    parse_bool(
                        row[
                            "architecture_internal_consistent"
                        ]
                    ),

                    parse_int(
                        row[
                            "evaluated_furniture_count"
                        ]
                    ),

                    parse_int(
                        row[
                            "oob_failed_object_count"
                        ]
                    ),

                    parse_float(
                        row[
                            "scene_oob_area_ratio"
                        ]
                    ),

                    parse_float(
                        row[
                            "max_object_oob_ratio"
                        ]
                    ),

                    parse_bool(
                        row[
                            "scene_oob_pass"
                        ]
                    ),

                    parse_float(
                        row[
                            "footprint_sum_area_m2"
                        ]
                    ),

                    parse_float(
                        row[
                            "furniture_union_area_m2"
                        ]
                    ),

                    parse_float(
                        row[
                            "furniture_inside_floor_area_m2"
                        ]
                    ),

                    parse_float(
                        row[
                            "furniture_outside_floor_area_m2"
                        ]
                    ),

                    parse_float(
                        row[
                            "furniture_overlap_area_m2"
                        ]
                    ),

                    parse_float(
                        row[
                            "occupancy_ratio"
                        ]
                    ),
                ),
            )

            count += 1

    return count


def import_object_evaluations(
    cursor,
    export_dir,
    evaluation_run_id,
    layout_map,
):
    path = (
        export_dir
        / "object_evaluations.csv"
    )

    count = 0

    with path.open(
        "r",
        encoding="utf-8-sig",
        newline="",
    ) as file:
        reader = csv.DictReader(file)

        for row in reader:
            layout_id = require_layout_id(
                layout_map,
                row["file"],
            )

            cursor.execute(
                """
                INSERT INTO object_evaluations (
                    evaluation_run_id,
                    layout_id,
                    object_index,
                    object_id,
                    class_label,
                    model_id,
                    footprint_source,
                    footprint_area_m2,
                    oob_area_m2,
                    oob_ratio,
                    oob_pass,
                    effective_pixels_per_meter
                )
                VALUES (
                    ?, ?, ?, ?, ?, ?,
                    ?, ?, ?, ?, ?, ?
                )
                """,
                (
                    evaluation_run_id,
                    layout_id,

                    parse_int(
                        row["object_index"]
                    ),

                    row["object_id"],
                    row["class_label"],
                    row["model_id"],
                    row["footprint_source"],

                    parse_float(
                        row[
                            "footprint_area_m2"
                        ]
                    ),

                    parse_float(
                        row["oob_area_m2"]
                    ),

                    parse_float(
                        row["oob_ratio"]
                    ),

                    parse_bool(
                        row["oob_pass"]
                    ),

                    parse_float(
                        row[
                            "effective_pixels_per_meter"
                        ]
                    ),
                ),
            )

            count += 1

    return count


def import_pair_evaluations(
    cursor,
    export_dir,
    evaluation_run_id,
    layout_map,
):
    path = (
        export_dir
        / "pair_evaluations.csv"
    )

    count = 0

    with path.open(
        "r",
        encoding="utf-8-sig",
        newline="",
    ) as file:
        reader = csv.DictReader(file)

        for row in reader:
            layout_a_id = require_layout_id(
                layout_map,
                row["scene_a"],
            )

            layout_b_id = require_layout_id(
                layout_map,
                row["scene_b"],
            )

            objects_a = parse_int(
                row["objects_a"]
            )

            objects_b = parse_int(
                row["objects_b"]
            )

            # DB制約
            # layout_a_id < layout_b_id
            # を必ず満たす。
            if layout_a_id > layout_b_id:
                layout_a_id, layout_b_id = (
                    layout_b_id,
                    layout_a_id,
                )

                objects_a, objects_b = (
                    objects_b,
                    objects_a,
                )

            cursor.execute(
                """
                INSERT INTO pair_evaluations (
                    evaluation_run_id,
                    layout_a_id,
                    layout_b_id,
                    objects_a,
                    objects_b,
                    matched_objects,
                    composition_iou,
                    position_mean_m,
                    size_area_diff_mean,
                    orientation_diff_mean_deg,
                    footprint_iou_mean,
                    layout_footprint_similarity
                )
                VALUES (
                    ?, ?, ?, ?, ?, ?,
                    ?, ?, ?, ?, ?, ?
                )
                """,
                (
                    evaluation_run_id,
                    layout_a_id,
                    layout_b_id,
                    objects_a,
                    objects_b,

                    parse_int(
                        row[
                            "matched_objects"
                        ]
                    ),

                    parse_float(
                        row[
                            "composition_iou"
                        ]
                    ),

                    parse_float(
                        row[
                            "position_mean_m"
                        ]
                    ),

                    parse_float(
                        row[
                            "size_area_diff_mean"
                        ]
                    ),

                    parse_float(
                        row[
                            "orientation_diff_mean_deg"
                        ]
                    ),

                    parse_float(
                        row[
                            "footprint_iou_mean"
                        ]
                    ),

                    parse_float(
                        row[
                            "layout_footprint_similarity"
                        ]
                    ),
                ),
            )

            count += 1

    return count


def main():
    parser = argparse.ArgumentParser()

    parser.add_argument(
        "--db",
        required=True,
        type=Path,
    )

    parser.add_argument(
        "--db-export-dir",
        required=True,
        type=Path,
    )

    parser.add_argument(
        "--experiment-name",
        required=True,
    )

    parser.add_argument(
        "--room-name",
        required=True,
    )

    args = parser.parse_args()

    db_path = args.db.resolve()

    export_dir = (
        args.db_export_dir.resolve()
    )

    run_info_path = (
        export_dir
        / "evaluation_run.json"
    )

    required_files = [
        run_info_path,

        export_dir
        / "layout_evaluations.csv",

        export_dir
        / "object_evaluations.csv",

        export_dir
        / "pair_evaluations.csv",
    ]

    for path in required_files:
        if not path.exists():
            raise FileNotFoundError(
                path
            )

    with run_info_path.open(
        "r",
        encoding="utf-8",
    ) as file:
        run_info = json.load(file)

    connection = sqlite3.connect(
        db_path
    )

    connection.execute(
        "PRAGMA foreign_keys = ON"
    )

    cursor = connection.cursor()

    try:
        room_group_id = (
            get_room_group_id(
                cursor,
                args.experiment_name,
                args.room_name,
            )
        )

        layout_map = get_layout_map(
            cursor,
            room_group_id,
        )

        print(
            "DB layouts :",
            len(layout_map),
        )

        evaluation_run_id = (
            create_evaluation_run(
                cursor,
                room_group_id,
                run_info,
            )
        )

        layout_count = (
            import_layout_evaluations(
                cursor,
                export_dir,
                evaluation_run_id,
                layout_map,
            )
        )

        object_count = (
            import_object_evaluations(
                cursor,
                export_dir,
                evaluation_run_id,
                layout_map,
            )
        )

        pair_count = (
            import_pair_evaluations(
                cursor,
                export_dir,
                evaluation_run_id,
                layout_map,
            )
        )

        connection.commit()

    except Exception:
        connection.rollback()
        raise

    finally:
        connection.close()

    print()
    print(
        "Evaluation run ID :",
        evaluation_run_id,
    )

    print(
        "Layout evaluations:",
        layout_count,
    )

    print(
        "Object evaluations:",
        object_count,
    )

    print(
        "Pair evaluations  :",
        pair_count,
    )


if __name__ == "__main__":
    main()