import Cocoa

final class OSDWindowController {
    private var panel: NSPanel?
    private var label: NSTextField?
    private var dotView: NSView?
    private var hideWorkItem: DispatchWorkItem?

    func show(message: String, enabled: Bool) {
        DispatchQueue.main.async { [weak self] in
            self?.present(message: message, enabled: enabled)
        }
    }

    private func present(message: String, enabled: Bool) {
        hideWorkItem?.cancel()

        let width: CGFloat = 340
        let height: CGFloat = 48

        if panel == nil {
            let p = NSPanel(
                contentRect: NSRect(x: 0, y: 0, width: width, height: height),
                styleMask: [.borderless, .nonactivatingPanel],
                backing: .buffered,
                defer: false
            )
            p.level = .floating
            p.isOpaque = false
            p.backgroundColor = .clear
            p.hasShadow = true
            p.ignoresMouseEvents = true
            p.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]

            let effectView = NSVisualEffectView(frame: NSRect(x: 0, y: 0, width: width, height: height))
            effectView.material = .hudWindow
            effectView.blendingMode = .behindWindow
            effectView.state = .active
            effectView.wantsLayer = true
            effectView.layer?.cornerRadius = height / 2
            effectView.layer?.masksToBounds = true
            effectView.layer?.borderWidth = 1
            effectView.layer?.borderColor = NSColor.white.withAlphaComponent(0.18).cgColor

            let dot = NSView(frame: NSRect(x: 18, y: (height - 10) / 2, width: 10, height: 10))
            dot.wantsLayer = true
            dot.layer?.cornerRadius = 5
            effectView.addSubview(dot)

            let text = NSTextField(labelWithString: "")
            text.frame = NSRect(x: 38, y: 12, width: width - 52, height: 24)
            text.font = NSFont.systemFont(ofSize: 14, weight: .semibold)
            text.textColor = .labelColor
            text.alignment = .left
            effectView.addSubview(text)

            p.contentView = effectView
            self.panel = p
            self.label = text
            self.dotView = dot
        }

        guard let panel = panel, let label = label, let dotView = dotView else { return }

        label.stringValue = message
        dotView.layer?.backgroundColor = (
            enabled
                ? NSColor(calibratedRed: 1.0, green: 0.231, blue: 0.188, alpha: 1.0)
                : NSColor.systemGray
        ).cgColor

        if let screen = NSScreen.main {
            let frame = screen.visibleFrame
            let x = frame.midX - width / 2
            let y = frame.minY + 84
            panel.setFrameOrigin(NSPoint(x: x, y: y))
        }

        panel.alphaValue = 0
        panel.orderFrontRegardless()
        NSAnimationContext.runAnimationGroup { ctx in
            ctx.duration = 0.16
            panel.animator().alphaValue = 1.0
        }

        let work = DispatchWorkItem { [weak self] in
            guard let p = self?.panel else { return }
            NSAnimationContext.runAnimationGroup({ ctx in
                ctx.duration = 0.25
                p.animator().alphaValue = 0.0
            }, completionHandler: {
                p.orderOut(nil)
            })
        }
        hideWorkItem = work
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5, execute: work)
    }
}
