using System;
using System.Collections.Generic;
using UnityEngine;

namespace MazenFootball
{
    [Serializable]
    public class TeamInfo
    {
        public string id;
        public string name;
        public string shortName;
        public string type; // governorate | district
        public string governorate;
        public string primaryColor;
        public string secondaryColor;
        public string pattern; // stripes | sash | halves | plain | checker | hoops

        public Color Primary => ParseColor(primaryColor, Color.red);
        public Color Secondary => ParseColor(secondaryColor, Color.white);

        private static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }
    }

    [Serializable]
    public class TeamDatabaseFile
    {
        public TeamInfo[] teams;
    }

    public static class TeamDatabase
    {
        private static List<TeamInfo> _all;

        public static List<TeamInfo> All
        {
            get
            {
                if (_all == null) Load();
                return _all;
            }
        }

        public static List<TeamInfo> ByType(string type)
        {
            var result = new List<TeamInfo>();
            foreach (TeamInfo team in All)
                if (team.type == type) result.Add(team);
            return result;
        }

        private static void Load()
        {
            _all = new List<TeamInfo>();
            TextAsset asset = Resources.Load<TextAsset>("Data/teams");
            if (asset != null)
            {
                TeamDatabaseFile file = JsonUtility.FromJson<TeamDatabaseFile>(asset.text);
                if (file != null && file.teams != null) _all.AddRange(file.teams);
            }

            if (_all.Count == 0)
            {
                Debug.LogWarning("Mazen football: teams.json not found in Resources/Data, using fallback teams.");
                _all.Add(new TeamInfo { id = "cairo", name = "القاهرة", shortName = "القاهرة", type = "governorate", governorate = "القاهرة", primaryColor = "#C8102E", secondaryColor = "#FFFFFF", pattern = "sash" });
                _all.Add(new TeamInfo { id = "giza", name = "الجيزة", shortName = "الجيزة", type = "governorate", governorate = "الجيزة", primaryColor = "#F2A900", secondaryColor = "#1B2A4A", pattern = "stripes" });
            }
        }
    }
}
