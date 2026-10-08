import argparse                         # コマンドライン引数
import re                               # sample番号抽出
import sqlite3                          # SQLite操作
from pathlib import Path                # パス操作


SAMPLE_PATTERN = re.compile(
     r"sample_unified-(\d+)_scenestate\.json$"
)                                      # sample番号の規則


def create_database(db_path):
    db_path.parent.mkdir(
        parents=True,
        exist_ok=True
    )                                   # DBフォルダ作成

    connection = sqlite3.connect(
        db_path
    )                                   # SQLiteへ接続

    connection.execute(
        "PRAGMA foreign_keys = ON"
    )                                   # 外部キーを有効化

    cursor = connection.cursor()        # SQL実行用Cursor

    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS experiments (
            experiment_id INTEGER PRIMARY KEY,
            experiment_name TEXT NOT NULL UNIQUE,
            root_path TEXT NOT NULL,
            created_at TEXT DEFAULT CURRENT_TIMESTAMP
        )
        """
    )                                   # 実験テーブル作成

    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS room_groups (
            room_group_id INTEGER PRIMARY KEY,
            experiment_id INTEGER NOT NULL,
            room_name TEXT NOT NULL,
            relative_folder TEXT NOT NULL,
            created_at TEXT DEFAULT CURRENT_TIMESTAMP,

            FOREIGN KEY (experiment_id)
                REFERENCES experiments(experiment_id)
                ON DELETE CASCADE,

            UNIQUE (
                experiment_id,
                room_name
            )
        )
        """
    )                                   # 部屋形状テーブル作成

    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS layouts (
            layout_id INTEGER PRIMARY KEY,
            room_group_id INTEGER NOT NULL,
            sample_index INTEGER NOT NULL,
            file_name TEXT NOT NULL,
            relative_path TEXT NOT NULL,

            FOREIGN KEY (room_group_id)
                REFERENCES room_groups(room_group_id)
                ON DELETE CASCADE,

            UNIQUE (
                room_group_id,
                sample_index
            ),

            UNIQUE (
                room_group_id,
                file_name
            )
        )
        """
    )                                   # レイアウトテーブル作成

    cursor.execute(
        """
        CREATE TABLE IF NOT EXISTS similarities (
            similarity_id INTEGER PRIMARY KEY,
            layout_a_id INTEGER NOT NULL,
            layout_b_id INTEGER NOT NULL,
            similarity REAL NOT NULL,
            metric_name TEXT NOT NULL DEFAULT 'default',

            FOREIGN KEY (layout_a_id)
                REFERENCES layouts(layout_id)
                ON DELETE CASCADE,

            FOREIGN KEY (layout_b_id)
                REFERENCES layouts(layout_id)
                ON DELETE CASCADE,

            CHECK (
                layout_a_id < layout_b_id
            ),

            UNIQUE (
                layout_a_id,
                layout_b_id,
                metric_name
            )
        )
        """
    )                                   # 類似度テーブル作成

    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_layout_room
        ON layouts(room_group_id)
        """
    )                                   # Layout検索高速化

    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_similarity_a
        ON similarities(layout_a_id)
        """
    )                                   # 類似度検索高速化

    cursor.execute(
        """
        CREATE INDEX IF NOT EXISTS
        idx_similarity_b
        ON similarities(layout_b_id)
        """
    )                                   # 逆方向検索高速化

    connection.commit()                 # DBへ確定

    return connection                   # 接続を返す


def register_experiment(
    connection,
    experiment_name,
    root_path
):
    cursor = connection.cursor()        # Cursor取得

    cursor.execute(
        """
        INSERT INTO experiments (
            experiment_name,
            root_path
        )
        VALUES (?, ?)

        ON CONFLICT(experiment_name)
        DO UPDATE SET
            root_path = excluded.root_path
        """,
        (
            experiment_name,
            str(root_path)
        )
    )                                   # 実験登録・更新

    connection.commit()                 # DBへ確定

    cursor.execute(
        """
        SELECT experiment_id
        FROM experiments
        WHERE experiment_name = ?
        """,
        (experiment_name,)
    )                                   # 登録ID取得

    return cursor.fetchone()[0]         # experiment_idを返す


def register_room_group(
    connection,
    experiment_id,
    room_name,
    relative_folder
):
    cursor = connection.cursor()        # Cursor取得

    cursor.execute(
        """
        INSERT INTO room_groups (
            experiment_id,
            room_name,
            relative_folder
        )
        VALUES (?, ?, ?)

        ON CONFLICT(
            experiment_id,
            room_name
        )
        DO UPDATE SET
            relative_folder =
                excluded.relative_folder
        """,
        (
            experiment_id,
            room_name,
            relative_folder
        )
    )                                   # 部屋形状を登録・更新

    connection.commit()                 # DBへ確定

    cursor.execute(
        """
        SELECT room_group_id
        FROM room_groups
        WHERE experiment_id = ?
          AND room_name = ?
        """,
        (
            experiment_id,
            room_name
        )
    )                                   # room_group_id取得

    return cursor.fetchone()[0]         # IDを返す


def register_layouts(
    connection,
    room_group_id,
    experiment_root,
    json_folder
):
    json_files = sorted(
        json_folder.glob("*.json")
    )                                   # JSON一覧取得

    registered_count = 0                # 登録数

    cursor = connection.cursor()        # Cursor取得

    for json_path in json_files:
        match = SAMPLE_PATTERN.match(
            json_path.name
        )                               # ファイル名規則確認

        if match is None:
            print(
                "[SKIP]",
                json_path.name
            )                           # 規則外JSONは除外
            continue

        sample_index = int(
            match.group(1)
        )                               # sample番号取得

        relative_path = json_path.relative_to(
            experiment_root
        )                               # 実験Rootからの相対パス

        cursor.execute(
            """
            INSERT INTO layouts (
                room_group_id,
                sample_index,
                file_name,
                relative_path
            )
            VALUES (?, ?, ?, ?)

            ON CONFLICT(
                room_group_id,
                sample_index
            )
            DO UPDATE SET
                file_name =
                    excluded.file_name,
                relative_path =
                    excluded.relative_path
            """,
            (
                room_group_id,
                sample_index,
                json_path.name,
                relative_path.as_posix()
            )
        )                               # Layout登録・更新

        registered_count += 1           # 登録数+1

    connection.commit()                 # DBへ確定

    return registered_count             # 登録件数を返す


def main():
    parser = argparse.ArgumentParser()  # 引数Parser作成

    parser.add_argument(
        "--db",
        required=True,
        type=Path
    )                                   # DB保存場所

    parser.add_argument(
        "--room-name",
        required=True,
        type=str
    )                                   # 部屋形状グループ名

    parser.add_argument(
        "--experiment-root",
        required=True,
        type=Path
    )                                   # 実験Root

    parser.add_argument(
        "--json-folder",
        required=True,
        type=Path
    )                                   # JSON保存フォルダ

    args = parser.parse_args()          # 引数取得

    experiment_root = (
        args.experiment_root.resolve()
    )                                   # 絶対パス化

    json_folder = (
        args.json_folder.resolve()
    )                                   # 絶対パス化

    if not experiment_root.exists():
        raise FileNotFoundError(
            experiment_root
        )                               # 実験Root確認

    if not json_folder.exists():
        raise FileNotFoundError(
            json_folder
        )                               # JSONフォルダ確認

    experiment_name = (
        experiment_root.name
    )                                   # 実験名取得

    room_name = (
        args.room_name
    )                                         # 部屋グループ名取得

    relative_folder = (
        json_folder
        .relative_to(experiment_root)
        .as_posix()
    )                                   # 相対フォルダ取得

    connection = create_database(
        args.db.resolve()
    )                                   # DB作成

    experiment_id = register_experiment(
        connection,
        experiment_name,
        experiment_root
    )                                   # 実験登録

    room_group_id = register_room_group(
        connection,
        experiment_id,
        room_name,
        relative_folder
    )                                   # 部屋グループ登録

    count = register_layouts(
        connection,
        room_group_id,
        experiment_root,
        json_folder
    )                                   # JSON一覧登録

    connection.close()                  # DB接続終了

    print(
        "Experiment :",
        experiment_name
    )

    print(
        "Room group :",
        room_name
    )

    print(
        "Layouts    :",
        count
    )

    print(
        "Database   :",
        args.db.resolve()
    )


if __name__ == "__main__":
    main()                              # main実行