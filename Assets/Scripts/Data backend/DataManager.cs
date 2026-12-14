using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class DataManager : MonoBehaviour
{
    public static DataManager Instance;
    
    private DataGetter _dataGetter;
    private Dictionary<string, List<DataPoint>> _dataDict = new Dictionary<string, List<DataPoint>>();


    
    private void Awake()
    {
        //Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        _dataGetter = gameObject.AddComponent<DataGetter>();
    }
    

    /// <summary>
    ///   <para>Gets a specific data point of a specific sensor/api.</para>
    /// </summary>
    /// <param name="dataType">The type of api you want to call.</param>
    /// <param name="sensorId">The ID of the specific sensor you want to get data from.</param>
    /// <param name="index">Index of the specific datapoint you want.</param>
    public DataPoint GetDataPoint(StaticVariables.DataType dataType, string sensorId, int index)
    {
        switch (dataType)
        {
            case  StaticVariables.DataType.CarbonSensor or StaticVariables.DataType.SoilSensor:
                return TryGetTreeDataPoint(sensorId, index, dataType);
            default:
                Debug.LogError($"{dataType} is empty");
                return new DataPoint();
        }
    }

    /// <summary>
    ///   <para>Gets a list of data points of a specific sensor/api.</para>
    /// </summary>
    /// <param name="dataType">The type of api you want to call.</param>
    /// <param name="sensorId">The ID of the specific sensor you want to get data from.</param>
    /// <param name="maxPoints">Amount of data points to return, starting at the end.</param>
    public List<DataPoint> GetDataPoints(StaticVariables.DataType dataType, string sensorId, int maxPoints)
    {
        switch (dataType)
        {
            case  StaticVariables.DataType.CarbonSensor or  StaticVariables.DataType.SoilSensor or StaticVariables.DataType.CyberSensor:
                return TryGetTreeDataPoints(sensorId, maxPoints, dataType);
            default:
                Debug.LogError($"{dataType} is empty");
                return new List<DataPoint>();
        }
    }

    public void DataTest(int dataAmount, int attempts)
    {
        List<List<(int, double)>> dataPoints = new();
        
        string key = _dataDict.Keys.First();
        string countUrl = $"https://boomluisteraareu-default-rtdb.europe-west1.firebasedatabase.app/feed/latest/count/{key}.json";
        int storedDataAmount = _dataGetter.GetDataAmount(countUrl);
        
        int steps = storedDataAmount / attempts;
        var sw = new Stopwatch();

        for (int i = 0; i < attempts; i++)
        {
            List<(int, double)> times = new();
            for (int k = 0; k <= dataAmount; k++)
            {
                int maxPoints = (dataAmount - k) * steps + 1;

                sw.Restart();
                var data = _dataGetter.GetData(key, maxPoints);
                sw.Stop();

                times.Add((data.Count, sw.Elapsed.TotalMilliseconds));
            }
            dataPoints.Add(times);
        }

        SaveTestResults(dataPoints, false);
    }
    
    public void DataTest2(int dataAmount, int attempts)
    {
        List<List<(int, double)>> dataPoints = new();
        
        string key = _dataDict.Keys.First();
        string countUrl = $"https://boomluisteraareu-default-rtdb.europe-west1.firebasedatabase.app/feed/latest/count/{key}.json";
        int storedDataAmount = _dataGetter.GetDataAmount(countUrl);
        
        int steps = storedDataAmount / attempts;
        var sw = new Stopwatch();

        for (int i = 0; i < attempts; i++)
        {
            List<(int, double)> times = new();
            for (int k = dataAmount; k >= 0; k--)
            {
                int maxPoints = Math.Max(1, k * 500);

                sw.Restart();
                var data = _dataGetter.GetDataString(key, maxPoints);
                sw.Stop();

                times.Add((maxPoints, sw.Elapsed.TotalMilliseconds));
            }
            dataPoints.Add(times);
        }

        SaveTestResults(dataPoints, false);
    }
    
    public void OldDataTest(int dataAmount, int attempts)
    {
        List<List<(int, double)>> dataPoints = new();
        
        string key = _dataDict.Keys.First();
        string countUrl = $"https://boomluisteraareu-default-rtdb.europe-west1.firebasedatabase.app/feed/latest/count/{key}.json";
        int storedDataAmount = _dataGetter.GetDataAmount(countUrl);
        
        int steps = storedDataAmount / attempts;

        var sw = new Stopwatch();

        for (int i = 0; i < attempts; i++)
        {
            List<(int, double)> times = new();
            
            for (int k = dataAmount; k >= 0; k--)
            {
                int maxPoints = (dataAmount - k) * steps + 1;

                sw.Restart();
                //var data = _dataGetter.GetDataOld(key, maxPoints);
                sw.Stop();

               // times.Add((data.Count, sw.Elapsed.TotalMilliseconds));
            }

            
            dataPoints.Add(times);
        }

        SaveTestResults(dataPoints, true);
    }
    
    public void OldDataTest2(int dataAmount, int attempts)
    {
        List<List<(int, double)>> dataPoints = new();
        
        string key = _dataDict.Keys.First();
        string countUrl = $"https://boomluisteraareu-default-rtdb.europe-west1.firebasedatabase.app/feed/latest/count/{key}.json";
        int storedDataAmount = _dataGetter.GetDataAmount(countUrl);
        
        int steps = storedDataAmount / attempts;

        var sw = new Stopwatch();

        for (int i = 0; i < attempts; i++)
        {
            List<(int, double)> times = new();
            
            for (int k = 0; k <= dataAmount; k++)
            {
                int maxPoints = Math.Max(1, k * 500);

                sw.Restart();
                var data = _dataGetter.GetDataOldString(key, maxPoints);
                sw.Stop();

                times.Add((maxPoints, sw.Elapsed.TotalMilliseconds));
            }

            
            dataPoints.Add(times);
        }

        SaveTestResults(dataPoints, true);
    }
    
    private List<List<(int, double)>> _resultsCol2, _resultsCol3;

    private string SaveTestResults(List<List<(int, double)>> data, bool thirdColumn)
    {
        if (thirdColumn) _resultsCol3 = data; else _resultsCol2 = data;

        string path = Path.Combine(Application.persistentDataPath, $"testResults.csv");
        var csv = new StringBuilder();

        int attempts = Math.Max(_resultsCol2?.Count ?? 0, _resultsCol3?.Count ?? 0);
        int maxRows = new[] { _resultsCol2, _resultsCol3 }
            .Where(r => r != null)
            .SelectMany(r => r)
            .Max(a => a.Count);

        var deviceLines = new List<string>
        {
            $"Device name,{Csv(SystemInfo.deviceName)}",
            $"Model,{Csv(SystemInfo.deviceModel)}",
            $"Platform,{Application.platform}",
            $"os,{Csv(SystemInfo.operatingSystem)}",
            $"Device type,{SystemInfo.deviceType}",
            ",",
            $"CPU Name,{Csv(SystemInfo.processorType)}",
            $"CPU Cores,{SystemInfo.processorCount}",
            $"MHz,{SystemInfo.processorFrequency}",
            $"CPU RAM,{SystemInfo.systemMemorySize}",
            ",",
            $"GPU Name,{Csv(SystemInfo.graphicsDeviceName)}",
            $"vRam,{SystemInfo.graphicsMemorySize}"
        };

        string gap = ",,";
        int totalRows = Math.Max(maxRows, deviceLines.Count);

        (int, double)? Get(List<List<(int, double)>> list, int a, int row) =>
            list != null && a < list.Count && row < list[a].Count ? list[a][row] : ((int, double)?)null;

        string Fmt(double v) => v.ToString(CultureInfo.InvariantCulture);

        for (int row = 0; row < totalRows; row++)
        {
            string left = row < deviceLines.Count ? deviceLines[row] : ",";

            var cells = Enumerable.Range(0, attempts).Select(a =>
            {
                var c2 = Get(_resultsCol2, a, row);
                var c3 = Get(_resultsCol3, a, row);
                if (c2 == null && c3 == null) return ",,";

                int count = (c2 ?? c3).Value.Item1;
                return $"{count},{(c2.HasValue ? Fmt(c2.Value.Item2) : "")},{(c3.HasValue ? Fmt(c3.Value.Item2) : "")}";
            });

            csv.AppendLine(left + gap + string.Join(",,", cells));
        }

        File.WriteAllText(path, csv.ToString());
        return $"Saved at {path}";
    }

    static string Csv(string s)
    {
        s ??= "";
        if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
            s = "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
    
    private DataPoint TryGetTreeDataPoint(string sensorId, int index, StaticVariables.DataType dataType)
    {
        if (_dataDict.ContainsKey(sensorId))
        {
            List<DataPoint> dataPointList = _dataDict[sensorId];
            if (index < dataPointList.Count)
            {
                return dataPointList[index];
            }
        }
        List<DataPoint> dataPoints = _dataGetter.GetData(sensorId, index);
        TrySaveDataPoints(sensorId, dataPoints);
        return dataPoints[index];
    }

    private List<DataPoint> TryGetTreeDataPoints(string sensorId, int index, StaticVariables.DataType dataType)
    {
        if (_dataDict.ContainsKey(sensorId))
        {
            List<DataPoint> dataPointList = _dataDict[sensorId];
            if (index > dataPointList.Count)
            {
                for (int i = dataPointList.Count; i < index; i++)
                {
                    dataPointList[i] = dataPointList[i];
                }
                return dataPointList;
            }
        }
        List<DataPoint> dataPoints = _dataGetter.GetData(sensorId, index);
        TrySaveDataPoints(sensorId, dataPoints);
        return dataPoints;
    }

    private void TrySaveDataPoints(string treeID, List<DataPoint> dataPoints)
    {
        //for now i assume the data always starts at the end
        if (_dataDict.ContainsKey(treeID))
        {
            List<DataPoint> dataPointList = _dataDict[treeID];
            if (dataPoints.Count > dataPointList.Count)
            {
                int maxIndex = dataPointList.Count;
                for (int index = maxIndex; index < dataPoints.Count; index++)
                {
                    dataPointList[index] = dataPoints[index];
                }
            }
            else
            {
                Debug.Log("data exists already");
                return;
            }
        }
        else
        {
            TryAddDataPointsToDictionary(treeID, dataPoints);
        }
    }

    private void TryAddDataPointsToDictionary(string sensorId, List<DataPoint> dataPoints)
    {
        if (_dataDict.ContainsKey(sensorId))
        {
            _dataDict[sensorId].AddRange(dataPoints);
            return;
        }
        
        _dataDict.Add(sensorId, dataPoints);
    }
}
