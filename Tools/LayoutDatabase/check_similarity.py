import sqlite3
from pathlib import Path


BASE_DIR = Path(__file__).resolve().parents[2]

DB_PATH = (
    BASE_DIR
    / "Database"
    / "layout_catalog.sqlite"
)

TARGET_SAMPLE = 23


connection = sqlite3.connect(DB_PATH)
cursor = connection.cursor()


# ---------------------------------------------------------
# 対象Layoutを取得
# ---------------------------------------------------------
cursor.execute(
    """
    SELECT
        layout_id,
        file_name
    FROM layouts
    WHERE sample_index = ?
    """,
    (TARGET_SAMPLE,),
)

target = cursor.fetchone()

if target is None:
    raise RuntimeError(
        f"sample_index={TARGET_SAMPLE} がありません"
    )

target_layout_id = target[0]
target_file_name = target[1]


# ---------------------------------------------------------
# 最新の評価Runを取得
# ---------------------------------------------------------
cursor.execute(
    """
    SELECT MAX(evaluation_run_id)
    FROM evaluation_runs
    """
)

evaluation_run_id = cursor.fetchone()[0]

if evaluation_run_id is None:
    raise RuntimeError(
        "evaluation_runがありません"
    )


# ---------------------------------------------------------
# 対象Layoutとの類似度を取得
#
# pair_evaluationsでは、
# 対象がA側の場合とB側の場合の両方があるため、
# CASEで相手側Layoutを取り出す。
# ---------------------------------------------------------
cursor.execute(
    """
    SELECT
        CASE
            WHEN p.layout_a_id = ?
                THEN lb.sample_index
            ELSE
                la.sample_index
        END AS other_sample_index,

        CASE
            WHEN p.layout_a_id = ?
                THEN lb.file_name
            ELSE
                la.file_name
        END AS other_file_name,

        p.layout_footprint_similarity

    FROM pair_evaluations AS p

    INNER JOIN layouts AS la
        ON la.layout_id = p.layout_a_id

    INNER JOIN layouts AS lb
        ON lb.layout_id = p.layout_b_id

    WHERE p.evaluation_run_id = ?
      AND (
            p.layout_a_id = ?
         OR p.layout_b_id = ?
      )

    ORDER BY
        p.layout_footprint_similarity DESC
    """,
    (
        target_layout_id,
        target_layout_id,
        evaluation_run_id,
        target_layout_id,
        target_layout_id,
    ),
)

rows = cursor.fetchall()


print(
    "Target:",
    TARGET_SAMPLE,
    target_file_name,
)

print(
    "Evaluation run:",
    evaluation_run_id,
)

print(
    "Similar layouts:",
    len(rows),
)

print()

print("Top 10:")

for (
    sample_index,
    file_name,
    similarity,
) in rows[:10]:
    print(
        f"sample={sample_index:02d}  "
        f"similarity={similarity:.6f}  "
        f"{file_name}"
    )


connection.close()