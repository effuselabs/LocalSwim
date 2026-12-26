import Foundation

/// Cuts a program off from the network for good. It is applied once, before any work, and can't be undone.
/// Apple does not support custom sandbox profiles in other companies' apps, so Phase 1 has to settle what replaces this.
enum Seal {
    @_silgen_name("sandbox_init")
    private static func sandboxInit(_ profile: UnsafePointer<CChar>, _ flags: UInt64, _ error: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>) -> Int32

    /// Blocking sockets is not enough. macOS has services that download on a program's behalf, and any program
    /// can ask for a web page to be opened. Those are closed as well.
    private static let common = """
        (version 1)(allow default)
        (deny network*)
        (deny lsopen)
        (deny appleevent-send)
        (deny mach-lookup (global-name-prefix "com.apple.nsurlsessiond") (global-name-regex #"^com\\.apple\\.WebKit"))
        (deny process-exec*)
        """

    static let helper = common

    /// The controller may start the model server, which inherits the same limits, and talk to it through one file.
    static func controller(programs: [String], socket: String) -> String {
        common
            + "(allow process-exec* " + programs.map { "(literal \(quoted($0)))" }.joined(separator: " ") + ")"
            + "(allow network* (local unix-socket (path-literal \(quoted(socket)))) (remote unix-socket (path-literal \(quoted(socket)))))"
    }

    static func apply(_ profile: String) {
        var error: UnsafeMutablePointer<CChar>?
        guard sandboxInit(profile, 0, &error) == 0 else {
            say("LocalSwim could not block the internet, so it did not start. \(error.map { String(cString: $0) } ?? "")")
            exit(5)
        }
    }

    private static func quoted(_ path: String) -> String {
        "\"" + path.replacingOccurrences(of: "\\", with: "\\\\").replacingOccurrences(of: "\"", with: "\\\"") + "\""
    }
}
