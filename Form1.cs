using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    public partial class Form1 : Form
    {
        private string dllPath;
        private string favoriteProcessName;
        private bool watchFavoriteProcess;
        private bool isUpdatingProcessSelection;
        private readonly Timer processWatchTimer = new Timer { Interval = 3000 };
        private readonly Timer runtimeStatusTimer = new Timer { Interval = 3000 };
        private Process watchedFavoriteProcess;

        private static readonly Color PositiveStatusColor = Color.LightGreen;
        private static readonly Color NegativeStatusColor = Color.LightCoral;
        private static readonly Color NeutralStatusColor = Color.White;

        public Form1()
        {
            InitializeComponent();
            InitializeResponsiveLayout();
            RestoreWindowPlacement();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, IntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out UIntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool IsWow64Process(IntPtr hProcess, out bool wow64Process);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr lpThreadAttributes, IntPtr dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, out IntPtr lpThreadId);

        [DllImport("psapi.dll", SetLastError = true)]
        static extern bool EnumProcessModules(IntPtr hProcess, IntPtr[] lphModule, uint cb, out uint lpcbNeeded);

        [DllImport("psapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern uint GetModuleFileNameEx(IntPtr hProcess, IntPtr hModule, StringBuilder lpFilename, int nSize);

        const uint PROCESS_CREATE_THREAD = 0x0002;
        const uint PROCESS_VM_OPERATION = 0x0008;
        const uint PROCESS_VM_READ = 0x0010;
        const uint PROCESS_VM_WRITE = 0x0020;
        const uint PROCESS_QUERY_INFORMATION = 0x0400;
        const uint PROCESS_INJECT_ACCESS = PROCESS_CREATE_THREAD | PROCESS_QUERY_INFORMATION |
            PROCESS_VM_OPERATION | PROCESS_VM_WRITE | PROCESS_VM_READ;
        const uint MEM_COMMIT = 0x1000;
        const uint PAGE_READWRITE = 0x04;
        const uint MAX_PATH = 260;

        
        private async void btnBrowse_Click(object sender, EventArgs e)
        {
            //btnBrowse.BackColor = System.Drawing.Color.Orange;
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "DLL Files (*.dll)|*.dll";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    dllPath = openFileDialog.FileName;
                    txtFilePath.Text = dllPath;
                    SaveSettings(); // Save settings when the DLL path is selected
                    UpdateRuntimeStatus();
                }
            }
            //await Task.Delay(50); // Asynchronous delay
            //btnBrowse.BackColor = System.Drawing.SystemColors.MenuHighlight;
        }

        private const string ConfigFilePath = "config.txt";

        private void SaveSettings()
        {
            using (StreamWriter writer = new StreamWriter(ConfigFilePath))
            {
                writer.WriteLine(dllPath);
                writer.WriteLine(favoriteProcessName ?? string.Empty);
                writer.WriteLine(watchFavoriteProcess);
            }
        }

        private void AddFavoriteSection(IEnumerable<string> processEntries)
        {
            if (string.IsNullOrWhiteSpace(favoriteProcessName))
                return;

            cmbProcesses.Items.Add($"Favorite / Recent: {favoriteProcessName}");
            cmbProcesses.Items.Add(new string('-', 50));

            List<string> favorites = processEntries.Where(IsFavoriteProcessEntry).ToList();
            if (favorites.Count == 0)
                cmbProcesses.Items.Add("(Waiting for favorite process to start)");
            else
                foreach (string entry in favorites)
                    cmbProcesses.Items.Add(entry);

            cmbProcesses.Items.Add("");
        }

        private bool IsFavoriteProcessEntry(string entry)
        {
            if (!IsProcessEntry(entry))
                return false;

            int processNameEnd = entry.LastIndexOf(" (");
            return processNameEnd > 0
                && string.Equals(entry.Substring(0, processNameEnd), favoriteProcessName, StringComparison.OrdinalIgnoreCase);
        }

        private void PopulateProcessList()
        {
            Process[] processes = Process.GetProcesses();
            cmbProcesses.Items.Clear();

            List<Process> foregroundProcesses = new List<Process>();
            List<Process> backgroundProcesses = new List<Process>();

            foreach (Process process in processes)
            {
                if (process.MainWindowHandle != IntPtr.Zero)
                    foregroundProcesses.Add(process);
                else
                    backgroundProcesses.Add(process);
            }

            // Sort alphabetically by ProcessName + PID
            var sortedForeground = foregroundProcesses
                .OrderBy(p => p.ProcessName.ToLower())
                .Select(p => $"{p.ProcessName} ({p.Id})")
                .ToList();

            var sortedBackground = backgroundProcesses
                .OrderBy(p => p.ProcessName.ToLower())
                .Select(p => $"{p.ProcessName} ({p.Id})")
                .ToList();

            AddFavoriteSection(sortedForeground.Concat(sortedBackground));
            cmbProcesses.Items.Add("Foreground Processes:");
            cmbProcesses.Items.Add(new string('-', 50));
            foreach (var entry in sortedForeground)
            {
                cmbProcesses.Items.Add(entry);
            }

            cmbProcesses.Items.Add("");
            cmbProcesses.Items.Add("Background Processes:");
            cmbProcesses.Items.Add(new string('-', 50));
            foreach (var entry in sortedBackground)
            {
                cmbProcesses.Items.Add(entry);
            }
        }

        private void FilterProcessList(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                PopulateProcessList();
                return;
            }

            keyword = keyword.ToLower();

            Process[] processes = Process.GetProcesses();
            List<string> foreground = processes.Where(p => p.MainWindowHandle != IntPtr.Zero)
                .OrderBy(p => p.ProcessName.ToLower())
                .Select(p => $"{p.ProcessName} ({p.Id})")
                .Where(name => name.ToLower().Contains(keyword))
                .ToList();

            List<string> background = processes.Where(p => p.MainWindowHandle == IntPtr.Zero)
                .OrderBy(p => p.ProcessName.ToLower())
                .Select(p => $"{p.ProcessName} ({p.Id})")
                .Where(name => name.ToLower().Contains(keyword))
                .ToList();

            string currentText = cmbProcesses.Text;

            cmbProcesses.TextChanged -= cmbProcesses_TextChanged; // temporarily detach handler to prevent recursion
            cmbProcesses.Items.Clear();

            AddFavoriteSection(foreground.Concat(background));
            cmbProcesses.Items.Add("Foreground Processes:");
            cmbProcesses.Items.Add(new string('-', 50));
            foreach (var name in foreground) cmbProcesses.Items.Add(name);

            cmbProcesses.Items.Add("");
            cmbProcesses.Items.Add("Background Processes:");
            cmbProcesses.Items.Add(new string('-', 50));
            foreach (var name in background) cmbProcesses.Items.Add(name);

            cmbProcesses.DroppedDown = true;
            cmbProcesses.Text = currentText; // restore text
            cmbProcesses.SelectionStart = cmbProcesses.Text.Length; // fix caret position

            cmbProcesses.TextChanged += cmbProcesses_TextChanged; // reattach handler
        }

        private void cmbProcesses_TextChanged(object sender, EventArgs e)
        {
            if (isUpdatingProcessSelection)
                return;

            FilterProcessList(cmbProcesses.Text);
        }

        private void cmbProcesses_SelectionChangeCommitted(object sender, EventArgs e)
        {
            string selected = cmbProcesses.SelectedItem?.ToString();
            if (!IsProcessEntry(selected))
            {
                // Headings and separators are visual grouping only.  If one is clicked,
                // restore the full list instead of leaving the ComboBox filtered to it.
                isUpdatingProcessSelection = true;
                PopulateProcessList();
                cmbProcesses.SelectedIndex = -1;
                cmbProcesses.Text = string.Empty;
                cmbProcesses.DroppedDown = true;
                isUpdatingProcessSelection = false;
                UpdateRuntimeStatus();
                return;
            }

            SaveFavoriteProcessSelection(selected);

            isUpdatingProcessSelection = true;
            cmbProcesses.Text = selected;
            cmbProcesses.DroppedDown = false; // close dropdown
            isUpdatingProcessSelection = false;
            UpdateRuntimeStatus();
        }

        private static bool IsProcessEntry(string item)
        {
            if (string.IsNullOrWhiteSpace(item))
                return false;

            int openParenIndex = item.LastIndexOf("(");
            int closeParenIndex = item.LastIndexOf(")");
            return openParenIndex > 0
                && closeParenIndex > openParenIndex
                && int.TryParse(item.Substring(openParenIndex + 1, closeParenIndex - openParenIndex - 1), out _);
        }

        private static string GetProcessNameFromEntry(string entry)
        {
            int processNameEnd = entry.LastIndexOf(" (");
            return processNameEnd > 0 ? entry.Substring(0, processNameEnd) : string.Empty;
        }

        private void SaveFavoriteProcessSelection(string selected)
        {
            if (!IsProcessEntry(selected))
                return;

            string processName = GetProcessNameFromEntry(selected);
            if (string.Equals(favoriteProcessName, processName, StringComparison.OrdinalIgnoreCase))
                return;

            favoriteProcessName = processName;
            SaveSettings();

            if (watchFavoriteProcess)
            {
                ShowWaitingStatus();
                StopMonitoringFavoriteProcess();
                processWatchTimer.Start();
            }
            else
            {
                ShowWatchStatus($"Favorite saved: {GetFavoriteExecutableName()}", Color.White);
            }
        }

        private void cmbProcesses_DropDownClosed(object sender, EventArgs e)
        {
            // Arrow-key navigation updates SelectedIndex programmatically, so save it
            // once the user closes the list as well as when they click an item.
            SaveFavoriteProcessSelection(cmbProcesses.SelectedItem?.ToString());
        }

        private string GetFavoriteExecutableName()
        {
            if (string.IsNullOrWhiteSpace(favoriteProcessName))
                return "favorite process";

            return favoriteProcessName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? favoriteProcessName
                : favoriteProcessName + ".exe";
        }

        private void ShowWatchStatus(string message, Color color)
        {
            lblWatchStatus.Text = "Watch status: " + message;
            lblWatchStatus.ForeColor = color;
        }

        private void ShowWaitingStatus()
        {
            if (string.IsNullOrWhiteSpace(favoriteProcessName))
                ShowWatchStatus("Select a process to create a favorite.", Color.White);
            else
                ShowWatchStatus($"Waiting for {GetFavoriteExecutableName()}...", Color.Gold);
        }

        private void chkWatchProcess_CheckedChanged(object sender, EventArgs e)
        {
            watchFavoriteProcess = chkWatchProcess.Checked;
            SaveSettings();

            if (watchFavoriteProcess)
            {
                ShowWaitingStatus();
                processWatchTimer.Start();
            }
            else
            {
                processWatchTimer.Stop();
                StopMonitoringFavoriteProcess();
                ShowWatchStatus("Disabled", Color.White);
            }
        }

        private void processWatchTimer_Tick(object sender, EventArgs e)
        {
            if (!watchFavoriteProcess)
                return;

            if (string.IsNullOrWhiteSpace(favoriteProcessName))
            {
                ShowWaitingStatus();
                return;
            }

            Process favorite = Process.GetProcessesByName(favoriteProcessName)
                .OrderByDescending(process => process.MainWindowHandle != IntPtr.Zero)
                .ThenBy(process => process.Id)
                .FirstOrDefault();

            if (favorite == null)
            {
                ShowWaitingStatus();
                return;
            }

            string favoriteEntry = $"{favorite.ProcessName} ({favorite.Id})";
            ShowWatchStatus($"{GetFavoriteExecutableName()} found (PID {favorite.Id})", Color.LightGreen);
            if (string.Equals(cmbProcesses.SelectedItem?.ToString(), favoriteEntry, StringComparison.OrdinalIgnoreCase))
            {
                if (MonitorFavoriteProcess(favorite))
                    processWatchTimer.Stop();
                return;
            }

            isUpdatingProcessSelection = true;
            PopulateProcessList();
            int favoriteIndex = cmbProcesses.Items.IndexOf(favoriteEntry);
            if (favoriteIndex >= 0)
            {
                cmbProcesses.SelectedIndex = favoriteIndex;
                cmbProcesses.Text = favoriteEntry;
            }
            isUpdatingProcessSelection = false;

            if (MonitorFavoriteProcess(favorite))
                processWatchTimer.Stop();
        }

        private bool MonitorFavoriteProcess(Process process)
        {
            StopMonitoringFavoriteProcess();
            watchedFavoriteProcess = process;

            try
            {
                watchedFavoriteProcess.EnableRaisingEvents = true;
                watchedFavoriteProcess.Exited += watchedFavoriteProcess_Exited;
                return true;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                StopMonitoringFavoriteProcess();
                ShowWatchStatus($"{GetFavoriteExecutableName()} found; checking periodically", Color.Gold);
                processWatchTimer.Start();
                return false;
            }
            catch (InvalidOperationException)
            {
                StopMonitoringFavoriteProcess();
                ShowWaitingStatus();
                processWatchTimer.Start();
                return false;
            }
        }

        private void StopMonitoringFavoriteProcess()
        {
            if (watchedFavoriteProcess == null)
                return;

            watchedFavoriteProcess.Exited -= watchedFavoriteProcess_Exited;
            watchedFavoriteProcess.Dispose();
            watchedFavoriteProcess = null;
        }

        private void watchedFavoriteProcess_Exited(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            BeginInvoke((Action)(() =>
            {
                StopMonitoringFavoriteProcess();
                if (!watchFavoriteProcess)
                    return;

                isUpdatingProcessSelection = true;
                PopulateProcessList();
                cmbProcesses.SelectedIndex = -1;
                cmbProcesses.Text = string.Empty;
                isUpdatingProcessSelection = false;
                ShowWaitingStatus();
                processWatchTimer.Start();
            }));
        }

        private void cmbProcesses_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Up && e.KeyCode != Keys.Down)
                return;

            // With no current process, the default ComboBox behavior opens on a
            // heading/separator. Open it ourselves and move directly to a process.
            bool hasValidSelection = IsProcessEntry(cmbProcesses.SelectedItem?.ToString());
            if (!cmbProcesses.DroppedDown && hasValidSelection)
                return;

            if (!cmbProcesses.DroppedDown)
                cmbProcesses.DroppedDown = true;

            int direction = e.KeyCode == Keys.Down ? 1 : -1;
            int index = cmbProcesses.SelectedIndex;
            if (index < 0)
                index = direction > 0 ? -1 : cmbProcesses.Items.Count;

            for (int candidate = index + direction;
                candidate >= 0 && candidate < cmbProcesses.Items.Count;
                candidate += direction)
            {
                string item = cmbProcesses.Items[candidate]?.ToString();
                if (!IsProcessEntry(item))
                    continue;

                isUpdatingProcessSelection = true;
                cmbProcesses.SelectedIndex = candidate;
                isUpdatingProcessSelection = false;
                break;
            }

            // The standard ComboBox navigation would otherwise select the heading/separator row.
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            //btnRefresh.BackColor = System.Drawing.Color.Orange;

            string selectedProcessEntry = cmbProcesses.SelectedItem?.ToString();
            string selectedProcessName = IsProcessEntry(selectedProcessEntry)
                ? GetProcessNameFromEntry(selectedProcessEntry)
                : string.Empty;

            isUpdatingProcessSelection = true;
            PopulateProcessList();

            if (!string.IsNullOrWhiteSpace(selectedProcessName))
            {
                string refreshedProcessEntry = cmbProcesses.Items
                    .Cast<object>()
                    .Select(item => item?.ToString())
                    .FirstOrDefault(entry => string.Equals(entry, selectedProcessEntry, StringComparison.OrdinalIgnoreCase))
                    ?? cmbProcesses.Items
                        .Cast<object>()
                        .Select(item => item?.ToString())
                        .FirstOrDefault(entry => IsProcessEntry(entry)
                            && string.Equals(GetProcessNameFromEntry(entry), selectedProcessName, StringComparison.OrdinalIgnoreCase));

                if (refreshedProcessEntry != null)
                {
                    cmbProcesses.SelectedItem = refreshedProcessEntry;
                    cmbProcesses.Text = refreshedProcessEntry;
                    cmbProcesses.DroppedDown = false;
                }
            }

            isUpdatingProcessSelection = false;
            UpdateRuntimeStatus();

            //await Task.Delay(50); // Asynchronous delay
            //btnRefresh.BackColor = System.Drawing.SystemColors.MenuHighlight;
        }

        private void LoadSettings()
        {
            if (File.Exists(ConfigFilePath))
            {
                using (StreamReader reader = new StreamReader(ConfigFilePath))
                {
                    dllPath = reader.ReadLine();
                    favoriteProcessName = reader.ReadLine();
                    bool.TryParse(reader.ReadLine(), out watchFavoriteProcess);

                    // Set the file path textbox
                    txtFilePath.Text = dllPath;
                }
            }

            PopulateProcessList();
        }

        private void cmbProcesses_MouseDown(object sender, MouseEventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            if (comboBox != null)
            {
                comboBox.DroppedDown = true;
            }
        }

        private void cmbProcesses_DropDown(object sender, EventArgs e)
        {
            PopulateProcessList();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            string appName = "Zenbeau's Injector";

            if (Environment.Is64BitProcess)
            {
                this.Text = appName + " (64-bit)";
            }
            else
            {
                this.Text = appName + " (32-bit)";
            }

            // Populate the ComboBox with process names only if it's empty
            if (cmbProcesses.Items.Count == 0)
            {
                PopulateProcessList();
            }

            cmbProcesses.TextChanged += cmbProcesses_TextChanged;
            cmbProcesses.SelectionChangeCommitted += cmbProcesses_SelectionChangeCommitted;
            cmbProcesses.KeyDown += cmbProcesses_KeyDown;
            cmbProcesses.DropDownClosed += cmbProcesses_DropDownClosed;

            // Load saved settings
            LoadSettings();
            chkWatchProcess.Checked = watchFavoriteProcess;
            chkWatchProcess.CheckedChanged += chkWatchProcess_CheckedChanged;
            processWatchTimer.Tick += processWatchTimer_Tick;
            runtimeStatusTimer.Tick += runtimeStatusTimer_Tick;
            runtimeStatusTimer.Start();
            if (watchFavoriteProcess)
            {
                ShowWaitingStatus();
                processWatchTimer.Start();
            }
            else
            {
                ShowWatchStatus("Disabled", Color.White);
            }

            UpdateRuntimeStatus();
        }

        private void runtimeStatusTimer_Tick(object sender, EventArgs e)
        {
            UpdateRuntimeStatus();
        }


        private void UpdateRuntimeStatus()
        {
            string selectedEntry = cmbProcesses.SelectedItem?.ToString();
            bool hasSelectedProcess = IsProcessEntry(selectedEntry);
            string processName = hasSelectedProcess
                ? GetProcessNameFromEntry(selectedEntry)
                : favoriteProcessName;
            Process process = null;

            // Include lookup/reselection in the handler: these can also fail
            // when Windows refuses access or the selected process exits.
            try
            {
                if (!hasSelectedProcess)
                {
                    bool processFound = UpdateUnselectedProcessStatus(processName);
                    if (string.IsNullOrWhiteSpace(dllPath) || !File.Exists(dllPath))
                        SetDllStatus("No DLL selected", NeutralStatusColor);
                    else if (!string.IsNullOrWhiteSpace(processName) && !processFound)
                        SetDllStatus($"{Path.GetFileName(dllPath)} is not injected (process not found)", NegativeStatusColor);
                    else
                        SetDllStatus("Select a running process to check", NeutralStatusColor);
                    return;
                }

                if (!TryGetSelectedProcess(out process))
                {
                    bool replacementSelected = TrySelectRestartedProcess(processName);
                    if (!replacementSelected || !TryGetSelectedProcess(out process))
                    {
                        SetProcessStatus($"{GetExecutableName(processName)} not found", NegativeStatusColor);
                        SetDllStatus(GetMissingProcessDllStatus(), NegativeStatusColor);
                        return;
                    }
                }

                SetProcessStatus($"{GetExecutableName(process.ProcessName)} found (PID {process.Id})", PositiveStatusColor);
                if (string.IsNullOrWhiteSpace(dllPath) || !File.Exists(dllPath))
                {
                    SetDllStatus("No DLL selected", NeutralStatusColor);
                    return;
                }

                string dllName = Path.GetFileName(dllPath);
                bool isInjected = IsDllLoaded(process, dllName);
                SetDllStatus($"{dllName} is {(isInjected ? "injected" : "not injected")}",
                    isInjected ? PositiveStatusColor : NegativeStatusColor);
            }
            catch (ArgumentException)
            {
                SetProcessStatus($"{GetExecutableName(processName)} not found", NegativeStatusColor);
                SetDllStatus(GetMissingProcessDllStatus(), NegativeStatusColor);
            }
            catch (InvalidOperationException)
            {
                SetProcessStatus($"{GetExecutableName(processName)} not found", NegativeStatusColor);
                SetDllStatus(GetMissingProcessDllStatus(), NegativeStatusColor);
            }
            catch (System.ComponentModel.Win32Exception error)
            {
                if (error.NativeErrorCode == 5)
                {
                    SetProcessStatus($"{GetExecutableName(processName)}: access denied", Color.Gold);
                    SetDllStatus("Unable to check (access denied)", Color.Gold);
                }
                else if (error.NativeErrorCode == 299)
                {
                    SetDllStatus("Unable to check: use the injector matching the process architecture", Color.Gold);
                }
                else
                {
                    SetDllStatus($"Unable to check (Windows error {error.NativeErrorCode})", Color.Gold);
                }
            }
            finally
            {
                process?.Dispose();
            }
        }

        private bool TrySelectRestartedProcess(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName))
                return false;

            Process[] matchingProcesses = Process.GetProcessesByName(processName);
            try
            {
                Process replacementProcess = matchingProcesses
                    .OrderByDescending(candidate => candidate.MainWindowHandle != IntPtr.Zero)
                    .ThenBy(candidate => candidate.Id)
                    .FirstOrDefault();

                if (replacementProcess == null)
                    return false;

                string expectedEntry = $"{replacementProcess.ProcessName} ({replacementProcess.Id})";
                bool wasUpdatingSelection = isUpdatingProcessSelection;

                try
                {
                    isUpdatingProcessSelection = true;
                    PopulateProcessList();

                    string replacementEntry = cmbProcesses.Items
                        .Cast<object>()
                        .Select(item => item?.ToString())
                        .FirstOrDefault(entry => string.Equals(entry, expectedEntry, StringComparison.OrdinalIgnoreCase));

                    if (replacementEntry == null)
                        return false;

                    cmbProcesses.SelectedItem = replacementEntry;
                    cmbProcesses.Text = replacementEntry;
                    cmbProcesses.DroppedDown = false;
                    return true;
                }
                finally
                {
                    isUpdatingProcessSelection = wasUpdatingSelection;
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            finally
            {
                foreach (Process matchingProcess in matchingProcesses)
                    matchingProcess.Dispose();
            }
        }

        private bool UpdateUnselectedProcessStatus(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName))
            {
                SetProcessStatus("No process selected", NeutralStatusColor);
                return false;
            }

            Process[] matchingProcesses = Process.GetProcessesByName(processName);
            try
            {
                Process foundProcess = matchingProcesses
                    .OrderByDescending(process => process.MainWindowHandle != IntPtr.Zero)
                    .ThenBy(process => process.Id)
                    .FirstOrDefault();

                if (foundProcess == null)
                {
                    SetProcessStatus($"{GetExecutableName(processName)} not found", NegativeStatusColor);
                    return false;
                }

                SetProcessStatus($"{GetExecutableName(processName)} found (not selected)", PositiveStatusColor);
                return true;
            }
            finally
            {
                foreach (Process matchingProcess in matchingProcesses)
                    matchingProcess.Dispose();
            }
        }

        private string GetMissingProcessDllStatus()
        {
            if (string.IsNullOrWhiteSpace(dllPath) || !File.Exists(dllPath))
                return "No DLL selected";

            return $"{Path.GetFileName(dllPath)} is not injected (process not found)";
        }

        private static string GetExecutableName(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName))
                return "Process";

            return processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? processName
                : processName + ".exe";
        }

        private void SetProcessStatus(string message, Color color)
        {
            lblProcessStatus.Text = "Process status: " + message;
            lblProcessStatus.ForeColor = color;
        }

        private void SetDllStatus(string message, Color color)
        {
            lblDllStatus.Text = "DLL status: " + message;
            lblDllStatus.ForeColor = color;
        }


        private bool IsDllLoaded(Process process, string dllName)
        {
            // Process.Handle requests broad access. A status query needs only
            // query information and memory read permissions.
            IntPtr handle = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, false, process.Id);
            if (handle == IntPtr.Zero)
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

            try
            {
                IntPtr[] modules = new IntPtr[1024];
                uint bytesNeeded;
                uint capacity = (uint)(IntPtr.Size * modules.Length);
                if (!EnumProcessModules(handle, modules, capacity, out bytesNeeded))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

                if (bytesNeeded > capacity)
                {
                    modules = new IntPtr[checked((int)((bytesNeeded + (uint)IntPtr.Size - 1) / (uint)IntPtr.Size))];
                    capacity = (uint)(IntPtr.Size * modules.Length);
                    if (!EnumProcessModules(handle, modules, capacity, out bytesNeeded))
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    if (bytesNeeded > capacity)
                        throw new System.ComponentModel.Win32Exception(234); // Module list changed; retry on next tick.
                }

                int moduleCount = (int)(bytesNeeded / (uint)IntPtr.Size);
                for (int i = 0; i < moduleCount; i++)
                {
                    StringBuilder moduleName = new StringBuilder((int)MAX_PATH);
                    uint length = GetModuleFileNameEx(handle, modules[i], moduleName, moduleName.Capacity);
                    if (length == 0)
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    if (string.Equals(Path.GetFileName(moduleName.ToString()), dllName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        private bool TryGetSelectedProcess(out Process process)
        {
            process = null;
            string selected = cmbProcesses.Text;
            int openParenIndex = selected.LastIndexOf("(");
            int closeParenIndex = selected.LastIndexOf(")");

            if (openParenIndex == -1 || closeParenIndex == -1 || closeParenIndex < openParenIndex)
                return false;

            string idStr = selected.Substring(openParenIndex + 1, closeParenIndex - openParenIndex - 1);
            if (!int.TryParse(idStr, out int pid))
                return false;

            try
            {
                process = Process.GetProcessById(pid);
                // GetProcessById verifies that the PID exists. HasExited adds
                // an unnecessary process-handle permission check here; callers
                // already handle a process exiting during the operation.
                return true;
            }
            catch (ArgumentException)
            {
                // The selected PID no longer exists (for example, after the game restarts).
                return false;
            }
            catch (InvalidOperationException)
            {
                // The process exited while its state was being checked.
                process?.Dispose();
                process = null;
                return false;
            }
        }

        private void ShowStaleProcessMessage(string staleProcessEntry)
        {
            string processName = GetProcessNameFromEntry(staleProcessEntry);

            isUpdatingProcessSelection = true;
            PopulateProcessList();
            cmbProcesses.SelectedIndex = -1;
            cmbProcesses.Text = string.Empty;
            isUpdatingProcessSelection = false;

            string replacementEntry = cmbProcesses.Items
                .Cast<object>()
                .Select(item => item?.ToString())
                .FirstOrDefault(entry => IsProcessEntry(entry)
                    && string.Equals(GetProcessNameFromEntry(entry), processName, StringComparison.OrdinalIgnoreCase));

            if (replacementEntry == null)
            {
                MessageBox.Show(
                    $"{processName} is no longer running, and no restarted instance was found.\n\n" +
                    "The process list has been refreshed. Start the process, then select it and try again.",
                    "Process No Longer Running",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(
                $"The previous {processName} process is no longer running. A restarted instance was found.\n\n" +
                $"{replacementEntry} will be selected automatically. Click Inject again to continue.",
                "Restarted Process Found",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            isUpdatingProcessSelection = true;
            cmbProcesses.SelectedItem = replacementEntry;
            cmbProcesses.Text = replacementEntry;
            cmbProcesses.DroppedDown = false;
            isUpdatingProcessSelection = false;
        }

        private async void btnInject_Click(object sender, EventArgs e)
        {
            //btnInject.BackColor = System.Drawing.Color.Orange;

            if (string.IsNullOrEmpty(dllPath) || !File.Exists(dllPath))
            {
                MessageBox.Show("Please select a valid DLL file.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //await Task.Delay(50);
                //btnInject.BackColor = System.Drawing.SystemColors.MenuHighlight;
                return;
            }

            string selectedProcessEntry = cmbProcesses.SelectedItem?.ToString();
            if (!IsProcessEntry(selectedProcessEntry))
            {
                MessageBox.Show("Please select a process from the dropdown.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //await Task.Delay(50);
                //btnInject.BackColor = System.Drawing.SystemColors.MenuHighlight;
                return;
            }

            Process targetProcess = null;
            try
            {
                if (!TryGetSelectedProcess(out targetProcess))
                {
                    ShowStaleProcessMessage(selectedProcessEntry);
                    return;
                }

                // Check if DLL is already loaded
                if (IsDllLoaded(targetProcess, Path.GetFileName(dllPath)))
                {
                    MessageBox.Show($"The DLL is already injected into process: {targetProcess.ProcessName}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    //await Task.Delay(50);
                    //btnInject.BackColor = System.Drawing.SystemColors.MenuHighlight;
                    return;
                }

                // Inject DLL into the target process
                InjectDLL(targetProcess);
            }
            catch (ArgumentException)
            {
                ShowStaleProcessMessage(selectedProcessEntry);
            }
            catch (InvalidOperationException)
            {
                ShowStaleProcessMessage(selectedProcessEntry);
            }
            catch (System.ComponentModel.Win32Exception error)
            {
                string message = error.NativeErrorCode == 5
                    ? "Windows denied access to the selected process. Injection was not completed."
                    : $"Unable to access the selected process (Windows error {error.NativeErrorCode}).";
                MessageBox.Show(message, "Process Access Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                targetProcess?.Dispose();
            }

            //await Task.Delay(50);
            //btnInject.BackColor = System.Drawing.SystemColors.MenuHighlight;
        }

        private void InjectDLL(Process targetProcess)
        {
            IntPtr processHandle = OpenProcess(PROCESS_INJECT_ACCESS, false, targetProcess.Id);
            if (processHandle == IntPtr.Zero)
            {
                MessageBox.Show("Failed to open process.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            IntPtr loadLibraryAddress = GetProcAddress(GetModuleHandle("kernel32.dll"), "LoadLibraryA");
            if (loadLibraryAddress == IntPtr.Zero)
            {
                MessageBox.Show("Failed to get address of LoadLibraryA.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            IntPtr dllPathLength = (IntPtr)((dllPath.Length + 1) * Marshal.SizeOf(typeof(char)));
            IntPtr allocatedMemory = VirtualAllocEx(processHandle, IntPtr.Zero, dllPathLength, MEM_COMMIT, PAGE_READWRITE);
            if (allocatedMemory == IntPtr.Zero)
            {
                MessageBox.Show("Failed to allocate memory in target process.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            bool Is32BitProcess(IntPtr handle)
            {
                bool isWow64;
                if (!IsWow64Process(handle, out isWow64))
                {
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                }
                return isWow64;
            }

            // Check if the DLL architecture matches the target process architecture
            bool is32BitProcess = Is32BitProcess(processHandle);
            bool is32BitDLL = Is32BitDLL(dllPath);

            if (is32BitProcess != is32BitDLL)
            {
                MessageBox.Show("Mismatch between DLL architecture and target process architecture.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            byte[] dllBytes = Encoding.ASCII.GetBytes(dllPath);
            UIntPtr bytesWritten;
            bool result = WriteProcessMemory(processHandle, allocatedMemory, dllBytes, (uint)dllBytes.Length, out bytesWritten);
            if (!result || bytesWritten == UIntPtr.Zero)
            {
                MessageBox.Show("Failed to write DLL path to target process memory.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            IntPtr remoteThread = CreateRemoteThread(processHandle, IntPtr.Zero, IntPtr.Zero, loadLibraryAddress, allocatedMemory, 0, out _);
            if (remoteThread == IntPtr.Zero)
            {
                MessageBox.Show($"Failed to create remote thread in target process. Error code: {Marshal.GetLastWin32Error()}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show("DLL successfully injected!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool Is32BitDLL(string dllPath)
        {
            const ushort IMAGE_FILE_MACHINE_I386 = 0x014c; // 32-bit
            const ushort IMAGE_FILE_MACHINE_AMD64 = 0x8664; // 64-bit

            try
            {
                using (var fs = new FileStream(dllPath, FileMode.Open, FileAccess.Read))
                using (var reader = new BinaryReader(fs))
                {
                    // Read the PE header (assume it starts at offset 0x3C)
                    fs.Seek(0x3C, SeekOrigin.Begin);
                    int peHeaderOffset = reader.ReadInt32();

                    // Move to the PE header signature
                    fs.Seek(peHeaderOffset, SeekOrigin.Begin);
                    string peSignature = Encoding.ASCII.GetString(reader.ReadBytes(4));
                    if (peSignature != "PE\0\0")
                        throw new Exception("Not a valid PE file");

                    // Read the machine type
                    fs.Seek(peHeaderOffset + 4, SeekOrigin.Begin);
                    ushort machineType = reader.ReadUInt16();

                    // Determine if the DLL is 32-bit or 64-bit
                    if (machineType == IMAGE_FILE_MACHINE_I386)
                    {
                        return true; // 32-bit DLL
                    }
                    else if (machineType == IMAGE_FILE_MACHINE_AMD64)
                    {
                        return false; // 64-bit DLL
                    }
                    else
                    {
                        throw new Exception("Unsupported DLL architecture.");
                    }
                }
            }
            catch
            {
                throw new Exception("Failed to determine DLL architecture.");
            }
        }
    }
}
