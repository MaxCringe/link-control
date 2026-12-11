using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace LinkControl.Core
{
    internal sealed class AppConfig
    {
        public string Relay = "wss://link-control-relay.appleiiddd.workers.dev";
        public string Site = "https://link-control.vercel.app";
        public string ProPrice = "$1";
        public bool ForcePro;

        private static string CachePath
        {
            get
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkControl");
                Directory.CreateDirectory(root);
                return Path.Combine(root, "config.cache.json");
            }
        }

        public static AppConfig Load()
        {
            AppConfig config = new AppConfig();

            string json = TryFetch();
            if (string.IsNullOrEmpty(json))
            {
                try
                {
                    if (File.Exists(CachePath)) json = File.ReadAllText(CachePath);
                }
                catch (Exception) { }
            }

            if (!string.IsNullOrEmpty(json))
            {
                Apply(config, json);
                try { File.WriteAllText(CachePath, json, Encoding.UTF8); } catch (Exception) { }
            }
            return config;
        }

        private static string TryFetch()
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://link-control.vercel.app/config.json");
                request.Timeout = 2500;
                request.ReadWriteTimeout = 2500;
                request.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Apply(AppConfig config, string json)
        {
            string relay = Extract(json, "relay");
            if (!string.IsNullOrEmpty(relay)) config.Relay = relay;

            string site = Extract(json, "site");
            if (!string.IsNullOrEmpty(site)) config.Site = site.TrimEnd('/');

            string price = Extract(json, "proPrice");
            if (!string.IsNullOrEmpty(price)) config.ProPrice = price;

            Match forcePro = Regex.Match(json, "\"forcePro\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
            if (forcePro.Success) config.ForcePro = forcePro.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private static string Extract(string json, string key)
        {
            Match match = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : null;
        }
    }
}
