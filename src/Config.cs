using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace EyePet
{
    public sealed class AppConfig
    {
        public int WorkMinutes = 20;
        public int RestSeconds = 20;
        public bool Sound = true;
        public bool AllowSkip = true;
        public bool Strict = true;
        public const bool DefaultAutoStart = true;
        public bool AutoStart = DefaultAutoStart;
        internal bool NeedsAutoStartMigration { get; private set; }
        public double PetScale = 1.0;
        public bool HasPos = false;
        public double PosX = 0;
        public double PosY = 0;
        public bool PetHidden = false;

        public static string Folder
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(appData)) appData = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(appData, "EyePet");
            }
        }

        public static string FilePath { get { return Path.Combine(Folder, "config.json"); } }

        public AppConfig Clone()
        {
            return (AppConfig)MemberwiseClone();
        }

        public void Normalize()
        {
            if (WorkMinutes < 1) WorkMinutes = 1;
            if (WorkMinutes > 120) WorkMinutes = 120;
            if (RestSeconds < 5) RestSeconds = 5;
            if (RestSeconds > 300) RestSeconds = 300;
            if (PetScale < 0.6) PetScale = 0.6;
            if (PetScale > 1.8) PetScale = 1.8;
            if (double.IsNaN(PosX) || double.IsInfinity(PosX)) PosX = 0;
            if (double.IsNaN(PosY) || double.IsInfinity(PosY)) PosY = 0;
        }

        public static AppConfig Load()
        {
            AppConfig c = new AppConfig();
            try
            {
                if (!File.Exists(FilePath)) return c;
                string text = File.ReadAllText(FilePath, Encoding.UTF8);
                bool autoStartDefaultApplied = false;
                Regex rx = new Regex("\"(?<k>[A-Za-z]+)\"\\s*:\\s*(?:\"(?<s>[^\"]*)\"|(?<b>true|false)|(?<n>-?[0-9]+(?:\\.[0-9]+)?))");
                foreach (Match m in rx.Matches(text))
                {
                    string k = m.Groups["k"].Value;
                    bool isBool = m.Groups["b"].Success;
                    bool bv = isBool && m.Groups["b"].Value == "true";
                    double nv = 0;
                    if (m.Groups["n"].Success)
                        double.TryParse(m.Groups["n"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out nv);

                    switch (k)
                    {
                        case "workMinutes": c.WorkMinutes = (int)nv; break;
                        case "restSeconds": c.RestSeconds = (int)nv; break;
                        case "sound": c.Sound = bv; break;
                        case "allowSkip": c.AllowSkip = bv; break;
                        case "strict": c.Strict = bv; break;
                        case "autoStart": c.AutoStart = bv; break;
                        case "autoStartDefaultApplied": autoStartDefaultApplied = bv; break;
                        case "petScale": c.PetScale = nv; break;
                        case "hasPos": c.HasPos = bv; break;
                        case "posX": c.PosX = nv; break;
                        case "posY": c.PosY = nv; break;
                        case "petHidden": c.PetHidden = bv; break;
                    }
                }
                if (!autoStartDefaultApplied)
                {
                    c.AutoStart = DefaultAutoStart;
                    c.NeedsAutoStartMigration = true;
                }
            }
            catch
            {
            }
            c.Normalize();
            return c;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                List<string> lines = new List<string>();
                lines.Add("  \"workMinutes\": " + WorkMinutes);
                lines.Add("  \"restSeconds\": " + RestSeconds);
                lines.Add("  \"sound\": " + (Sound ? "true" : "false"));
                lines.Add("  \"allowSkip\": " + (AllowSkip ? "true" : "false"));
                lines.Add("  \"strict\": " + (Strict ? "true" : "false"));
                lines.Add("  \"autoStart\": " + (AutoStart ? "true" : "false"));
                lines.Add("  \"autoStartDefaultApplied\": true");
                lines.Add("  \"petScale\": " + PetScale.ToString("0.###", CultureInfo.InvariantCulture));
                lines.Add("  \"hasPos\": " + (HasPos ? "true" : "false"));
                lines.Add("  \"posX\": " + PosX.ToString("0.##", CultureInfo.InvariantCulture));
                lines.Add("  \"posY\": " + PosY.ToString("0.##", CultureInfo.InvariantCulture));
                lines.Add("  \"petHidden\": " + (PetHidden ? "true" : "false"));
                string json = "{\r\n" + string.Join(",\r\n", lines.ToArray()) + "\r\n}\r\n";
                File.WriteAllText(FilePath, json, new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }
}
