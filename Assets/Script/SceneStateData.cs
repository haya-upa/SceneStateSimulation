using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;



[Serializable]
public class SceneStateRoot
{
    public SceneData scene;
}

[Serializable]
public class SceneData
{
    public ArchData arch;

    // JSON内のキーが "object" なので、C#予約語回避のため @object を使う
    [JsonProperty("object")]
    public ObjectData[] @object;
}

[Serializable]
public class ArchData
{
    public List<ArchElement> elements;
}

[Serializable]
public class ArchElement
{
    public string id;
    public string type;

    // Floor / Wall の輪郭点・端点
    // JSON座標: [x, y, z]
    public float[][] points;

    // Wall用。存在しない場合もあるため、0ならBuilder側でデフォルト値を使う
    public float height;
    public float depth;
}

[Serializable]
public class ObjectData
{
    public string id;

    // 例: chair, table, sofa など
    public string class_label;

    public BBox bbox;

    // JSONによっては transform / modelId などを持つ可能性がある
    // 今の床・壁・家具Cube生成では使わない
    public TransformData transform;
    public string modelId;
    public string model_id;
}

[Serializable]
public class BBox
{
    // bbox.size の想定:
    // [width, height, depth]
    public float[] size;

    // bbox.position の想定:
    // JSON座標 [x, y, z]
    public float[] position;

    // 家具向き。存在するJSONのみ使う
    // orientation はJSONによって float / 配列 / null になり得るため JToken で受ける
    //public JToken orientation;
}

[Serializable]
public class TransformData
{
    public float[] position;
    public float[] scale;
    public float[] rotation;
}

