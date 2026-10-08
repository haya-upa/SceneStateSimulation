import argparse
import json
import sqlite3
import subprocess
import sys
from pathlib import Path


SCRIPT_DIR = Path(__file__).resolve().parent


def run_script(script_name, arguments):
    script_path = SCRIPT_DIR / script_name

    if not script_path.exists():
        raise FileNotFoundError(f"スクリプトがありません: {script_path}")

    command = [
        sys.executable,
        str(script_path),
        *arguments,
    ]

    print()
    print("実行:", script_name)

    subprocess.run(
        command,
        check=True,
    )


def get_room_group_id(
    connection,
    experiment_name,
    room_name,
):
    cursor = connection.cursor()

    cursor.execute(
        """
        SELECT rg.room_group_id
        FROM room_groups AS rg
        INNER JOIN experiments AS e
            ON e.experiment_id = rg.experiment_id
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
        return None

    return row[0]


def find_same_evaluation(
    connection,
    room_group_id,
    run_info,
):
    cursor = connection.cursor()

    cursor.execute(
        """
        SELECT evaluation_run_id
        FROM evaluation_runs
        WHERE room_group_id = ?
          AND evaluator_name = ?
          AND json_glob = ?
          AND oob_threshold = ?
          AND round_decimals = ?
          AND pixels_per_meter = ?
          AND max_raster_side = ?
          AND include_lamps = ?
        ORDER BY evaluation_run_id DESC
        LIMIT 1
        """,
        (
            room_group_id,
            run_info["evaluator_name"],
            run_info["json_glob"],
            run_info["oob_threshold"],
            run_info["round_decimals"],
            run_info["pixels_per_meter"],
            run_info["max_raster_side"],
            int(run_info["include_lamps"]),
        ),
    )

    row = cursor.fetchone()

    return row[0] if row else None


def print_summary(
    connection,
    room_group_id,
):
    cursor = connection.cursor()

    cursor.execute(
        """
        SELECT COUNT(*)
        FROM layouts
        WHERE room_group_id = ?
        """,
        (room_group_id,),
    )

    layout_count = cursor.fetchone()[0]

    cursor.execute(
        """
        SELECT MAX(evaluation_run_id)
        FROM evaluation_runs
        WHERE room_group_id = ?
        """,
        (room_group_id,),
    )

    latest_run = cursor.fetchone()[0]

    pair_count = 0
    object_count = 0

    if latest_run is not None:
        cursor.execute(
            """
            SELECT COUNT(*)
            FROM pair_evaluations
            WHERE evaluation_run_id = ?
            """,
            (latest_run,),
        )

        pair_count = cursor.fetchone()[0]

        cursor.execute(
            """
            SELECT COUNT(*)
            FROM object_evaluations
            WHERE evaluation_run_id = ?
            """,
            (latest_run,),
        )

        object_count = cursor.fetchone()[0]

    print()
    print("===== 登録結果 =====")
    print("Layouts          :", layout_count)
    print("Latest Eval Run  :", latest_run)
    print("Object Eval      :", object_count)
    print("Pair Eval        :", pair_count)


def main():
    parser = argparse.ArgumentParser()

    parser.add_argument(
        "--db",
        required=True,
        type=Path,
    )

    parser.add_argument(
        "--experiment-root",
        required=True,
        type=Path,
    )

    parser.add_argument(
        "--json-folder",
        required=True,
        type=Path,
    )

    parser.add_argument(
        "--db-export-dir",
        required=True,
        type=Path,
    )

    parser.add_argument(
        "--room-name",
        required=True,
    )

    parser.add_argument(
        "--force-evaluation",
        action="store_true",
    )

    args = parser.parse_args()

    db_path = args.db.resolve()
    experiment_root = args.experiment_root.resolve()
    json_folder = args.json_folder.resolve()
    export_dir = args.db_export_dir.resolve()

    experiment_name = experiment_root.name

    run_info_path = (
        export_dir
        / "evaluation_run.json"
    )

    if not experiment_root.is_dir():
        raise NotADirectoryError(experiment_root)

    if not json_folder.is_dir():
        raise NotADirectoryError(json_folder)

    if not export_dir.is_dir():
        raise NotADirectoryError(export_dir)

    if not run_info_path.exists():
        raise FileNotFoundError(run_info_path)

    # 評価用テーブルを用意
    run_script(
        "add_evaluation_schema.py",
        [],
    )

    # LayoutをDBへ登録
    run_script(
        "layout_db.py",
        [
            "--db",
            str(db_path),

            "--experiment-root",
            str(experiment_root),

            "--json-folder",
            str(json_folder),

            "--room-name",
            args.room_name,
        ],
    )

    with run_info_path.open(
        "r",
        encoding="utf-8",
    ) as file:
        run_info = json.load(file)

    connection = sqlite3.connect(db_path)

    room_group_id = get_room_group_id(
        connection,
        experiment_name,
        args.room_name,
    )

    if room_group_id is None:
        connection.close()

        raise RuntimeError(
            "Room Groupの登録に失敗しています。"
        )

    same_run = find_same_evaluation(
        connection,
        room_group_id,
        run_info,
    )

    connection.close()

    # 同じ評価条件がすでに登録済み
    if (
        same_run is not None
        and not args.force_evaluation
    ):
        print()
        print(
            "同じ評価条件のEvaluation Runが"
            "すでに存在します。"
        )
        print(
            "Evaluation Run ID:",
            same_run,
        )
        print(
            "評価結果の再登録をスキップします。"
        )

    else:
        run_script(
            "import_evaluation.py",
            [
                "--db",
                str(db_path),

                "--db-export-dir",
                str(export_dir),

                "--experiment-name",
                experiment_name,

                "--room-name",
                args.room_name,
            ],
        )

    connection = sqlite3.connect(db_path)

    print_summary(
        connection,
        room_group_id,
    )

    connection.close()


if __name__ == "__main__":
    main()