import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// gc26_2048 rules picture (page 1): a small 4x4 field like the game's crate with a few grass and hay items, and
// four arrows around it — items slide left / right and up / down. 640x640 PNG with a clear background.
// Run: swift Tools~/make_rules_swipe.swift Resources/gc26_2048
let dir = CommandLine.arguments[1]
let size = 640
func rgb(_ hex: UInt32, _ a: CGFloat = 1) -> CGColor {
    CGColor(srgbRed: CGFloat((hex >> 16) & 255) / 255, green: CGFloat((hex >> 8) & 255) / 255, blue: CGFloat(hex & 255) / 255, alpha: a)
}
func load(_ name: String) -> CGImage {
    let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: dir + "/" + name) as CFURL, nil)!
    return CGImageSourceCreateImageAtIndex(src, 0, nil)!
}
let ink = rgb(0x3a2a1c), wood = rgb(0xc98a4b), plank = rgb(0xefd3a4), slot = rgb(0xd9b37c)
let grassBg = rgb(0xe2f5cf), hayBg = rgb(0xfff1c2), arrow = rgb(0xffc93c)
let cs = CGColorSpace(name: CGColorSpace.sRGB)!
let ctx = CGContext(data: nil, width: size, height: size, bitsPerComponent: 8, bytesPerRow: 0, space: cs,
                    bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
ctx.interpolationQuality = .high
ctx.setLineJoin(.round); ctx.setLineCap(.round)

func rounded(_ r: CGRect, _ radius: CGFloat) -> CGPath { CGPath(roundedRect: r, cornerWidth: radius, cornerHeight: radius, transform: nil) }

// the crate (y goes up), with a shadow like the game's boxes
let crate = CGRect(x: 130, y: 130, width: 380, height: 380)
ctx.addPath(rounded(crate.offsetBy(dx: 0, dy: -9), 30)); ctx.setFillColor(rgb(0x2b2014, 0.5)); ctx.fillPath()
ctx.addPath(rounded(crate, 30)); ctx.setFillColor(wood); ctx.fillPath()
ctx.addPath(rounded(crate, 30)); ctx.setStrokeColor(ink); ctx.setLineWidth(7); ctx.strokePath()
let pan = crate.insetBy(dx: 22, dy: 22)
ctx.addPath(rounded(pan, 18)); ctx.setFillColor(plank); ctx.fillPath()

// 4x4 slots; items: 1 = grass, 2 = hay; rows from the top
let items: [[Int]] = [
    [1, 0, 0, 2],
    [0, 2, 0, 0],
    [0, 0, 1, 0],
    [1, 0, 0, 1],
]
let grass = load("item_1.png"), hay = load("item_2.png")
let gap: CGFloat = 10
let cell = (pan.width - gap * 5) / 4
for row in 0..<4 {
    for col in 0..<4 {
        let x = pan.minX + gap + CGFloat(col) * (cell + gap)
        let y = pan.maxY - gap - cell - CGFloat(row) * (cell + gap)
        let r = CGRect(x: x, y: y, width: cell, height: cell)
        let level = items[row][col]
        if level == 0 {
            ctx.addPath(rounded(r, 12)); ctx.setFillColor(slot); ctx.fillPath()
            continue
        }
        ctx.addPath(rounded(r, 12)); ctx.setFillColor(level == 1 ? grassBg : hayBg); ctx.fillPath()
        ctx.addPath(rounded(r, 12)); ctx.setStrokeColor(ink); ctx.setLineWidth(4); ctx.strokePath()
        ctx.draw(level == 1 ? grass : hay, in: r.insetBy(dx: cell * 0.1, dy: cell * 0.1))
    }
}

// an arrow from the middle of a crate side outwards: a thick shaft and a head, cheese yellow with an ink outline
func arrowPath(from a: CGPoint, to b: CGPoint) -> CGPath {
    let dx = b.x - a.x, dy = b.y - a.y
    let len = (dx * dx + dy * dy).squareRoot()
    let ux = dx / len, uy = dy / len, px = -uy, py = ux
    let shaft: CGFloat = 18, head: CGFloat = 42, headLen: CGFloat = 46
    let neck = CGPoint(x: b.x - ux * headLen, y: b.y - uy * headLen)
    let p = CGMutablePath()
    p.move(to: CGPoint(x: a.x + px * shaft, y: a.y + py * shaft))
    p.addLine(to: CGPoint(x: neck.x + px * shaft, y: neck.y + py * shaft))
    p.addLine(to: CGPoint(x: neck.x + px * head, y: neck.y + py * head))
    p.addLine(to: b)
    p.addLine(to: CGPoint(x: neck.x - px * head, y: neck.y - py * head))
    p.addLine(to: CGPoint(x: neck.x - px * shaft, y: neck.y - py * shaft))
    p.addLine(to: CGPoint(x: a.x - px * shaft, y: a.y - py * shaft))
    p.closeSubpath()
    return p
}
let c = CGFloat(size) / 2
for (from, to) in [(CGPoint(x: 118, y: c), CGPoint(x: 14, y: c)),          // left
                   (CGPoint(x: 522, y: c), CGPoint(x: 626, y: c)),         // right
                   (CGPoint(x: c, y: 522), CGPoint(x: c, y: 626)),         // up
                   (CGPoint(x: c, y: 118), CGPoint(x: c, y: 14))] {        // down
    let p = arrowPath(from: from, to: to)
    ctx.addPath(p); ctx.setFillColor(arrow); ctx.fillPath()
    ctx.addPath(p); ctx.setStrokeColor(ink); ctx.setLineWidth(7); ctx.strokePath()
}

let img = ctx.makeImage()!
let dest = CGImageDestinationCreateWithURL(URL(fileURLWithPath: dir + "/rules_swipe.png") as CFURL, UTType.png.identifier as CFString, 1, nil)!
CGImageDestinationAddImage(dest, img, nil)
CGImageDestinationFinalize(dest)
