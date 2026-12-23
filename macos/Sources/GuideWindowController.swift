import Cocoa
import ApplicationServices

final class GuideWindowController: NSWindowController {
    private let statusDot = NSView()
    private let statusSubtitle = NSTextField(labelWithString: "")
    private let mainSwitch = NSSwitch()
    private let undoSwitch = NSSwitch()
    private let startupSwitch = NSSwitch()
    private let accessBanner = NSView()
    private let testField = NSTextField()

    private let iosRed = NSColor(calibratedRed: 1.0, green: 0.231, blue: 0.188, alpha: 1.0)       // #FF3B30
    private let iosRedDark = NSColor(calibratedRed: 0.843, green: 0.0, blue: 0.082, alpha: 1.0)    // #D70015
    private let iosRedSoft = NSColor(calibratedRed: 1.0, green: 0.941, blue: 0.937, alpha: 1.0)    // #FFF0EF
    private let iosGroupedBg = NSColor(calibratedRed: 0.949, green: 0.949, blue: 0.969, alpha: 1.0) // #F2F2F7

    var onToggleRequested: (() -> Void)?
    var onRequestAccessibility: (() -> Void)?

    convenience init() {
        let window = NSWindow(
            contentRect: NSRect(x: 0, y: 0, width: 392, height: 528),
            styleMask: [.titled, .closable, .miniaturizable],
            backing: .buffered,
            defer: false
        )
        window.title = "YangiLotin"
        window.isReleasedWhenClosed = false
        window.center()
        self.init(window: window)
        buildUI()
        refresh()
    }

    private func makeCard(frame: NSRect) -> NSView {
        let v = NSView(frame: frame)
        v.wantsLayer = true
        v.layer?.cornerRadius = 16
        v.layer?.backgroundColor = NSColor.white.cgColor
        v.layer?.borderWidth = 1
        v.layer?.borderColor = NSColor(calibratedWhite: 0.91, alpha: 1.0).cgColor
        return v
    }

    private func buildUI() {
        guard let content = window?.contentView else { return }
        content.wantsLayer = true
        content.layer?.backgroundColor = iosGroupedBg.cgColor

        let width: CGFloat = 392
        let pad: CGFloat = 18
        let cardW = width - pad * 2

        // 1. Top iOS Hero Card (Red App Icon + Title + Status + NSSwitch)
        let heroCard = makeCard(frame: NSRect(x: pad, y: 528 - 18 - 84, width: cardW, height: 84))
        content.addSubview(heroCard)

        let logoView = NSImageView(frame: NSRect(x: 14, y: 14, width: 56, height: 56))
        logoView.imageScaling = .scaleProportionallyUpOrDown
        if let resPath = Bundle.main.path(forResource: "logo_256", ofType: "png"),
           let img = NSImage(contentsOfFile: resPath) {
            logoView.image = img
        } else {
            logoView.image = NSApp.applicationIconImage
        }
        heroCard.addSubview(logoView)

        let titleLbl = NSTextField(labelWithString: "YangiLotin")
        titleLbl.frame = NSRect(x: 80, y: 44, width: 180, height: 24)
        titleLbl.font = NSFont.systemFont(ofSize: 17, weight: .bold)
        titleLbl.textColor = NSColor(calibratedWhite: 0.11, alpha: 1.0)
        heroCard.addSubview(titleLbl)

        statusDot.frame = NSRect(x: 80, y: 24, width: 9, height: 9)
        statusDot.wantsLayer = true
        statusDot.layer?.cornerRadius = 4.5
        heroCard.addSubview(statusDot)

        statusSubtitle.frame = NSRect(x: 94, y: 20, width: 195, height: 17)
        statusSubtitle.font = NSFont.systemFont(ofSize: 12)
        statusSubtitle.textColor = NSColor(calibratedWhite: 0.50, alpha: 1.0)
        heroCard.addSubview(statusSubtitle)

        mainSwitch.frame = NSRect(x: cardW - 56, y: 29, width: 42, height: 26)
        mainSwitch.target = self
        mainSwitch.action = #selector(toggleClicked)
        heroCard.addSubview(mainSwitch)

        // 2. 4-tile Red iOS Alphabet Preview Card
        let alphaCard = makeCard(frame: NSRect(x: pad, y: 528 - 114 - 80, width: cardW, height: 80))
        content.addSubview(alphaCard)

        let pairs: [(String, String)] = [("o'", "ö"), ("g'", "ğ"), ("sh", "ş"), ("ch", "ç")]
        let tilePad: CGFloat = 10
        let tileGap: CGFloat = 8
        let tileW = (cardW - tilePad * 2 - tileGap * 3) / 4
        let tileH = 80 - tilePad * 2

        for (i, pair) in pairs.enumerated() {
            let tx = tilePad + CGFloat(i) * (tileW + tileGap)
            let tile = NSView(frame: NSRect(x: tx, y: tilePad, width: tileW, height: tileH))
            tile.wantsLayer = true
            tile.layer?.cornerRadius = 12
            tile.layer?.backgroundColor = iosRedSoft.cgColor
            alphaCard.addSubview(tile)

            let bigLbl = NSTextField(labelWithString: pair.1)
            bigLbl.frame = NSRect(x: 0, y: 22, width: tileW, height: 28)
            bigLbl.alignment = .center
            bigLbl.font = NSFont.systemFont(ofSize: 21, weight: .bold)
            bigLbl.textColor = iosRedDark
            tile.addSubview(bigLbl)

            let smallLbl = NSTextField(labelWithString: pair.0)
            smallLbl.frame = NSRect(x: 0, y: 5, width: tileW, height: 16)
            smallLbl.alignment = .center
            smallLbl.font = NSFont.systemFont(ofSize: 11.5, weight: .medium)
            smallLbl.textColor = NSColor(calibratedWhite: 0.48, alpha: 1.0)
            tile.addSubview(smallLbl)
        }

        // 3. Accessibility warning banner (hidden when granted)
        accessBanner.frame = NSRect(x: pad, y: 282, width: cardW, height: 42)
        accessBanner.wantsLayer = true
        accessBanner.layer?.cornerRadius = 12
        accessBanner.layer?.backgroundColor = iosRedSoft.cgColor
        accessBanner.layer?.borderWidth = 1
        accessBanner.layer?.borderColor = iosRed.withAlphaComponent(0.35).cgColor

        let warnLabel = NSTextField(labelWithString: "Accessibility ruxsati kerak")
        warnLabel.frame = NSRect(x: 12, y: 12, width: 205, height: 18)
        warnLabel.font = NSFont.systemFont(ofSize: 12, weight: .semibold)
        warnLabel.textColor = iosRedDark
        accessBanner.addSubview(warnLabel)

        let grantBtn = NSButton(title: "Ruxsat berish", target: self, action: #selector(grantClicked))
        grantBtn.bezelStyle = .rounded
        grantBtn.frame = NSRect(x: cardW - 118, y: 7, width: 108, height: 28)
        accessBanner.addSubview(grantBtn)
        content.addSubview(accessBanner)

        // 4. Live Test Card
        let testCard = makeCard(frame: NSRect(x: pad, y: 182, width: cardW, height: 90))
        content.addSubview(testCard)

        let testHeader = NSTextField(labelWithString: "SINAB KO‘RING")
        testHeader.frame = NSRect(x: 16, y: 62, width: 200, height: 16)
        testHeader.font = NSFont.systemFont(ofSize: 10.5, weight: .bold)
        testHeader.textColor = NSColor(calibratedWhite: 0.52, alpha: 1.0)
        testCard.addSubview(testHeader)

        testField.frame = NSRect(x: 14, y: 18, width: cardW - 28, height: 34)
        testField.placeholderString = "shahar, choy, o'zbek, g'oya..."
        testField.font = NSFont.systemFont(ofSize: 14)
        testField.bezelStyle = .roundedBezel
        testCard.addSubview(testField)

        // 5. Grouped iOS Settings Card
        let settingsCard = makeCard(frame: NSRect(x: pad, y: 74, width: cardW, height: 104))
        content.addSubview(settingsCard)

        let sep = NSView(frame: NSRect(x: 16, y: 46, width: cardW - 32, height: 1))
        sep.wantsLayer = true
        sep.layer?.backgroundColor = NSColor(calibratedWhite: 0.90, alpha: 1.0).cgColor
        settingsCard.addSubview(sep)

        let undoLbl = NSTextField(labelWithString: "Harfni orqaga qaytarish")
        undoLbl.frame = NSRect(x: 16, y: 72, width: 230, height: 18)
        undoLbl.font = NSFont.systemFont(ofSize: 13.5, weight: .regular)
        undoLbl.textColor = NSColor(calibratedWhite: 0.11, alpha: 1.0)
        settingsCard.addSubview(undoLbl)

        let undoSub = NSTextField(labelWithString: "ş ni Backspace bosib sh ga qaytaradi")
        undoSub.frame = NSRect(x: 16, y: 54, width: 245, height: 15)
        undoSub.font = NSFont.systemFont(ofSize: 11, weight: .regular)
        undoSub.textColor = NSColor(calibratedWhite: 0.50, alpha: 1.0)
        settingsCard.addSubview(undoSub)

        undoSwitch.frame = NSRect(x: cardW - 56, y: 63, width: 42, height: 26)
        undoSwitch.target = self
        undoSwitch.action = #selector(undoClicked)
        settingsCard.addSubview(undoSwitch)

        let startLbl = NSTextField(labelWithString: "macOS bilan ishga tushsin")
        startLbl.frame = NSRect(x: 16, y: 14, width: 230, height: 19)
        startLbl.font = NSFont.systemFont(ofSize: 13.5, weight: .regular)
        startLbl.textColor = NSColor(calibratedWhite: 0.11, alpha: 1.0)
        settingsCard.addSubview(startLbl)

        startupSwitch.frame = NSRect(x: cardW - 56, y: 11, width: 42, height: 26)
        startupSwitch.target = self
        startupSwitch.action = #selector(startupClicked)
        settingsCard.addSubview(startupSwitch)

        // 6. Bottom Buttons + Shortcut Hint
        let btnGap: CGFloat = 10
        let btnW = (cardW - btnGap) / 2

        let guideBtn = NSButton(title: "Qo‘llanma", target: self, action: #selector(guideClicked))
        guideBtn.bezelStyle = .rounded
        guideBtn.frame = NSRect(x: pad, y: 34, width: btnW, height: 32)
        content.addSubview(guideBtn)

        let closeBtn = NSButton(title: "Yopish", target: self, action: #selector(closeClicked))
        closeBtn.bezelStyle = .rounded
        closeBtn.contentTintColor = iosRed
        closeBtn.frame = NSRect(x: pad + btnW + btnGap, y: 34, width: cardW - btnW - btnGap, height: 32)
        content.addSubview(closeBtn)

        let footer = NSTextField(labelWithString: "Tezkor tugma: Control + Option + L  •  Menyu panelida Ş")
        footer.frame = NSRect(x: pad, y: 10, width: cardW, height: 16)
        footer.alignment = .center
        footer.font = NSFont.systemFont(ofSize: 11)
        footer.textColor = NSColor(calibratedWhite: 0.50, alpha: 1.0)
        content.addSubview(footer)
    }

    func refresh() {
        let enabled = AppSettings.shared.isEnabled
        let trusted = AXIsProcessTrusted()

        statusDot.layer?.backgroundColor = (enabled ? iosRed : NSColor.systemGray).cgColor
        statusSubtitle.stringValue = enabled ? "Yoqilgan • Eski lotinda yozing" : "O‘chirilgan • Harflar almashmaydi"
        mainSwitch.state = enabled ? .on : .off
        undoSwitch.state = AppSettings.shared.undoOnBackspace ? .on : .off
        startupSwitch.state = AppSettings.shared.launchAtLogin ? .on : .off
        accessBanner.isHidden = trusted
    }

    func presentWindow() {
        refresh()
        window?.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        window?.makeFirstResponder(testField)
    }

    @objc private func toggleClicked() {
        onToggleRequested?()
    }

    @objc private func grantClicked() {
        onRequestAccessibility?()
    }

    @objc private func undoClicked() {
        AppSettings.shared.undoOnBackspace = (undoSwitch.state == .on)
    }

    @objc private func startupClicked() {
        AppSettings.shared.setLaunchAtLogin(startupSwitch.state == .on)
        refresh()
    }

    @objc private func guideClicked() {
        let alert = NSAlert()
        alert.messageText = "YangiLotin: Qo‘llanma"
        alert.informativeText = """
        Eski lotinda yozavering, harflarni YangiLotin avtomatik almashtiradi:

              o'  →  ö          O'  →  Ö
              g'  →  ğ          G'  →  Ğ
              sh  →  ş          Sh  →  Ş
              ch  →  ç          Ch  →  Ç

        • Yoqish / o‘chirish: menyu panelidagi «Ş» belgisi yoki Control + Option + L.
        • Inglizcha so‘zda (masalan «show») almashtirishni qaytarish uchun darhol Backspace bosing.
        • Yozganlaringiz saqlanmaydi va hech qayerga yuborilmaydi.
        """
        alert.addButton(withTitle: "Tushunarli")
        if let w = window {
            alert.beginSheetModal(for: w, completionHandler: nil)
        } else {
            alert.runModal()
        }
    }

    @objc private func closeClicked() {
        window?.orderOut(nil)
    }
}
