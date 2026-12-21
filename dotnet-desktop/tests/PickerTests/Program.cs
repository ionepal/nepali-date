// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Plain console tests of the desktop pickers (no test framework): the shared core (PICKER-SPEC §6), the WinForms
// controls, the WPF controls, and rendered PNGs of both. Usage: PickerTests [folder for the PNGs]
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace PickerTests
{
    internal static class T
    {
        public static int Passed, Failed;
        public static readonly List<string> Failures = new List<string>();
        public static string? OutDir;

        public static void Check(string name, bool ok, string? detail = null)
        {
            if (ok) { Passed++; return; }
            Failed++;
            string line = "FAIL " + name + (detail != null ? " — " + detail : "");
            Failures.Add(line);
            Console.WriteLine(line);
        }

        public static void Eq<TV>(string name, TV expected, TV actual) =>
            Check(name, EqualityComparer<TV>.Default.Equals(expected, actual), "expected <" + expected + "> got <" + actual + ">");

        public static void Run(string group, Action body)
        {
            try { body(); }
            catch (Exception e) { Check(group + " threw", false, e.ToString()); }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            T.OutDir = args.Length > 0 ? args[0] : null;
            if (T.OutDir != null) Directory.CreateDirectory(T.OutDir);
            string fx =
#if NETFRAMEWORK
                ".NET Framework " + Environment.Version;
#else
                System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
#endif
            Console.WriteLine("Picker tests on " + fx);

            T.Run("core", CoreTests.Run);
            T.Run("winforms", WinFormsTests.Run);

            Exception? wpfError = null;
            var th = new Thread(() => { try { WpfTests.Run(); } catch (Exception e) { wpfError = e; } });
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
            th.Join();
            if (wpfError != null) T.Check("wpf threw", false, wpfError.ToString());

            Console.WriteLine($"passed {T.Passed}, failed {T.Failed}");
            return T.Failed == 0 ? 0 : 1;
        }
    }
}
