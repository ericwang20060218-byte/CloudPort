using System;
using System.IO;
using System.Linq;
using CloudPort.Core;

// Executable integration example. Never connects to an Apple account.
class Program
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("Failed: " + name);
        Console.WriteLine("PASS " + name);
    }

    static void ExpectCancellation(Action action)
    {
        try { action(); }
        catch (OperationCanceledException) { return; }
        throw new Exception("Expected cancellation.");
    }

    static void Main()
    {
        var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "CloudPort-" + Guid.NewGuid().ToString("N")));
        try
        {
            var input = Path.Combine(temp.FullName, "测试：旅行.txt");
            var output = Path.Combine(temp.FullName, "copy.txt");
            File.WriteAllText(input, "CloudPort.Core");
            var drive = CloudPortClient.OpenSandbox();
            using (drive)
            {
                Check(drive.List().Count == 0, "isolated session");
                drive.CreateFolder("", "demo");
                drive.Upload(input, "demo", (bytes, total, rate) => Console.WriteLine("{0}/{1} bytes", bytes, total));
                var file = drive.List("demo").Single();
                Check(file.Name == Path.GetFileName(input) && file.Size == new FileInfo(input).Length, "upload and list");
                ExpectCancellation(() => drive.Upload(input, "demo"));
                drive.Move("demo", file, "", "moved.txt");
                drive.Download("moved.txt", output);
                Check(File.ReadAllText(output) == "CloudPort.Core", "move, rename and download");
                ExpectCancellation(() => drive.Download("moved.txt", output));
                var targets = drive.List().ToArray();
                ExpectCancellation(() => drive.Delete("", targets, prompt => false));
                Check(drive.List().Count == 2, "refuse overwrite and deletion");
                drive.Delete("", targets, prompt => true); // Temporary sandbox entries only.
                Check(drive.List().Count == 0 && File.Exists(input), "delete only sandbox entries");
            }
            try { drive.List(); throw new Exception("Session not closed."); }
            catch (ObjectDisposedException) { Console.WriteLine("PASS disposed session"); }
        }
        finally { temp.Delete(true); }
    }
}
