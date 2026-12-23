import Foundation
import ServiceManagement

final class AppSettings {
    static let shared = AppSettings()

    private let defaults = UserDefaults.standard

    private enum Keys {
        static let enabled = "yangilotin.enabled"
        static let undoOnBackspace = "yangilotin.undoOnBackspace"
        static let excludedBundleIds = "yangilotin.excludedBundleIds"
        static let initialized = "yangilotin.initialized"
    }

    static let defaultExcludedBundleIds: [String] = []

    var isEnabled: Bool {
        didSet {
            defaults.set(isEnabled, forKey: Keys.enabled)
            onChange?()
        }
    }

    var undoOnBackspace: Bool {
        didSet {
            defaults.set(undoOnBackspace, forKey: Keys.undoOnBackspace)
            onChange?()
        }
    }

    var excludedBundleIds: Set<String> {
        didSet {
            defaults.set(Array(excludedBundleIds).sorted(), forKey: Keys.excludedBundleIds)
            onChange?()
        }
    }

    var onChange: (() -> Void)?

    private init() {
        if !defaults.bool(forKey: Keys.initialized) {
            defaults.set(true, forKey: Keys.initialized)
            defaults.set(true, forKey: Keys.enabled)
            defaults.set(true, forKey: Keys.undoOnBackspace)
            defaults.set(Self.defaultExcludedBundleIds, forKey: Keys.excludedBundleIds)
        }

        self.isEnabled = defaults.object(forKey: Keys.enabled) as? Bool ?? true
        self.undoOnBackspace = defaults.object(forKey: Keys.undoOnBackspace) as? Bool ?? true
        let list = defaults.stringArray(forKey: Keys.excludedBundleIds) ?? Self.defaultExcludedBundleIds
        self.excludedBundleIds = Set(list)
    }

    func isExcluded(bundleIdentifier: String?) -> Bool {
        guard let id = bundleIdentifier, !id.isEmpty else { return false }
        return excludedBundleIds.contains(id)
    }

    func toggleExcluded(bundleIdentifier: String) {
        if excludedBundleIds.contains(bundleIdentifier) {
            excludedBundleIds.remove(bundleIdentifier)
        } else {
            excludedBundleIds.insert(bundleIdentifier)
        }
    }

    // MARK: - Launch at Login

    var launchAtLogin: Bool {
        if #available(macOS 13.0, *) {
            return SMAppService.mainApp.status == .enabled
        } else {
            return FileManager.default.fileExists(atPath: launchAgentURL.path)
        }
    }

    func setLaunchAtLogin(_ enable: Bool) {
        if #available(macOS 13.0, *) {
            do {
                if enable {
                    try SMAppService.mainApp.register()
                } else {
                    try SMAppService.mainApp.unregister()
                }
            } catch {
                NSLog("YangiLotin: SMAppService error: %@", error.localizedDescription)
                setLegacyLaunchAgent(enable)
            }
        } else {
            setLegacyLaunchAgent(enable)
        }
    }

    private var launchAgentURL: URL {
        let dir = FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/LaunchAgents", isDirectory: true)
        return dir.appendingPathComponent("uz.yangilotin.app.plist")
    }

    private func setLegacyLaunchAgent(_ enable: Bool) {
        let fm = FileManager.default
        if enable {
            let dir = launchAgentURL.deletingLastPathComponent()
            try? fm.createDirectory(at: dir, withIntermediateDirectories: true)
            let execPath = Bundle.main.executablePath ?? "/Applications/YangiLotin.app/Contents/MacOS/YangiLotin"
            let plist: [String: Any] = [
                "Label": "uz.yangilotin.app",
                "ProgramArguments": [execPath, "--tray"],
                "RunAtLoad": true,
                "KeepAlive": false,
            ]
            if let data = try? PropertyListSerialization.data(fromPropertyList: plist, format: .xml, options: 0) {
                try? data.write(to: launchAgentURL)
            }
        } else {
            try? fm.removeItem(at: launchAgentURL)
        }
    }
}
