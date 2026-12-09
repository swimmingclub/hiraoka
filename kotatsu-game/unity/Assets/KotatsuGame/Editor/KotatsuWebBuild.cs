using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.Build;
#endif

namespace KotatsuGame.EditorTools
{
    /// <summary>
    /// Web build for embedding in your own site, playable on phones and PCs.
    ///
    /// Menu:
    ///   Kotatsu / Web設定を適用 (スマホ+PC)       ... Player Settings only
    ///   Kotatsu / Webビルド (どのサーバーでも動く)   ... gzip + decompression fallback  → Builds/Web
    ///   Kotatsu / Webビルド (Brotli・最小サイズ)     ... Brotli, needs HTTPS + server headers → Builds/WebBrotli
    ///
    /// Command line (CI / no Editor window):
    ///   Unity -batchmode -quit -projectPath . -buildTarget WebGL
    ///         -executeMethod KotatsuGame.EditorTools.KotatsuWebBuild.BuildFromCommandLine
    ///         [-buildPath Builds/Web] [-brotli]
    /// </summary>
    public static class KotatsuWebBuild
    {
        public const string TemplateName = "Kotatsu";
        const string DefaultPath = "Builds/Web";
        const string BrotliPath = "Builds/WebBrotli";

        [MenuItem("Kotatsu/Web設定を適用 (スマホ+PC)", priority = 20)]
        public static void ApplyMenu() => Apply(false);

        [MenuItem("Kotatsu/Webビルド (どのサーバーでも動く)", priority = 21)]
        public static void BuildMenu() => Build(DefaultPath, false, true);

        [MenuItem("Kotatsu/Webビルド (Brotli・最小サイズ)", priority = 22)]
        public static void BuildBrotliMenu() => Build(BrotliPath, true, true);

        public static void BuildFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool brotli = args.Contains("-brotli");
            string path = brotli ? BrotliPath : DefaultPath;
            int i = Array.IndexOf(args, "-buildPath");
            if (i >= 0 && i + 1 < args.Length) path = args[i + 1];
            bool ok = Build(path, brotli, false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// Player Settings for a small, fast web build that runs on iOS / Android browsers and desktop.
        /// brotli=false: gzip + decompression fallback. Works on any host, even one where you cannot set
        ///   response headers (GitHub Pages, rental servers, plain http). Slightly slower first load.
        /// brotli=true: smallest download, but the server must send "Content-Encoding: br" and the page
        ///   must be served over HTTPS, otherwise the game does not start.
        /// </summary>
        public static void Apply(bool brotli)
        {
            KotatsuSetup.Setup(); // materials, scene, build scene list

            // --- compression / loading ---
            PlayerSettings.WebGL.compressionFormat = brotli ? WebGLCompressionFormat.Brotli : WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = !brotli;
            PlayerSettings.WebGL.dataCaching = true;         // 2回目以降はブラウザのキャッシュから即起動
            PlayerSettings.WebGL.nameFilesAsHashes = true;   // 更新時に古いキャッシュを掴まない
            PlayerSettings.WebGL.template = "PROJECT:" + TemplateName;

            // --- size ---
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            SetStatic(typeof(PlayerSettings.WebGL), "debugSymbolMode", "Off"); // Unity 2022+
            SetStatic(typeof(PlayerSettings.WebGL), "debugSymbols", false);    // Unity 2021
            SetStatic(typeof(PlayerSettings.WebGL), "showDiagnostics", false);
#if UNITY_2021_2_OR_NEWER
            var target = NamedBuildTarget.WebGL;
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High); // reflection targets are kept by link.xml
#else
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High);
#endif
#if UNITY_2022_1_OR_NEWER
            PlayerSettings.SetIl2CppCodeGeneration(target, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
#endif
            // Release code optimisation lives in the WebGL extension assembly; set it by reflection so
            // this file compiles even when the WebGL module is not installed.
            SetWebGLUserBuildSetting("codeOptimization", "DiskSizeLTO", "DiskSize", "Size");

            // --- memory: start small (old iPhones kill tabs that grab too much), grow as the world streams in ---
            SetStatic(typeof(PlayerSettings.WebGL), "initialMemorySize", 64);
            SetStatic(typeof(PlayerSettings.WebGL), "memoryGrowthMode", "Geometric");
            SetStatic(typeof(PlayerSettings.WebGL), "maximumMemorySize", 1024);
            SetStatic(typeof(PlayerSettings.WebGL), "memorySize", 256); // Unity 2021 (no growth settings there)

            // --- graphics: WebGL 2 only (WebGPU is still experimental on phones) ---
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

            // --- player ---
            PlayerSettings.runInBackground = false;   // タブを隠したら止まる(電池・発熱対策)
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "My project")
                PlayerSettings.productName = "回転コタツ";
#if UNITY_6000_0_OR_NEWER
            PlayerSettings.SplashScreen.show = false; // Unity 6 は Personal でもスプラッシュを消せる
#endif

            AssetDatabase.SaveAssets();
            Debug.Log("[Kotatsu] Web settings applied (" + (brotli ? "Brotli" : "gzip + fallback") + ")\n"
                + "  compression = " + PlayerSettings.WebGL.compressionFormat
                + ", fallback = " + PlayerSettings.WebGL.decompressionFallback + "\n"
                + "  template = " + PlayerSettings.WebGL.template
                + ", exceptions = " + PlayerSettings.WebGL.exceptionSupport + "\n"
                + "  stripEngineCode = " + PlayerSettings.stripEngineCode
                + ", dataCaching = " + PlayerSettings.WebGL.dataCaching);
        }

        public static bool Build(string outPath, bool brotli, bool interactive)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                const string msg = "WebGL Build Support がインストールされていません。Unity Hub → インストール → 歯車 → モジュールを加える → Web Build Support を追加してください。";
                Debug.LogError("[Kotatsu] " + msg);
                if (interactive) EditorUtility.DisplayDialog("回転コタツ", msg, "OK");
                return false;
            }

            Apply(brotli);

            if (Directory.Exists(outPath)) Directory.Delete(outPath, true);
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = outPath,
                target = BuildTarget.WebGL,
#if UNITY_2021_2_OR_NEWER
                targetGroup = BuildTargetGroup.WebGL,
#endif
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary sum = report.summary;
            if (sum.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Kotatsu] Web build failed: " + sum.result + " (" + sum.totalErrors + " errors)");
                return false;
            }

            WriteServerConfig(outPath, brotli);
            string full = Path.GetFullPath(outPath);
            Debug.Log("[Kotatsu] Web build OK → " + full + "  (" + (sum.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, "
                + sum.totalTime.TotalSeconds.ToString("0") + " s)\n"
                + "このフォルダを丸ごとサイトにアップロードし、index.html を開くか iframe で埋め込んでください (embed-example.html 参照)。");
            if (interactive) EditorUtility.RevealInFinder(Path.Combine(full, "index.html"));
            return true;
        }

        /// <summary>
        /// Apache (.htaccess) rules that send the right Content-Encoding / Content-Type, and an IIS
        /// web.config that lets IIS serve the unknown file extensions at all (it answers 404 otherwise).
        /// With gzip + fallback the headers are optional (the game also runs without them, the browser
        /// just decompresses in JavaScript). With Brotli they are required; on IIS that needs the
        /// URL Rewrite module, which is not set up here.
        /// </summary>
        static void WriteServerConfig(string outPath, bool brotli)
        {
            string ext = brotli ? "br" : "unityweb";
            string enc = brotli ? "br" : "gzip";
            var ht = new StringBuilder();
            ht.AppendLine("# 回転コタツ: Unity Web build server settings (Apache / most rental servers)");
            ht.AppendLine("# Upload this file together with index.html. Safe to delete if your server ignores .htaccess.");
            ht.AppendLine("<IfModule mod_mime.c>");
            ht.AppendLine("  AddType application/wasm .wasm");
            ht.AppendLine("</IfModule>");
            ht.AppendLine("<IfModule mod_headers.c>");
            ht.AppendLine("  <FilesMatch \"\\." + ext + "$\">");
            ht.AppendLine("    Header set Content-Encoding " + enc);
            ht.AppendLine("    Header set Content-Type application/octet-stream");
            ht.AppendLine("  </FilesMatch>");
            ht.AppendLine("  <FilesMatch \"\\.js\\." + ext + "$\">");
            ht.AppendLine("    Header set Content-Type application/javascript");
            ht.AppendLine("  </FilesMatch>");
            ht.AppendLine("  <FilesMatch \"\\.wasm\\." + ext + "$\">");
            ht.AppendLine("    Header set Content-Type application/wasm");
            ht.AppendLine("  </FilesMatch>");
            ht.AppendLine("</IfModule>");
            ht.AppendLine("<IfModule mod_deflate.c>");
            ht.AppendLine("  SetEnvIfNoCase Request_URI \"\\." + ext + "$\" no-gzip dont-vary");
            ht.AppendLine("</IfModule>");
            File.WriteAllText(Path.Combine(outPath, ".htaccess"), ht.ToString(), new UTF8Encoding(false));

            string wc =
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                "<!-- 回転コタツ: IIS / Azure server settings -->\n" +
                "<configuration>\n" +
                "  <system.webServer>\n" +
                "    <staticContent>\n" +
                "      <remove fileExtension=\".wasm\" /><mimeMap fileExtension=\".wasm\" mimeType=\"application/wasm\" />\n" +
                "      <remove fileExtension=\"." + ext + "\" /><mimeMap fileExtension=\"." + ext + "\" mimeType=\"application/octet-stream\" />\n" +
                "    </staticContent>\n" +
                "  </system.webServer>\n" +
                "</configuration>\n";
            File.WriteAllText(Path.Combine(outPath, "web.config"), wc, new UTF8Encoding(false));
        }

        // ---- reflection helpers (settings that moved between Unity versions) ----

        static void SetStatic(Type type, string name, object value)
        {
            var p = type.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (p == null || !p.CanWrite) return;
            try
            {
                object v = p.PropertyType.IsEnum ? Enum.Parse(p.PropertyType, value.ToString(), true)
                                                 : Convert.ChangeType(value, p.PropertyType);
                p.SetValue(null, v);
            }
            catch (Exception e) { Debug.LogWarning("[Kotatsu] Could not set " + name + ": " + e.Message); }
        }

        static void SetWebGLUserBuildSetting(string name, params string[] candidates)
        {
            Type t = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType("UnityEditor.WebGL.UserBuildSettings", false);
                if (t != null) break;
            }
            var p = t?.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (p == null || !p.CanWrite || !p.PropertyType.IsEnum) return;
            foreach (var c in candidates)
            {
                if (!Enum.GetNames(p.PropertyType).Contains(c)) continue;
                p.SetValue(null, Enum.Parse(p.PropertyType, c));
                return;
            }
        }
    }
}
