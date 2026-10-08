import sqlite3
from pathlib import Path


BASE_DIR = Path(__file__).resolve().parents[2]

DB_PATH = (
    BASE_DIR
    / "Database"
    / "layout_catalog.sqlite"
)


connection = sqlite3.connect(DB_PATH)
cursor = connection.cursor()


cursor.execute(
    "SELECT COUNT(*) FROM experiments"
)
experiment_count = cursor.fetchone()[0]


cursor.execute(
    "SELECT COUNT(*) FROM room_groups"
)
room_count = cursor.fetchone()[0]


cursor.execute(
    "SELECT COUNT(*) FROM layouts"
)
layout_count = cursor.fetchone()[0]


cursor.execute(
    """
    SELECT
        MIN(sample_index),
        MAX(sample_index)
    FROM layouts
    """
)
min_sample, max_sample = cursor.fetchone()


cursor.execute(
    """
    SELECT sample_index
    FROM layouts
    ORDER BY sample_index
    """
)

sample_indices = [
    row[0]
    for row in cursor.fetchall()
]


expected_indices = set(range(100))
actual_indices = set(sample_indices)

missing_indices = sorted(
    expected_indices - actual_indices
)


cursor.execute(
    """
    SELECT
        sample_index,
        file_name,
        relative_path
    FROM layouts
    ORDER BY sample_index
    LIMIT 5
    """
)

first_layouts = cursor.fetchall()


print("Database:")
print(DB_PATH)

print()

print("Experiments :", experiment_count)
print("Room groups :", room_count)
print("Layouts     :", layout_count)

print()

print("Sample min  :", min_sample)
print("Sample max  :", max_sample)
print("Missing     :", missing_indices)

print()

print("First 5 layouts:")

for row in first_layouts:
    print(row)


connection.close()