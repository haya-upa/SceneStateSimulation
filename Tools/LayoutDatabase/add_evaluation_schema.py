import sqlite3
from pathlib import Path


BASE_DIR = Path(__file__).resolve().parents[2]

DB_PATH = (
    BASE_DIR
    / "Database"
    / "layout_catalog.sqlite"
)


def main():
    connection = sqlite3.connect(DB_PATH)

    connection.execute(
        "PRAGMA foreign_keys = ON"
    )

    cursor = connection.cursor()


    # =========================================================
    # 1. 評価実行単位
    # =========================================================
    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS evaluation_runs (
            evaluation_run_id INTEGER PRIMARY KEY,

            room_group_id INTEGER NOT NULL,

            evaluator_name TEXT NOT NULL,

            json_glob TEXT NOT NULL,

            oob_threshold REAL NOT NULL,

            round_decimals INTEGER NOT NULL,

            pixels_per_meter REAL NOT NULL,

            max_raster_side INTEGER NOT NULL,

            include_lamps INTEGER NOT NULL
                CHECK (
                    include_lamps IN (0, 1)
                ),

            created_at TEXT NOT NULL
                DEFAULT CURRENT_TIMESTAMP,

            FOREIGN KEY (
                room_group_id
            )
            REFERENCES room_groups(
                room_group_id
            )
            ON DELETE CASCADE
        )
        """
    )


    # =========================================================
    # 2. レイアウト単位評価
    # =========================================================
    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS layout_evaluations (
            evaluation_run_id INTEGER NOT NULL,

            layout_id INTEGER NOT NULL,

            arch_geometry_hash TEXT,

            same_architecture_as_reference INTEGER,

            furniture_hash TEXT,

            floor_count INTEGER,

            floor_area_m2 REAL,

            floor_bounds_width_m REAL,

            floor_bounds_height_m REAL,

            floor_element_count INTEGER,

            wall_element_count INTEGER,

            door_hole_count INTEGER,

            window_hole_count INTEGER,

            invalid_wall_count INTEGER,

            invalid_hole_count INTEGER,

            floor_wall_boundary_match INTEGER,

            architecture_internal_consistent INTEGER,

            evaluated_furniture_count INTEGER,

            oob_failed_object_count INTEGER,

            scene_oob_area_ratio REAL,

            max_object_oob_ratio REAL,

            scene_oob_pass INTEGER,

            footprint_sum_area_m2 REAL,

            furniture_union_area_m2 REAL,

            furniture_inside_floor_area_m2 REAL,

            furniture_outside_floor_area_m2 REAL,

            furniture_overlap_area_m2 REAL,

            occupancy_ratio REAL,

            PRIMARY KEY (
                evaluation_run_id,
                layout_id
            ),

            FOREIGN KEY (
                evaluation_run_id
            )
            REFERENCES evaluation_runs(
                evaluation_run_id
            )
            ON DELETE CASCADE,

            FOREIGN KEY (
                layout_id
            )
            REFERENCES layouts(
                layout_id
            )
            ON DELETE CASCADE
        )
        """
    )


    # =========================================================
    # 3. 家具単位評価
    # =========================================================
    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS object_evaluations (
            evaluation_run_id INTEGER NOT NULL,

            layout_id INTEGER NOT NULL,

            object_index INTEGER NOT NULL,

            object_id TEXT,

            class_label TEXT,

            model_id TEXT,

            footprint_source TEXT,

            footprint_area_m2 REAL,

            oob_area_m2 REAL,

            oob_ratio REAL,

            oob_pass INTEGER,

            effective_pixels_per_meter REAL,

            PRIMARY KEY (
                evaluation_run_id,
                layout_id,
                object_index
            ),

            FOREIGN KEY (
                evaluation_run_id
            )
            REFERENCES evaluation_runs(
                evaluation_run_id
            )
            ON DELETE CASCADE,

            FOREIGN KEY (
                layout_id
            )
            REFERENCES layouts(
                layout_id
            )
            ON DELETE CASCADE
        )
        """
    )


    # =========================================================
    # 4. レイアウトペア評価
    # =========================================================
    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS pair_evaluations (
            evaluation_run_id INTEGER NOT NULL,

            layout_a_id INTEGER NOT NULL,

            layout_b_id INTEGER NOT NULL,

            objects_a INTEGER NOT NULL,

            objects_b INTEGER NOT NULL,

            matched_objects INTEGER NOT NULL,

            composition_iou REAL,

            position_mean_m REAL,

            size_area_diff_mean REAL,

            orientation_diff_mean_deg REAL,

            footprint_iou_mean REAL,

            layout_footprint_similarity REAL NOT NULL,

            PRIMARY KEY (
                evaluation_run_id,
                layout_a_id,
                layout_b_id
            ),

            FOREIGN KEY (
                evaluation_run_id
            )
            REFERENCES evaluation_runs(
                evaluation_run_id
            )
            ON DELETE CASCADE,

            FOREIGN KEY (
                layout_a_id
            )
            REFERENCES layouts(
                layout_id
            )
            ON DELETE CASCADE,

            FOREIGN KEY (
                layout_b_id
            )
            REFERENCES layouts(
                layout_id
            )
            ON DELETE CASCADE,

            CHECK (
                layout_a_id < layout_b_id
            )
        )
        """
    )


    # =========================================================
    # 検索用Index
    # =========================================================
    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_layout_eval_layout
        ON layout_evaluations(
            layout_id
        )
        """
    )

    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_pair_eval_a
        ON pair_evaluations(
            layout_a_id
        )
        """
    )

    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_pair_eval_b
        ON pair_evaluations(
            layout_b_id
        )
        """
    )

    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_pair_eval_similarity
        ON pair_evaluations(
            layout_footprint_similarity
        )
        """
    )


    connection.commit()


    # =========================================================
    # 作成確認
    # =========================================================
    expected_tables = [
        "evaluation_runs",
        "layout_evaluations",
        "object_evaluations",
        "pair_evaluations",
    ]

    print("Database:")
    print(DB_PATH)
    print()

    print("Evaluation tables:")

    for table_name in expected_tables:
        cursor.execute(
            """
            SELECT name
            FROM sqlite_master
            WHERE type = 'table'
              AND name = ?
            """,
            (table_name,)
        )

        exists = cursor.fetchone() is not None

        print(
            table_name,
            ":",
            "OK" if exists else "MISSING"
        )


    connection.close()


if __name__ == "__main__":
    main()