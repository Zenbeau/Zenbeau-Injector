using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    public partial class Form1
    {
        private const int InjectHotkeyId = 0x5A49;
        private bool injectHotkeyRegistered, handlingInjectHotkey;
        private int injectHotkeyError;
        private ToolTip injectHotkeyTooltip;
        private readonly Timer injectHotkeyTimer = new Timer { Interval = 20 };
        private bool injectHotkeyDown;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        private void RegisterInjectHotkey()
        {
            if (DesignMode || injectHotkeyRegistered || !IsHandleCreated || Disposing) return;
            injectHotkeyRegistered = RegisterHotKey(Handle, InjectHotkeyId,
                0x0001 | 0x4000 /* MOD_ALT | MOD_NOREPEAT */, (uint)Keys.Insert);
            injectHotkeyError = injectHotkeyRegistered ? 0 : Marshal.GetLastWin32Error();
            if (injectHotkeyRegistered)
            {
                // Some fullscreen applications prevent WM_HOTKEY delivery. Read
                // current key state as a fallback, without installing a keyboard hook.
                injectHotkeyDown = IsInjectHotkeyDown();
                injectHotkeyTimer.Tick -= PollInjectHotkey;
                injectHotkeyTimer.Tick += PollInjectHotkey;
                injectHotkeyTimer.Start();
            }
            UpdateInjectHotkeyTooltip();
        }

        private static bool IsInjectHotkeyDown()
        {
            return GetAsyncKeyState((int)Keys.Menu) < 0 &&
                GetAsyncKeyState((int)Keys.Insert) < 0 &&
                GetAsyncKeyState((int)Keys.ControlKey) >= 0 &&
                GetAsyncKeyState((int)Keys.ShiftKey) >= 0 &&
                GetAsyncKeyState((int)Keys.LWin) >= 0 &&
                GetAsyncKeyState((int)Keys.RWin) >= 0;
        }

        private void PollInjectHotkey(object sender, EventArgs e)
        {
            UpdateInjectHotkeyState(IsInjectHotkeyDown());
        }

        private void UpdateInjectHotkeyState(bool down)
        {
            if (!down) { injectHotkeyDown = false; return; }
            InvokeInjectHotkey();
        }

        private void InvokeInjectHotkey()
        {
            if (!injectHotkeyRegistered || injectHotkeyDown || handlingInjectHotkey) return;
            // Both notification and polling share this latch. Holding the keys,
            // or receiving both paths, must not inject twice. Release re-arms it.
            injectHotkeyDown = true;
            if (!Enabled || !Visible || !btnInject.Enabled || Disposing) return;
            handlingInjectHotkey = true;
            try
            {
                // Preserve the accepted process, rather than a hovered list row.
                if (cmbProcesses.DroppedDown)
                {
                    bool previous = isUpdatingProcessSelection;
                    isUpdatingProcessSelection = true;
                    try
                    {
                        string entry = cmbProcesses.Text;
                        cmbProcesses.SelectedIndex = cmbProcesses.Items.IndexOf(entry);
                        cmbProcesses.Text = entry;
                        cmbProcesses.DroppedDown = false;
                    }
                    finally { isUpdatingProcessSelection = previous; }
                }
                btnInject.PerformClick();
            }
            finally { handlingInjectHotkey = false; }
        }

        private void UpdateInjectHotkeyTooltip()
        {
            injectHotkeyTooltip?.SetToolTip(btnInject, injectHotkeyRegistered
                ? "Alt+Insert is the hotkey to inject.\nInjects the selected DLL into the selected process, including while the game has focus."
                : "Alt+Insert is the hotkey to inject.\nThe hotkey is currently unavailable (Windows error " + injectHotkeyError + "). Another application may be using it; close that application and activate this injector to retry. You can still click Inject.");
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterInjectHotkey();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            RegisterInjectHotkey();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            injectHotkeyTimer.Stop();
            injectHotkeyDown = false;
            if (injectHotkeyRegistered) UnregisterHotKey(Handle, InjectHotkeyId);
            injectHotkeyRegistered = false;
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0312 /* WM_HOTKEY */ && message.WParam.ToInt32() == InjectHotkeyId)
            {
                InvokeInjectHotkey();
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
        }
    }
}
