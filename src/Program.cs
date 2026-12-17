using System;
using System.IO;
using System.Windows.Forms;

namespace AgencyFee
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                LogError(e.Exception);
                MessageBox.Show("程序遇到未处理的问题：\r\n" + e.Exception.Message,
                    "招标代理服务费计算器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            try
            {
                MainForm form = new MainForm();
                int autoCloseSeconds = 0;
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("/autoclose=", StringComparison.OrdinalIgnoreCase))
                    {
                        int.TryParse(args[i].Substring(11), out autoCloseSeconds);
                    }
                }
                if (autoCloseSeconds > 0)
                {
                    Timer timer = new Timer();
                    timer.Interval = autoCloseSeconds * 1000;
                    timer.Tick += delegate { timer.Stop(); form.Close(); };
                    form.Shown += delegate { timer.Start(); };
                }
                Application.Run(form);
            }
            catch (Exception ex)
            {
                LogError(ex);
                MessageBox.Show("程序启动失败：\r\n" + ex.Message,
                    "招标代理服务费计算器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void LogError(Exception ex)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup_error.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex + "\r\n\r\n");
            }
            catch { }
        }
    }
}
