// The only part that needs an administrator. It adds or removes the firewall rules for the programs in its own folder, and
// for any other program named after the command. It does nothing else.
using System.Runtime.InteropServices;
using LocalSwim.Windows;

if (args.Length == 0 || args[0] is not ("block-internet" or "remove"))
{
    Console.Error.WriteLine("localswim-setup block-internet|remove [other programs]");
    return 2;
}
var programs = NoInternet.ProgramsIn(AppContext.BaseDirectory).Concat(args[1..]).ToList();
try
{
    if (args[0] == "remove")
    {
        NoInternet.Remove(programs);
        return 0;
    }
    NoInternet.Add(programs);
    var problem = NoInternet.Problem(programs);
    Console.WriteLine(problem ?? "LocalSwim's internet access is blocked.");
    return problem is null ? 0 : 1;
}
catch (Exception e) when (e is COMException or UnauthorizedAccessException or InvalidOperationException)
{
    Console.Error.WriteLine($"The firewall rules could not be changed: {e.Message}");
    return 1;
}
