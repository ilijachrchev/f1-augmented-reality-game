using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DriverJSON
{
    public string name;
    public string code;
    public int number;
    public int speed;
    public int cornering;
    public int reliability;
}

[Serializable]
public class TeamJSON
{
    public string teamName;
    public string teamColor;
    public List<DriverJSON> drivers;
}

[Serializable]
public class F1Data
{
    public List<TeamJSON> teams;
}

public class DataLoader : MonoBehaviour
{
    public static List<TeamData> Teams { get; private set; }
    public static List<DriverData> Drivers { get; private set; }

    void Awake()
    {
        EnsureLoaded();
    }

    public static void EnsureLoaded()
    {
        if (Teams != null && Drivers != null)
        {
            return;
        }

        LoadF1Data();
    }

    private static void LoadF1Data()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>("f1_2024");

        if (jsonFile == null)
        {
            Debug.LogError("f1_2024.json not found in Resources folder!");
            return;
        }

        F1Data data = JsonUtility.FromJson<F1Data>(jsonFile.text);
        Teams = new List<TeamData>();
        Drivers = new List<DriverData>();

        if (data == null || data.teams == null)
        {
            Debug.LogError("f1_2024.json is invalid or contains no teams.");
            return;
        }

        foreach (TeamJSON t in data.teams)
        {
            TeamData team = new TeamData();
            team.teamId = t.teamName.Replace(" ", "_").ToLower();
            team.displayName = t.teamName;
            team.colorHex = t.teamColor;

            List<string> driverIdList = new List<string>();

            foreach (DriverJSON d in t.drivers)
            {
                DriverData driver = new DriverData();
                driver.driverId = d.code.ToLower();
                driver.fullName = d.name;
                driver.carNumber = d.number;
                driver.teamId = team.teamId;
                driver.speed = d.speed;
                driver.cornering = d.cornering;
                driver.reliability = d.reliability;

                driverIdList.Add(driver.driverId);
                Drivers.Add(driver);
            }

            team.driverIds = driverIdList.ToArray();
            Teams.Add(team);
        }

        Debug.Log($"Loaded {Teams.Count} teams and {Drivers.Count} drivers successfully.");
    }
}
