import AppKit
import Synchronization

/// The part the person starts. It starts the other parts, opens apps for them, and watches for Stop.
/// It has to stay outside the network block, because macOS ignores an app's start options when a sealed program
/// opens it. So it is kept small, and it opens only what the request names.
final class Launcher {
    private let arguments: [String]
    private let request: String
    private var helper: pid_t = 0, controller: pid_t = 0
    private var toHelper: Int32 = -1, fromHelper: Int32 = -1
    private let stopped = Flag()
    private let folder: String

    init(arguments: [String]) {
        self.arguments = arguments
        request = Launcher.value("--request", arguments)
            ?? Launcher.value("--request-file", arguments).flatMap { try? String(contentsOfFile: $0, encoding: .utf8) } ?? ""
        var template = Array("/private/tmp/localswim.XXXXXX".utf8CString)
        folder = String(cString: mkdtemp(&template)) // Only this user can open it. It holds the way in to the model.
    }

    static func value(_ name: String, _ arguments: [String]) -> String? {
        guard let i = arguments.firstIndex(of: name), i + 1 < arguments.count else { return nil }
        return arguments[i + 1]
    }

    func run() -> Never {
        let me = Bundle.main.executablePath!
        let program = Bundle.main.bundlePath + "/Contents/Resources/controller/localswim"
        let socket = folder + "/model.sock"
        let server = Launcher.value("--server", arguments).map { URL(fileURLWithPath: $0).resolvingSymlinksInPath().path } ?? ""

        let asks = pipe(), replies = pipe(), opens = pipe(), opened = pipe()
        (toHelper, fromHelper) = (opened.write, opens.read)
        // The helper gets its four pipe ends as 3 to 6, the controller its two as 3 and 4. Nothing else can reach them.
        helper = spawn(me, ["serve"], [asks.read, replies.write, opened.read, opens.write])
        controller = spawn(me, ["sealed", Seal.controller(programs: [program, server].filter { !$0.isEmpty }, socket: socket), program] + arguments + ["--server-socket", socket],
                           [replies.read, asks.write])
        for end in [asks.read, asks.write, replies.read, replies.write, opens.write, opened.read] { close(end) }

        Thread.detachNewThread { self.serveOpens() }
        let watch = Thread { self.watchForStop() }
        watch.qualityOfService = .userInteractive
        watch.start()
        Thread.detachNewThread {
            var status: Int32 = 0
            while waitpid(self.controller, &status, 0) < 0 && errno == EINTR {}
            self.finish(status & 0x7f == 0 ? (status >> 8) & 0xff : 4)
        }
        signal(SIGTERM, SIG_IGN)
        let quit = DispatchSource.makeSignalSource(signal: SIGTERM, queue: .global())
        quit.setEventHandler { kill(self.controller, SIGKILL) }
        quit.resume()
        while true { RunLoop.current.run(until: Date().addingTimeInterval(1)) }
    }

    private func finish(_ code: Int32) -> Never {
        kill(helper, SIGKILL)
        kill(-controller, SIGKILL) // The model server shares its group.
        try? FileManager.default.removeItem(atPath: folder)
        exit(code)
    }

    // ---- Stop ----

    /// Esc or a mouse movement. This runs in a different program from the helper and the controller, so it works when
    /// either hangs. LocalSwim never moves the pointer on a Mac, and sends its keys straight to one app, so any change is the person's.
    private func watchForStop() {
        let expected = pointer()
        while true {
            usleep(25_000)
            let now = pointer()
            let moved = abs(now.x - expected.x) > 15 || abs(now.y - expected.y) > 15
            guard moved || CGEventSource.keyState(.hidSystemState, key: 53) else { continue }
            stopped.set()
            kill(helper, SIGUSR1)
            kill(controller, SIGINT)
            sleep(3)
            say("LocalSwim did not close in time after a stop, so it was ended.")
            kill(controller, SIGKILL)
            return
        }
    }

    private func pointer() -> CGPoint { CGEvent(source: nil)?.location ?? .zero }

    // ---- Opening apps ----

    private func serveOpens() {
        let line = Line(input: fromHelper, output: toHelper)
        while let data = line.read() {
            guard let ask = try? JSONDecoder().decode(Launch.self, from: data) else { continue }
            line.write(stopped.isSet ? Launched(problem: "stopped") : open(ask))
        }
    }

    /// The check on the request is repeated here on purpose. Opening a web address is a way to send data out, and this
    /// is the only place it can happen.
    private func open(_ ask: Launch) -> Launched {
        let options = NSWorkspace.OpenConfiguration()
        options.activates = true
        switch ask.what {
        case "note":
            // A separate copy of TextEdit, so notes the person has open are never touched. These settings last for this copy only.
            options.createsNewApplicationInstance = true
            options.arguments = ["-NSShowAppCentricOpenPanelInsteadOfUntitledFile", "NO", "-RichText", "0", "-ApplePersistenceIgnoreState", "YES",
                                 "-SmartQuotes", "NO", "-SmartDashes", "NO", "-TextReplacement", "NO", "-CorrectSpellingAutomatically", "NO"]
            return openApp("com.apple.TextEdit", options)
        case "app":
            // The same names as Platform.Mac.Apps in LocalSwim.Core.
            let listed = ["Calculator": "com.apple.calculator", "Finder": "com.apple.finder", "System Settings": "com.apple.systempreferences",
                          "Mail": "com.apple.mail", "Calendar": "com.apple.iCal", "Notes": "com.apple.Notes", "Safari": "com.apple.Safari"]
            guard let id = listed[ask.argument], request.localizedCaseInsensitiveContains(ask.argument)
            else { return Launched(problem: "that app is not on the list, or not in the request") }
            return openApp(id, options)
        case "folder":
            guard request.contains("\"\(ask.argument)\"") else { return Launched(problem: "that folder is not in the request") }
            var isFolder: ObjCBool = false
            guard FileManager.default.fileExists(atPath: ask.argument, isDirectory: &isFolder), isFolder.boolValue
            else { return Launched(problem: "that folder does not exist") }
            return wait({ nil }) { done in
                NSWorkspace.shared.open([URL(fileURLWithPath: ask.argument)], withApplicationAt: URL(fileURLWithPath: "/System/Library/CoreServices/Finder.app"),
                                        configuration: options, completionHandler: done)
            }
        case "permission":
            let check = Process()
            check.executableURL = Bundle.main.executableURL
            check.arguments = ["has-permission"]
            guard (try? check.run()) != nil else { return Launched(problem: "could not check") }
            check.waitUntilExit()
            if check.terminationStatus == 0 { return Launched() }
            // Puts LocalSwim in the list in System Settings, and shows the person where that is.
            _ = AXIsProcessTrustedWithOptions(["AXTrustedCheckOptionPrompt": true] as CFDictionary)
            return Launched(problem: "no permission")
        case "select":
            let file = URL(fileURLWithPath: ask.argument)
            guard request.contains("\"\(file.deletingLastPathComponent().path)\""), FileManager.default.fileExists(atPath: file.path)
            else { return Launched(problem: "that file is not in the folder in the request") }
            DispatchQueue.main.sync { NSWorkspace.shared.activateFileViewerSelecting([file]) }
            return Launched()
        case "page":
            let addresses = request.split(whereSeparator: { " \"\n\t".contains($0) }).map { $0.trimmingCharacters(in: CharacterSet(charactersIn: ".,)")) }
            guard ask.argument.hasPrefix("http"), addresses.contains(ask.argument) || addresses.contains(where: { "https://" + $0 == ask.argument })
                    || isSearchForTypedWords(ask.argument) else { return Launched(problem: "that address is not in the request") }
            // Safari can't be opened with an empty profile, and would bring the person's sign-ins.
            guard let browser = ["com.google.Chrome", "com.microsoft.edgemac"].first(where: { NSWorkspace.shared.urlForApplication(withBundleIdentifier: $0) != nil })
            else { return Launched(problem: "Chrome or Edge is needed for web pages, and neither was found") }
            options.createsNewApplicationInstance = true
            options.arguments = ["--user-data-dir=\(ask.profile)", "--no-first-run", "--no-default-browser-check", "--disable-sync",
                                 "--use-mock-keychain", "--force-renderer-accessibility", "--new-window", ask.argument]
            return openApp(browser, options)
        default: return Launched(problem: "unknown app")
        }
    }

    /// A search sends words to a website, so they must be the person's own. The same two addresses as QuickCommand in LocalSwim.Core.
    private func isSearchForTypedWords(_ address: String) -> Bool {
        guard ["https://duckduckgo.com/?q=", "https://www.youtube.com/results?search_query="].contains(where: address.hasPrefix),
              let items = URLComponents(string: address)?.queryItems, items.count == 1, let words = items[0].value, !words.isEmpty else { return false }
        return request.contains(words)
    }

    private func openApp(_ id: String, _ options: NSWorkspace.OpenConfiguration) -> Launched {
        guard let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) else { return Launched(problem: "the app was not found") }
        // Chrome can start without macOS ever reporting that it did, so also look for a new copy.
        let before = Set(NSRunningApplication.runningApplications(withBundleIdentifier: id).map(\.processIdentifier))
        return wait({ NSRunningApplication.runningApplications(withBundleIdentifier: id).first { !before.contains($0.processIdentifier) } },
                    { NSWorkspace.shared.openApplication(at: url, configuration: options, completionHandler: $0) })
    }

    private func wait(_ look: @escaping () -> NSRunningApplication?, _ start: @escaping (@escaping (NSRunningApplication?, Error?) -> Void) -> Void) -> Launched {
        let done = DispatchSemaphore(value: 0)
        let box = Box(Launched(problem: "the app did not open"))
        DispatchQueue.main.async {
            start { app, error in
                box.value = app.map { Launched(pid: $0.processIdentifier) } ?? Launched(problem: error?.localizedDescription ?? "the app did not open")
                done.signal()
            }
        }
        for _ in 0..<60 {
            if done.wait(timeout: .now() + 1) == .success { return box.value }
            if let app = DispatchQueue.main.sync(execute: look) { return Launched(pid: app.processIdentifier) }
        }
        return Launched(problem: "the app did not open")
    }

    // ---- Starting the other parts ----

    private func pipe() -> (read: Int32, write: Int32) {
        var ends: [Int32] = [0, 0]
        guard Darwin.pipe(&ends) == 0 else { fatalError("no pipe") }
        // High numbers, so handing them over as 3 to 6 can't overwrite one that is still needed.
        let moved = ends.map { end in let high = fcntl(end, F_DUPFD_CLOEXEC, 20); close(end); return high }
        return (moved[0], moved[1])
    }

    private func spawn(_ path: String, _ arguments: [String], _ ends: [Int32]) -> pid_t {
        var actions: posix_spawn_file_actions_t?
        posix_spawn_file_actions_init(&actions)
        for (i, end) in ends.enumerated() { posix_spawn_file_actions_adddup2(&actions, end, Int32(3 + i)) }
        for standard in Int32(0)...2 { posix_spawn_file_actions_addinherit_np(&actions, standard) }
        var attributes: posix_spawnattr_t?
        posix_spawnattr_init(&attributes)
        posix_spawnattr_setflags(&attributes, Int16(POSIX_SPAWN_SETPGROUP | POSIX_SPAWN_CLOEXEC_DEFAULT))
        posix_spawnattr_setpgroup(&attributes, 0)
        var pid: pid_t = 0
        let argv = ([path] + arguments).map { strdup($0) } + [nil]
        let result = posix_spawn(&pid, path, &actions, &attributes, argv, environ)
        guard result == 0 else {
            say("LocalSwim could not start \(path): \(String(cString: strerror(result)))")
            exit(5)
        }
        return pid
    }
}

final class Box<T>: @unchecked Sendable {
    var value: T
    init(_ value: T) { self.value = value }
}

/// A yes or no that threads and signal handlers can share.
final class Flag: Sendable {
    private let value = Atomic<Bool>(false)
    var isSet: Bool { value.load(ordering: .sequentiallyConsistent) }
    func set() { value.store(true, ordering: .sequentiallyConsistent) }
}
