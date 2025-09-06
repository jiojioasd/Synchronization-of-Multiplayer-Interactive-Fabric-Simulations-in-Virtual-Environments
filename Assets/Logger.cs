using System;
using System.IO;
using UnityEngine;

public class PositionLogger : MonoBehaviour
{
    [Tooltip("日志文件名（不带扩展名），如：object1_log")]
    public string fileName = "default_log";

    private string filePath;

    void Start()
    {
        // 写入到项目根目录
        string fileSafeName = fileName.EndsWith(".csv") ? fileName : fileName + ".csv";
        filePath = Path.Combine(Application.dataPath, "../" + fileSafeName);

        File.WriteAllText(filePath, "Time,X,Y,Z\n");
        Debug.Log("[PositionLogger] Log file: " + Path.GetFullPath(filePath));
    }

    void Update()
    {
        Vector3 pos = transform.position;
        string line = $"{Time.time:F4},{pos.x:F6},{pos.y:F6},{pos.z:F6}\n";
        File.AppendAllText(filePath, line);
    }
}