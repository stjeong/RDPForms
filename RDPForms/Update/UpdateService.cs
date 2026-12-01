using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace RDPForms.Update
{
    [DataContract]
    public class GitHubRelease
    {
        [DataMember(Name = "tag_name")] public string TagName { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "body")] public string Body { get; set; }
        [DataMember(Name = "html_url")] public string HtmlUrl { get; set; }
        [DataMember(Name = "assets")] public List<GitHubAsset> Assets { get; set; }

        public Version Version => UpdateService.ParseVersion(TagName);

        public GitHubAsset FindAsset(string extension)
        {
            return Assets?.FirstOrDefault(a => a.Name.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
        }
    }

    [DataContract]
    public class GitHubAsset
    {
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "size")] public long Size { get; set; }
        [DataMember(Name = "browser_download_url")] public string DownloadUrl { get; set; }
    }

    public class UpdateService : IDisposable
    {
        public const string Repository = "stjeong/RDPForms";
        public const string AfterUpdateArgument = "--after-update";
        const string OldFileSuffix = ".rdpforms-old";

        readonly HttpClient _http;

        public UpdateService()
        {
            _http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("RDPForms-Updater/" + MainForm.Version);
        }

        public void Dispose()
        {
            _http.Dispose();
        }

        public static Version CurrentVersion => ParseVersion(MainForm.Version);

        public static string AppDirectory => AppDomain.CurrentDomain.BaseDirectory;

        public static string UpdateTempDirectory => Path.Combine(Path.GetTempPath(), "RDPForms-update");

        // "v1.0.9", "1.0.9+abc" -> 1.0.9
        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string value = text.Trim().TrimStart('v', 'V');
            int cut = value.IndexOfAny(new[] { '+', '-', ' ' });
            if (cut >= 0)
            {
                value = value.Substring(0, cut);
            }

            return Version.TryParse(value, out Version version) ? Normalize(version) : null;
        }

        static Version Normalize(Version v)
        {
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
        }

        public async Task<GitHubRelease> GetLatestReleaseAsync(CancellationToken cancellationToken)
        {
            string url = $"https://api.github.com/repos/{Repository}/releases/latest";
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Accept.ParseAdd("application/vnd.github+json");
                using (HttpResponseMessage response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false))
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        return null; // no release published yet
                    }

                    response.EnsureSuccessStatusCode();
                    using (Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(GitHubRelease));
                        return (GitHubRelease)serializer.ReadObject(stream);
                    }
                }
            }
        }

        public async Task<string> DownloadAsync(GitHubAsset asset, IProgress<double> progress, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(UpdateTempDirectory);
            string path = Path.Combine(UpdateTempDirectory, Path.GetFileName(asset.Name));
            string partial = path + ".part";

            using (HttpResponseMessage response = await _http.GetAsync(asset.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength ?? asset.Size;

                using (Stream source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (FileStream target = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    long received = 0;
                    int read;
                    while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                    {
                        await target.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                        received += read;
                        if (total > 0)
                        {
                            progress?.Report((double)received / total);
                        }
                    }
                }
            }

            File.Delete(path);
            File.Move(partial, path);
            return path;
        }

        #region Packaged (MSIX) detection

        const int APPMODEL_ERROR_NO_PACKAGE = 15700;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetCurrentPackageFullName(ref int packageFullNameLength, System.Text.StringBuilder packageFullName);

        public static bool IsPackaged
        {
            get
            {
                try
                {
                    int length = 0;
                    return GetCurrentPackageFullName(ref length, null) != APPMODEL_ERROR_NO_PACKAGE;
                }
                catch (EntryPointNotFoundException)
                {
                    return false;
                }
            }
        }

        #endregion

        #region MSIX install

        public static bool IsCertificateTrusted(string cerPath)
        {
            using (X509Certificate2 certificate = X509CertificateLoader.LoadCertificateFromFile(cerPath))
            {
                foreach (StoreName storeName in new[] { StoreName.TrustedPeople, StoreName.Root })
                {
                    using (X509Store store = new X509Store(storeName, StoreLocation.LocalMachine))
                    {
                        store.Open(OpenFlags.ReadOnly);
                        if (store.Certificates.Find(X509FindType.FindByThumbprint, certificate.Thumbprint, false).Count > 0)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        // Adds the certificate to LocalMachine\TrustedPeople; shows a UAC prompt. Returns false if the user declined or it failed.
        public static bool TrustCertificate(string cerPath)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo("certutil.exe", $"-addstore TrustedPeople \"{cerPath}\"")
            {
                Verb = "runas",
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };

            try
            {
                using (Process process = Process.Start(startInfo))
                {
                    process.WaitForExit();
                    return process.ExitCode == 0;
                }
            }
            catch (Win32Exception)
            {
                return false; // UAC prompt cancelled
            }
        }

        #endregion

        #region Launch after exit

        // How long closing the windows may take before the process is ended anyway
        // (tearing down an open RDP session can stall the UI thread).
        static readonly TimeSpan ExitWatchdogDelay = TimeSpan.FromSeconds(15);

        // The program to start once this process has fully exited: the updated exe or the MSIX installer.
        static ProcessStartInfo _pendingLaunch;
        static int _exitStarted;

        public static bool HasPendingLaunch => _pendingLaunch != null;

        public static void ScheduleRestart()
        {
            _pendingLaunch = new ProcessStartInfo(Path.Combine(AppDirectory, "RDPForms.exe"), AfterUpdateArgument)
            {
                WorkingDirectory = AppDirectory,
            };
        }

        public static void ScheduleInstaller(string msixPath)
        {
            _pendingLaunch = new ProcessStartInfo(msixPath) { WorkingDirectory = Path.GetDirectoryName(msixPath) };
        }

        // Ends the process after ExitWatchdogDelay if closing the windows has not finished by then.
        public static void StartExitWatchdog()
        {
            new Thread(() =>
            {
                Thread.Sleep(ExitWatchdogDelay);
                ExitAndLaunchPending();
            })
            { IsBackground = true, Name = "Update exit watchdog" }.Start();
        }

        // Hands the pending launch to a hidden waiter that starts it once this process is gone, then ends this process.
        // Called by Program.Main after the windows have closed, or by the watchdog; only the first call acts.
        public static void ExitAndLaunchPending()
        {
            if (Interlocked.Exchange(ref _exitStarted, 1) == 0 && _pendingLaunch != null)
            {
                try
                {
                    StartWaiter(_pendingLaunch, Process.GetCurrentProcess().Id);
                }
                catch (Exception ex) when (ex is Win32Exception || ex is FileNotFoundException || ex is InvalidOperationException)
                {
                    // No PowerShell: start it directly. The restarted exe waits for this process itself.
                    ProcessStartInfo direct = _pendingLaunch;
                    if (direct.Arguments == AfterUpdateArgument)
                    {
                        direct.Arguments += " " + Process.GetCurrentProcess().Id;
                    }
                    direct.UseShellExecute = true;
                    Process.Start(direct);
                }
            }

            Environment.Exit(0);
        }

        static void StartWaiter(ProcessStartInfo launch, int pid)
        {
            string arguments = string.IsNullOrEmpty(launch.Arguments) ? "" : $" -ArgumentList {Quote(launch.Arguments)}";
            string script =
                "$ErrorActionPreference = 'SilentlyContinue'\n" +
                $"Wait-Process -Id {pid}\n" +
                $"Start-Process -FilePath {Quote(launch.FileName)}{arguments} -WorkingDirectory {Quote(launch.WorkingDirectory)}\n";
            string encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));

            string powershell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            Process.Start(new ProcessStartInfo(powershell, "-NoProfile -NonInteractive -EncodedCommand " + encoded)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetTempPath(),
            }).Dispose();
        }

        // PowerShell single-quoted string literal.
        static string Quote(string value)
        {
            return "'" + (value ?? "").Replace("'", "''") + "'";
        }

        #endregion

        #region Zip install

        public static bool CanWriteAppDirectory()
        {
            string probe = Path.Combine(AppDirectory, ".write-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (IOException) { return false; }
        }

        // Replaces the files in the app folder with the ones in the zip.
        // Files in use can't be overwritten but can be renamed, so each existing file is moved to "*.old" first.
        // On failure everything is put back.
        public static void ApplyZip(string zipPath)
        {
            string extractDir = Path.Combine(UpdateTempDirectory, Path.GetFileNameWithoutExtension(zipPath));
            if (Directory.Exists(extractDir))
            {
                Directory.Delete(extractDir, true);
            }
            ZipFile.ExtractToDirectory(zipPath, extractDir);

            if (!File.Exists(Path.Combine(extractDir, "RDPForms.exe")))
            {
                throw new InvalidDataException("업데이트 파일에 RDPForms.exe가 없습니다.");
            }

            string appDir = AppDirectory;
            List<(string target, string backup)> replaced = new List<(string, string)>();
            List<string> added = new List<string>();

            try
            {
                foreach (string source in Directory.GetFiles(extractDir, "*", SearchOption.AllDirectories))
                {
                    string relative = source.Substring(extractDir.Length).TrimStart(Path.DirectorySeparatorChar);
                    string target = Path.Combine(appDir, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));

                    if (File.Exists(target))
                    {
                        string backup = target + OldFileSuffix;
                        if (File.Exists(backup))
                        {
                            File.Delete(backup);
                        }
                        File.Move(target, backup);
                        replaced.Add((target, backup));
                    }
                    else
                    {
                        added.Add(target);
                    }

                    File.Copy(source, target);
                }
            }
            catch
            {
                foreach (string target in added)
                {
                    TryDelete(target);
                }
                foreach ((string target, string backup) in replaced)
                {
                    TryDelete(target);
                    try { File.Move(backup, target); } catch { }
                }
                throw;
            }
            finally
            {
                try { Directory.Delete(extractDir, true); } catch { }
            }
        }

        // Called at startup after a zip update: removes the backed-up files and the downloaded update.
        // Versions up to 1.0.16 start the new exe before exiting and pass their process id; wait for it then.
        public static void CompleteZipUpdate(string[] args)
        {
            int index = Array.IndexOf(args, AfterUpdateArgument);
            if (index < 0)
            {
                return;
            }

            if (index + 1 < args.Length && int.TryParse(args[index + 1], out int pid))
            {
                try
                {
                    using (Process previous = Process.GetProcessById(pid))
                    {
                        previous.WaitForExit(60000);
                    }
                }
                catch (ArgumentException) { } // already exited
            }

            try
            {
                foreach (string old in Directory.GetFiles(AppDirectory, "*" + OldFileSuffix, SearchOption.AllDirectories))
                {
                    TryDelete(old);
                }
            }
            catch { }

            try
            {
                if (Directory.Exists(UpdateTempDirectory))
                {
                    Directory.Delete(UpdateTempDirectory, true);
                }
            }
            catch { }
        }

        static void TryDelete(string path)
        {
            try { File.Delete(path); } catch { }
        }

        #endregion
    }
}
