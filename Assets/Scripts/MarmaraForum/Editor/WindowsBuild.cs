using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Asama 10: tek tikla Windows surumu. Menu: Marmara Forum > Windows Build Al.
    ///
    /// Cikti: proje klasorundeki Build/ (git'e girmez):
    ///   MarmaraForum.exe (+ MarmaraForum_Data ve Unity dosyalari)  -> arkadaslara bu klasorun tamami verilir
    ///   Host.bat                 oyunu kurar (sen sunucu olursun)
    ///   Katil.bat                IP sorar, o oyuna katilir
    ///   Bot_Ekle.bat             IP sorar, o oyuna bir test botu ekler
    ///   Test_2/4/6/9_Oyuncu.bat  sen host olursun + 1/3/5/8 bot penceresi kendiliginden katilir
    /// </summary>
    static class WindowsBuild
    {
        const string Dir = "Build";
        const string Exe = "MarmaraForum.exe";

        [MenuItem("Marmara Forum/Windows Build Al")]
        static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                EditorUtility.DisplayDialog("Windows Build", "Bu Unity kurulumunda Windows build destegi yok.\n\nUnity Hub > Installs > (surumun) > Add modules > \"Windows Build Support\" ekleyip tekrar dene.", "Tamam");
                return;
            }

            NetworkPrefabs.Ensure(false);   // ag prefablari eksikse olustur (yoksa oyunda kimse dogmaz)
            AssetDatabase.SaveAssets();

            // pencere ayarlari: test pencereleri kucuk ve yan yana acilabilsin, arka planda da calissin
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.forceSingleInstance = false;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("Windows Build", "Build Settings'te etkin sahne yok (Assets/Scenes/SampleScene.unity ekli olmali).", "Tamam");
                return;
            }

            string exePath = Path.Combine(Dir, Exe);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });

            var sum = report.summary;
            if (sum.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Windows Build", $"Build basarisiz ({sum.result}), {sum.totalErrors} hata.\nAyrinti icin Console penceresine bak.", "Tamam");
                return;
            }

            WriteLaunchers();
            // test rehberi (proje klasorundeki Docs/) build'in yanina
            const string guide = "Docs/TEST_REHBERI.txt";
            if (File.Exists(guide)) File.Copy(guide, Path.Combine(Dir, "TEST_REHBERI.txt"), true);
            long bytes = Directory.GetFiles(Dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
            Debug.Log($"Marmara Forum: Windows build hazir -> {Path.GetFullPath(exePath)} ({bytes / (1024 * 1024)} MB, {sum.totalTime.TotalSeconds:0} sn)");
            EditorUtility.RevealInFinder(Path.GetFullPath(exePath));
            EditorUtility.DisplayDialog("Windows Build",
                $"Build hazir: {bytes / (1024 * 1024)} MB\n{Path.GetFullPath(Dir)}\n\n" +
                "Test icin Test_4_Oyuncu.bat gibi bir dosyaya cift tikla.\nArkadaslarina Build klasorunun TAMAMINI ver (sadece .exe yetmez).", "Tamam");
        }

        // ------------------------------------------------------------------ baslatici .bat dosyalari

        static void WriteLaunchers()
        {
            const string head = "@echo off\r\nchcp 65001 >nul\r\ncd /d \"%~dp0\"\r\n";
            const string bot = "start \"\" \"" + Exe + "\" -join {0} -joindelay {1} -bot -screen-fullscreen 0 -screen-width 480 -screen-height 270\r\n";
            const string askIp =
                "set IP=\r\n" +
                "set /p IP=Host'un IP adresi (bos birakirsan 127.0.0.1): \r\n" +
                "if \"%IP%\"==\"\" set IP=127.0.0.1\r\n";

            Write("Host.bat", head +
                "rem Oyunu kurar: sen hem sunucu hem oyuncu olursun. Arkadaslarin IP adresinle katilir.\r\n" +
                "start \"\" \"" + Exe + "\" -host\r\n");

            Write("Katil.bat", head +
                "rem Bir arkadasinin kurdugu oyuna katilir.\r\n" + askIp +
                "start \"\" \"" + Exe + "\" -join %IP%\r\n");

            Write("Bot_Ekle.bat", head +
                "rem Calisan bir oyuna kendi kendine oynayan bir test botu ekler (kucuk pencere).\r\n" + askIp +
                string.Format(bot, "%IP%", "0"));

            foreach (int players in new[] { 2, 4, 6, 9 })
            {
                var sb = new StringBuilder(head);
                sb.Append($"rem {players} oyunculu test: sen host olursun, {players - 1} bot penceresi kendiliginden katilir.\r\n");
                sb.Append("rem Botlar kucuk pencerelerde, dusuk grafikle ve sessiz calisir. Kapatmak icin pencereleri kapat.\r\n");
                sb.Append("start \"\" \"" + Exe + "\" -host -screen-fullscreen 0 -screen-width 1280 -screen-height 720\r\n");
                sb.Append("timeout /t 3 /nobreak >nul\r\n");
                for (int i = 1; i < players; i++)
                {
                    sb.Append(string.Format(bot, "127.0.0.1", 3 + i));
                    sb.Append("timeout /t 1 /nobreak >nul\r\n");
                }
                Write($"Test_{players}_Oyuncu.bat", sb.ToString());
            }
        }

        static void Write(string name, string text) =>
            File.WriteAllText(Path.Combine(Dir, name), text, new UTF8Encoding(false));
    }
}
