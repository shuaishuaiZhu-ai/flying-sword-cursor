// A striped backdrop window that counts clicks, plus a thread that starts the app, moves the mouse and takes screenshots.
import AppKit
let appPath = CommandLine.arguments[1], out = CommandLine.arguments[2], quick = CommandLine.arguments.count > 3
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
  let b = CGDisplayBounds(CGMainDisplayID()), W = b.width, H = b.height, cx = W / 2, cy = H / 2
  say("display \(W)x\(H) scale \(NSScreen.main!.backingScaleFactor) displays \(NSScreen.screens.count) postEvents \(CGPreflightPostEventAccess())")
  warp(cx, cy); nap(1); shot("0_before", cursor: true)
  run("/usr/bin/open", [appPath]); nap(6)
  guard let a = NSWorkspace.shared.runningApplications.first(where: { $0.bundleURL?.lastPathComponent == "FlyingSword.app" }) else { check("running", false); return }
  let pid = a.processIdentifier
  check("running", true, "pid \(pid) policy \(a.activationPolicy.rawValue)")
  for w in windows(pid) { say("window layer \(w[kCGWindowLayer as String]!) bounds \(w[kCGWindowBounds as String]!)") }
  let ls = windows(pid).map { ($0[kCGWindowLayer as String] as! Int, CGRect(dictionaryRepresentation: $0[kCGWindowBounds as String] as! CFDictionary)!) }
  check("overlay", ls.contains { $0.0 == 1000 && $0.1 == b }, "level 1000, full screen")
  func sword() -> CGRect? { windows(pid).first { ($0[kCGWindowLayer as String] as! Int) == 1001 }.map { CGRect(dictionaryRepresentation: $0[kCGWindowBounds as String] as! CFDictionary)! } }
  check("sword-at-pointer", sword().map { abs($0.minX + 4 - cx) < 2 && abs($0.minY + 4 - cy) < 2 } ?? false, "\(String(describing: sword()))")
  if !quick {
    pointerShown("after start"); shot("1_started", cursor: true)
    let bar = (CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as! [[String: Any]]).filter { ($0[kCGWindowLayer as String] as! Int) == 25 }
    for w in bar { say("menu bar item owner \(w[kCGWindowOwnerName as String] ?? "?") name \(w[kCGWindowName as String] ?? "?")") }
  }
  nap(7)
  var c = cpu(pid); nap(10); say("RESULT idle-cpu \((cpu(pid) - c) * 10)%")
  // Move, with a screenshot on the way.
  // n steps of 8 ms by the clock, so a slow machine takes larger steps instead of more time.
  func path(_ n: Int, _ f: (Double) -> (Double, Double), shotAt: Int = -1, _ name: String = "", drag: Bool = false) {
    let t0 = Date(); var shotDone = false
    while true {
      let i = min(Double(n - 1), Date().timeIntervalSince(t0) / 0.008), p = f(i)
      if drag { post(.leftMouseDragged, p.0, p.1) } else { warp(p.0, p.1) }
      if shotAt >= 0 && !shotDone && i >= Double(shotAt) { shotDone = true; shot(name, wait: false, cursor: true) }
      if i >= Double(n - 1) { break }
      usleep(3000)
    }
  }
  let wave: (Double) -> (Double, Double) = { t in (W * 0.1 + (t * 7).truncatingRemainder(dividingBy: W * 0.8), cy + sin(t / 22) * H * 0.25) }
  path(400, wave, shotAt: 130, "2_move"); nap(0.3)
  let end = wave(399); check("sword-follows", sword().map { abs($0.minX + 4 - end.0) < 2 && abs($0.minY + 4 - end.1) < 2 } ?? false, "\(String(describing: sword())) want \(end)")
  if quick { a.terminate(); nap(2); return }
  pointerShown("after moving"); shot("3_trail_gone", cursor: true)
  let before = clicks
  for i in 0..<3 { let x = cx + Double(i) * 30; post(.leftMouseDown, x, cy); nap(0.02); post(.leftMouseUp, x, cy); nap(0.05); sees("click \(i)"); if i == 0 { nap(0.02); shot("4_click", wait: false) }; nap(0.5) }
  check("click-through", clicks - before == 3, "\(clicks - before) of 3 clicks reached the window below")
  nap(1); sees("1 s after clicks")
  for i in 0..<5 { let x = cx + Double(i) * 12; post(.leftMouseDown, x, cy); usleep(30000); post(.leftMouseUp, x, cy); check("flash-\(i)", flash("after click \(i)") < 0.15) }
  sees("before drag"); let d0 = wave(0); post(.leftMouseDown, d0.0, d0.1); nap(0.05); sees("drag start"); path(300, wave, shotAt: 100, "5_drag", drag: true); let d1 = wave(299); sees("drag end"); post(.leftMouseUp, d1.0, d1.1); nap(0.05); sees("drag released"); nap(2); sees("2 s after drag"); check("hidden-after-drag", visibleFn() == 0)
  // Three circles in 1.8 s
  let t0 = Date(); c = cpu(pid)
  path(200, { t in let a = t / 60 * 2 * .pi; return (cx + cos(a) * 110, cy + sin(a) * 105) })
  say("circles took \(Date().timeIntervalSince(t0))"); let t1 = Date()
  for i in 1...7 { shot("6_array_\(i)"); sees("array \(i)"); say("shot \(i) at \(Date().timeIntervalSince(t1))"); nap(max(0, Double(i) - Date().timeIntervalSince(t1))) }
  say("RESULT array-cpu \((cpu(pid) - c) / Date().timeIntervalSince(t0) * 100)%")
  nap(3); pointerShown("after array"); check("hidden-after-array", visibleFn() == 0); shot("7_array_gone", cursor: true)
  if visibleFn() != 0 {
    for n in 1...6 {
      try! "\(n)".write(toFile: "/tmp/strategy", atomically: true, encoding: .utf8); nap(1.6); sees("after strategy \(n)")
      warp(cx + Double(n) * 20, cy); nap(0.6); sees("  after a move"); post(.leftMouseDown, cx, cy); post(.leftMouseUp, cx, cy); nap(0.6); sees("  after a click")
    }
  }
  nap(1.5)
  warp(cx + 110, cy)
  nap(1.2)
  let base = snapshot("esc_before")
  path(200, { t in let a = t / 60 * 2 * .pi; return (cx + cos(a) * 110, cy + sin(a) * 105) })
  nap(1.45)
  let activePixels = changed(base, snapshot("esc_active"))
  check("second-array-visible", activePixels > 5000, "changed pixels \(activePixels)")
  key(53)
  let residual = changed(base, snapshot("esc_cleared"))
  check("esc-clears-array", residual < 300, "changed pixels \(residual)")
  check("pointer-still-hidden", visibleFn() == 0)
  path(150, wave, shotAt: 85, "esc_trail")
  nap(0.35)
  let last = wave(149)
  check("sword-follows-after-esc", sword().map { abs($0.minX + 4 - last.0) < 2 && abs($0.minY + 4 - last.1) < 2 } ?? false)
  say("rss " + run("/bin/ps", ["-o", "rss=", "-p", "\(pid)"]))
  check("alive", !a.isTerminated)
  a.terminate(); nap(3)
  check("quit", NSRunningApplication(processIdentifier: pid) == nil || a.isTerminated); pointerShown("after quit"); check("pointer-back-after-quit", visibleFn() != 0); shot("8_after_quit", cursor: true)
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
  for (i, t) in [4.0, 8.4, 14.2, 17.0, 18.5, 20.8, 21.7, 22.6, 24.6, 26.2, 29.8, 32.0, 33.1, 34.8, 35.5, 37.8, 38.6, 40.0, 41.0, 42.8].enumerated() {
    nap(max(0, t - Date().timeIntervalSince(start))); let n = changed(base, snapshot("long_\(i)"))
    check("long-visible-\(i)", n > 15000, "at \(Date().timeIntervalSince(start)) s, changed pixels \(n)")
  }
  say("RESULT long-cpu \((cpu(a.processIdentifier) - c) / Date().timeIntervalSince(start) * 100)%")
  // The desktop returns during the final two seconds of the 46-second formation.
  nap(max(0, 44.6 - Date().timeIntervalSince(start)))
  let returning = changed(base, snapshot("long_return"))
  check("long-return", returning > 300, "changed pixels \(returning)")
  nap(max(0, 46.0 + 3.0 - Date().timeIntervalSince(start)))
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
  try? FileManager.default.removeItem(atPath: plist)
}
let app = NSApplication.shared; app.setActivationPolicy(.regular)
let win = NSWindow(contentRect: NSScreen.main!.frame, styleMask: [.borderless], backing: .buffered, defer: false)
win.contentView = Back(); win.makeKeyAndOrderFront(nil); app.activate(ignoringOtherApps: true)
Thread.detachNewThread { drive(); if !quick { long(); login() }; say("failed \(failed)"); exit(failed == 0 ? 0 : 1) }
app.run()
