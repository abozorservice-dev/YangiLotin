import Foundation

struct ReplacementRecord {
    let first: Character
    let second: Character
    let replaced: Character
}

enum KeyAction {
    case passThrough
    case replaceWith(String)       // Backspace 1 + type replacement string
    case undoTo(String)            // Backspace 1 + restore original 2 chars
}

final class ConverterEngine {
    private var pendingChar: Character? = nil
    private var lastReplacement: ReplacementRecord? = nil

    static let apostrophes: Set<Character> = [
        "'",       // U+0027 ASCII apostrophe
        "`",       // U+0060 grave accent
        "\u{2018}", // ‘ left single quotation mark
        "\u{2019}", // ’ right single quotation mark
        "\u{02BB}", // ʻ modifier letter turned comma
        "\u{02BC}", // ʼ modifier letter apostrophe
    ]

    static let starterChars: Set<Character> = ["o", "O", "g", "G", "s", "S", "c", "C"]

    func reset() {
        pendingChar = nil
        lastReplacement = nil
    }

    func handleBackspace(undoEnabled: Bool) -> KeyAction {
        if undoEnabled, let record = lastReplacement {
            lastReplacement = nil
            pendingChar = nil
            return .undoTo("\(record.first)\(record.second)")
        }
        reset()
        return .passThrough
    }

    func handleCharacter(_ ch: Character) -> KeyAction {
        if let prev = pendingChar, let replacement = matchDigraph(first: prev, second: ch) {
            pendingChar = nil
            lastReplacement = ReplacementRecord(first: prev, second: ch, replaced: replacement)
            return .replaceWith(String(replacement))
        }

        lastReplacement = nil
        if Self.starterChars.contains(ch) {
            pendingChar = ch
        } else {
            pendingChar = nil
        }
        return .passThrough
    }

    private func matchDigraph(first: Character, second: Character) -> Character? {
        if Self.apostrophes.contains(second) {
            switch first {
            case "o": return "\u{00F6}" // ö
            case "O": return "\u{00D6}" // Ö
            case "g": return "\u{011F}" // ğ
            case "G": return "\u{011E}" // Ğ
            default: return nil
            }
        }

        switch (first, second) {
        case ("s", "h"): return "\u{015F}" // ş
        case ("S", "h"), ("S", "H"): return "\u{015E}" // Ş
        case ("c", "h"): return "\u{00E7}" // ç
        case ("C", "h"), ("C", "H"): return "\u{00C7}" // Ç
        default: return nil
        }
    }
}
