import ApplicationServices

/// Short names for the Accessibility calls the prototype needs.
extension AXUIElement {
    func value(_ name: String) -> CFTypeRef? {
        var result: CFTypeRef?
        return AXUIElementCopyAttributeValue(self, name as CFString, &result) == .success ? result : nil
    }

    func text(_ name: String) -> String { value(name) as? String ?? "" }
    /// Many controls, such as TextEdit's text area, don't say whether they are enabled. Those are.
    var isEnabled: Bool { value(kAXEnabledAttribute) as? Bool ?? !role.isEmpty }
    func isTrue(_ name: String) -> Bool { value(name) as? Bool ?? false }

    func element(_ name: String) -> AXUIElement? {
        guard let found = value(name), CFGetTypeID(found) == AXUIElementGetTypeID() else { return nil }
        return (found as! AXUIElement)
    }

    @discardableResult func set(_ name: String, _ to: Any) -> Bool { AXUIElementSetAttributeValue(self, name as CFString, to as CFTypeRef) == .success }
    @discardableResult func perform(_ action: String) -> AXError { AXUIElementPerformAction(self, action as CFString) }

    var role: String { text(kAXRoleAttribute) }
    var identifier: String { text(kAXIdentifierAttribute) }
    var children: [AXUIElement] { value(kAXChildrenAttribute) as? [AXUIElement] ?? [] }
    var pid: pid_t { var id: pid_t = 0; AXUIElementGetPid(self, &id); return id }

    /// Web pages usually give a field's label as its description. Mac apps usually use the title.
    var label: String {
        for name in [kAXTitleAttribute, kAXDescriptionAttribute] {
            let found = text(name).trimmingCharacters(in: .whitespacesAndNewlines)
            if !found.isEmpty { return found }
        }
        guard let title = element(kAXTitleUIElementAttribute) else { return "" }
        let found = title.text(kAXValueAttribute)
        return (found.isEmpty ? title.text(kAXTitleAttribute) : found).trimmingCharacters(in: .whitespacesAndNewlines)
    }

    /// Everything below this element, in reading order. Stops early once enough was seen, because each step is a call to the other app.
    func all(limit: Int = 3000, skip: (AXUIElement) -> Bool = { _ in false }, where matches: (AXUIElement) -> Bool) -> [AXUIElement] {
        var found: [AXUIElement] = [], waiting = Array(children.reversed()), seen = 0
        while let next = waiting.popLast(), seen < limit {
            seen += 1
            if skip(next) { continue }
            if matches(next) { found.append(next) }
            waiting.append(contentsOf: next.children.reversed())
        }
        return found
    }

    func first(where matches: (AXUIElement) -> Bool) -> AXUIElement? {
        var waiting = Array(children.reversed()), seen = 0
        while let next = waiting.popLast(), seen < 3000 {
            seen += 1
            if matches(next) { return next }
            waiting.append(contentsOf: next.children.reversed())
        }
        return nil
    }
}
