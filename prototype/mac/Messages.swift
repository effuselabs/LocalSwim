import Foundation

/// What the controller asks the helper to do. One JSON object per line, over a pipe that only these two programs hold.
struct Request: Decodable {
    let id: Int
    let op: String
    var kind = ""
    var argument = ""
    var text = ""
    var profile = ""
    var target: Item?

    enum CodingKeys: CodingKey { case id, op, kind, argument, text, profile, target }
    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        id = try c.decode(Int.self, forKey: .id)
        op = try c.decode(String.self, forKey: .op)
        kind = try c.decodeIfPresent(String.self, forKey: .kind) ?? ""
        argument = try c.decodeIfPresent(String.self, forKey: .argument) ?? ""
        text = try c.decodeIfPresent(String.self, forKey: .text) ?? ""
        profile = try c.decodeIfPresent(String.self, forKey: .profile) ?? ""
        target = try c.decodeIfPresent(Item.self, forKey: .target)
    }
}

/// The same fields as UiItem in LocalSwim.Core.
struct Item: Codable {
    let id: String
    let kind: String
    let name: String
    var value = ""
    var isPassword = false
}

struct Reply: Encodable {
    var id = 0
    /// Set when the helper can't work at all, such as when permission is missing.
    var error: String?
    var ok = false
    var mayHaveHappened = false
    var detail = ""
    var screen: ScreenReply?
}

struct ScreenReply: Encodable {
    var app = ""
    var title = ""
    var items: [Item] = []
    var isDialog = false
    var text = ""
    var isNote = false
}

/// What the helper asks the launcher for. Only the launcher can open apps.
struct Launch: Codable {
    var what: String
    var argument = ""
    var profile = ""
}

struct Launched: Codable {
    var pid: Int32 = 0
    var problem = ""
}

/// Reads and writes whole lines on a pipe.
final class Line {
    private let input: FileHandle, output: FileHandle
    private var buffer = Data()

    init(input: Int32, output: Int32) {
        self.input = FileHandle(fileDescriptor: input, closeOnDealloc: false)
        self.output = FileHandle(fileDescriptor: output, closeOnDealloc: false)
    }

    /// Nil when the other side has gone.
    func read() -> Data? {
        while true {
            if let end = buffer.firstIndex(of: 10) {
                let line = buffer[buffer.startIndex..<end]
                buffer = Data(buffer[buffer.index(after: end)...])
                return Data(line)
            }
            let more = input.availableData
            if more.isEmpty { return nil }
            buffer.append(more)
        }
    }

    func write<T: Encodable>(_ value: T) {
        guard let data = try? JSONEncoder().encode(value) else { return }
        try? output.write(contentsOf: data + [10])
    }
}

func say(_ text: String) { try? FileHandle.standardError.write(contentsOf: Data((text + "\n").utf8)) }
