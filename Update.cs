// NumPad 2.7.0 - тихо автоматично обновяване и системната част на инсталирането.
//
// В Program Files\MaxaSoft\NumPad има два файла от една и съща версия:
//   NumPad.exe        - клавиатурата (uiAccess: пише и в програми, пуснати като администратор)
//   NumPad-Setup.exe  - инсталаторът; системната задача го пуска с --update (SYSTEM, без прозорци)
// Обновяването: една малка заявка към maxasoft.app веднъж на ден -> сваляне в папката на програмата
// (там пишат само администратори) -> размер, SHA-256 и подпис -> изчакване клавиатурата да е скрита ->
// смяна на файловете -> NumPad сам се пуска наново. Ако новата версия не тръгне, се връща предишната.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

// знаци между клавиатурата (потребител) и обновяването (SYSTEM): именувани обекти, без данни в тях
static class Signals
{
    public const string Running = @"Global\MaxaSoft.NumPad.Running";
    public const string Visible = @"Global\MaxaSoft.NumPad.Visible";
    public const string CheckNow = @"Global\MaxaSoft.NumPad.CheckNow";
    public static string Alive(string version) { return @"Global\MaxaSoft.NumPad.Alive." + version; }

    // обектът съществува, докато върнатото не се затвори; достъпен е и за другите потребители на компютъра
    public static IDisposable Raise(string name)
    {
        try
        {
            MutexSecurity sec = new MutexSecurity();
            sec.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                                                  MutexRights.FullControl, AccessControlType.Allow));
            bool created;
            return new Mutex(false, name, out created, sec);
        }
        catch { return null; }
    }

    public static bool IsRaised(string name)
    {
        try
        {
            Mutex m;
            if (!Mutex.TryOpenExisting(name, MutexRights.Synchronize, out m)) return false;
            m.Dispose();
            return true;
        }
        catch (UnauthorizedAccessException) { return true; }
        catch { return false; }
    }
}

public class UpdateEntry
{
    public string Version { get; set; }
    public string Url { get; set; }
    public string Sha256 { get; set; }
    public long Size { get; set; }
}

public class UpdateState
{
    public DateTime LastCheckUtc { get; set; }   // последната УСПЕШНА проверка
    public string ETag { get; set; }
    public string Body { get; set; }
    public string TriedVersion { get; set; }
    public DateTime TriedUtc { get; set; }
}

static class Updater
{
    public const string TaskName = "MaxaSoft NumPad Update";
    public const string Signer = "OGNYAN GEORGIEV ZDRAVKOV";   // по името на издателя, не по отпечатък
    const string DefaultUrl = "https://maxasoft.app/versions.json";

    static string Dir { get { return Path.Combine(App.InstallDir, "update"); } }
    static string StateFile { get { return Path.Combine(Dir, "state.json"); } }
    static string PrevDir { get { return Path.Combine(Dir, "previous"); } }

    // за проба: HKLM\SOFTWARE\MaxaSoft\NumPad, VersionsUrl (пише се само от администратор)
    static string VersionsUrl
    {
        get
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\MaxaSoft\NumPad"))
                {
                    string s = k == null ? null : k.GetValue("VersionsUrl") as string;
                    if (!string.IsNullOrEmpty(s)) return s;
                }
            }
            catch { }
            return DefaultUrl;
        }
    }

    static void Log(string m)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            string f = Path.Combine(Dir, "update.log");
            if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
            File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + App.Version + "] " + m + "\r\n", Encoding.UTF8);
        }
        catch { }
    }

    static UpdateState LoadState()
    {
        try
        {
            UpdateState s = new JavaScriptSerializer().Deserialize<UpdateState>(File.ReadAllText(StateFile, Encoding.UTF8));
            if (s != null) return s;
        }
        catch { }
        return new UpdateState();
    }

    static void SaveState(UpdateState s)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(StateFile, new JavaScriptSerializer().Serialize(s), new UTF8Encoding(false));
        }
        catch (Exception ex) { Log("state: " + ex.Message); }
    }

    public static bool IsNewer(string candidate, string current)
    {
        Version a, b;
        return Version.TryParse(candidate, out a) && Version.TryParse(current, out b) && a > b;
    }

    // {"apps": {"NumPad": {"version": "...", "url": "...", "sha256": "...", "size": 1}}}
    public static UpdateEntry Parse(string body, string current)
    {
        Dictionary<string, object> root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
        object o;
        if (root == null || !root.TryGetValue("apps", out o)) return null;
        Dictionary<string, object> apps = o as Dictionary<string, object>;
        if (apps == null || !apps.TryGetValue("NumPad", out o)) return null;
        Dictionary<string, object> e = o as Dictionary<string, object>;
        if (e == null) return null;
        UpdateEntry r = new UpdateEntry();
        if (e.TryGetValue("version", out o)) r.Version = o as string;
        if (e.TryGetValue("url", out o)) r.Url = o as string;
        if (e.TryGetValue("sha256", out o)) r.Sha256 = o as string;
        if (e.TryGetValue("size", out o) && o != null) r.Size = Convert.ToInt64(o);
        if (!IsNewer(r.Version, current) || string.IsNullOrEmpty(r.Sha256) || r.Size <= 0) return null;
        if (r.Url == null || !r.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return null;
        return r;
    }

    static HttpWebRequest Request(string url)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
        HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
        r.UserAgent = "NumPad/" + App.Version;
        r.Timeout = 30000;
        r.ReadWriteTimeout = 60000;
        return r;
    }

    // чете файла с версиите; при непроменен файл сайтът връща само „304“
    static string Fetch(UpdateState st)
    {
        HttpWebRequest r = Request(VersionsUrl);
        bool known = st != null && !string.IsNullOrEmpty(st.ETag) && !string.IsNullOrEmpty(st.Body);
        if (known) r.Headers["If-None-Match"] = st.ETag;
        try
        {
            using (HttpWebResponse resp = (HttpWebResponse)r.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string body = sr.ReadToEnd();
                if (st != null) { st.ETag = resp.Headers["ETag"]; st.Body = body; }
                return body;
            }
        }
        catch (WebException ex)
        {
            HttpWebResponse resp = ex.Response as HttpWebResponse;
            if (known && resp != null && resp.StatusCode == HttpStatusCode.NotModified) { resp.Close(); return st.Body; }
            throw;
        }
    }

    // бутонът „Провери за обновление“: само поглежда; null = няма по-нова; при грешка хвърля изключение
    public static UpdateEntry Look() { return Parse(Fetch(null), App.Version); }

    // пуска системната задача (потребителят има право само да я пусне)
    public static bool RunTask()
    {
        try
        {
            dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            svc.Connect();
            svc.GetFolder("\\").GetTask(TaskName).Run(null);
            return true;
        }
        catch { return false; }
    }

    public static bool Complete(string file, UpdateEntry e)
    {
        FileInfo f = new FileInfo(file);
        if (!f.Exists || f.Length == 0 || f.Length != e.Size) return false;
        using (FileStream s = File.OpenRead(file))
        using (SHA256 h = SHA256.Create())
            return string.Equals(BitConverter.ToString(h.ComputeHash(s)).Replace("-", ""), e.Sha256.Trim(),
                                 StringComparison.OrdinalIgnoreCase);
    }

    static string Download(UpdateEntry e)
    {
        Directory.CreateDirectory(Dir);
        string file = Path.Combine(Dir, "NumPad-Setup-" + new Version(e.Version) + ".exe");
        if (!Complete(file, e))
        {
            string part = file + ".part";
            using (WebResponse resp = Request(e.Url).GetResponse())
            using (Stream s = resp.GetResponseStream())
            using (FileStream f = File.Create(part)) s.CopyTo(f);
            // чак пълен и верен файл получава истинското име
            if (!Complete(part, e)) { Log(e.Version + ": empty, cut or changed download - not installed"); File.Delete(part); return null; }
            if (File.Exists(file)) File.Delete(file);
            File.Move(part, file);
        }
        return file;
    }

    // ---- системната задача: NumPad-Setup.exe --update ----
    public static void RunUpdate()
    {
        bool mine;
        using (Mutex one = new Mutex(true, @"Global\MaxaSoft.NumPad.Updating", out mine))
        {
            if (!mine) return;
            try { UpdateOnce(); }
            catch (Exception ex) { Log("update: " + ex.Message); }
        }
    }

    static void UpdateOnce()
    {
        SystemInstall.CleanOld();
        bool now = Signals.IsRaised(Signals.CheckNow);   // натиснат е бутонът в Настройки
        UpdateState st = LoadState();
        if (!now && DateTime.UtcNow - st.LastCheckUtc < TimeSpan.FromHours(20)) return;

        string body = Fetch(st);
        st.LastCheckUtc = DateTime.UtcNow;
        SaveState(st);
        UpdateEntry e = Parse(body, App.Version);
        if (e == null) return;
        // версия, която вече е сваляна обратно, не се опитва пак сама цяла седмица
        if (!now && st.TriedVersion == e.Version && DateTime.UtcNow - st.TriedUtc < TimeSpan.FromDays(7)) return;

        string setup = Download(e);
        if (setup == null) return;
        if (!Signature.IsOurs(setup)) { Log(e.Version + ": not signed by MaxaSoft - not installed"); File.Delete(setup); return; }
        Log(e.Version + " downloaded and checked");

        // клавиатурата се ползва -> изчаква да бъде скрита
        DateTime until = DateTime.UtcNow.AddHours(20);
        while (Signals.IsRaised(Signals.Visible))
        {
            if (DateTime.UtcNow > until) { Log(e.Version + " waits for the next check"); return; }
            Thread.Sleep(20000);
        }
        // последна проверка точно преди пускането (антивирус може да е изпразнил файла)
        if (!Complete(setup, e) || !Signature.IsOurs(setup)) { Log(e.Version + ": the file changed - not installed"); return; }

        st.TriedVersion = e.Version;
        st.TriedUtc = DateTime.UtcNow;
        SaveState(st);

        Directory.CreateDirectory(PrevDir);
        foreach (string f in SystemInstall.Files)
            File.Copy(Path.Combine(App.InstallDir, f), Path.Combine(PrevDir, f), true);

        bool running = Signals.IsRaised(Signals.Running);
        Log("installing " + e.Version);
        ProcessStartInfo psi = new ProcessStartInfo(setup, "--install-machine --quiet");
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        int code;
        using (Process p = Process.Start(psi))
        {
            if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } code = -1; }
            else code = p.ExitCode;
        }
        bool ok = code == 0;
        if (ok && running)
        {
            // работещият NumPad вижда новия файл, пуска го и той се обажда, че е тръгнал
            ok = false;
            for (int i = 0; i < 60 && !ok; i++)
            {
                Thread.Sleep(5000);
                ok = Signals.IsRaised(Signals.Alive(e.Version)) || !Signals.IsRaised(Signals.Running);
            }
        }
        if (ok) { Log(e.Version + " installed"); try { File.Delete(setup); } catch { } return; }

        Log(e.Version + " did not start (code " + code + ") - going back to " + App.Version);
        foreach (string f in SystemInstall.Files)
            SystemInstall.Swap(Path.Combine(App.InstallDir, f), File.ReadAllBytes(Path.Combine(PrevDir, f)));
        SystemInstall.WriteUninstallKey(App.Version);
    }
}

// ======================= Системната част на инсталирането (с администраторски права) =======================
static class SystemInstall
{
    public const string PayloadName = "NumPad.app.exe";   // клавиатурата вътре в инсталатора
    public static readonly string[] Files = { "NumPad.exe", "NumPad-Setup.exe" };

    public static byte[] Payload()
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadName))
        {
            if (s == null) return null;
            using (MemoryStream ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
        }
    }

    // работещ exe не може да се презапише, но може да се преименува
    public static void Swap(string target, byte[] data)
    {
        string tmp = target + ".new";
        File.WriteAllBytes(tmp, data);
        string old = null;
        if (File.Exists(target))
        {
            File.SetAttributes(target, FileAttributes.Normal);
            old = target + "." + DateTime.UtcNow.Ticks + ".old";
            File.Move(target, old);
        }
        try { File.Move(tmp, target); }
        catch { if (old != null) File.Move(old, target); throw; }
        if (old != null) try { File.Delete(old); } catch { }
    }

    public static void CleanOld()
    {
        try
        {
            foreach (string f in Directory.GetFiles(App.InstallDir, "*.old"))
                try { File.Delete(f); } catch { }
        }
        catch { }
    }

    public static int Install(bool quiet)
    {
        try
        {
            byte[] app = Payload();
            if (app == null) return 2;
            Directory.CreateDirectory(App.InstallDir);
            if (!quiet) Installer.StopOtherInstances();
            CleanOld();
            Swap(Path.Combine(App.InstallDir, Files[0]), app);
            Swap(Path.Combine(App.InstallDir, Files[1]), File.ReadAllBytes(Assembly.GetExecutingAssembly().Location));
            WriteUninstallKey(App.Version);
            RegisterTask();
            return 0;
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(App.InstallDir, "install-error.txt"), ex.ToString()); } catch { }
            return 1;
        }
    }

    public static void WriteUninstallKey(string version)
    {
        using (RegistryKey k = Registry.LocalMachine.CreateSubKey(App.UninstallKey))
        {
            string setup = Path.Combine(App.InstallDir, Files[1]);
            k.SetValue("DisplayName", "NumPad");
            k.SetValue("DisplayVersion", version);
            k.SetValue("Publisher", App.Publisher);
            k.SetValue("DisplayIcon", App.InstalledExe + ",0");
            k.SetValue("InstallLocation", App.InstallDir);
            k.SetValue("UninstallString", "\"" + setup + "\" --uninstall");
            k.SetValue("QuietUninstallString", "\"" + setup + "\" --uninstall --quiet");
            k.SetValue("URLInfoAbout", "https://maxasoft.app");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            long size = new FileInfo(App.InstalledExe).Length + new FileInfo(setup).Length;
            k.SetValue("EstimatedSize", (int)(size / 1024) + 1, RegistryValueKind.DWord);
        }
    }

    // при влизане в Windows и веднъж на ден (с отклонение до 2 часа); самата проверка е най-много веднъж на 20 часа
    static void RegisterTask()
    {
        string xml =
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<RegistrationInfo><Author>MaxaSoft</Author><Description>NumPad: quiet automatic update (once a day, maxasoft.app)</Description></RegistrationInfo>" +
            "<Triggers><LogonTrigger><Enabled>true</Enabled><Delay>PT2M</Delay></LogonTrigger>" +
            "<CalendarTrigger><StartBoundary>2026-01-01T12:00:00</StartBoundary><Enabled>true</Enabled><RandomDelay>PT2H</RandomDelay>" +
            "<ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay></CalendarTrigger></Triggers>" +
            "<Principals><Principal id=\"Author\"><UserId>S-1-5-18</UserId><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
            "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
            "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><StartWhenAvailable>true</StartWhenAvailable>" +
            "<RunOnlyIfNetworkAvailable>true</RunOnlyIfNetworkAvailable><ExecutionTimeLimit>P1D</ExecutionTimeLimit><Priority>7</Priority></Settings>" +
            "<Actions Context=\"Author\"><Exec><Command>" + System.Security.SecurityElement.Escape(Path.Combine(App.InstallDir, Files[1])) +
            "</Command><Arguments>--update</Arguments></Exec></Actions></Task>";
        dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        svc.Connect();
        // потребителите могат само да видят и да пуснат задачата (бутонът „Провери за обновление“)
        svc.GetFolder("\\").RegisterTask(Updater.TaskName, xml, 6, "S-1-5-18", null, 5,
                                         "D:(A;;FA;;;BA)(A;;FA;;;SY)(A;;GRGX;;;AU)");
    }

    public static string CleanCommand(string dir)
    {
        return "/d /c \"for /l %i in (1,1,300) do @(ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + dir + "\" 2>nul & " +
               "if not exist \"" + dir + "\" (rmdir \"" + Path.GetDirectoryName(dir) + "\" 2>nul & exit))\"";
    }

    public static int Uninstall()
    {
        Installer.StopOtherInstances();
        try
        {
            dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            svc.Connect();
            try { svc.GetFolder("\\").GetTask(Updater.TaskName).Stop(0); } catch { }   // ако точно сега обновява
            svc.GetFolder("\\").DeleteTask(Updater.TaskName, 0);
        }
        catch { }
        try { Registry.LocalMachine.DeleteSubKeyTree(App.UninstallKey, false); } catch { }
        // деинсталаторът работи от същата папка, затова тя се трие отвън, щом той приключи (опитва до 10 минути)
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", CleanCommand(App.InstallDir));
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WorkingDirectory = Environment.SystemDirectory;
            Process.Start(psi);
        }
        catch { return 1; }
        return 0;
    }
}

// ======================= Подпис на сваления файл (Authenticode) =======================
static class Signature
{
    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
    static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref WINTRUST_DATA data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WINTRUST_FILE_INFO { public int cbStruct; public string pcwszFilePath; public IntPtr hFile, pgKnownSubject; }

    [StructLayout(LayoutKind.Sequential)]
    struct WINTRUST_DATA
    {
        public int cbStruct;
        public IntPtr pPolicyCallbackData, pSIPClientData;
        public int dwUIChoice, fdwRevocationChecks, dwUnionChoice;
        public IntPtr pFile;
        public int dwStateAction;
        public IntPtr hWVTStateData, pwszURLReference;
        public int dwProvFlags, dwUIContext;
        public IntPtr pSignatureSettings;
    }

    public static bool IsOurs(string file)
    {
        try
        {
            if (!Trusted(file)) return false;
            X509Certificate c = X509Certificate.CreateFromSignedFile(file);
            return c.Subject.IndexOf(Updater.Signer, StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch (CryptographicException) { return false; }
    }

    static bool Trusted(string file)
    {
        WINTRUST_FILE_INFO fi = new WINTRUST_FILE_INFO();
        fi.cbStruct = Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
        fi.pcwszFilePath = file;
        IntPtr p = Marshal.AllocHGlobal(fi.cbStruct);
        try
        {
            Marshal.StructureToPtr(fi, p, false);
            WINTRUST_DATA d = new WINTRUST_DATA();
            d.cbStruct = Marshal.SizeOf(typeof(WINTRUST_DATA));
            d.dwUIChoice = 2;      // без прозорци
            d.dwUnionChoice = 1;   // файл
            d.pFile = p;
            d.dwProvFlags = 0x80;
            Guid action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            return WinVerifyTrust(IntPtr.Zero, ref action, ref d) == 0;
        }
        finally
        {
            Marshal.DestroyStructure(p, typeof(WINTRUST_FILE_INFO));
            Marshal.FreeHGlobal(p);
        }
    }
}
