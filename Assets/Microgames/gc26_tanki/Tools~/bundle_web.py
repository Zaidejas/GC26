"""Packs the browser version into one HTML file that opens with a double click, without a web server.

    python Tools~/bundle_web.py <Web~ folder> <output.html>

Every picture and model goes into the page as a data: address. three.js and the fonts still come from the
internet, as in the original page.
"""
import base64
import json
import os
import sys

TYPES = {".png": "image/png", ".json": "application/json"}

HOOK = """<script>
// Assets packed by Tools~/bundle_web.py: paths like "tanks/player.png" are answered from here.
const PACKED = %s;
const packedFetch = window.fetch.bind(window);
window.fetch = (path, options) => packedFetch(PACKED[path] || path, options);
const srcOf = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, "src");
Object.defineProperty(HTMLImageElement.prototype, "src", {
  get() { return srcOf.get.call(this); },
  set(path) { srcOf.set.call(this, PACKED[path] || path); }
});
</script>
"""


def main(folder, output):
    with open(os.path.join(folder, "steel-line.html"), encoding="utf-8") as page:
        html = page.read()
    packed = {}
    for root, _, files in os.walk(folder):
        for name in files:
            kind = TYPES.get(os.path.splitext(name)[1])
            if not kind:
                continue
            path = os.path.join(root, name)
            with open(path, "rb") as source:
                data = base64.b64encode(source.read()).decode("ascii")
            packed[os.path.relpath(path, folder).replace(os.sep, "/")] = "data:" + kind + ";base64," + data

    picture = '"url(bg/" + name + ".png)"'
    if html.count(picture) != 1:
        sys.exit("the page sets its background picture in another way now; update bundle_web.py")
    html = html.replace(picture, '"url(" + PACKED["bg/" + name + ".png"] + ")"')
    html = html.replace("<head>", "<head>\n" + HOOK % json.dumps(packed), 1) if "<head>" in html \
        else html.replace("<script", HOOK % json.dumps(packed) + "<script", 1)
    with open(output, "w", encoding="utf-8", newline="\n") as page:
        page.write(html)
    print(output, round(len(html) / 1e6, 1), "MB,", len(packed), "files packed")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
