import Cocoa
import ApplicationServices

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private var statusItem: NSStatusItem!
    private let keyboardTap = KeyboardTap()
    private let osd = OSDWindowController()
    private lazy var guideController = GuideWindowController()

    private var accessibilityPollTimer: Timer?
    private var lastExternalAppName: String?
    private var lastExternalBundleId: String?

    func applicationDidFinishLaunching(_ notification: Notification) {
        // Ensure single running instance
        if let bundleId = Bundle.main.bundleIdentifier {
            let running = NSRunningApplication.runningApplications(withBundleIdentifier: bundleId)
            if running.count > 1 {
                for app in running where app != NSRunningApplication.current {
                    app.activate(options: .activateIgnoringOtherApps)
                }
                NSApp.terminate(nil)
                return
            }
        }

        // Track frontmost app changes so menu can offer "<App> dasturida ishlamasin"
        NSWorkspace.shared.notificationCenter.addObserver(
            self,
            selector: #selector(frontmostAppChanged(_:)),
            name: NSWorkspace.didActivateApplicationNotification,
            object: nil
        )
        captureFrontmostApp(NSWorkspace.shared.frontmostApplication)

        setupStatusItem()
        setupCallbacks()

        // Try starting event tap; if Accessibility isn't granted yet, prompt and poll
        if AXIsProcessTrusted() {
            _ = keyboardTap.start()
        } else {
            requestAccessibilityPermission(prompt: true)
            startAccessibilityPolling()
        }

        let startInTray = CommandLine.arguments.contains("--tray")
        if !startInTray || !AXIsProcessTrusted() {
            guideController.presentWindow()
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        accessibilityPollTimer?.invalidate()
        keyboardTap.stop()
    }

    private func setupStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        updateStatusIcon()

        let menu = NSMenu()
        menu.delegate = self
        statusItem.menu = menu
    }

    private func setupCallbacks() {
        keyboardTap.onToggleHotkey = { [weak self] in
            self?.toggleEnabled(showOSD: true)
        }

        guideController.onToggleRequested = { [weak self] in
            self?.toggleEnabled(showOSD: true)
        }

        guideController.onRequestAccessibility = { [weak self] in
            self?.requestAccessibilityPermission(prompt: true)
            self?.startAccessibilityPolling()
        }

        AppSettings.shared.onChange = { [weak self] in
            self?.updateStatusIcon()
            self?.guideController.refresh()
        }
    }

    private func updateStatusIcon() {
        guard let button = statusItem.button else { return }
        let enabled = AppSettings.shared.isEnabled

        let size = NSSize(width: 22, height: 18)
        let img = NSImage(size: size, flipped: false) { rect in
            let badgeRect = NSRect(x: 1, y: 1, width: 20, height: 16)
            let path = NSBezierPath(roundedRect: badgeRect, xRadius: 4.5, yRadius: 4.5)

            if enabled {
                NSColor(calibratedRed: 1.0, green: 0.231, blue: 0.188, alpha: 1.0).setFill()
                path.fill()
            } else {
                NSColor.labelColor.withAlphaComponent(0.18).setFill()
                path.fill()
                NSColor.labelColor.withAlphaComponent(0.45).setStroke()
                path.lineWidth = 1.0
                path.stroke()
            }

            let attrs: [NSAttributedString.Key: Any] = [
                .font: NSFont.systemFont(ofSize: 12.5, weight: .bold),
                .foregroundColor: enabled ? NSColor.white : NSColor.labelColor.withAlphaComponent(0.65),
            ]
            let glyph = NSAttributedString(string: "Ş", attributes: attrs)
            let textSize = glyph.size()
            let tx = (rect.width - textSize.width) / 2.0
            let ty = (rect.height - textSize.height) / 2.0 - 0.5
            glyph.draw(at: NSPoint(x: tx, y: ty))
            return true
        }
        img.isTemplate = false
        button.image = img
        button.toolTip = enabled ? "YangiLotin: yoqilgan" : "YangiLotin: o‘chirilgan"
    }

    @objc private func frontmostAppChanged(_ note: Notification) {
        keyboardTap.resetState()
        if let app = note.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication {
            captureFrontmostApp(app)
        }
    }

    private func captureFrontmostApp(_ app: NSRunningApplication?) {
        guard let app = app,
              let bid = app.bundleIdentifier,
              bid != Bundle.main.bundleIdentifier else { return }
        lastExternalBundleId = bid
        lastExternalAppName = app.localizedName ?? bid
    }

    // MARK: - NSMenuDelegate

    func menuNeedsUpdate(_ menu: NSMenu) {
        menu.removeAllItems()
        let settings = AppSettings.shared

        let header = NSMenuItem(title: "YangiLotin 1.0", action: nil, keyEquivalent: "")
        header.isEnabled = false
        menu.addItem(header)

        if !AXIsProcessTrusted() {
            let warn = NSMenuItem(
                title: "⚠️ Accessibility ruxsatini yoqish…",
                action: #selector(menuGrantAccessibility),
                keyEquivalent: ""
            )
            warn.target = self
            menu.addItem(warn)
            menu.addItem(.separator())
        }

        let toggleTitle = settings.isEnabled
            ? "O‘chirish (hozir yoqilgan)    ⌃⌥L"
            : "Yoqish (hozir o‘chirilgan)    ⌃⌥L"
        let toggleItem = NSMenuItem(title: toggleTitle, action: #selector(menuToggleEnabled), keyEquivalent: "")
        toggleItem.target = self
        menu.addItem(toggleItem)

        let openItem = NSMenuItem(title: "Oynani ochish", action: #selector(menuOpenWindow), keyEquivalent: "")
        openItem.target = self
        menu.addItem(openItem)

        menu.addItem(.separator())

        if let appName = lastExternalAppName, let bid = lastExternalBundleId {
            let excludeItem = NSMenuItem(
                title: "\(appName) dasturida ishlamasin",
                action: #selector(menuToggleExcludeApp),
                keyEquivalent: ""
            )
            excludeItem.target = self
            excludeItem.state = settings.isExcluded(bundleIdentifier: bid) ? .on : .off
            menu.addItem(excludeItem)
        }

        let undoItem = NSMenuItem(
            title: "Backspace almashtirishni qaytarsin",
            action: #selector(menuToggleUndo),
            keyEquivalent: ""
        )
        undoItem.target = self
        undoItem.state = settings.undoOnBackspace ? .on : .off
        menu.addItem(undoItem)

        let loginItem = NSMenuItem(
            title: "macOS bilan birga ishga tushsin",
            action: #selector(menuToggleLaunchAtLogin),
            keyEquivalent: ""
        )
        loginItem.target = self
        loginItem.state = settings.launchAtLogin ? .on : .off
        menu.addItem(loginItem)

        menu.addItem(.separator())

        let quitItem = NSMenuItem(title: "Chiqish", action: #selector(menuQuit), keyEquivalent: "q")
        quitItem.target = self
        menu.addItem(quitItem)
    }

    // MARK: - Actions

    private func toggleEnabled(showOSD: Bool) {
        AppSettings.shared.isEnabled.toggle()
        keyboardTap.resetState()
        let enabled = AppSettings.shared.isEnabled
        if showOSD {
            osd.show(
                message: enabled ? "Yangi alifbo yoqildi:  ö  ğ  ş  ç" : "Yangi alifbo o‘chirildi",
                enabled: enabled
            )
        }
    }

    private func requestAccessibilityPermission(prompt: Bool) {
        let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: prompt] as CFDictionary
        _ = AXIsProcessTrustedWithOptions(options)

        if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility") {
            NSWorkspace.shared.open(url)
        }
    }

    private func startAccessibilityPolling() {
        accessibilityPollTimer?.invalidate()
        accessibilityPollTimer = Timer.scheduledTimer(withTimeInterval: 1.5, repeats: true) { [weak self] timer in
            guard let self = self else {
                timer.invalidate()
                return
            }
            if AXIsProcessTrusted() {
                timer.invalidate()
                self.accessibilityPollTimer = nil
                _ = self.keyboardTap.start()
                self.guideController.refresh()
                self.osd.show(message: "YangiLotin tayyor:  ö  ğ  ş  ç", enabled: true)
            }
        }
    }

    @objc private func menuGrantAccessibility() {
        requestAccessibilityPermission(prompt: true)
        startAccessibilityPolling()
    }

    @objc private func menuToggleEnabled() {
        toggleEnabled(showOSD: true)
    }

    @objc private func menuOpenWindow() {
        guideController.presentWindow()
    }

    @objc private func menuToggleExcludeApp() {
        guard let bid = lastExternalBundleId else { return }
        AppSettings.shared.toggleExcluded(bundleIdentifier: bid)
    }

    @objc private func menuToggleUndo() {
        AppSettings.shared.undoOnBackspace.toggle()
    }

    @objc private func menuToggleLaunchAtLogin() {
        let next = !AppSettings.shared.launchAtLogin
        AppSettings.shared.setLaunchAtLogin(next)
    }

    @objc private func menuQuit() {
        NSApp.terminate(nil)
    }
}
