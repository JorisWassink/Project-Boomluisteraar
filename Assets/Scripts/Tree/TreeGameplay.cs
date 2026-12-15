using System;
using System.Linq;
using System.Reflection;
using Unity.VisualScripting;
using UnityEngine;

public class TreeGameplay : TreeInstance
{
    [SerializeField] private GameObject modelParent;
    
    private DataManager dataManager;
    
    //Unity event functions
    private void Awake()
    {
        dataManager = GameManager.Instance.dataManager;
    }
    
    //Public functions
    public override void InitializeTree(string id)
    {
        GameObject modelObject = StaticVariables.GetTreeModel(id);
        Instantiate(modelObject, modelParent.transform);
        base.InitializeTree(id);
    }

    public string GetStatus()
    {
        var type = StaticVariables.GetTreeType(treeId);

        GeneralDataPoint gdp;
        var dataPoints = dataManager.GetDataPoints(type, treeId, 5);
        foreach (var dataPoint in dataPoints)
        {
            if(dataPoint.GetType() == typeof(GeneralDataPoint))
            {
                gdp = (GeneralDataPoint)dataPoint;
                return TranslateStatus(ComparePoint(gdp, 100));
            }
        }
        return "Tree-like";
    }

    private string TranslateStatus((string name, double amount) status)
    {
        bool isExtreme = Math.Abs(status.amount) > 2;
        bool isPositive = status.amount > 0;
        string statusString = "";
        var isPositiveString = isPositive ? "" : "not ";
        var amount = isExtreme ? "a lot" : "a little";

        switch (status.name)
        {
            case "growth":
                isPositiveString = isPositive ? "" : "not ";
                if(!isPositive) isExtreme = !isExtreme;
                amount = isExtreme ? "a lot" : "a little";
                statusString = $"Is {isPositiveString}growing {amount}";
                break;
            case "position" or "positionSTD":
                isPositiveString = isPositive ? "windy" : "windstill";
                amount = isExtreme ? "Very" : "A bit";
                statusString = $"{amount} {isPositiveString}";
                break;
            case "battery" or "heaterProbePowerInput":
                isPositiveString = isPositive ? "energetic" : "tired";
                amount = isExtreme ? "Very" : "A bit";
                statusString = $"{amount} {isPositiveString}";
                break;
            case "airTemperature":
                isPositiveString = isPositive ? "warm" : "cold";
                amount = isExtreme ? "Very" : "A bit";
                statusString = $"{amount} {isPositiveString}";
                break;
            case "airHumidity":
                isPositiveString = isPositive ? "wet" : "thirsty";
                amount = isExtreme ? "Very" : "A bit";
                statusString = $"{amount} {isPositiveString}";
                break;
            default:
                statusString = "Tree-like";
                break;
        }

        
        return statusString;
    }


    private (string, double) ComparePoint(GeneralDataPoint originalDataPoint, int amount)
    {
        var type = typeof(GeneralDataPoint);
        var dataType = StaticVariables.GetTreeType(treeId);
        var dataPoints = dataManager.GetDataPoints(dataType, treeId, amount);

        var filteredDataPoints = dataPoints
            .Where(dp => dp.stringType == originalDataPoint.stringType)
            .ToList();

        if (filteredDataPoints.Count == 0)
            return ("none", 0);

        var castDataPoint = originalDataPoint.ConvertTo(type);

        var props = type.GetProperties()
            .Where(p => p.PropertyType == typeof(double)
                        || p.PropertyType == typeof(float)
                        || p.PropertyType == typeof(int)
                        || p.PropertyType == typeof(Vector3))
            .ToList();

        double GetValue(PropertyInfo p, object item)
        {
            var v = p.GetValue(item);
            return v is Vector3 vec ? vec.magnitude : Convert.ToDouble(v);
        }

        var stats = props.ToDictionary(p => p.Name, p =>
        {
            var values = filteredDataPoints.Select(dp => GetValue(p, dp)).ToList();
            var mean = values.Average();
            var std = Math.Sqrt(values.Average(v => (v - mean) * (v - mean)));
            return (mean, std);
        });

        return props
            .Select(p =>
            {
                var (mean, std) = stats[p.Name];
                var z = std == 0 ? 0 : (GetValue(p, castDataPoint) - mean) / std;
                return (p.Name, z);
            })
            .OrderByDescending(x => Math.Abs(x.z)).First();
    }
}
