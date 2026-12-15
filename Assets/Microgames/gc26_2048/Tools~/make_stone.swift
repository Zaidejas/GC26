import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// gc26_2048 stone, 512x512 PNG with a clear background, in the game's ink-outlined style: a grey boulder with
// a light top, a darker base, two cracks and a little moss. It lies in a cell of the field and never moves.
// Run: swift Tools~/make_stone.swift Resources/gc26_2048
let dir = CommandLine.arguments[1]
let size = 512
func rgb(_ hex: UInt32, _ a: CGFloat = 1) -> CGColor {
    CGColor(srgbRed: CGFloat((hex >> 16) & 255) / 255, green: CGFloat((hex >> 8) & 255) / 255, blue: CGFloat(hex & 255) / 255, alpha: a)
}
let ink = rgb(0x3a2a1c), body = rgb(0x9a9a94), dark = rgb(0x74746e), light = rgb(0xc4c4bc), moss = rgb(0x8cb84a)
let line: CGFloat = 14
let cs = CGColorSpace(name: CGColorSpace.sRGB)!
let ctx = CGContext(data: nil, width: size, height: size, bitsPerComponent: 8, bytesPerRow: 0, space: cs,
                    bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
ctx.setLineJoin(.round); ctx.setLineCap(.round)

// soft shadow on the ground (y goes up)
ctx.setFillColor(rgb(0x000000, 0.18)); ctx.fillEllipse(in: CGRect(x: 70, y: 46, width: 372, height: 70))

// the boulder: a lumpy rounded shape
let rock = CGMutablePath()
rock.move(to: CGPoint(x: 70, y: 110))
rock.addCurve(to: CGPoint(x: 96, y: 300), control1: CGPoint(x: 44, y: 170), control2: CGPoint(x: 58, y: 250))
rock.addCurve(to: CGPoint(x: 250, y: 436), control1: CGPoint(x: 126, y: 380), control2: CGPoint(x: 180, y: 432))
rock.addCurve(to: CGPoint(x: 420, y: 330), control1: CGPoint(x: 330, y: 444), control2: CGPoint(x: 396, y: 400))
rock.addCurve(to: CGPoint(x: 446, y: 110), control1: CGPoint(x: 452, y: 260), control2: CGPoint(x: 466, y: 160))
rock.addCurve(to: CGPoint(x: 70, y: 110), control1: CGPoint(x: 330, y: 80), control2: CGPoint(x: 180, y: 80))
rock.closeSubpath()
ctx.addPath(rock); ctx.setFillColor(body); ctx.fillPath()

ctx.saveGState(); ctx.addPath(rock); ctx.clip()
// darker base and right side
ctx.setFillColor(dark)
ctx.fillEllipse(in: CGRect(x: 30, y: -60, width: 460, height: 230))
ctx.fillEllipse(in: CGRect(x: 330, y: 60, width: 200, height: 330))
// light top
ctx.setFillColor(light)
ctx.fillEllipse(in: CGRect(x: 120, y: 290, width: 210, height: 120))
ctx.setFillColor(rgb(0xe2e2da))
ctx.fillEllipse(in: CGRect(x: 160, y: 352, width: 70, height: 34))
// moss on the top left
ctx.setFillColor(moss)
ctx.fillEllipse(in: CGRect(x: 84, y: 300, width: 90, height: 50))
ctx.fillEllipse(in: CGRect(x: 120, y: 330, width: 80, height: 50))
ctx.restoreGState()

// cracks
ctx.setStrokeColor(ink); ctx.setLineWidth(10)
let crack = CGMutablePath()
crack.move(to: CGPoint(x: 300, y: 420)); crack.addLine(to: CGPoint(x: 284, y: 340)); crack.addLine(to: CGPoint(x: 316, y: 290))
crack.addLine(to: CGPoint(x: 296, y: 230))
crack.move(to: CGPoint(x: 316, y: 290)); crack.addLine(to: CGPoint(x: 360, y: 270))
crack.move(to: CGPoint(x: 120, y: 200)); crack.addLine(to: CGPoint(x: 170, y: 180)); crack.addLine(to: CGPoint(x: 190, y: 140))
ctx.addPath(crack); ctx.strokePath()

// outline
ctx.addPath(rock); ctx.setStrokeColor(ink); ctx.setLineWidth(line); ctx.strokePath()

let url = URL(fileURLWithPath: dir).appendingPathComponent("stone.png")
let d = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil)!
CGImageDestinationAddImage(d, ctx.makeImage()!, nil); CGImageDestinationFinalize(d)
print("wrote", url.path)
