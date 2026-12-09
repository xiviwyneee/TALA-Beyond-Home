using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: AssemblyTitle("TALA: Beyond Home")]
[assembly: AssemblyProduct("TALA: Beyond Home")]
[assembly: AssemblyDescription("TALA: Beyond Home by Group 7")]

internal static class PortableTala
{
    [STAThread]
    private static int Main(string[] args)
    {
        string unpacked = Path.Combine(Path.GetTempPath(), "TALA-Rover-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(unpacked);
            using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("tala.game.zip"))
            using (var gameFiles = new ZipArchive(payload, ZipArchiveMode.Read))
                gameFiles.ExtractToDirectory(unpacked);

            var start = new ProcessStartInfo(Path.Combine(unpacked, "TALA Beyond Home.exe"))
            {
                WorkingDirectory = unpacked,
                UseShellExecute = false,
                Arguments = string.Join(" ", args.Select(QuoteArgument))
            };
            using (var game = Process.Start(start))
            {
                game.WaitForExit();
                return game.ExitCode;
            }
        }
        catch (Exception error)
        {
            if (!args.Contains("--headless"))
                MessageBox.Show("Could not open TALA. " + error.Message, "TALA: Beyond Home", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        finally
        {
            try { Directory.Delete(unpacked, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static string QuoteArgument(string argument)
    {
        return "\"" + Regex.Replace(argument, @"(\\*)(""|$)", match =>
        {
            int slashes = match.Groups[1].Length * 2;
            return match.Groups[2].Length == 0 ? new string('\\', slashes) : new string('\\', slashes + 1) + "\"";
        }) + "\"";
    }
}