using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace ControlePC
{
    /// <summary>Valores do config.ini. Tudo que faltar ou for inválido fica no padrão.</summary>
    class Config
    {
        public double FastSpeed = 1800, SlowSpeed = 350, DeadZone = 0.15, Curve = 2.0;
        public int HoldY = 800, HoldView = 600, HoldPause = 1000, VolumeRepeat = 120, ScrollRepeat = 60;
        public bool StartWithWindows = true, PauseInGames = true, SilenceGameBar = true, SpaceInBrowser = false, FastOnRight = false;
        public List<string> Browsers = new List<string> { "brave", "chrome", "msedge", "firefox", "opera" };
        public List<string> AlwaysPause = new List<string>();
        public List<string> NeverPause = new List<string>();

        public static string FilePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini"); }
        }

        public static Config Load()
        {
            try { return Parse(File.ReadAllText(FilePath)); }
            catch (IOException) { return new Config(); }
            catch (UnauthorizedAccessException) { return new Config(); }
        }

        /// <summary>Recria o arquivo a partir do modelo embutido, se ele não existir.</summary>
        public static void EnsureFile()
        {
            if (File.Exists(FilePath)) return;
            using (Stream model = Assembly.GetExecutingAssembly().GetManifestResourceStream("config.ini"))
            using (FileStream file = File.Create(FilePath))
                model.CopyTo(file);
        }

        public static void SaveStartWithWindows(bool on)
        {
            EnsureFile();
            string text = SetValue(File.ReadAllText(FilePath), "geral", "iniciar_com_windows", on ? "sim" : "nao");
            File.WriteAllText(FilePath, text, new UTF8Encoding(false));
        }

        public static Config Parse(string text)
        {
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Split(';')[0];
                int eq = line.IndexOf('=');
                if (eq > 0) v[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }

            Config c = new Config();
            c.FastSpeed = Number(v, "velocidade_rapida", c.FastSpeed, 1, 20000);
            c.SlowSpeed = Number(v, "velocidade_precisa", c.SlowSpeed, 1, 20000);
            c.DeadZone = Number(v, "zona_morta", c.DeadZone, 0, 0.9);
            c.Curve = Number(v, "curva", c.Curve, 0.2, 10);
            c.HoldY = (int)Number(v, "segurar_Y_ms", c.HoldY, 100, 10000);
            c.HoldView = (int)Number(v, "segurar_View_ms", c.HoldView, 100, 10000);
            c.HoldPause = (int)Number(v, "segurar_pausa_ms", c.HoldPause, 100, 10000);
            c.VolumeRepeat = (int)Number(v, "repeticao_volume_ms", c.VolumeRepeat, 10, 10000);
            c.ScrollRepeat = (int)Number(v, "repeticao_rolagem_ms", c.ScrollRepeat, 10, 10000);
            c.StartWithWindows = YesNo(v, "iniciar_com_windows", c.StartWithWindows);
            c.PauseInGames = YesNo(v, "pausar_em_jogos", c.PauseInGames);
            c.SilenceGameBar = YesNo(v, "silenciar_gamebar", c.SilenceGameBar);
            string side;
            c.FastOnRight = v.TryGetValue("cursor_rapido", out side) && side.Equals("direito", StringComparison.OrdinalIgnoreCase);
            string x;
            c.SpaceInBrowser = v.TryGetValue("x_no_navegador", out x) &&
                (x.Equals("espaco", StringComparison.OrdinalIgnoreCase) || x.Equals("espaço", StringComparison.OrdinalIgnoreCase));
            List<string> browsers = Names(v, "navegadores");
            if (browsers.Count > 0) c.Browsers = browsers;
            c.AlwaysPause = Names(v, "sempre_pausar");
            c.NeverPause = Names(v, "nunca_pausar");
            return c;
        }

        /// <summary>Troca um valor sem mexer nos comentários nem no resto do arquivo.</summary>
        public static string SetValue(string text, string section, string key, string value)
        {
            Regex line = new Regex(@"^([ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*)[^;\r\n]*?([ \t]*(?:;[^\r\n]*)?)(?=\r|\n|\z)",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);
            if (line.IsMatch(text)) return line.Replace(text, "${1}" + value + "${2}");

            Regex header = new Regex(@"^[ \t]*\[" + Regex.Escape(section) + @"\][^\r\n]*(\r?\n|\z)", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            Match m = header.Match(text);
            if (m.Success && m.Groups[1].Length > 0)
                return text.Insert(m.Index + m.Length, key + "=" + value + "\r\n");
            return text + "\r\n[" + section + "]\r\n" + key + "=" + value + "\r\n";
        }

        static double Number(Dictionary<string, string> v, string key, double fallback, double min, double max)
        {
            string s; double n;
            if (!v.TryGetValue(key, out s)) return fallback;
            if (!double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out n)) return fallback;
            return n >= min && n <= max ? n : fallback;   // NaN também cai no padrão
        }

        static bool YesNo(Dictionary<string, string> v, string key, bool fallback)
        {
            string s;
            if (!v.TryGetValue(key, out s)) return fallback;
            switch (s.ToLowerInvariant())
            {
                case "sim": case "1": return true;
                case "nao": case "não": case "0": return false;
                default: return fallback;
            }
        }

        static List<string> Names(Dictionary<string, string> v, string key)
        {
            List<string> names = new List<string>();
            string s;
            if (!v.TryGetValue(key, out s)) return names;
            foreach (string part in s.Split(','))
            {
                string name = part.Trim().ToLowerInvariant();
                if (name.EndsWith(".exe")) name = name.Substring(0, name.Length - 4);
                if (name.Length > 0) names.Add(name);
            }
            return names;
        }
    }
}
