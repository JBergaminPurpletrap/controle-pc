using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace ControlePC
{
    /// <summary>
    /// Resposta a algo que mexe no Windows. Default: nada foi dito, vale o padrão.
    /// Unknown: não deu para ler ou entender, então nada pode ser mudado.
    /// </summary>
    enum Choice { Default, Yes, No, Unknown }

    /// <summary>Valores do config.ini. O que faltar ou for inválido fica no padrão, e o inválido é listado em Problems.</summary>
    class Config
    {
        public double FastSpeed = 1800, SlowSpeed = 350, DeadZone = 0.15, Curve = 2.0;
        public int HoldY = 800, HoldView = 600, HoldPause = 1000, VolumeRepeat = 120, ScrollRepeat = 60;
        public bool PauseInGames = true, SpaceInBrowser = false, FastOnRight = false, CloseFullscreen = false;
        public Choice StartWithWindows = Choice.Default, SilenceGameBar = Choice.Default;
        public List<string> Browsers = new List<string> { "brave", "chrome", "msedge", "firefox", "opera" };
        public List<string> AlwaysPause = new List<string>();
        public List<string> NeverPause = new List<string>();

        /// <summary>Linhas ignoradas, em texto para o usuário.</summary>
        public List<string> Problems = new List<string>();
        /// <summary>O arquivo existe, mas o Windows não deixou ler.</summary>
        public bool Unreadable;

        public static string FilePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini"); }
        }

        public static Config Load() { return Load(FilePath); }

        public static Config Load(string path)
        {
            try { return Parse(Decode(File.ReadAllBytes(path))); }
            catch (FileNotFoundException) { return new Config(); }   // primeira vez
            catch (DirectoryNotFoundException) { return new Config(); }
            catch (IOException) { return NotRead(); }
            catch (UnauthorizedAccessException) { return NotRead(); }
        }

        static Config NotRead()
        {
            Config c = new Config();
            c.Unreadable = true;
            c.StartWithWindows = c.SilenceGameBar = Choice.Unknown;
            return c;
        }

        /// <summary>UTF-8 ou UTF-16; se não for nenhum, é o ANSI de editores antigos.</summary>
        static string Decode(byte[] bytes)
        {
            try
            {
                using (StreamReader reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, true), true))
                    return reader.ReadToEnd();
            }
            catch (DecoderFallbackException) { return Encoding.Default.GetString(bytes); }
        }

        public static string Model
        {
            get
            {
                using (StreamReader reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("config.ini")))
                    return reader.ReadToEnd();
            }
        }

        /// <summary>Recria o arquivo a partir do modelo embutido, se ele não existir, já com "nao" no que foi recusado.</summary>
        public static void EnsureFile(string path, IEnumerable<string> refused)
        {
            if (File.Exists(path)) return;
            string text = Model;
            foreach (string option in refused) text = SetValue(text, "geral", option, "nao");
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        public static void SaveStartWithWindows(string path, bool on, IEnumerable<string> refused)
        {
            EnsureFile(path, refused);
            string text = SetValue(Decode(File.ReadAllBytes(path)), "geral", Setup.StartOption, on ? "sim" : "nao");
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        public static Config Parse(string text)
        {
            Config c = new Config();
            Reader r = new Reader(text, c.Problems);
            c.FastSpeed = r.Number("velocidade_rapida", c.FastSpeed, 50, 20000);
            c.SlowSpeed = r.Number("velocidade_precisa", c.SlowSpeed, 50, 20000);
            c.DeadZone = r.Number("zona_morta", c.DeadZone, 0, 0.9);
            c.Curve = r.Number("curva", c.Curve, 0.2, 10);
            c.FastOnRight = r.Word("cursor_rapido", "esquerdo", "direito");
            c.HoldY = (int)r.Number("segurar_Y_ms", c.HoldY, 100, 10000);
            c.HoldView = (int)r.Number("segurar_View_ms", c.HoldView, 100, 10000);
            c.HoldPause = (int)r.Number("segurar_pausa_ms", c.HoldPause, 100, 10000);
            c.VolumeRepeat = (int)r.Number("repeticao_volume_ms", c.VolumeRepeat, 10, 10000);
            c.ScrollRepeat = (int)r.Number("repeticao_rolagem_ms", c.ScrollRepeat, 10, 10000);
            c.StartWithWindows = r.YesNo(Setup.StartOption);
            c.SilenceGameBar = r.YesNo(Setup.GameBarOption);
            c.PauseInGames = r.YesNo("pausar_em_jogos", c.PauseInGames);
            c.CloseFullscreen = r.YesNo("fechar_tela_cheia", c.CloseFullscreen);
            c.SpaceInBrowser = r.Word("x_no_navegador", "midia", "espaco");
            List<string> browsers = r.Names("navegadores");
            if (browsers.Count > 0) c.Browsers = browsers;
            c.AlwaysPause = r.Names("sempre_pausar");
            c.NeverPause = r.Names("nunca_pausar");
            r.ReportUnknown();
            return c;
        }

        /// <summary>Troca um valor sem mexer nos comentários nem no resto do arquivo.</summary>
        public static string SetValue(string text, string section, string key, string value)
        {
            // Espaço aqui inclui o inseparável, que alguns editores e sites colocam.
            const string LineStart = @"(?<=\A|\r|\n)", Space = @"[^\S\r\n]*";
            Regex line = new Regex(LineStart + "(" + Space + Regex.Escape(key) + Space + "=" + Space + @")[^;\r\n]*?(" + Space + @"(?:;[^\r\n]*)?)(?=\r|\n|\z)",
                RegexOptions.IgnoreCase);
            if (line.IsMatch(text)) return line.Replace(text, "${1}" + value + "${2}");

            Regex header = new Regex(LineStart + Space + @"\[" + Regex.Escape(section) + @"\][^\r\n]*(\r\n|\n|\r|\z)", RegexOptions.IgnoreCase);
            Match m = header.Match(text);
            if (m.Success && m.Groups[1].Length > 0)
                return text.Insert(m.Index + m.Length, key + "=" + value + "\r\n");
            return text + "\r\n[" + section + "]\r\n" + key + "=" + value + "\r\n";
        }

        /// <summary>Lê as linhas "nome=valor" e anota o que não entendeu.</summary>
        class Reader
        {
            class Entry { public string Key, Value; public int Line; public bool Used; }

            static readonly Regex Comment = new Regex(@"(^|\s);.*");
            readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            readonly List<string> problems;

            public Reader(string text, List<string> problems)
            {
                this.problems = problems;
                string[] lines = text.Split(new string[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '[') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) { problems.Add("Linha " + (i + 1) + ": " + line + " (falta o nome ou o sinal de igual)"); continue; }
                    Entry e = new Entry();
                    e.Key = line.Substring(0, eq).Trim(); e.Value = line.Substring(eq + 1).Trim(); e.Line = i + 1;
                    entries[e.Key] = e;
                }
            }

            Entry Find(string key)
            {
                Entry e;
                if (!entries.TryGetValue(key, out e)) return null;
                e.Used = true;
                return e;
            }

            static string Clean(string value) { return value.Split(';')[0].Trim().Trim('"', '\'').Trim().ToLowerInvariant(); }

            void Report(Entry e, string expected)
            {
                problems.Add("Linha " + e.Line + ": " + e.Key + "=" + Comment.Replace(e.Value, "") + " (" + expected + ")");
            }

            public double Number(string key, double fallback, double min, double max)
            {
                Entry e = Find(key); double n;
                if (e == null) return fallback;
                if (double.TryParse(Clean(e.Value).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out n) && n >= min && n <= max) return n;
                Report(e, string.Format(CultureInfo.GetCultureInfo("pt-BR"), "use um número de {0} a {1}, sem ponto de milhar", min, max));
                return fallback;
            }

            public Choice YesNo(string key)
            {
                Entry e = Find(key);
                if (e == null) return Choice.Default;
                switch (Clean(e.Value))
                {
                    case "sim": case "s": case "1": case "true": case "on": case "yes": case "y": return Choice.Yes;
                    case "nao": case "não": case "n": case "0": case "false": case "off": case "no": return Choice.No;
                }
                Report(e, "use sim ou nao");
                return Choice.Unknown;
            }

            public bool YesNo(string key, bool fallback)
            {
                Choice choice = YesNo(key);
                return choice == Choice.Yes || choice != Choice.No && fallback;
            }

            /// <summary>True se for a segunda palavra. A primeira é o padrão.</summary>
            public bool Word(string key, string standard, string other)
            {
                Entry e = Find(key);
                if (e == null) return false;
                string word = Clean(e.Value).Replace('ç', 'c').Replace('í', 'i');
                if (word == other) return true;
                if (word != standard) Report(e, "use " + standard + " ou " + other);
                return false;
            }

            /// <summary>Aceita vírgula ou ponto e vírgula, com ou sem .exe, e também o caminho completo.</summary>
            public List<string> Names(string key)
            {
                List<string> names = new List<string>();
                Entry e = Find(key);
                if (e == null) return names;
                // Aqui o ";" só começa um comentário depois de um espaço: em "brave;chrome" ele separa.
                foreach (string part in Comment.Replace(e.Value, "").Split(',', ';'))
                {
                    string name = part.Trim().Trim('"', '\'').ToLowerInvariant();
                    name = name.Substring(name.LastIndexOfAny(new char[] { '\\', '/' }) + 1);
                    if (name.EndsWith(".exe")) name = name.Substring(0, name.Length - 4);
                    if (name.Length > 0) names.Add(name);
                }
                return names;
            }

            public void ReportUnknown()
            {
                foreach (Entry e in entries.Values)
                    if (!e.Used) problems.Add("Linha " + e.Line + ": " + e.Key + " (essa opção não existe)");
            }
        }
    }
}
