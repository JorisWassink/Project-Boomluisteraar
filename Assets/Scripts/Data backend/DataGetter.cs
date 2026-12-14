using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class DataGetter : MonoBehaviour
{
    static readonly HttpClient HttpClient = new HttpClient(new HttpClientHandler { UseProxy = false });
    
    private static readonly Dictionary<StaticVariables.DataType, HashSet<int>> IgnoredTypes = new()
    {
        [StaticVariables.DataType.CarbonSensor] = new() { 3, 6, 7 },
        [StaticVariables.DataType.CyberSensor]  = new() { 3 },
        [StaticVariables.DataType.SoilSensor]   = new() { 4, 5, 6, 7, 8 },
    };
    
    private readonly string latestUrl = $"https://boomluisteraareu-default-rtdb.europe-west1.firebasedatabase.app/feed/latest";

    //Public Functions
    public List<DataPoint> GetData(string id, int maxPoints)
    {
        List<DataPoint> points = new();
        
        //first get the keys
        string countUrl = $"{latestUrl}/count/{id}.json";
        int dataAmount = GetDataAmount(countUrl);
        
        
        int newest = dataAmount - 1;
        int oldest = Math.Max(0, dataAmount - maxPoints - 1);
        
        string url = $"{latestUrl}/data/{id}.json" +
                     $"?orderBy=%22%24key%22&startAt=%22{oldest}%22&endAt=%22{newest}%22";
        try
        {
            string json = HttpClient.GetStringAsync(url).Result;
            points = ParseData(json);
        }
        catch (Exception e)
        {
            Debug.Log(e.Message);
        }

        return new List<DataPoint>(points);
    }
    
    public string GetDataString(string id, int maxPoints)
    {
        List<DataPoint> points = new();
        
        //first get the keys
        string countUrl = $"{latestUrl}/count/{id}.json";
        int dataAmount = GetDataAmount(countUrl);
        
        
        int newest = dataAmount - 1;
        int oldest = Math.Max(0, dataAmount - maxPoints - 1);
        
        string url = $"{latestUrl}/data/{id}.json" +
                     $"?orderBy=%22%24key%22&startAt=%22{oldest}%22&endAt=%22{newest}%22";
       
            string json = HttpClient.GetStringAsync(url).Result;
            return json;
    

        //return new List<DataPoint>(points);
    }
    
    public string GetDataOldString(string id, int maxPoints)
    {
        List<OldDataPoint> points = new();

        string url = $"http://nature4cloud.org:5002/nbiot_ap/TTCyber/{id}/ttcloud.txt";
        
        
            string json = HttpClient.GetStringAsync(url).Result;
            return json;
    }


    public int GetDataAmount(string url)
    {
        string json = HttpClient.GetStringAsync(url).Result;
        if (json == "null") return 0;

        return int.Parse(json);
    }

    //Helpers
    private List<DataPoint> ParseData(string json)
    {
        List<DataPoint> points = new ();
        if (string.IsNullOrEmpty(json) || json == "null") return points;

        var token = JToken.Parse(json);

        if (token is JArray arr)              
        {
            foreach (var item in arr)
                if (item is JObject o) points.Add(ParsePoint(o));
        }
        else if (token is JObject obj)
        {
            if (obj["dataType"] != null)                
                points.Add(ParsePoint(obj));
            else                                       
                foreach (var prop in obj.Properties())
                    if (prop.Value is JObject o) points.Add(ParsePoint(o));
        }

        return points;
    }

    
    private DataPoint ParsePoint(JObject obj)
    {
        return (string)obj["dataType"] switch
        {
            "SapFlow"       => obj.ToObject<SapFlowDataPoint>(),
            "Spectrometer"  => obj.ToObject<SpectrometerDataPoint>(),
            "Spectrometer2" => obj.ToObject<Spectrometer2DataPoint>(),
            "General"          => obj.ToObject<GeneralDataPoint>(),
            "Soil"          => obj.ToObject<SoilDataPoint>(),
            _               => obj.ToObject<DataPoint>(),
        };
    }
    
    
    
    //old
    private static List<OldDataPoint> ParseOldDataPoints(string rawText, int maxPoints, StaticVariables.DataType dataType)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return new List<OldDataPoint>();

        List<OldDataPoint> result = new List<OldDataPoint>(maxPoints);
        int lineEnd = rawText.Length;
        int count = 0;
        
        IgnoredTypes.TryGetValue(dataType, out var skip); // null if no filter for this type
        while (lineEnd > 0 && count < maxPoints)
        {
            int newlineIndex = rawText.LastIndexOf('\n', lineEnd - 1);
            int lineStart = newlineIndex + 1;
            int length = lineEnd - lineStart;

            lineEnd = newlineIndex;

            if (length > 0 && rawText[lineStart + length - 1] == '\r')
                length--;
            
            if (length > 0)
            {
                var line = rawText.AsSpan(lineStart, length);
                var parts = line.ToString().Split(';');
                int dataPointType = ParseInt(GetPart(parts, 2));

                if (skip?.Contains(dataPointType) == true) continue;
                
                result.Add(new OldDataPoint
                {
                    date = GetPart(parts, 0),
                    V2 = GetPart(parts, 1),
                    V3 = ParseInt(GetPart(parts, 2)),
                    V4 = GetPart(parts, 3),
                    V5 = ParseDouble(GetPart(parts, 4)),
                    V6 = ParseDouble(GetPart(parts, 5)),
                    V7 = ParseDouble(GetPart(parts, 6)),
                    V8 = ParseDouble(GetPart(parts, 7)),
                    V9 = ParseDouble(GetPart(parts, 8)),
                    V10 = ParseDouble(GetPart(parts, 9)),
                    V11 = ParseDouble(GetPart(parts, 10)),
                    V12 = ParseDouble(GetPart(parts, 11)),
                    V13 = ParseDouble(GetPart(parts, 12)),
                    V14 = ParseDouble(GetPart(parts, 13)),
                    V15 = ParseDouble(GetPart(parts, 14)),
                    V16 = ParseDouble(GetPart(parts, 15)),
                    V17 = ParseDouble(GetPart(parts, 16)),
                    V18 = ParseDouble(GetPart(parts, 17)),
                    V19 = ParseDouble(GetPart(parts, 18)),
                    V20 = ParseDouble(GetPart(parts, 19)),
                    V21 = ParseDouble(GetPart(parts, 20)),
                    V22 = ParseDouble(GetPart(parts, 21)),
                    V23 = ParseDouble(GetPart(parts, 22)),
                    V24 = ParseDouble(GetPart(parts, 23)),
                });
                count++;
            }
        }

        result.Reverse(); // we collected newest-to-oldest, flip to chronological order
        return result;
    }
    private static string GetPart(string[] parts, int index) => index < parts.Length ? parts[index].Trim() : "";

    private static double ParseDouble(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) ? result : 0;

    private static int ParseInt(string value) =>
        int.TryParse(value, out var result) ? result : 0;
}

public class DataPoint
{
    public string time { get; set; } = "";
    public string sensorId { get; set; } = "";
    public int stringType { get; set; }
    public string timeStamp { get; set; } = "";
}

public class OldDataPoint
{
    public string date { get; set; } = "";
    public string V2 { get; set; } = "";
    public int V3 { get; set; }
    public string V4 { get; set; } = "";
    public double V5 { get; set; }
    public double V6 { get; set; }
    public double V7 { get; set; }
    public double V8 { get; set; }
    public double V9 { get; set; }
    public double V10 { get; set; }
    public double V11 { get; set; }
    public double V12 { get; set; }
    public double V13 { get; set; }
    public double V14 { get; set; }
    public double V15 { get; set; }
    public double V16 { get; set; }
    public double V17 { get; set; }
    public double V18 { get; set; }
    public double V19 { get; set; }
    public double V20 { get; set; }
    public double V21 { get; set; }
    public double V22 { get; set; }
    public double V23 { get; set; }
    public double V24 { get; set; }
    public string StartMeasuring { get; set; } = "";
    public string BoomNr { get; set; } = "";
    public string Soort { get; set; } = "";
    public int Plantjaar { get; set; }
    public string DataLink { get; set; } = "";
}

public class SapFlowDataPoint : DataPoint
{
    public List<SapReading> SapFlowScans { get; set; } =  new ();
}

public class GeneralDataPoint : DataPoint
{
    public Vec position { get; set; } = new Vec();
    public Vec positionSTD { get; set; } = new Vec();
    public float battery { get; set; }
    public float heaterProbePowerInput { get; set; }
    public float airTemperature { get; set; }
    public float airHumidity { get; set; }
    public float growth { get; set; }
    
    public override string ToString()
    {
        return $"position: {position}\n" +
               $"positionSTD: {positionSTD}\n" +
               $"battery: {battery}\n" +
               $"heaterProbePowerInput: {heaterProbePowerInput}\n" +
               $"airTemperature: {airTemperature}\n" +
               $"airHumidity: {airHumidity}\n" +
               $"growth: {growth}";
    }
}

public class SoilDataPoint : DataPoint
{
    public Vec acceleration { get; set; } = new Vec();
    public Vec accelerationSTD { get; set; } = new Vec();
    public float batteryVoltage { get; set; }    // V
    public float airTemperature { get; set; }    // °C
    public float airHumidity { get; set; }       // %
    public float soilHumidity { get; set; }      // mV (raw)
    public float soilTemperature { get; set; }   // Ohm (raw)

    public override string ToString()
    {
        return $"Data Type: Soil\n" +
               $"acceleration: {acceleration}\n" +
               $"acceleration_std: {accelerationSTD}\n" +
               $"Battery Voltage: {batteryVoltage} V\n" +
               $"Air Temperature: {airTemperature} °C\n" +
               $"Air Relative Humidity: {airHumidity} %\n" +
               $"Soil Humidity 1: {soilHumidity} mV (raw)\n" +
               $"Soil Temperature: {soilTemperature} Ohm (raw)";
    }
}

public class SpectrometerDataPoint : DataPoint
{
    public float gain { get; set; }
    public Dictionary<string, float> channels { get; set; } = new Dictionary<string, float>();

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Data Type: Spectrometer");
        sb.AppendLine($"Gain: {gain}");
        foreach (var kv in channels)
            sb.AppendLine($"\t{kv.Key.Replace("nm", "")}: {kv.Value}");
        return sb.ToString().TrimEnd();
    }
}

public class Spectrometer2DataPoint : SpectrometerDataPoint
{
    public float clearNoCalib { get; set; }
    public float nitNoCalib { get; set; }

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Data Type: Spectrometer (2)");
        sb.AppendLine($"Gain: {gain}");
        foreach (var kv in channels)
            sb.AppendLine($"\t{kv.Key.Replace("nm", "")}: {kv.Value}");
        sb.AppendLine($"CLEAR No Calib: {clearNoCalib}");
        sb.Append($"NIT No Calib: {nitNoCalib}");
        return sb.ToString();
    }
}


public class Vec
{
    public float x, y, z;
    public Vector3 ToVector3() => new Vector3(x, y, z);
}

public class SapReading
{
    [JsonProperty("scanNumber")]      public int scanNumber { get; set; }
    [JsonProperty("timeStamp")]       public double timeIndex { get; set; }
    [JsonProperty("downStreamProbe")] public double downProbe { get; set; }
    [JsonProperty("heater")]          public double heatProbe { get; set; }
    [JsonProperty("upStreamProbe")]   public double upProbe { get; set; }
}