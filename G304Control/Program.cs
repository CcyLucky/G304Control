using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace G304Control
{
    static class Program
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--gen-icon" && args.Length > 1)
            {
                TrayIconGenerator.SaveStaticAppIcon(args[1]);
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\G304Control_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("G304 控制中心已经在运行，请检查右下角系统托盘图标。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try { SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
