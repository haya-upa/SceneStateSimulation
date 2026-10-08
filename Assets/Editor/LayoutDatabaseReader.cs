using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

using Mono.Data.SqliteClient;

using UnityEditor;
using UnityEngine;


public sealed class RoomGroupRecord
{
    public int roomGroupId;
    public string roomName;
    public string experimentName;
    public string experimentRootPath;
}


public sealed class LayoutRecord
{
    public int layoutId;
    public int roomGroupId;
    public int sampleIndex;

    public string fileName;
    public string relativePath;
    public string absolutePath;
}


public sealed class LayoutSimilarityRecord
{
    public int layoutId;
    public int sampleIndex;

    public string fileName;
    public string absolutePath;

    public double similarity;
}


public static class LayoutDatabaseReader
{
    public static string GetDatabasePath()
    {
        string projectRoot =
            Path.GetDirectoryName(
                Application.dataPath
            );

        if (string.IsNullOrEmpty(projectRoot))
        {
            throw new InvalidOperationException(
                "UnityプロジェクトRootを取得できません。"
            );
        }

        return Path.Combine(
            projectRoot,
            "Database",
            "layout_catalog.sqlite"
        );
    }


    private static IDbConnection OpenConnection()
    {
        string databasePath =
            GetDatabasePath();

        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException(
                "SQLite DBが見つかりません。",
                databasePath
            );
        }

        string connectionString =
            "URI=file:" + databasePath;

        IDbConnection connection =
            new SqliteConnection(
                connectionString
            );

        connection.Open();

        return connection;
    }


    public static List<RoomGroupRecord>
        GetRoomGroups()
    {
        List<RoomGroupRecord> result =
            new List<RoomGroupRecord>();

        using (
            IDbConnection connection =
                OpenConnection()
        )
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                @"
                SELECT
                    rg.room_group_id,
                    rg.room_name,
                    e.experiment_name,
                    e.root_path
                FROM room_groups AS rg
                INNER JOIN experiments AS e
                    ON e.experiment_id =
                       rg.experiment_id
                ORDER BY
                    rg.room_group_id;
                ";

            using (
                IDataReader reader =
                    command.ExecuteReader()
            )
            {
                while (reader.Read())
                {
                    RoomGroupRecord record =
                        new RoomGroupRecord();

                    record.roomGroupId =
                        Convert.ToInt32(
                            reader["room_group_id"]
                        );

                    record.roomName =
                        Convert.ToString(
                            reader["room_name"]
                        );

                    record.experimentName =
                        Convert.ToString(
                            reader["experiment_name"]
                        );

                    record.experimentRootPath =
                        Convert.ToString(
                            reader["root_path"]
                        );

                    result.Add(record);
                }
            }
        }

        return result;
    }


    public static List<LayoutRecord>
        GetLayouts(
            int roomGroupId
        )
    {
        List<LayoutRecord> result =
            new List<LayoutRecord>();

        using (
            IDbConnection connection =
                OpenConnection()
        )
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                @"
                SELECT
                    l.layout_id,
                    l.room_group_id,
                    l.sample_index,
                    l.file_name,
                    l.relative_path,
                    e.root_path
                FROM layouts AS l
                INNER JOIN room_groups AS rg
                    ON rg.room_group_id =
                       l.room_group_id
                INNER JOIN experiments AS e
                    ON e.experiment_id =
                       rg.experiment_id
                WHERE l.room_group_id = @roomGroupId
                ORDER BY l.sample_index;
                ";

            AddParameter(
                command,
                "@roomGroupId",
                roomGroupId
            );

            using (
                IDataReader reader =
                    command.ExecuteReader()
            )
            {
                while (reader.Read())
                {
                    string rootPath =
                        Convert.ToString(
                            reader["root_path"]
                        );

                    string relativePath =
                        Convert.ToString(
                            reader["relative_path"]
                        );

                    LayoutRecord record =
                        new LayoutRecord();

                    record.layoutId =
                        Convert.ToInt32(
                            reader["layout_id"]
                        );

                    record.roomGroupId =
                        Convert.ToInt32(
                            reader["room_group_id"]
                        );

                    record.sampleIndex =
                        Convert.ToInt32(
                            reader["sample_index"]
                        );

                    record.fileName =
                        Convert.ToString(
                            reader["file_name"]
                        );

                    record.relativePath =
                        relativePath;

                    record.absolutePath =
                        BuildAbsolutePath(
                            rootPath,
                            relativePath
                        );

                    result.Add(record);
                }
            }
        }

        return result;
    }


    public static int GetLatestEvaluationRunId(
        int roomGroupId
    )
    {
        using (
            IDbConnection connection =
                OpenConnection()
        )
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                @"
                SELECT
                    MAX(evaluation_run_id)
                FROM evaluation_runs
                WHERE room_group_id = @roomGroupId;
                ";

            AddParameter(
                command,
                "@roomGroupId",
                roomGroupId
            );

            object value =
                command.ExecuteScalar();

            if (
                value == null ||
                value == DBNull.Value
            )
            {
                return -1;
            }

            return Convert.ToInt32(value);
        }
    }


    public static List<LayoutSimilarityRecord>
        GetSimilarLayouts(
            int roomGroupId,
            int targetLayoutId
        )
    {
        List<LayoutSimilarityRecord> result =
            new List<LayoutSimilarityRecord>();

        int evaluationRunId =
            GetLatestEvaluationRunId(
                roomGroupId
            );

        if (evaluationRunId < 0)
        {
            return result;
        }

        using (
            IDbConnection connection =
                OpenConnection()
        )
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                @"
                SELECT
                    CASE
                        WHEN p.layout_a_id =
                             @targetLayoutId
                        THEN lb.layout_id
                        ELSE la.layout_id
                    END AS other_layout_id,

                    CASE
                        WHEN p.layout_a_id =
                             @targetLayoutId
                        THEN lb.sample_index
                        ELSE la.sample_index
                    END AS other_sample_index,

                    CASE
                        WHEN p.layout_a_id =
                             @targetLayoutId
                        THEN lb.file_name
                        ELSE la.file_name
                    END AS other_file_name,

                    CASE
                        WHEN p.layout_a_id =
                             @targetLayoutId
                        THEN lb.relative_path
                        ELSE la.relative_path
                    END AS other_relative_path,

                    e.root_path,

                    p.layout_footprint_similarity

                FROM pair_evaluations AS p

                INNER JOIN layouts AS la
                    ON la.layout_id =
                       p.layout_a_id

                INNER JOIN layouts AS lb
                    ON lb.layout_id =
                       p.layout_b_id

                INNER JOIN room_groups AS rg
                    ON rg.room_group_id =
                       @roomGroupId

                INNER JOIN experiments AS e
                    ON e.experiment_id =
                       rg.experiment_id

                WHERE
                    p.evaluation_run_id =
                        @evaluationRunId

                    AND
                    (
                        p.layout_a_id =
                            @targetLayoutId

                        OR

                        p.layout_b_id =
                            @targetLayoutId
                    )

                ORDER BY
                    p.layout_footprint_similarity
                    DESC;
                ";

            AddParameter(
                command,
                "@targetLayoutId",
                targetLayoutId
            );

            AddParameter(
                command,
                "@evaluationRunId",
                evaluationRunId
            );

            AddParameter(
                command,
                "@roomGroupId",
                roomGroupId
            );

            using (
                IDataReader reader =
                    command.ExecuteReader()
            )
            {
                while (reader.Read())
                {
                    string rootPath =
                        Convert.ToString(
                            reader["root_path"]
                        );

                    string relativePath =
                        Convert.ToString(
                            reader[
                                "other_relative_path"
                            ]
                        );

                    LayoutSimilarityRecord record =
                        new LayoutSimilarityRecord();

                    record.layoutId =
                        Convert.ToInt32(
                            reader[
                                "other_layout_id"
                            ]
                        );

                    record.sampleIndex =
                        Convert.ToInt32(
                            reader[
                                "other_sample_index"
                            ]
                        );

                    record.fileName =
                        Convert.ToString(
                            reader[
                                "other_file_name"
                            ]
                        );

                    record.absolutePath =
                        BuildAbsolutePath(
                            rootPath,
                            relativePath
                        );

                    record.similarity =
                        Convert.ToDouble(
                            reader[
                                "layout_footprint_similarity"
                            ]
                        );

                    result.Add(record);
                }
            }
        }

        return result;
    }


    private static string BuildAbsolutePath(
        string rootPath,
        string relativePath
    )
    {
        string normalizedRelativePath =
            relativePath.Replace(
                '/',
                Path.DirectorySeparatorChar
            );

        return Path.GetFullPath(
            Path.Combine(
                rootPath,
                normalizedRelativePath
            )
        );
    }


    private static void AddParameter(
        IDbCommand command,
        string name,
        object value
    )
    {
        IDbDataParameter parameter =
            command.CreateParameter();

        parameter.ParameterName = name;
        parameter.Value = value;

        command.Parameters.Add(parameter);
    }
}


public static class LayoutDatabaseReaderTest
{
    [MenuItem(
        "Tools/Database/Layout Reader Test"
    )]
    public static void Run()
    {
        try
        {
            List<RoomGroupRecord> roomGroups =
                LayoutDatabaseReader
                .GetRoomGroups();

            Debug.Log(
                "Room Groups = " +
                roomGroups.Count
            );

            if (roomGroups.Count == 0)
            {
                return;
            }

            RoomGroupRecord room =
                roomGroups[0];

            Debug.Log(
                "Room = " +
                room.roomName
            );

            List<LayoutRecord> layouts =
                LayoutDatabaseReader
                .GetLayouts(
                    room.roomGroupId
                );

            Debug.Log(
                "Layouts = " +
                layouts.Count
            );

            LayoutRecord target = null;

            foreach (
                LayoutRecord layout
                in layouts
            )
            {
                if (
                    layout.sampleIndex == 0
                )
                {
                    target = layout;
                    break;
                }
            }

            if (target == null)
            {
                Debug.LogError(
                    "sample 0 がありません。"
                );

                return;
            }

            Debug.Log(
                "Target = " +
                target.fileName
            );

            Debug.Log(
                "Target Path = " +
                target.absolutePath
            );

            Debug.Log(
                "Target Exists = " +
                File.Exists(
                    target.absolutePath
                )
            );

            List<LayoutSimilarityRecord>
                similarities =
                    LayoutDatabaseReader
                    .GetSimilarLayouts(
                        room.roomGroupId,
                        target.layoutId
                    );

            Debug.Log(
                "Similar Layouts = " +
                similarities.Count
            );

            int showCount =
                Mathf.Min(
                    5,
                    similarities.Count
                );

            for (
                int i = 0;
                i < showCount;
                i++
            )
            {
                LayoutSimilarityRecord item =
                    similarities[i];

                Debug.Log(
                    "Rank " +
                    (i + 1) +
                    " / sample=" +
                    item.sampleIndex +
                    " / similarity=" +
                    item.similarity.ToString(
                        "F6"
                    ) +
                    " / " +
                    item.fileName
                );
            }
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "Layout Reader Test失敗\n" +
                ex
            );
        }
    }
}