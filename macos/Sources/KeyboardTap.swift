import Cocoa
import Carbon.HIToolbox
import ApplicationServices

final class KeyboardTap {
    static let injectedTag: Int64 = 0x594C544E // 'YLTN'

    private let engine = ConverterEngine()
    private var eventTap: CFMachPort?
    private var runLoopSource: CFRunLoopSource?
    private var isRunning = false

    var onToggleHotkey: (() -> Void)?

    func resetState() {
        engine.reset()
    }

    func start() -> Bool {
        if isRunning { return true }

        let mask: CGEventMask =
            (1 << CGEventType.keyDown.rawValue) |
            (1 << CGEventType.leftMouseDown.rawValue) |
            (1 << CGEventType.rightMouseDown.rawValue) |
            (1 << CGEventType.otherMouseDown.rawValue)

        let userInfo = UnsafeMutableRawPointer(Unmanaged.passUnretained(self).toOpaque())

        guard let tap = CGEvent.tapCreate(
            tap: .cgSessionEventTap,
            place: .headInsertEventTap,
            options: .defaultTap,
            eventsOfInterest: mask,
            callback: { proxy, type, event, refcon -> Unmanaged<CGEvent>? in
                guard let refcon = refcon else { return Unmanaged.passUnretained(event) }
                let instance = Unmanaged<KeyboardTap>.fromOpaque(refcon).takeUnretainedValue()
                return instance.handleEvent(proxy: proxy, type: type, event: event)
            },
            userInfo: userInfo
        ) else {
            return false
        }

        let source = CFMachPortCreateRunLoopSource(kCFAllocatorDefault, tap, 0)
        CFRunLoopAddSource(CFRunLoopGetMain(), source, .commonModes)
        CGEvent.tapEnable(tap: tap, enable: true)

        self.eventTap = tap
        self.runLoopSource = source
        self.isRunning = true
        return true
    }

    func stop() {
        if let tap = eventTap {
            CGEvent.tapEnable(tap: tap, enable: false)
        }
        if let source = runLoopSource {
            CFRunLoopRemoveSource(CFRunLoopGetMain(), source, .commonModes)
        }
        eventTap = nil
        runLoopSource = nil
        isRunning = false
        engine.reset()
    }

    var active: Bool { isRunning }

    private func handleEvent(
        proxy: CGEventTapProxy,
        type: CGEventType,
        event: CGEvent
    ) -> Unmanaged<CGEvent>? {
        if type == .tapDisabledByTimeout || type == .tapDisabledByUserInput {
            if let tap = eventTap {
                CGEvent.tapEnable(tap: tap, enable: true)
            }
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        // Ignore our own synthetic events
        if event.getIntegerValueField(.eventSourceUserData) == Self.injectedTag {
            return Unmanaged.passUnretained(event)
        }

        // Mouse clicks reset typing state
        if type == .leftMouseDown || type == .rightMouseDown || type == .otherMouseDown {
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        guard type == .keyDown else {
            return Unmanaged.passUnretained(event)
        }

        let keyCode = UInt16(event.getIntegerValueField(.keyboardEventKeycode))
        let flags = event.flags

        // Global toggle shortcut: Control + Option + L (macOS equivalent of Ctrl + Alt + L)
        let hasCtrl = flags.contains(.maskControl)
        let hasOpt = flags.contains(.maskAlternate)
        let hasCmd = flags.contains(.maskCommand)
        if hasCtrl && hasOpt && !hasCmd && keyCode == UInt16(kVK_ANSI_L) {
            engine.reset()
            DispatchQueue.main.async { [weak self] in
                self?.onToggleHotkey?()
            }
            return nil
        }

        // If disabled, do nothing
        let settings = AppSettings.shared
        guard settings.isEnabled else {
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        // Skip password / secure input fields
        if IsSecureEventInputEnabled() {
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        // Skip excluded applications (only those explicitly excluded by the user)
        if let frontApp = NSWorkspace.shared.frontmostApplication {
            if settings.isExcluded(bundleIdentifier: frontApp.bundleIdentifier) {
                engine.reset()
                return Unmanaged.passUnretained(event)
            }
        }

        // Ignore command/control/option shortcuts
        if hasCmd || hasCtrl || hasOpt {
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        // Backspace handling
        if keyCode == UInt16(kVK_Delete) {
            switch engine.handleBackspace(undoEnabled: settings.undoOnBackspace) {
            case .passThrough:
                return Unmanaged.passUnretained(event)
            case .undoTo(let restored):
                injectBackspaceAndText(restored)
                return nil
            case .replaceWith:
                return Unmanaged.passUnretained(event)
            }
        }

        // Navigation / control keys reset state
        let resetKeys: Set<UInt16> = [
            UInt16(kVK_Return), UInt16(kVK_Tab), UInt16(kVK_Escape),
            UInt16(kVK_ForwardDelete), UInt16(kVK_LeftArrow), UInt16(kVK_RightArrow),
            UInt16(kVK_UpArrow), UInt16(kVK_DownArrow), UInt16(kVK_Home),
            UInt16(kVK_End), UInt16(kVK_PageUp), UInt16(kVK_PageDown),
        ]
        if resetKeys.contains(keyCode) {
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        // Extract Unicode character from current keyboard layout
        var length = 0
        var unicodeChars = [UniChar](repeating: 0, count: 4)
        event.keyboardGetUnicodeString(
            maxStringLength: 4,
            actualStringLength: &length,
            unicodeString: &unicodeChars
        )

        guard length == 1, let scalar = UnicodeScalar(unicodeChars[0]) else {
            engine.reset()
            return Unmanaged.passUnretained(event)
        }

        let ch = Character(scalar)
        switch engine.handleCharacter(ch) {
        case .passThrough:
            return Unmanaged.passUnretained(event)
        case .replaceWith(let replacement):
            injectBackspaceAndText(replacement)
            return nil
        case .undoTo(let restored):
            injectBackspaceAndText(restored)
            return nil
        }
    }

    private func injectBackspaceAndText(_ text: String) {
        guard let source = CGEventSource(stateID: .hidSystemState) else { return }

        // 1. Delete previous character
        if let bsDown = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(kVK_Delete), keyDown: true),
           let bsUp = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(kVK_Delete), keyDown: false) {
            bsDown.flags = []
            bsUp.flags = []
            bsDown.setIntegerValueField(.eventSourceUserData, value: Self.injectedTag)
            bsUp.setIntegerValueField(.eventSourceUserData, value: Self.injectedTag)
            bsDown.post(tap: .cghidEventTap)
            bsUp.post(tap: .cghidEventTap)
        }

        // 2. Inject replacement Unicode characters
        for ch in text {
            var utf16 = Array(String(ch).utf16)
            if let keyDown = CGEvent(keyboardEventSource: source, virtualKey: 0, keyDown: true),
               let keyUp = CGEvent(keyboardEventSource: source, virtualKey: 0, keyDown: false) {
                keyDown.flags = []
                keyUp.flags = []
                keyDown.keyboardSetUnicodeString(stringLength: utf16.count, unicodeString: &utf16)
                keyUp.keyboardSetUnicodeString(stringLength: utf16.count, unicodeString: &utf16)
                keyDown.setIntegerValueField(.eventSourceUserData, value: Self.injectedTag)
                keyUp.setIntegerValueField(.eventSourceUserData, value: Self.injectedTag)
                keyDown.post(tap: .cghidEventTap)
                keyUp.post(tap: .cghidEventTap)
            }
        }
    }
}
