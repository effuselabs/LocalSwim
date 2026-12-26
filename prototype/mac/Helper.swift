import AppKit

private let stopSignal = Flag()
private struct Stopped: Error {}
private struct Problem: Error { let text: String; init(_ text: String) { self.text = text } }

/// Reads and operates one window through the Accessibility API. It takes orders only from the pipe it was started with,
/// and touches only the window it opened and that window's own sheets.
final class Helper {
    private let controller = Line(input: 3, output: 4)
    private let launcher = Line(input: 5, output: 6)
    private let maxItems = 40

    private var app = "" // "note", "folder" or "page"
    private var pid: pid_t = 0
    private var process = AXUIElementCreateSystemWide()
    private var window: AXUIElement?
    private var folder = ""
    private var saveAs: (path: String, name: String, place: String)?
    private var elements: [String: AXUIElement] = [:]

    func serve() -> Never {
        signal(SIGUSR1) { _ in stopSignal.set() }
        while let line = controller.read() {
            guard let request = try? JSONDecoder().decode(Request.self, from: line) else { continue }
            var reply = answer(request)
            reply.id = request.id
            controller.write(reply)
        }
        exit(0)
    }

    private func answer(_ request: Request) -> Reply {
        // Without permission, keys vanish without any error, so ask before every action. A running program keeps being told
        // that it has permission after losing it, so the launcher asks with a fresh one.
        if request.op == "hello" || request.op == "act", (try? ask(Launch(what: "permission")))?.problem != "" {
            return Reply(error: "LocalSwim does not have permission to use other apps. Open System Settings, Privacy & Security, Accessibility, and turn on LocalSwim.")
        }
        do {
            switch request.op {
            case "hello": return Reply(ok: true)
            case "observe": return Reply(ok: true, screen: read())
            case "there": return Reply(ok: request.target.map(stillThere) ?? false)
            case "act": return try act(request)
            default: return Reply(error: "The helper does not know \"\(request.op)\".")
            }
        } catch is Stopped { return Reply(mayHaveHappened: true, detail: "stopped") }
        catch let problem as Problem { return Reply(mayHaveHappened: true, detail: problem.text) }
        catch { return Reply(mayHaveHappened: true, detail: "\(error)") }
    }

    // ---- Reading ----

    private func read() -> ScreenReply {
        elements.removeAll()
        guard let window else { return ScreenReply() }
        let name = ["note": "TextEdit", "folder": "Finder", "page": "browser"][app] ?? ""
        guard !window.role.isEmpty else { return ScreenReply(app: name, title: "(window closed)") }
        let top = topmost()
        if !CFEqual(top, window) { return readDialog(top, name) }

        let title = window.text(kAXTitleAttribute)
        switch app {
        case "note": return ScreenReply(app: name, title: title, items: items([editor()]), isNote: true)
        case "folder": return ScreenReply(app: name, title: title, items: files().prefix(maxItems).map { remember($0.element, "File", $0.name) })
        default: return ScreenReply(app: name, title: title, items: items(pageControls()))
        }
    }

    private func readDialog(_ dialog: AXUIElement, _ name: String) -> ScreenReply {
        if dialog.identifier == "save-panel" {
            let parts = ["saveAsNameTextField", "OKButton", "CancelButton"].map { id in dialog.first { $0.identifier == id } }
            return ScreenReply(app: name, title: "Save", items: items(parts), isDialog: true)
        }
        let words = dialog.all { $0.role == kAXStaticTextRole }.map { $0.text(kAXValueAttribute) }.filter { !$0.isEmpty }
        return ScreenReply(app: name, title: dialog.label, items: items(dialog.all { $0.role == kAXButtonRole }), isDialog: true, text: words.joined(separator: " "))
    }

    /// The window, or the newest sheet on it, following sheets opened by sheets. A separate alert of the same app also counts.
    private func topmost() -> AXUIElement {
        guard var top = window else { return process }
        if app != "folder", let alert = windows().first(where: { $0.text(kAXSubroleAttribute) == kAXDialogSubrole && !CFEqual($0, top) }) { top = alert }
        while let sheet = top.children.first(where: { $0.role == kAXSheetRole }) { top = sheet }
        return top
    }

    private func windows() -> [AXUIElement] { process.value(kAXWindowsAttribute) as? [AXUIElement] ?? [] }
    private func editor() -> AXUIElement? { window?.first { $0.role == kAXTextAreaRole } }

    private func pageControls() -> [AXUIElement] {
        guard let page = window?.first(where: { $0.role == "AXWebArea" }) else { return [] }
        return page.all { kind(of: $0) != nil }
    }

    private func kind(of element: AXUIElement) -> String? {
        switch element.role {
        case kAXTextFieldRole: return "Edit"
        case kAXTextAreaRole: return app == "note" ? "Document" : "Edit"
        case kAXPopUpButtonRole, kAXComboBoxRole: return "ComboBox"
        case kAXCheckBoxRole: return "CheckBox"
        case kAXRadioButtonRole: return "RadioButton"
        case kAXButtonRole: return "Button"
        case "AXLink": return "Hyperlink"
        default: return nil
        }
    }

    /// Finder can hide file extensions, so names come from the files themselves.
    private func files() -> [(element: AXUIElement, name: String)] {
        guard let window else { return [] }
        let here = URL(fileURLWithPath: folder).resolvingSymlinksInPath().path
        var names = Set<String>()
        return window.all(skip: { $0.text(kAXDescriptionAttribute) == "sidebar" || $0.role == kAXToolbarRole }) { $0.value(kAXURLAttribute) != nil }.compactMap { element in
            guard let link = element.value(kAXURLAttribute) as? NSURL, let real = link.filePathURL?.resolvingSymlinksInPath(),
                  real.deletingLastPathComponent().path == here, names.insert(real.lastPathComponent).inserted else { return nil }
            return (element, real.lastPathComponent)
        }
    }

    private func items(_ found: [AXUIElement?]) -> [Item] {
        found.compactMap { $0 }.filter { $0.isEnabled }.prefix(maxItems).compactMap { element in
            kind(of: element).map { remember(element, $0, name(of: element)) }
        }
    }

    private func remember(_ element: AXUIElement, _ kind: String, _ name: String) -> Item {
        let id = "e\(elements.count + 1)"
        elements[id] = element
        let secret = element.text(kAXSubroleAttribute) == kAXSecureTextFieldSubrole
        let holds = ["Edit", "Document", "ComboBox"].contains(kind) && !secret
        return Item(id: id, kind: kind, name: name, value: holds ? shownValue(element) : "", isPassword: secret)
    }

    private func name(of element: AXUIElement) -> String {
        if element.identifier == "saveAsNameTextField" { return "Save As:" }
        return app == "note" && element.role == kAXTextAreaRole ? "Text editor" : element.label
    }

    private func contents(_ element: AXUIElement) -> String { element.text(kAXValueAttribute) }

    /// A Mac save box splits the path into a name and a folder. The full path is given only while both still show what was put there.
    private func shownValue(_ element: AXUIElement) -> String {
        let value = contents(element)
        guard element.identifier == "saveAsNameTextField", let saveAs, value == saveAs.name, savePlace() == saveAs.place else { return value }
        return saveAs.path
    }

    private func savePlace() -> String { window?.first { $0.identifier == "where popup" }.map(contents) ?? "" }

    private func stillThere(_ target: Item) -> Bool {
        guard let element = elements[target.id], !element.role.isEmpty else { return false }
        if target.kind == "File" { return files().contains { $0.name == target.name } }
        return element.isEnabled && name(of: element) == target.name
    }

    // ---- Acting ----

    private func act(_ request: Request) throws -> Reply {
        try checkStop()
        switch request.kind {
        case "OpenApp" where request.argument == "TextEdit": return try openNote()
        case "OpenApp": return try openListed(request.argument)
        case "OpenFolder": return try openFolder(request.argument)
        case "OpenUrl": return try openPage(request.argument, request.profile)
        case "Save": return try openSaveBox()
        case "Type", "Choose", "Rename", "Click":
            guard let target = request.target, let element = elements[target.id] else { return unchanged("the control is gone") }
            if element.identifier == "saveAsNameTextField" { return try setSavePath(element, request.text) }
            switch request.kind {
            case "Type": return try type(element, request.text)
            case "Choose": return try choose(element, request.text)
            case "Rename": return try rename(target.name, request.text)
            default: return try click(element)
            }
        default: return unchanged("LocalSwim can't do that yet")
        }
    }

    private func openNote() throws -> Reply {
        try open(Launch(what: "note"))
        guard try wait(15, { self.editor() != nil }), let editor = editor() else { return unsure("TextEdit has no text area") }
        return contents(editor).isEmpty ? done("an empty note is open") : unsure("the new note is not empty")
    }

    /// Only opens the app and checks that it is in front. It does not become the window LocalSwim works in.
    private func openListed(_ name: String) throws -> Reply {
        let opened = try ask(Launch(what: "app", argument: name))
        guard opened.problem.isEmpty else { return unsure(opened.problem) }
        let opening = AXUIElementCreateApplication(opened.pid)
        return try wait(15) { opening.isTrue(kAXFrontmostAttribute) } ? done("the app is open and in front") : unsure("the app did not come to the front")
    }

    private func openFolder(_ path: String) throws -> Reply {
        folder = path
        let title = FileManager.default.displayName(atPath: path)
        try open(Launch(what: "folder", argument: path)) { $0.text(kAXTitleAttribute) == title }
        let expected = (try? FileManager.default.contentsOfDirectory(atPath: path).filter { !$0.hasPrefix(".") }.count) ?? 0
        return try wait(15) { self.files().count >= min(expected, 1) } ? done("the folder is open") : unsure("the folder opened but its files can't be read")
    }

    private func openPage(_ address: String, _ profile: String) throws -> Reply {
        try open(Launch(what: "page", argument: address, profile: profile))
        return try wait(45) { !self.pageControls().isEmpty } ? done("the page is open") : unsure("the page opened but its controls can't be read")
    }

    private func ask(_ launch: Launch) throws -> Launched {
        launcher.write(launch)
        guard let line = launcher.read(), let answer = try? JSONDecoder().decode(Launched.self, from: line) else { throw Problem("the launcher did not answer") }
        return answer
    }

    private func open(_ launch: Launch, _ isRight: @escaping (AXUIElement) -> Bool = { _ in true }) throws {
        let opened = try ask(launch)
        guard opened.problem.isEmpty else { throw Problem(opened.problem) }
        pid = opened.pid
        process = AXUIElementCreateApplication(pid)
        // A frozen app must not freeze the helper for long.
        AXUIElementSetMessagingTimeout(process, 5)
        var found: AXUIElement?
        guard try wait(45, {
            let standard = self.windows().filter { $0.text(kAXSubroleAttribute) == kAXStandardWindowSubrole && isRight($0) }
            found = standard.first { $0.isTrue(kAXMainAttribute) } ?? standard.first
            return found != nil
        }) else { throw Problem("no window opened") }
        window = found
        app = launch.what
    }

    private func type(_ element: AXUIElement, _ text: String) throws -> Reply {
        let isNote = app == "note"
        let before = contents(element)
        let expected = isNote ? before + text : text
        if before == expected { return done("already there") }
        if let problem = try focus(element) { return unchanged(problem) }
        if isNote { try press(Key.down, .maskCommand) } else { try press(Key.a, .maskCommand) }
        guard try send(text) else { return unsure("another window took the focus while typing (\(frontApp()))") }
        if try wait(2, { self.contents(element) == expected }) { return done("typed and read back") }
        // Setting the whole value is safe after a partial attempt.
        element.set(kAXValueAttribute, expected)
        if try wait(2, { self.contents(element) == expected }) { return done("typed, corrected and read back") }
        return unsure("the field holds \(contents(element).count) characters instead of \(expected.count)")
    }

    private func choose(_ element: AXUIElement, _ text: String) throws -> Reply {
        if contents(element) == text { return done("already chosen") }
        if let problem = try focus(element) { return unchanged(problem) }
        element.perform(kAXPressAction)
        var choice: AXUIElement?
        let isListed = try wait(4) {
            // The open menu sits in the window, beside the page. The page itself is skipped, so nothing on it can pose as the menu.
            choice = self.process.all(limit: 1500, skip: { $0.role == "AXWebArea" || $0.role == kAXMenuBarRole }) {
                $0.role == kAXMenuItemRole && $0.label == text
            }.first
            return choice != nil
        }
        guard isListed, let choice else {
            try press(Key.escape) // Goes only to the app, so it doesn't count as the person's Esc.
            return unsure("\"\(text)\" is not in the list")
        }
        choice.perform(kAXPressAction)
        return try wait(3) { self.contents(element) == text } ? done("chosen and read back") : unsure("the list shows \"\(contents(element))\"")
    }

    private func rename(_ old: String, _ new: String) throws -> Reply {
        if new.isEmpty || new.contains("/") || new.contains(":") || new.hasPrefix(".") { return unchanged("that is not a valid file name") }
        if (new as NSString).pathExtension != (old as NSString).pathExtension { return unchanged("changing the kind of file is not supported yet") }
        guard try bringToFront() else { return unchanged("another window is in front (\(frontApp()))") }
        // The launcher does this, because Finder ignores a selection made through the Accessibility API.
        let selected = try ask(Launch(what: "select", argument: (folder as NSString).appendingPathComponent(old)))
        guard selected.problem.isEmpty else { return unchanged(selected.problem) }
        usleep(500_000)
        guard try bringToFront() else { return unchanged("another window is in front (\(frontApp()))") }
        try press(Key.enter)

        var box: AXUIElement?
        let stem = (old as NSString).deletingPathExtension
        guard try wait(5, {
            box = self.process.element(kAXFocusedUIElementAttribute)
            return box?.role == kAXTextFieldRole && [old, stem].contains(self.contents(box!))
        }), let box else { return unchanged("the name box did not open") }

        // With extensions hidden the box shows "report", and typing "new.txt" would create "new.txt.txt".
        let typed = contents(box) == old ? new : (new as NSString).deletingPathExtension
        try press(Key.a, .maskCommand)
        let sent = try send(typed)
        guard sent, try wait(2, { self.contents(box) == typed }) else {
            try press(Key.escape)
            return unsure(sent ? "the new name was not typed correctly, so it was cancelled" : "another window took the focus while typing (\(frontApp()))")
        }
        try press(Key.enter)
        let files = FileManager.default, place = folder as NSString
        return try wait(5) { files.fileExists(atPath: place.appendingPathComponent(new)) && !files.fileExists(atPath: place.appendingPathComponent(old)) }
            ? done("renamed and checked on disk") : unsure("the file does not have its new name")
    }

    private func openSaveBox() throws -> Reply {
        guard try bringToFront() else { return unchanged("another window is in front (\(frontApp()))") }
        saveAs = nil
        try press(Key.s, .maskCommand)
        return try wait(15) { self.topmost().identifier == "save-panel" } ? done("the save box is open") : unsure("the save box did not open")
    }

    /// Chooses the folder with "Go to Folder", then types the name.
    private func setSavePath(_ field: AXUIElement, _ path: String) throws -> Reply {
        let place = (path as NSString).deletingLastPathComponent, name = (path as NSString).lastPathComponent
        var isFolder: ObjCBool = false
        guard path.hasPrefix("/"), FileManager.default.fileExists(atPath: place, isDirectory: &isFolder), isFolder.boolValue
        else { return unchanged("that folder does not exist") }
        guard try bringToFront() else { return unchanged("another window is in front (\(frontApp()))") }

        saveAs = nil
        try press(Key.g, [.maskCommand, .maskShift])
        var box: AXUIElement?
        guard try wait(8, { box = self.topmost().first { $0.identifier == "PathTextField" }; return box != nil }), let box
        else { return unsure("\"Go to Folder\" did not open") }
        if let problem = try focus(box) { return unsure(problem) }
        try press(Key.a, .maskCommand)
        guard try send(place) else { return unsure("another window took the focus while typing (\(frontApp()))") }
        if try !wait(2, { self.contents(box) == place }) { box.set(kAXValueAttribute, place) }
        guard try wait(2, { self.contents(box) == place }) else { return unsure("the folder was not typed correctly") }
        try press(Key.enter)
        let shown = FileManager.default.displayName(atPath: place)
        guard try wait(8, { self.topmost().identifier == "save-panel" && self.savePlace() == shown })
        else { return unsure("the save box shows \"\(savePlace())\" instead of \"\(shown)\"") }

        guard let field = topmost().first(where: { $0.identifier == "saveAsNameTextField" }) else { return unsure("the name field is gone") }
        if let problem = try focus(field) { return unsure(problem) }
        try press(Key.a, .maskCommand)
        guard try send(name) else { return unsure("another window took the focus while typing (\(frontApp()))") }
        if try !wait(2, { self.contents(field) == name }) { field.set(kAXValueAttribute, name) }
        guard try wait(2, { self.contents(field) == name }) else { return unsure("the name was not typed correctly") }
        saveAs = (path, name, shown)
        return done("the folder and name are set and read back")
    }

    private func click(_ element: AXUIElement) throws -> Reply {
        guard try bringToFront() else { return unchanged("another window is in front (\(frontApp()))") }
        let before = summary(), saving = element.identifier == "OKButton" ? saveAs?.path : nil
        let result = element.perform(kAXPressAction)
        // "Cannot complete" only means the app was slow to answer. It may still have worked.
        if result != .success && result != .cannotComplete { return unchanged("the control can't be pressed") }
        guard try wait(6, { self.summary() != before }) else { return unsure("nothing visible changed") }
        // The save box closes a moment before the file is on disk. A question, such as "Replace?", ends the wait too.
        if let saving {
            _ = try wait(3) { FileManager.default.fileExists(atPath: saving) || (self.read().isDialog && self.topmost().identifier != "save-panel") }
        }
        return done("clicked, and the window changed")
    }

    private func summary() -> String {
        let screen = read()
        return ([screen.title, "\(screen.isDialog)", screen.text] + screen.items.map { "\($0.kind)|\($0.name)|\($0.value)" }).joined(separator: "\n")
    }

    // ---- Focus and keys ----

    private func isInFront() -> Bool {
        AXUIElementCreateSystemWide().element(kAXFocusedApplicationAttribute)?.pid == pid || process.isTrue(kAXFrontmostAttribute)
    }

    private func frontApp() -> String { AXUIElementCreateSystemWide().element(kAXFocusedApplicationAttribute)?.text(kAXTitleAttribute) ?? "unknown" }

    private func bringToFront() throws -> Bool {
        guard let window else { return false }
        func ready() -> Bool { isInFront() && window.isTrue(kAXMainAttribute) }
        if ready() { return true }
        window.perform(kAXRaiseAction)
        window.set(kAXMainAttribute, true)
        process.set(kAXFrontmostAttribute, true)
        return try wait(4, ready)
    }

    /// Returns nil when the field is ready for typing, or what went wrong.
    private func focus(_ element: AXUIElement) throws -> String? {
        guard try bringToFront() else { return "another window is in front (\(frontApp()))" }
        element.set(kAXFocusedAttribute, true)
        return try wait(3) { self.hasFocus(element) } ? nil : "the field did not take the focus"
    }

    private func hasFocus(_ element: AXUIElement) -> Bool {
        element.isTrue(kAXFocusedAttribute) || process.element(kAXFocusedUIElementAttribute).map { CFEqual($0, element) } == true
    }

    private enum Key { static let a: CGKeyCode = 0, s: CGKeyCode = 1, g: CGKeyCode = 5, enter: CGKeyCode = 36, escape: CGKeyCode = 53, down: CGKeyCode = 125 }

    private func press(_ key: CGKeyCode, _ flags: CGEventFlags = []) throws {
        try checkStop()
        guard isInFront() else { throw Problem("another window took the focus (\(frontApp()))") }
        post(key, flags, nil)
        usleep(60_000)
    }

    /// Types one character at a time, and gives up as soon as another app is in front.
    private func send(_ text: String) throws -> Bool {
        for character in text {
            try checkStop()
            guard isInFront() else { return false }
            post(0, [], Array(String(character).utf16))
            usleep(12_000)
        }
        return true
    }

    /// Down and up go together, so a stop can't leave a key held. They go to the one app LocalSwim is working in,
    /// not to whatever is in front, so a window that pops up can't receive them. The save box is the exception. macOS runs
    /// it as a separate program that ignores such keys, so they go to whatever is in front, checked before every key.
    private func post(_ key: CGKeyCode, _ flags: CGEventFlags, _ text: [UInt16]?) {
        let toSaveBox = window?.children.contains { $0.role == kAXSheetRole } ?? false
        for down in [true, false] {
            guard let event = CGEvent(keyboardEventSource: nil, virtualKey: key, keyDown: down) else { return }
            event.flags = flags
            if let text { event.keyboardSetUnicodeString(stringLength: text.count, unicodeString: text) }
            if toSaveBox { event.post(tap: .cghidEventTap) } else { event.postToPid(pid) }
        }
    }

    // ---- Small helpers ----

    private func checkStop() throws { if stopSignal.isSet { throw Stopped() } }

    private func wait(_ seconds: Double, _ condition: () -> Bool) throws -> Bool {
        let end = Date().addingTimeInterval(seconds)
        while true {
            try checkStop()
            if condition() { return true }
            if Date() > end { return false }
            usleep(100_000)
        }
    }

    private func done(_ detail: String) -> Reply { Reply(ok: true, mayHaveHappened: true, detail: detail) }
    private func unchanged(_ detail: String) -> Reply { Reply(detail: detail) }
    private func unsure(_ detail: String) -> Reply { Reply(mayHaveHappened: true, detail: detail) }
}
