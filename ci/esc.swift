// A striped backdrop window that counts clicks, plus a thread that starts the app, moves the mouse and takes screenshots.
import AppKit
let appPath = CommandLine.arguments[1], out = CommandLine.arguments[2], quick = CommandLine.arguments.count > 3
let legacy = (Bundle(path: appPath)?.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String) == "1.0.6"
let noNap = ProcessInfo.processInfo.beginActivity(options: [.userInitiated, .latencyCritical], reason: "test")
let visibleFn = unsafeBitCast(dlsym(UnsafeMutableRawPointer(bitPattern: -2), "CGCursorIsVisible"), to: (@convention(c) () -> Int32).self)
let clock: DateFormatter = { let f = DateFormatter(); f.dateFormat = "HH:mm:ss.SSS"; return f }()
// How long the pointer shows during the next second, checked every 2 ms.
func flash(_ what: String) -> Double { let t0 = Date(); var last = t0, sum = 0.0; while last.timeIntervalSince(t0) < 1 { usleep(2000); let t = Date(); if visibleFn() != 0 { sum += t.timeIntervalSince(last) }; last = t }; say("pointer flash \(what): \(Int(sum * 1000)) ms of 1000"); return sum }
func sees(_ when: String) { say("\(clock.string(from: Date())) pointer \(visibleFn() != 0 ? "VISIBLE" : "hidden ") \(when)") }
func pointerShown(_ when: String) { let v = (0..<20).map { _ -> Int32 in usleep(50000); return visibleFn() }; say("pointer visible \(when): \(v.reduce(0, +)) of 20 samples") }
var clicks = 0, failed = 0
func say(_ s: String) { print(s); fflush(stdout) }
func check(_ name: String, _ ok: Bool, _ info: String = "") { if !ok { failed += 1 }; say("RESULT \(name) \(ok ? "PASS" : "FAIL") \(info)") }
class Back: NSView {
  override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
  override func mouseDown(with e: NSEvent) { clicks += 1 }
  override func draw(_ r: NSRect) {
    NSColor(white: 0.92, alpha: 1).setFill(); bounds.fill()
    NSColor(calibratedRed: 0.3, green: 0.45, blue: 0.8, alpha: 1).setFill()
    for i in stride(from: 0.0, to: bounds.width, by: 120) { NSRect(x: i, y: 0, width: 40, height: bounds.height).fill() }
  }
}
@discardableResult func run(_ exe: String, _ a: [String], wait: Bool = true) -> String {
  let p = Process(), o = Pipe(); p.executableURL = URL(fileURLWithPath: exe); p.arguments = a; p.standardOutput = o
  try! p.run(); if !wait { return "" }
  let d = o.fileHandleForReading.readDataToEndOfFile(); p.waitUntilExit(); return String(data: d, encoding: .utf8)!
}
func shot(_ n: String, wait: Bool = true, cursor: Bool = false) { run("/usr/sbin/screencapture", (cursor ? ["-C"] : []) + ["-x", "-t", "jpg", "\(out)/\(n).jpg"], wait: wait) }
func nap(_ s: Double) { Thread.sleep(forTimeInterval: s) }
func warp(_ x: Double, _ y: Double) { CGWarpMouseCursorPosition(CGPoint(x: x, y: y)) }
func post(_ t: CGEventType, _ x: Double, _ y: Double) { CGEvent(mouseEventSource: nil, mouseType: t, mouseCursorPosition: CGPoint(x: x, y: y), mouseButton: .left)?.post(tap: .cghidEventTap) }
func windows(_ pid: pid_t) -> [[String: Any]] {
  (CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as! [[String: Any]]).filter { ($0[kCGWindowOwnerPID as String] as! pid_t) == pid }
}
func cpu(_ pid: pid_t) -> Double {
  let t = run("/bin/ps", ["-o", "time=", "-p", "\(pid)"]).trimmingCharacters(in: .whitespacesAndNewlines).split(separator: ":").map { Double($0) ?? 0 }
  return t.reduce(0) { $0 * 60 + $1 }
}
func snapshot(_ label: String) -> [UInt8] {
  let file = "\(out)/\(label).png"
  run("/usr/sbin/screencapture", ["-x","-t","png",file])
  let image = NSBitmapImageRep(data: try! Data(contentsOf: URL(fileURLWithPath: file)))!.cgImage!
  var pixels = [UInt8](repeating: 0, count: 256 * 160 * 4)
  pixels.withUnsafeMutableBytes { buf in
    let ctx = CGContext(data: buf.baseAddress, width: 256, height: 160, bitsPerComponent: 8, bytesPerRow: 1024, space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.draw(image, in: CGRect(x:0,y:0,width:256,height:160))
  }
  return pixels
}
func changed(_ a: [UInt8], _ b: [UInt8]) -> Int {
  var count = 0
  for p in stride(from: 12*1024, to: 148*1024, by: 4) {
    if (0..<3).contains(where: { abs(Int(a[p+$0])-Int(b[p+$0])) > 15 }) { count += 1 }
  }
  return count
}
func drive() {
  let b = CGDisplayBounds(CGMainDisplayID()), cx = b.width / 2, cy = b.height / 2
  warp(cx, cy); nap(1)
  run("/usr/bin/open", [appPath]); nap(6)
  guard let a = NSWorkspace.shared.runningApplications.first(where: { $0.bundleURL?.lastPathComponent == "FlyingSword.app" }) else { say("TRIAL norun"); check("started", false); return }
  nap(7)
  func circles() {
    let t0 = Date()
    while true { let t = min(199.0, Date().timeIntervalSince(t0) / 0.008), an = t / 60 * 2 * .pi; warp(cx + cos(an) * 110, cy + sin(an) * 105); if t >= 199 { break }; usleep(3000) }
  }
  // Same order as the release check: one whole array, a pause, then Esc during the second.
  circles(); nap(10); nap(1.5)
  warp(cx + 110, cy); nap(1.2)
  let base = snapshot("base")
  circles(); nap(1.45)
  let active = changed(base, snapshot("active"))
  say("TRIAL-FRONT \(NSWorkspace.shared.frontmostApplication?.bundleURL?.lastPathComponent ?? "?")")
  let t0 = Date()
  key(53)
  check("active-before-esc", active > 5000)
  var line = "TRIAL active \(active)"
  for (i, at) in [0.0, 1.3, 3.3].enumerated() {
    nap(max(0, at - Date().timeIntervalSince(t0)))
    let started = Date().timeIntervalSince(t0)
    let r = changed(base, snapshot("after\(i)"))
    if !legacy && i == 0 { check("esc-clears-array", r < 300, "changed pixels \(r)") }
    line += String(format: " | %.2f-%.2fs %d", started, Date().timeIntervalSince(t0), r)
  }
  say(line)
  a.terminate(); nap(3)
}

func key(_ k: CGKeyCode) { for d in [true, false] { CGEvent(keyboardEventSource: nil, virtualKey: k, keyDown: d)?.post(tap: .cghidEventTap); nap(0.06) }; nap(0.15) }
func pickFromEnd(_ ups: Int, _ name: String) {
  let bar = (CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as! [[String: Any]]).filter { ($0[kCGWindowLayer as String] as! Int) == 25 }
    .map { CGRect(dictionaryRepresentation: $0[kCGWindowBounds as String] as! CFDictionary)! }.filter { $0.width < 100 }.min { $0.minX < $1.minX }
  guard let b = bar else { say("no menu bar item"); return }
  warp(b.midX, b.midY); nap(0.2); post(.leftMouseDown, b.midX, b.midY); nap(0.05); post(.leftMouseUp, b.midX, b.midY); nap(0.8)
  for _ in 0..<ups { key(126) }; shot(name); key(36); nap(1.5)
}
// The long formation, chosen in the saved settings, played to its natural end.
func long() {
  let dir = NSHomeDirectory() + "/Library/Application Support/FlyingSwordTrail", file = dir + "/settings.txt"
  try? FileManager.default.createDirectory(atPath: dir, withIntermediateDirectories: true)
  try! "qingming\n64\n1\n0\nMyriadSwords\n".write(toFile: file, atomically: true, encoding: .utf8)
  let b = CGDisplayBounds(CGMainDisplayID()), cx = b.width / 2, cy = b.height / 2
  warp(cx + 110, cy); run("/usr/bin/open", [appPath]); nap(7)
  guard let a = NSWorkspace.shared.runningApplications.first(where: { $0.bundleURL?.lastPathComponent == "FlyingSword.app" }) else { check("long-running", false); return }
  let base = snapshot("long_before"), t0 = Date()
  while Date().timeIntervalSince(t0) < 1.75 { let v = Date().timeIntervalSince(t0) / 0.48 * 2 * .pi; warp(cx + cos(v) * 110, cy + sin(v) * 105); usleep(6000) }
  warp(cx + 110, cy)
  let start = Date(), c = cpu(a.processIdentifier)
  var times = [4.0, 8.4, 14.2, 17.0, 18.5, 20.8, 21.7, 22.6]
  if !legacy { times += [24.6, 26.2, 29.8, 32.0, 33.1, 34.8, 35.5, 37.8, 38.6, 40.0, 41.0, 42.8] }
  for (i, t) in times.enumerated() {
    nap(max(0, t - Date().timeIntervalSince(start))); let n = changed(base, snapshot("long_\(i)"))
    check("long-visible-\(i)", n > 15000, "at \(Date().timeIntervalSince(start)) s, changed pixels \(n)")
  }
  say("RESULT long-cpu \((cpu(a.processIdentifier) - c) / Date().timeIntervalSince(start) * 100)%")
  // The desktop returns during the final two seconds of both formations.
  nap(max(0, (legacy ? 24.6 : 44.6) - Date().timeIntervalSince(start)))
  let returning = changed(base, snapshot("long_return"))
  check("long-return", returning > 300, "changed pixels \(returning)")
  nap(max(0, (legacy ? 26.2 : 46.0) + 3.0 - Date().timeIntervalSince(start)))
  let left = changed(base, snapshot("long_after")); check("long-ends", left < 300, "changed pixels \(left)")
  check("long-alive", !a.isTerminated); a.terminate(); nap(3); try? FileManager.default.removeItem(atPath: file)
}
// The app was started by its own launch agent.
func login() {
  let plist = NSHomeDirectory() + "/Library/LaunchAgents/io.github.shuaishuaizhu-ai.flying-sword-cursor.plist", bin = appPath + "/Contents/MacOS/FlyingSwordTrail"
  try? FileManager.default.createDirectory(atPath: NSHomeDirectory() + "/Library/LaunchAgents", withIntermediateDirectories: true)
  try! "<?xml version=\"1.0\" encoding=\"UTF-8\"?><plist version=\"1.0\"><dict><key>Label</key><string>io.github.shuaishuaizhu-ai.flying-sword-cursor</string><key>ProgramArguments</key><array><string>\(bin)</string></array><key>RunAtLoad</key><true/></dict></plist>".write(toFile: plist, atomically: true, encoding: .utf8)
  run("/bin/launchctl", ["load", plist]); nap(6)
  let pid = run("/usr/bin/pgrep", ["-f", bin]).trimmingCharacters(in: .whitespacesAndNewlines); check("started-by-launchd", pid != "", "pid \(pid)")
  pickFromEnd(2, "9_menu_login"); nap(1)
  for _ in 0..<20 where FileManager.default.fileExists(atPath: plist) { nap(0.5) }
  check("login-item-off", !FileManager.default.fileExists(atPath: plist)); check("app-survives-login-item-off", run("/usr/bin/pgrep", ["-f", bin]).contains(pid) && pid != "")
  pickFromEnd(2, "9_menu_login2"); for _ in 0..<20 where !FileManager.default.fileExists(atPath: plist) { nap(0.5) }
  check("login-item-on", FileManager.default.fileExists(atPath: plist))
  pickFromEnd(1, "9_menu_quit"); nap(1); check("menu-quit", run("/usr/bin/pgrep", ["-f", bin]) == "")
  // Both versions use the same job label. Removing the plist alone leaves that label registered.
  run("/bin/launchctl", ["unload", plist])
  try? FileManager.default.removeItem(atPath: plist)
}
let app = NSApplication.shared; app.setActivationPolicy(.regular)
let win = NSWindow(contentRect: NSScreen.main!.frame, styleMask: [.borderless], backing: .buffered, defer: false)
win.contentView = Back(); win.makeKeyAndOrderFront(nil); app.activate(ignoringOtherApps: true)
Thread.detachNewThread { drive(); if !quick { long(); login() }; say("failed \(failed)"); exit(failed == 0 ? 0 : 1) }
app.run()
