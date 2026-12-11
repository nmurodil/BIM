using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace ArchHelper.Setup
{
    /// <summary>
    /// ArchHelper plugini uchun o'rnatuvchi va o'chiruvchi dastur.
    /// ArchHelperSetup.exe     -> o'rnatadi.
    /// ArchHelperUninstall.exe -> o'chiradi.
    /// </summary>
    internal static class Program
    {
        private const string PluginName = "BIM";
        private const string DisplayName = "BIM for Revit";
        private const string Version = "1.0.0";
        private const string Publisher = "Murod1l";
        private const string RevitVersion = "2027";

        private static string AddinsFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Autodesk", "Revit", "Addins", RevitVersion);

        private static string InstallFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            PluginName);

        private static string UninstallerPath => Path.Combine(InstallFolder, "BIM-uninstall.exe");

        private const string UninstallKeyPath =
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BIM_Revit2027";

        private static bool _silent;

        private static string LogPath => Path.Combine(Path.GetTempPath(), "ArchHelperSetup.log");

        [STAThread]
        private static int Main(string[] args)
        {
            _silent = args.Any(arg => arg.Equals("--silent", StringComparison.OrdinalIgnoreCase));

            try
            {
                int result = IsUninstallMode(args) ? Uninstall() : Install();
                Log("Tugadi. Kod: " + result);
                return result;
            }
            catch (Exception ex)
            {
                Log("XATO: " + ex);
                ShowError(ex.Message);
                return 1;
            }
        }

        private static void Log(string text)
        {
            if (!_silent)
            {
                return;
            }

            try
            {
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + text + Environment.NewLine);
            }
            catch (Exception)
            {
                // Log yozilmasa ham davom etamiz.
            }
        }

        private static void ShowInfo(string text)
        {
            Log(text);
            if (_silent)
            {
                return;
            }

            WinForms.MessageBox.Show(text, DisplayName, WinForms.MessageBoxButtons.OK, WinForms.MessageBoxIcon.Information);
        }

        private static bool Confirm(string text)
        {
            if (_silent)
            {
                Log("Avtomatik tasdiqlandi: " + text);
                return true;
            }

            return WinForms.MessageBox.Show(text, DisplayName, WinForms.MessageBoxButtons.YesNo, WinForms.MessageBoxIcon.Question)
                == WinForms.DialogResult.Yes;
        }

        private static bool IsUninstallMode(string[] args)
        {
            if (args.Any(arg => arg.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            string? exePath = Environment.ProcessPath;
            if (exePath is null)
            {
                return false;
            }

            string exeName = Path.GetFileNameWithoutExtension(exePath);
            return exeName.Contains("uninstall", StringComparison.OrdinalIgnoreCase);
        }

        private static int Install()
        {
            if (IsRevitRunning())
            {
                ShowError("Revit hozir ochiq.\n\nAvval Revit ni yoping, keyin o'rnatuvchini qayta ishga tushiring.");
                return 1;
            }

            Directory.CreateDirectory(AddinsFolder);
            Directory.CreateDirectory(InstallFolder);

            ExtractResource("ArchHelper.dll", Path.Combine(AddinsFolder, "ArchHelper.dll"));
            ExtractResource("ArchHelper.addin", Path.Combine(AddinsFolder, "ArchHelper.addin"));

            CopySelfAsUninstaller();

            WriteUninstallKey();

            ShowInfo(
                "BIM o'rnatildi.\n\n" +
                "Fayllar: " + AddinsFolder + "\n\n" +
                "Endi Revit ni oching. Yuqori lentada (ribbon) \"BIM\" tabi o'zi chiqadi.\n" +
                "\"Sheets PDF\" tugmasi barcha sheetlarni bitta PDF qiladi.\n" +
                "\"Kutubxona\" tugmasi papkadagi oilalarni rasmi bilan ko'rsatadi.");

            return 0;
        }

        private static int Uninstall()
        {
            if (IsRevitRunning())
            {
                ShowError("Revit hozir ochiq.\n\nAvval Revit ni yoping, keyin o'chiruvchini qayta ishga tushiring.");
                return 1;
            }

            if (!Confirm("BIM Revit dan o'chirilsinmi?"))
            {
                return 0;
            }

            DeleteFile(Path.Combine(AddinsFolder, "ArchHelper.dll"));
            DeleteFile(Path.Combine(AddinsFolder, "ArchHelper.addin"));

            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(UninstallKeyPath, true))
            {
                key?.Dispose();
            }

            Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);

            ShowInfo("BIM o'chirildi.");

            ScheduleFolderDelete(InstallFolder);
            return 0;
        }

        /// <summary>O'zini o'chiruvchi exe sifatida nusxalaydi.</summary>
        private static void CopySelfAsUninstaller()
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
            {
                throw new InvalidOperationException("Dastur yo'li topilmadi.");
            }

            if (string.Equals(
                    Path.GetFullPath(exePath),
                    Path.GetFullPath(UninstallerPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            File.Copy(exePath, UninstallerPath, true);
        }

        private static void WriteUninstallKey()
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath, true)
                ?? throw new InvalidOperationException("Registry yozilmadi.");

            key.SetValue("DisplayName", DisplayName);
            key.SetValue("DisplayVersion", Version);
            key.SetValue("Publisher", Publisher);
            key.SetValue("InstallLocation", InstallFolder);
            key.SetValue("DisplayIcon", UninstallerPath);
            key.SetValue("UninstallString", "\"" + UninstallerPath + "\"");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);

            string estimatedSize = (new FileInfo(UninstallerPath).Length / 1024)
                .ToString(CultureInfo.InvariantCulture);
            key.SetValue("EstimatedSize", estimatedSize, RegistryValueKind.DWord);
        }

        private static void ExtractResource(string resourceName, string targetPath)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using Stream? stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException("Resurs topilmadi: " + resourceName);

            using FileStream file = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None);
            stream.CopyTo(file);
        }

        private static void DeleteFile(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        /// <summary>Dastur yopilgandan keyin o'z papkasini o'chiradi.</summary>
        private static void ScheduleFolderDelete(string folder)
        {
            if (!Directory.Exists(folder))
            {
                return;
            }

            string quotedFolder = "\"" + folder + "\"";
            Process.Start(new ProcessStartInfo(
                "cmd.exe",
                "/c timeout /t 3 /nobreak >nul & rmdir /s /q " + quotedFolder)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
            });
        }

        private static bool IsRevitRunning()
        {
            return Process.GetProcesses()
                .Any(process =>
                {
                    try
                    {
                        // Faqat Revit.exe. "RevitAccelerator" kabi fon xizmatlari hisobga olinmaydi.
                        return process.ProcessName.Equals("Revit", StringComparison.OrdinalIgnoreCase);
                    }
                    catch (Exception)
                    {
                        return false;
                    }
                });
        }

        private static void ShowError(string text)
        {
            Log("XATO: " + text);
            if (_silent)
            {
                return;
            }

            WinForms.MessageBox.Show(
                text,
                DisplayName,
                WinForms.MessageBoxButtons.OK,
                WinForms.MessageBoxIcon.Warning);
        }
    }
}
