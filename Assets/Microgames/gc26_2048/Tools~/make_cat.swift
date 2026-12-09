import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// gc26_2048 cat ability pictures, 512x512 PNG with a clear background, in the game's ink-outlined style:
//   cat_face.png  - the ginger cat, awake (the cat button when it can be called and while it guards);
//   cat_sleep.png - the same cat asleep with "z z" (the button after the cat was used this level).
// Run: swift Tools~/make_cat.swift Resources/gc26_2048
let dir = CommandLine.arguments[1]
let size = 512
func rgb(_ hex: UInt32, _ a: CGFloat = 1) -> CGColor {
    CGColor(srgbRed: CGFloat((hex >> 16) & 255) / 255, green: CGFloat((hex >> 8) & 255) / 255, blue: CGFloat(hex & 255) / 255, alpha: a)
}
let ink = rgb(0x3a2a1c), fur = rgb(0xf2a24a), stripe = rgb(0xd17a26), white = rgb(0xfff6e8)
let pink = rgb(0xf6b6c2), nose = rgb(0xf08aa0), eye = rgb(0x8cc63f)
let line: CGFloat = 14

func draw(asleep: Bool, to name: String) {
    let cs = CGColorSpace(name: CGColorSpace.sRGB)!
    let ctx = CGContext(data: nil, width: size, height: size, bitsPerComponent: 8, bytesPerRow: 0, space: cs,
                        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.setLineJoin(.round); ctx.setLineCap(.round)

    func shape(_ path: CGPath, _ fill: CGColor, stroke: Bool = true) {
        ctx.addPath(path); ctx.setFillColor(fill); ctx.fillPath()
        if stroke { ctx.addPath(path); ctx.setStrokeColor(ink); ctx.setLineWidth(line); ctx.strokePath() }
    }
    func tri(_ a: CGPoint, _ b: CGPoint, _ c: CGPoint) -> CGPath {
        let p = CGMutablePath(); p.move(to: a); p.addLine(to: b); p.addLine(to: c); p.closeSubpath(); return p
    }
    func mirror(_ x: CGFloat) -> CGFloat { CGFloat(size) - x }

    // ears (behind the head), y goes up
    for side in [false, true] {
        func pt(_ x: CGFloat, _ y: CGFloat) -> CGPoint { CGPoint(x: side ? mirror(x) : x, y: y) }
        shape(tri(pt(92, 300), pt(118, 482), pt(250, 382)), fur)
        shape(tri(pt(124, 330), pt(138, 438), pt(214, 374)), pink, stroke: false)
    }
    // head
    let head = CGPath(ellipseIn: CGRect(x: 52, y: 40, width: 408, height: 350), transform: nil)
    shape(head, fur)
    // forehead stripes
    ctx.saveGState(); ctx.addPath(head); ctx.clip()
    for (x, w) in [(256.0, 26.0), (206.0, 20.0), (306.0, 20.0)] {
        shape(tri(CGPoint(x: x - w, y: 392), CGPoint(x: x + w, y: 392), CGPoint(x: x, y: x == 256 ? 300 : 322)), stripe, stroke: false)
    }
    // cheek stripes
    for side in [false, true] {
        for y in [196.0, 236.0] {
            let x0: CGFloat = 52, x1: CGFloat = 112
            let a = CGPoint(x: side ? mirror(x0) : x0, y: y + 12), b = CGPoint(x: side ? mirror(x1) : x1, y: y)
            let c = CGPoint(x: side ? mirror(x0) : x0, y: y - 12)
            shape(tri(a, b, c), stripe, stroke: false)
        }
    }
    ctx.restoreGState()
    ctx.addPath(head); ctx.setStrokeColor(ink); ctx.setLineWidth(line); ctx.strokePath()

    // muzzle
    let muzzle = CGMutablePath()
    muzzle.addEllipse(in: CGRect(x: 150, y: 86, width: 120, height: 104))
    muzzle.addEllipse(in: CGRect(x: 242, y: 86, width: 120, height: 104))
    ctx.addPath(muzzle); ctx.setFillColor(white); ctx.fillPath()

    // eyes
    for cx in [170.0, 342.0] {
        if asleep {
            let p = CGMutablePath()
            p.addArc(center: CGPoint(x: cx, y: 250), radius: 40, startAngle: .pi * 1.15, endAngle: .pi * 1.85, clockwise: false)
            ctx.addPath(p); ctx.setStrokeColor(ink); ctx.setLineWidth(line); ctx.strokePath()
        } else {
            let e = CGPath(ellipseIn: CGRect(x: cx - 40, y: 196, width: 80, height: 96), transform: nil)
            shape(e, eye)
            ctx.setFillColor(ink)
            ctx.fillEllipse(in: CGRect(x: cx - 11, y: 208, width: 22, height: 72))
            ctx.setFillColor(rgb(0xffffff))
            ctx.fillEllipse(in: CGRect(x: cx + 6, y: 256, width: 18, height: 18))
        }
    }

    // nose and mouth
    shape(tri(CGPoint(x: 230, y: 186), CGPoint(x: 282, y: 186), CGPoint(x: 256, y: 158)), nose)
    let mouth = CGMutablePath()
    mouth.move(to: CGPoint(x: 256, y: 158)); mouth.addLine(to: CGPoint(x: 256, y: 136))
    mouth.addArc(center: CGPoint(x: 232, y: 136), radius: 24, startAngle: 0, endAngle: -.pi * 0.9, clockwise: true)
    mouth.move(to: CGPoint(x: 256, y: 136))
    mouth.addArc(center: CGPoint(x: 280, y: 136), radius: 24, startAngle: .pi, endAngle: -.pi * 0.1, clockwise: false)
    ctx.addPath(mouth); ctx.setStrokeColor(ink); ctx.setLineWidth(10); ctx.strokePath()

    // whiskers
    let wh = CGMutablePath()
    for (y0, y1) in [(150.0, 168.0), (130.0, 126.0)] {
        wh.move(to: CGPoint(x: 160, y: y0)); wh.addLine(to: CGPoint(x: 20, y: y1))
        wh.move(to: CGPoint(x: 352, y: y0)); wh.addLine(to: CGPoint(x: 492, y: y1))
    }
    ctx.addPath(wh); ctx.setStrokeColor(ink); ctx.setLineWidth(8); ctx.strokePath()

    // sleep: "z z" over the right ear
    if asleep {
        for (x, y, s) in [(372.0, 400.0, 44.0), (436.0, 456.0, 34.0)] {
            let z = CGMutablePath()
            z.move(to: CGPoint(x: x, y: y + s)); z.addLine(to: CGPoint(x: x + s, y: y + s))
            z.addLine(to: CGPoint(x: x, y: y)); z.addLine(to: CGPoint(x: x + s, y: y))
            ctx.addPath(z); ctx.setStrokeColor(rgb(0xffffff)); ctx.setLineWidth(22); ctx.strokePath()
            ctx.addPath(z); ctx.setStrokeColor(ink); ctx.setLineWidth(10); ctx.strokePath()
        }
    }

    let img = ctx.makeImage()!
    let url = URL(fileURLWithPath: dir + "/" + name)
    let dest = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil)!
    CGImageDestinationAddImage(dest, img, nil)
    CGImageDestinationFinalize(dest)
}

draw(asleep: false, to: "cat_face.png")
draw(asleep: true, to: "cat_sleep.png")
