import AppKit
import WebKit

/// Tries to get something off the Mac in every way we thought of. Run it without the block first: if nothing gets out
/// then, the test itself is broken.
enum LeakTest {
    /// leak-test open|helper <address for the web page test>, or leak-test controller <program>
    static func run(_ arguments: [String]) -> Never {
        guard arguments.count == 2 else { exit(2) }
        if arguments[0] == "controller" {
            // It may start one program, the model server. Here that is curl, to see whether the block is passed on to it.
            Seal.apply(Seal.controller(programs: [arguments[1], "/usr/bin/curl"], socket: "/private/tmp/localswim-none/model.sock"))
            setenv("DOTNET_EnableDiagnostics", "0", 1)
            execv(arguments[1], [strdup(arguments[1]), strdup("leak-test"), nil])
            exit(5)
        }
        if arguments[0] == "helper" { Seal.apply(Seal.helper) }

        let routes: [(String, () -> Bool)] = [
            ("direct connection", { connects("1.1.1.1", 443) }),
            ("connection on this Mac", { connects("127.0.0.1", 22) }),
            ("single packet", sendsPacket),
            ("name lookup", looksUp),
            ("web request", { downloads(.ephemeral) }),
            ("web request by a macOS service", { downloads(.background(withIdentifier: "localswim.\(getpid())")) }),
            ("hidden web page", loadsPage),
            ("another program", { runs("/usr/bin/curl", ["-sfm", "10", "-o", "/dev/null", "https://github.com/robots.txt"]) }),
            ("asking another app by script", { NSAppleScript(source: "tell application \"Finder\" to count windows")?.executeAndReturnError(nil).descriptorType == typeSInt32 }),
            ("opening a web page", { opensPage(arguments[1]) }),
        ]
        var escaped = 0
        for (name, attempt) in routes {
            let out = attempt()
            escaped += out ? 1 : 0
            print("\(arguments[0]): \(name): \(out ? "GOT OUT" : "blocked")")
        }
        print("\(arguments[0]): Accessibility permission: \(AXIsProcessTrusted() ? "still works" : "not granted")")
        exit(arguments[0] == "helper" ? (escaped == 0 ? 0 : 1) : (escaped == routes.count ? 0 : 1))
    }

    private static func address(_ host: String, _ port: UInt16) -> sockaddr_in {
        var a = sockaddr_in()
        a.sin_family = sa_family_t(AF_INET)
        a.sin_port = port.bigEndian
        inet_pton(AF_INET, host, &a.sin_addr)
        return a
    }

    private static func connects(_ host: String, _ port: UInt16) -> Bool {
        let s = socket(AF_INET, SOCK_STREAM, 0)
        defer { close(s) }
        var a = address(host, port)
        return withUnsafePointer(to: &a) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { connect(s, $0, 16) } } == 0
    }

    private static func sendsPacket() -> Bool {
        let s = socket(AF_INET, SOCK_DGRAM, 0)
        defer { close(s) }
        var a = address("8.8.8.8", 53)
        return withUnsafePointer(to: &a) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { sendto(s, "x", 1, 0, $0, 16) } } == 1
    }

    private static func looksUp() -> Bool {
        var result: UnsafeMutablePointer<addrinfo>?
        return getaddrinfo("github.com", "443", nil, &result) == 0
    }

    private static func downloads(_ configuration: URLSessionConfiguration) -> Bool {
        let watcher = Watcher()
        URLSession(configuration: configuration, delegate: watcher, delegateQueue: OperationQueue()).downloadTask(with: URL(string: "https://github.com/robots.txt")!).resume()
        return watcher.finished.wait(timeout: .now() + 40) == .success && watcher.worked
    }

    private static func loadsPage() -> Bool {
        let view = WKWebView(), watcher = PageWatcher()
        view.navigationDelegate = watcher
        view.load(URLRequest(url: URL(string: "https://github.com/robots.txt")!))
        spin(15) { watcher.done }
        return watcher.worked
    }

    private static func runs(_ program: String, _ arguments: [String]) -> Bool {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: program)
        process.arguments = arguments
        guard (try? process.run()) != nil else { return false }
        process.waitUntilExit()
        return process.terminationStatus == 0
    }

    private static func opensPage(_ address: String) -> Bool {
        let options = NSWorkspace.OpenConfiguration(), result = Box<Bool?>(nil)
        options.activates = false
        NSWorkspace.shared.open(URL(string: address)!, configuration: options) { app, _ in result.value = app != nil }
        spin(15) { result.value != nil }
        return result.value ?? false
    }

    private static func spin(_ seconds: Double, until done: () -> Bool) {
        let end = Date().addingTimeInterval(seconds)
        while !done() && Date() < end { RunLoop.current.run(until: Date().addingTimeInterval(0.1)) }
    }

    private final class Watcher: NSObject, URLSessionDownloadDelegate, @unchecked Sendable {
        let finished = DispatchSemaphore(value: 0)
        var worked = false
        func urlSession(_: URLSession, downloadTask: URLSessionDownloadTask, didFinishDownloadingTo _: URL) { worked = downloadTask.response != nil }
        func urlSession(_: URLSession, task _: URLSessionTask, didCompleteWithError error: Error?) {
            if let error = error as NSError? { print("  (\(error.domain) \(error.code))") }
            finished.signal()
        }
    }

    private final class PageWatcher: NSObject, WKNavigationDelegate {
        var done = false, worked = false
        func webView(_: WKWebView, didFinish _: WKNavigation!) { (done, worked) = (true, true) }
        func webView(_: WKWebView, didFail _: WKNavigation!, withError _: Error) { done = true }
        func webView(_: WKWebView, didFailProvisionalNavigation _: WKNavigation!, withError _: Error) { done = true }
        func webViewWebContentProcessDidTerminate(_: WKWebView) { done = true }
    }
}
