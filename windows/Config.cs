using Microsoft.Win32;

namespace SPITidesSaver
{
    // Screen saver settings, kept in HKEY_CURRENT_USER\Software\SPI Tides Screen Saver.
    class Config
    {
        const string Key = @"Software\SPI Tides Screen Saver";
        public const string Site = "https://tides.kiteboardokoboji.com/";

        public string Location = "spi";   // "spi" = South Padre Island, "spirit" = Big Spirit Lake
        public bool AllScreens = true;    // show the app on every monitor (otherwise extra monitors go black)

        public string Url => Site + "?loc=" + Location;

        public static Config Load()
        {
            var c = new Config();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
                {
                    if (k != null)
                    {
                        string loc = k.GetValue("Location") as string;
                        if (loc == "spi" || loc == "spirit") c.Location = loc;
                        if (k.GetValue("AllScreens") is int a) c.AllScreens = a != 0;
                    }
                }
            }
            catch { }
            return c;
        }

        public void Save()
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key))
            {
                k.SetValue("Location", Location);
                k.SetValue("AllScreens", AllScreens ? 1 : 0, RegistryValueKind.DWord);
            }
        }
    }
}
