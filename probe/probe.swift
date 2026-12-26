import AppKit
import ApplicationServices
import Network
import Darwin

@_silgen_name("sandbox_init") func sandbox_init(_ p: UnsafePointer<CChar>, _ f: UInt64, _ e: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>) -> Int32
setvbuf(stdout, nil, _IONBF, 0)
var args = Array(CommandLine.arguments.dropFirst())
if let i = args.firstIndex(of: "--seatbelt") {
    args.remove(at: i)
    var e: UnsafeMutablePointer<CChar>? = nil
    let p = "(version 1)(allow default)(deny network*)(deny process-exec*)(deny mach-lookup (global-name-prefix \"com.apple.nsurlsessiond\"))"
    print("sandbox_init", sandbox_init(p, 0, &e), e.map { String(cString: $0) } ?? "")
}
func at(_ e: AXUIElement, _ a: String) -> CFTypeRef? { var v: CFTypeRef?; return AXUIElementCopyAttributeValue(e, a as CFString, &v) == .success ? v : nil }
func dump(_ e: AXUIElement, _ d: Int = 0, _ max: Int = 9) {
    let keys = ["AXRole","AXSubrole","AXIdentifier","AXTitle","AXDescription","AXValue","AXDocument","AXFilename","AXURL","AXFocused"]
    let s = keys.compactMap { k -> String? in guard let v = at(e,k) else { return nil }; let t = String(describing: v).replacingOccurrences(of: "\n", with: "\\n"); return t.isEmpty ? nil : "\(k.dropFirst(2))=\(t.prefix(70))" }.joined(separator: " ")
    print(String(repeating: "  ", count: d) + s)
    if d < max, let c = at(e, "AXChildren") as? [AXUIElement] { for x in c.prefix(40) { dump(x, d+1, max) } }
}
func tcp(_ host: String, _ port: UInt16) -> String {
    let s = socket(AF_INET, SOCK_STREAM, 0); if s < 0 { return "socket errno \(errno)" }; defer { close(s) }
    var a = sockaddr_in(); a.sin_family = sa_family_t(AF_INET); a.sin_port = port.bigEndian; inet_pton(AF_INET, host, &a.sin_addr)
    var tv = timeval(tv_sec: 5, tv_usec: 0); setsockopt(s, SOL_SOCKET, SO_SNDTIMEO, &tv, socklen_t(MemoryLayout<timeval>.size))
    let r = withUnsafePointer(to: &a) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { connect(s, $0, 16) } }
    return r == 0 ? "CONNECTED" : "blocked/failed errno \(errno) \(String(cString: strerror(errno)))"
}
func udp() -> String {
    let s = socket(AF_INET, SOCK_DGRAM, 0); if s < 0 { return "socket errno \(errno)" }; defer { close(s) }
    var a = sockaddr_in(); a.sin_family = sa_family_t(AF_INET); a.sin_port = UInt16(53).bigEndian; inet_pton(AF_INET, "8.8.8.8", &a.sin_addr)
    let r = withUnsafePointer(to: &a) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { sendto(s, "x", 1, 0, $0, 16) } }
    return r == 1 ? "SENT" : "errno \(errno)"
}
func dns() -> String { var r: UnsafeMutablePointer<addrinfo>?; let c = getaddrinfo("leak-\(getpid()).example.com", "443", nil, &r); return "code \(c) \(String(cString: gai_strerror(c)))" }
func dnsReal() -> String { var r: UnsafeMutablePointer<addrinfo>?; let c = getaddrinfo("github.com", "443", nil, &r); return c == 0 ? "RESOLVED" : "code \(c)" }
final class D: NSObject, URLSessionDownloadDelegate {
    let g = DispatchSemaphore(value: 0); var out = "no answer in 25 s"
    func urlSession(_ s: URLSession, downloadTask t: URLSessionDownloadTask, didFinishDownloadingTo l: URL) { out = "DOWNLOADED \((t.response as? HTTPURLResponse)?.statusCode ?? 0)" }
    func urlSession(_ s: URLSession, task: URLSessionTask, didCompleteWithError e: Error?) { if let e { out = "error \((e as NSError).domain) \((e as NSError).code)" }; g.signal() }
}
func url(_ c: URLSessionConfiguration) -> String { let d = D(); let s = URLSession(configuration: c, delegate: d, delegateQueue: OperationQueue()); s.downloadTask(with: URL(string: "https://api.github.com/zen")!).resume(); _ = d.g.wait(timeout: .now()+25); return d.out }
func sh(_ p: String, _ a: [String]) -> String { let t = Process(); t.executableURL = URL(fileURLWithPath: p); t.arguments = a; do { try t.run(); t.waitUntilExit(); return "exit \(t.terminationStatus)" } catch { return "could not start: \((error as NSError).code)" } }
func key(_ k: CGKeyCode, _ f: CGEventFlags = []) { for d in [true,false] { let e = CGEvent(keyboardEventSource: nil, virtualKey: k, keyDown: d)!; e.flags = f; e.post(tap: .cghidEventTap) }; usleep(50000) }
func spin(_ s: Double) { RunLoop.current.run(until: Date().addingTimeInterval(s)) }
func launch(_ id: String, _ a: [String], new: Bool) -> NSRunningApplication? {
    guard let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) else { print("no app", id); return nil }
    let c = NSWorkspace.OpenConfiguration(); c.arguments = a; c.createsNewApplicationInstance = new; c.activates = true
    var r: NSRunningApplication?; var done = false
    NSWorkspace.shared.openApplication(at: u, configuration: c) { x, e in r = x; if let e { print("launch error", e) }; done = true }
    let end = Date().addingTimeInterval(100); while !done && Date() < end { spin(0.1) }; print("launched after", 100 - end.timeIntervalSinceNow, done); return r
}
switch args.first ?? "" {
case "trust": print("AXIsProcessTrusted", AXIsProcessTrusted(), "post", CGPreflightPostEventAccess(), "listen", CGPreflightListenEventAccess())
case "front": print("front", NSWorkspace.shared.frontmostApplication?.bundleIdentifier ?? "nil"); print(NSWorkspace.shared.runningApplications.filter { $0.activationPolicy == .regular }.map { $0.bundleIdentifier ?? "?" })
case "openurl":
    var done = false; let c = NSWorkspace.OpenConfiguration(); c.activates = false
    NSWorkspace.shared.open(URL(string: args[1])!, configuration: c) { a, e in print("open url ->", a?.bundleIdentifier ?? "nil", e.map { "\($0)" } ?? "no error"); done = true }
    let end = Date().addingTimeInterval(15); while !done && Date() < end { spin(0.1) }
case "files":
    print("read", (try? String(contentsOfFile: args[1], encoding: .utf8)) ?? "nil", "exists", FileManager.default.fileExists(atPath: args[1]), "list", (try? FileManager.default.contentsOfDirectory(atPath: (args[1] as NSString).deletingLastPathComponent)) ?? ["denied"])
case "leak":
    print("tcp 1.1.1.1:443      ", tcp("1.1.1.1", 443)); print("tcp loopback :22     ", tcp("127.0.0.1", 22))
    print("udp 8.8.8.8:53       ", udp()); print("dns example          ", dns()); print("dns github           ", dnsReal())
    print("URLSession           ", url(.ephemeral)); print("URLSession background", url(.background(withIdentifier: "ls.\(getpid())")))
    print("system service (xpc nsurlstorage) skipped")
    print("curl child           ", sh("/usr/bin/curl", ["-sS","-m","10","-o","/dev/null","https://api.github.com/zen"]))
    print("AX trusted           ", AXIsProcessTrusted())
case "textedit":
    guard let app = launch("com.apple.TextEdit", ["-NSShowAppCentricOpenPanelInsteadOfUntitledFile","NO","-RichText","0","-ApplePersistenceIgnoreState","YES","-SmartQuotes","0","-SmartDashes","0","-CorrectSpellingAutomatically","0"], new: true) else { exit(1) }
    spin(4); print("pid", app.processIdentifier, "active", app.isActive, "front", NSWorkspace.shared.frontmostApplication?.bundleIdentifier ?? "nil")
    let ax = AXUIElementCreateApplication(app.processIdentifier)
    for w in at(ax,"AXWindows") as? [AXUIElement] ?? [] { print("WINDOW"); dump(w) }
    let e = CGEvent(keyboardEventSource: nil, virtualKey: 0, keyDown: true)!; let t = Array("Hi café 1\"2".utf16); e.keyboardSetUnicodeString(stringLength: t.count, unicodeString: t); e.post(tap: .cghidEventTap); spin(0.5)
    key(1, .maskCommand); spin(4)
    for w in at(ax,"AXWindows") as? [AXUIElement] ?? [] { print("WINDOW after cmd-S"); dump(w, 0, 12) }
    key(5, [.maskCommand, .maskShift]); spin(3)
    for w in at(ax,"AXWindows") as? [AXUIElement] ?? [] { print("WINDOW after cmd-shift-G"); dump(w, 0, 12) }
    app.forceTerminate()
case "finder":
    let dir = URL(fileURLWithPath: args[1]); NSWorkspace.shared.open(dir); spin(4)
    let f = NSRunningApplication.runningApplications(withBundleIdentifier: "com.apple.finder")[0]; let ax = AXUIElementCreateApplication(f.processIdentifier)
    for w in at(ax,"AXWindows") as? [AXUIElement] ?? [] { print("FINDER"); dump(w, 0, 10) }
case "chrome":
    let id = args.count > 2 ? args[2] : "com.google.Chrome"
    guard let app = launch(id, ["--user-data-dir=/tmp/prof-\(getpid())","--no-first-run","--no-default-browser-check","--disable-sync","--force-renderer-accessibility","--new-window",args[1]], new: true) else { exit(1) }
    spin(10); print("pid", app.processIdentifier, "front", NSWorkspace.shared.frontmostApplication?.bundleIdentifier ?? "nil")
    let ax = AXUIElementCreateApplication(app.processIdentifier)
    for w in at(ax,"AXWindows") as? [AXUIElement] ?? [] { print("BROWSER"); dump(w, 0, 22) }
    app.forceTerminate()
case "pointer":
    let a = CGEvent(source: nil)!.location; CGWarpMouseCursorPosition(CGPoint(x: a.x+100, y: a.y)); spin(0.2); print("pointer", a, "->", CGEvent(source: nil)!.location)
    let e = CGEvent(keyboardEventSource: nil, virtualKey: 53, keyDown: true)!; e.post(tap: .cghidEventTap); usleep(50000)
    print("esc hid", CGEventSource.keyState(.hidSystemState, key: 53), "session", CGEventSource.keyState(.combinedSessionState, key: 53))
    CGEvent(keyboardEventSource: nil, virtualKey: 53, keyDown: false)!.post(tap: .cghidEventTap); usleep(50000)
    print("esc after", CGEventSource.keyState(.hidSystemState, key: 53), "counter", CGEventSource.counterForEventType(.combinedSessionState, eventType: .keyDown))
default: print("?")
}
