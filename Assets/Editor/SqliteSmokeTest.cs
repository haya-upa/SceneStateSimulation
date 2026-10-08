using System;
using System.Data;
using System.IO;

using Mono.Data.SqliteClient;

using UnityEditor;
using UnityEngine;


public static class SqliteSmokeTest
{
    [MenuItem("Tools/Database/SQLite Smoke Test")]
    public static void Run()
    {
        // UnityプロジェクトのRootを取得
        string projectRoot =
            Path.GetDirectoryName(
                Application.dataPath
            );

        if (string.IsNullOrEmpty(projectRoot))
        {
            Debug.LogError(
                "UnityプロジェクトRootを取得できません。"
            );

            return;
        }

        // Database/layout_catalog.sqlite
        string databasePath =
            Path.Combine(
                projectRoot,
                "Database",
                "layout_catalog.sqlite"
            );

        Debug.Log(
            "SQLite DB Path: " +
            databasePath
        );

        // DBファイル存在確認
        if (!File.Exists(databasePath))
        {
            Debug.LogError(
                "SQLite DBが見つかりません: " +
                databasePath
            );

            return;
        }

        string connectionString =
            "URI=file:" + databasePath;

        IDbConnection connection = null;

        try
        {
            connection =
                new SqliteConnection(
                    connectionString
                );

            connection.Open();

            Debug.Log(
                "SQLite接続成功"
            );

            CheckLayoutCount(connection);

            CheckPairCount(connection);

            CheckRoomGroup(connection);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "SQLite接続テスト失敗\n" +
                ex
            );
        }
        finally
        {
            if (connection != null)
            {
                connection.Close();
                connection.Dispose();
            }
        }
    }


    private static void CheckLayoutCount(
        IDbConnection connection
    )
    {
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                "SELECT COUNT(*) FROM layouts;";

            object result =
                command.ExecuteScalar();

            Debug.Log(
                "layouts count = " +
                result
            );
        }
    }


    private static void CheckPairCount(
        IDbConnection connection
    )
    {
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                "SELECT COUNT(*) " +
                "FROM pair_evaluations;";

            object result =
                command.ExecuteScalar();

            Debug.Log(
                "pair_evaluations count = " +
                result
            );
        }
    }


    private static void CheckRoomGroup(
        IDbConnection connection
    )
    {
        using (
            IDbCommand command =
                connection.CreateCommand()
        )
        {
            command.CommandText =
                "SELECT room_group_id, room_name FROM room_groups ORDER BY room_group_id;";

            using (
                IDataReader reader =
                    command.ExecuteReader()
            )
            {
                while (reader.Read())
                {
                    Debug.Log(
                        "Room Group: id=" +
                        reader["room_group_id"] +
                        " / name=" +
                        reader["room_name"]
                    );
                }
            }
        }
    }
}