import AppKit

// One program with three jobs, so macOS shows one name in the Accessibility list.
func startedByLauncher() -> Bool {
    var path = [CChar](repeating: 0, count: 4096)
    return proc_pidpath(getppid(), &path, 4096) > 0 && String(cString: path) == Bundle.main.executableURL?.resolvingSymlinksInPath().path
}

let arguments = Array(CommandLine.arguments.dropFirst())
switch arguments.first {
case "serve":
    guard startedByLauncher() else {
        say("The helper only works for LocalSwim itself.")
        exit(6)
    }
    Seal.apply(Seal.helper)
    Helper().serve()
case "sealed": // sealed <profile> <program> <arguments>
    Seal.apply(arguments[1])
    setenv("DOTNET_EnableDiagnostics", "0", 1) // .NET would otherwise open a socket for debuggers.
    execv(arguments[2], arguments[2...].map { strdup($0) } + [nil])
    say("LocalSwim could not start its controller: \(String(cString: strerror(errno)))")
    exit(5)
case "has-permission":
    exit(AXIsProcessTrusted() && CGPreflightPostEventAccess() ? 0 : 1)
case "leak-test":
    LeakTest.run(Array(arguments.dropFirst()))
case "run":
    Launcher(arguments: arguments).run()
default:
    say("LocalSwim run --server <llama-server> --model <file.gguf> [--request <text> | --request-file <file>] [--result <file>] [--log <file>] [--browser-profile <folder>] [--unattended]")
    exit(2)
}
