// A stand-in for min-ed-launcher and companion apps in the tests (docs/decisions/v0.11.md, docs/plan.md "FakeLauncher").
// It prints "ARGS: a|b|..." and then follows the script given by "--fake-script <path>", one command per line:
//   out <text>    a line on stdout          outn <text>   stdout without a newline (a login prompt)
//   err <text>    a line on stderr          sleep <ms>    waits
//   wait          blocks until killed       readkey       waits for a line on stdin (EOF ends it too)
//   exit <code>   exits with that code (0 at the end of the script otherwise)
// It never asks for, reads or stores a credential: a "login prompt" is only printed text.

using System.Text;

var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
var stderr = new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { AutoFlush = true };

stdout.WriteLine("ARGS: " + string.Join("|", args));

int scriptIndex = Array.IndexOf(args, "--fake-script");
if (scriptIndex < 0 || scriptIndex + 1 >= args.Length)
{
    return 0;
}

foreach (string raw in File.ReadAllLines(args[scriptIndex + 1]))
{
    string line = raw.TrimEnd('\r');
    if (line.Length == 0)
    {
        continue;
    }

    int space = line.IndexOf(' ');
    string command = space < 0 ? line : line[..space];
    string rest = space < 0 ? "" : line[(space + 1)..];

    switch (command)
    {
        case "out":
            stdout.WriteLine(rest);
            break;
        case "outn":
            stdout.Write(rest);
            break;
        case "err":
            stderr.WriteLine(rest);
            break;
        case "sleep":
            Thread.Sleep(int.Parse(rest, System.Globalization.CultureInfo.InvariantCulture));
            break;
        case "wait":
            Thread.Sleep(Timeout.Infinite);
            break;
        case "readkey":
            Console.In.ReadLine();
            break;
        case "exit":
            return int.Parse(rest, System.Globalization.CultureInfo.InvariantCulture);
        default:
            stderr.WriteLine("FakeLauncher: unknown command: " + command);
            return 99;
    }
}

return 0;
