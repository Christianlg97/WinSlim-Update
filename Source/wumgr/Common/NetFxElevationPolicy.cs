using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace wumgr
{
    // Las actualizaciones .NET Framework de 26H2 (componentes 4.0.15928) cambian
    // atributos de las claves ClickOnce de dfsvc.exe; si una imagen aligerada las
    // borro, CBS revierte la instalacion con 0x800F0922. Valores tomados de los
    // manifiestos amd64/wow64_dfsvc de WinSxS. Solo se crean claves ausentes.
    static class NetFxElevationPolicy
    {
        const string Policy64 = @"SOFTWARE\Microsoft\Internet Explorer\Low Rights\ElevationPolicy\";
        const string Policy32 = @"SOFTWARE\Wow6432Node\Microsoft\Internet Explorer\Low Rights\ElevationPolicy\";
        const string ClickOnceClsid = "{20FD4E26-8E0F-4F73-A0E0-F27B8C57BE6F}";

        public static bool IsNetFrameworkUpdate(string title)
        {
            return title != null && title.IndexOf(".NET Framework", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static List<string> RestoreMissingKeys()
        {
            if (!Environment.Is64BitOperatingSystem)
                return new List<string>();
            using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                return RestoreMissingKeys(hklm, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        }

        // root permite comprobar la logica en una rama temporal sin tocar HKLM.
        public static List<string> RestoreMissingKeys(RegistryKey root, string windowsPath)
        {
            string net64 = Path.Combine(windowsPath, @"Microsoft.NET\Framework64\v4.0.30319\");
            string net32 = Path.Combine(windowsPath, @"Microsoft.NET\Framework\v4.0.30319\");
            List<string> restored = new List<string>();
            RestoreKey(root, Policy64 + "{1F1E561D-AF17-4510-B996-351BBA0862A7}", null, restored);
            RestoreKey(root, Policy64 + "{C8999AEC-AECE-4E27-9BCB-5358B13F9FF9}", net64, restored);
            RestoreKey(root, Policy32 + "{C8999AED-AECE-4E27-9BCB-5358B13F9FF9}", net64, restored);
            RestoreKey(root, Policy32 + "{C8999AEC-AECE-4E27-9BCB-5358B13F9FF9}", net32, restored);
            RestoreKey(root, Policy32 + "{1F1E561D-AF17-4510-B996-351BBA0862A7}", null, restored);
            return restored;
        }

        // appPath null = clave del objeto COM de ClickOnce (CLSID); si no, entrada de dfsvc.exe.
        static void RestoreKey(RegistryKey root, string path, string appPath, List<string> restored)
        {
            using (RegistryKey existing = root.OpenSubKey(path))
            {
                if (existing != null)
                    return;
            }
            using (RegistryKey key = root.CreateSubKey(path))
            {
                if (appPath == null)
                    key.SetValue("CLSID", ClickOnceClsid, RegistryValueKind.String);
                else
                {
                    key.SetValue("AppName", "dfsvc.exe", RegistryValueKind.String);
                    key.SetValue("AppPath", appPath, RegistryValueKind.String);
                }
                key.SetValue("Policy", 3, RegistryValueKind.DWord);
            }
            restored.Add(path);
        }
    }
}
