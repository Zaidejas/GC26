import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers

// gc26_2048 menu icon: the cheese on the game's sky and meadow, the mouse peeking from a corner. 256x256 PNG.
let args = CommandLine.arguments
let res = args[1], out = args[2]
let size = 256
func load(_ name: String) -> CGImage {
    let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: res + "/" + name) as CFURL, nil)!
    return CGImageSourceCreateImageAtIndex(src, 0, nil)!
}
func rgb(_ hex: UInt32, _ a: CGFloat = 1) -> CGColor {
    CGColor(srgbRed: CGFloat((hex >> 16) & 255) / 255, green: CGFloat((hex >> 8) & 255) / 255, blue: CGFloat(hex & 255) / 255, alpha: a)
}
let cs = CGColorSpace(name: CGColorSpace.sRGB)!
let ctx = CGContext(data: nil, width: size, height: size, bitsPerComponent: 8, bytesPerRow: 0, space: cs,
                    bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
ctx.interpolationQuality = .high
let s = CGFloat(size)
let outline: CGFloat = 8
let box = CGRect(x: outline / 2, y: outline / 2, width: s - outline, height: s - outline)
let shape = CGPath(roundedRect: box, cornerWidth: 52, cornerHeight: 52, transform: nil)

// background, clipped to the rounded square (y goes up)
ctx.saveGState()
ctx.addPath(shape); ctx.clip()
ctx.setFillColor(rgb(0x93c862)); ctx.fill(CGRect(x: 0, y: 0, width: s, height: s))           // meadow
ctx.setFillColor(rgb(0x5f9a3a, 0.6)); ctx.fill(CGRect(x: 0, y: 0, width: s, height: s * 0.24)) // deep meadow
ctx.setFillColor(rgb(0xcdeaf3)); ctx.fill(CGRect(x: 0, y: s * 0.66, width: s, height: s * 0.34)) // sky
ctx.setFillColor(rgb(0xffffff, 0.95))
ctx.fillEllipse(in: CGRect(x: 30, y: 206, width: 74, height: 22))
ctx.fillEllipse(in: CGRect(x: 150, y: 222, width: 56, height: 16))
// the cheese, large, a little left of the middle
let cheese = load("item_8.png")
ctx.draw(cheese, in: CGRect(x: -6, y: 18, width: 226, height: 226))
// the mouse peeks in from the bottom right corner, after the cheese
let mouse = load("mouse_face.png")
let mw: CGFloat = 132, mh = mw * CGFloat(mouse.height) / CGFloat(mouse.width)
ctx.draw(mouse, in: CGRect(x: s - mw + 4, y: -4, width: mw, height: mh))
ctx.restoreGState()

// ink outline like the game's boxes
ctx.addPath(shape)
ctx.setStrokeColor(rgb(0x3a2a1c)); ctx.setLineWidth(outline); ctx.strokePath()

let img = ctx.makeImage()!
let dest = CGImageDestinationCreateWithURL(URL(fileURLWithPath: out) as CFURL, UTType.png.identifier as CFString, 1, nil)!
CGImageDestinationAddImage(dest, img, nil)
CGImageDestinationFinalize(dest)
