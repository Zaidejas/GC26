"""Builds the five exam slides with python-pptx.

    python Tools~/build_presentation.py <folder with screenshots> <output.pptx>

The folder needs prototype_menu.png, prototype_game.png, final_menu.png and final_game.png, all 1080x1920.
"""
import io
import os
import re
import sys

from PIL import Image
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.dml import MSO_THEME_COLOR as C
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR
from pptx.util import Inches, Pt

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "Resources", "gc26_tanki")
NAME = "[YOUR NAME]"

# The game's own colours: dark violet ground, sand text, orange for actions, teal for the reactor.
COLORS = {"dk1": "1B1622", "lt1": "FFFFFF", "dk2": "332A3D", "lt2": "FFE9BE", "accent1": "E8602F", "accent2": "35F2D0",
          "accent3": "C9A768", "accent4": "8E7FA3", "accent5": "57A05A", "accent6": "F2C14E", "hlink": "35F2D0", "folHlink": "C9A768"}


def themed(deck):
    master = deck.slide_master
    part = next(r.target_part for r in master.part.rels.values() if r.reltype.endswith("/theme"))
    xml = part.blob.decode("utf-8")
    for slot, value in COLORS.items():
        xml = re.sub(r"(<a:%s>).*?(</a:%s>)" % (slot, slot), r'\g<1><a:srgbClr val="%s"/>\g<2>' % value, xml, flags=re.S)
    xml = re.sub(r'(<a:(?:major|minor)Font>\s*<a:latin typeface=")[^"]*', r"\g<1>Arial", xml)
    part._blob = xml.encode("utf-8")
    fill = master.background.fill
    fill.solid()
    fill.fore_color.theme_color = C.TEXT_1


def build(shots, output):
    deck = Presentation()
    deck.slide_width, deck.slide_height = Inches(13.333), Inches(7.5)
    themed(deck)
    layout = next(l for l in deck.slide_layouts if l.name == "Title Only")
    for shape in list(layout.placeholders):
        if shape.placeholder_format.type != 1 and shape.placeholder_format.idx != 0:
            shape._element.getparent().remove(shape._element)
    head = layout.placeholders[0]
    head.left, head.top, head.width, head.height = Inches(.7), Inches(.5), Inches(11.9), Inches(.9)

    def slide(title, notes):
        s = deck.slides.add_slide(layout)
        t = s.shapes.title.text_frame
        t.text = title
        t.vertical_anchor = MSO_ANCHOR.MIDDLE
        t.margin_left = 0
        p = t.paragraphs[0]
        p.alignment = 1
        style(p.runs[0], 38, C.BACKGROUND_2, True)
        s.notes_slide.notes_text_frame.text = notes
        return s

    def style(run, size, color, bold=False):
        run.font.size, run.font.bold = Pt(size), bold
        run.font.color.theme_color = color

    def text(s, x, y, w, h, lines, anchor=MSO_ANCHOR.TOP):
        """lines: (text, size, color, bold), one paragraph each."""
        frame = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h)).text_frame
        frame.word_wrap, frame.vertical_anchor = True, anchor
        frame.margin_left = frame.margin_right = frame.margin_top = frame.margin_bottom = 0
        for i, (words, size, color, bold) in enumerate(lines):
            p = frame.paragraphs[0] if i == 0 else frame.add_paragraph()
            p.space_after = Pt(5)
            r = p.add_run()
            r.text = words
            style(r, size, color, bold)

    def card(s, x, y, w, h):
        c = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h))
        c.adjustments[0] = .12 / min(w, h)
        c.fill.solid()
        c.fill.fore_color.theme_color = C.TEXT_2
        c.line.fill.background()
        c.shadow.inherit = False

    def picture(s, image, x, y, h, alt):
        """Adds a picture by height; it is made no larger than the slide can show."""
        if isinstance(image, str):
            image = Image.open(image)
        limit = int(h * 200)
        if image.height > limit:
            image = image.resize((round(image.width * limit / image.height), limit), Image.LANCZOS)
        data = io.BytesIO()
        image.save(data, "PNG")
        data.seek(0)
        pic = s.shapes.add_picture(data, Inches(x), Inches(y), height=Inches(h))
        pic._element.nvPicPr.cNvPr.set("descr", alt)
        return pic.width / 914400

    def shot(name):
        return Image.open(os.path.join(shots, name + ".png")).convert("RGB")

    def drawing(name):
        """One tank drawing, cut to its outline."""
        image = Image.open(os.path.join(ART, "Tanks", name + ".png")).convert("RGBA")
        return image.crop(image.getchannel("A").getbbox())

    icon = lambda name: os.path.join(ART, "Icons", name + ".png")

    # 1
    s = slide("Why this game: room to grow",
              "Игра называется Steel Line. Это танки для телефона: защищаешь реактор от волн врагов.\n"
              "Я выбрал эту идею, потому что в ней есть что развивать. Основа простая: танк, реактор, враги. "
              "А дальше на неё легко добавлять режимы, танки, врагов и улучшения.")
    text(s, .7, 1.55, 7.6, .8, [("Steel Line, a phone tank game made in Unity 6", 20, C.ACCENT_2, True), (NAME, 18, C.BACKGROUND_1, False)])
    text(s, .7, 2.75, 7.6, .8, [("The base is simple: one tank, one reactor, waves of enemies. Everything else grows from it.", 18, C.BACKGROUND_1, False)])
    for i, (number, label) in enumerate([("20", "campaign levels"), ("6", "fortresses to attack"), ("4", "tanks to drive"), ("8", "kinds of enemies")]):
        x, y = .7 + (i % 2) * 3.95, 3.95 + (i // 2) * 1.5
        card(s, x, y, 3.65, 1.2)
        text(s, x + .3, y, 1.2, 1.2, [(number, 44, C.ACCENT_1, True)], MSO_ANCHOR.MIDDLE)
        text(s, x + 1.55, y, 1.95, 1.2, [(label, 16, C.BACKGROUND_1, False)], MSO_ANCHOR.MIDDLE)
    picture(s, shot("final_game"), 9.3, 1.55, 5.3, "A battle in Steel Line")

    # 2
    s = slide("What I added of my own",
              "Своё в игре: у каждого танка своя способность, у врагов разные роли, а в штурме игрок сам нападает на чужой реактор.\n"
              "Чужих картинок и звуков нет. Модели делаются из рисунков скриптами, звуки игра создаёт кодом.")
    tanks = [("player", "Guard", "A beam across the map"), ("player_squall", "Squall", "Shots in four directions"),
             ("player_bastion", "Bastion", "A shield dome that stuns"), ("player_phantom", "Phantom", "A dash and a cloak")]
    for i, (model, name, power) in enumerate(tanks):
        x = .7 + i * 3.04
        card(s, x, 1.6, 2.78, 3.3)
        art = drawing(model)
        w = 1.75 * art.width / art.height
        picture(s, art, x + (2.78 - w) / 2, 1.85, 1.75, name + " tank")
        text(s, x + .25, 3.8, 2.35, 1.05, [(name, 20, C.BACKGROUND_2, True), (power, 14, C.BACKGROUND_1, False)])
    facts = [("tank", "Enemies with roles", "Miners lay mines, fixers repair others, rammers blow up."),
             ("assault", "Assault mode", "The roles swap: you break into the enemy fortress."),
             ("star", "My own art and sound", "Models come from drawings, sounds are made in code.")]
    for i, (name, title, words) in enumerate(facts):
        x = .7 + i * 4.05
        picture(s, icon(name), x, 5.4, .55, "")
        text(s, x + .75, 5.4, 3.05, 1.7, [(title, 18, C.ACCENT_2, True), (words, 15, C.BACKGROUND_1, False)])

    # 3
    s = slide("Hardest: phone controls and balance",
              "Первое, управление. На телефоне нужно было ехать и стрелять двумя пальцами, это неудобно. "
              "Я убрал кнопку огня: танк стреляет сам, когда враг на линии, а джойстик стал большим.\n"
              "Второе, баланс. Прокачанный танк был слишком сильным. Теперь сердечек не больше пяти, "
              "а враги в выживании становятся крепче и стреляют чаще.")
    for x, title, before, after in [
            (.7, "Phone controls", "Driving and firing needed two fingers at once.", "The tank fires by itself. One big stick is left."),
            (6.82, "Balance", "A fully upgraded tank was too strong.", "Hearts stop at 5, and enemies grow with the waves.")]:
        card(s, x, 1.6, 5.8, 5.2)
        text(s, x + .35, 1.85, 5.1, .5, [(title, 24, C.BACKGROUND_2, True)])
        text(s, x + .35, 2.5, 2.4, 1.5, [("Problem", 16, C.ACCENT_1, True), (before, 15, C.BACKGROUND_1, False)])
        text(s, x + 3.05, 2.5, 2.4, 1.5, [("Fix", 16, C.ACCENT_2, True), (after, 15, C.BACKGROUND_1, False)])
    for x, name, label, top in [(1.05, "prototype_game", "Before", 1410), (3.75, "final_game", "After", 1370)]:
        image = shot(name)
        picture(s, image.crop((0, top, 1080, top + 510)), x, 4.4, 1.1, label + ": the bottom of the screen")
        text(s, x, 5.62, 2.3, .4, [(label, 14, C.BACKGROUND_1, False)])
    for i, (number, label) in enumerate([("+1", "enemy health every 5 waves"), ("-30%", "enemy reload time by wave 11")]):
        y = 4.3 + i * 1.15
        text(s, 7.17, y, 1.7, .9, [(number, 40, C.ACCENT_1, True)], MSO_ANCHOR.MIDDLE)
        text(s, 9.0, y, 3.3, .9, [(label, 16, C.BACKGROUND_1, False)], MSO_ANCHOR.MIDDLE)

    # 4
    s = slide("Screenshots: from prototype to game",
              "Слева прототип в браузере, справа игра в Unity. Экраны одни и те же: меню и первый уровень.\n"
              "Видно, что добавились штурм, гараж, награды и обучение, а кнопка огня пропала.")
    for x, label, names in [(.95, "Browser prototype", ("prototype_menu", "prototype_game")), (7.05, "Final game in Unity", ("final_menu", "final_game"))]:
        text(s, x, 1.5, 5.3, .4, [(label, 18, C.ACCENT_2, True)])
        for i, name in enumerate(names):
            picture(s, shot(name), x + i * 2.8, 2.0, 4.6, label + ", " + ("menu", "battle")[i])
            text(s, x + i * 2.8, 6.72, 2.55, .35, [(("Menu", "First level")[i], 14, C.BACKGROUND_1, False)])

    # 5
    s = slide("What I'd improve next",
              "Дальше я бы проверил игру на разных телефонах, добавил музыку, таблицу рекордов для выживания и новые карты.")
    plans = [("tank", "Test on more phones", "Different screens and weaker devices, with friends playing."),
             ("play", "Add music", "The game has only sound effects now."),
             ("trophy", "Online records", "A shared table for survival waves, so there is someone to beat."),
             ("assault", "More maps", "New fortresses, and a level editor for players.")]
    for i, (name, title, words) in enumerate(plans):
        x, y = .7 + (i % 2) * 6.12, 1.7 + (i // 2) * 2.6
        card(s, x, y, 5.8, 2.25)
        picture(s, icon(name), x + .4, y + .67, .9, "")
        text(s, x + 1.7, y, 3.75, 2.25, [(title, 22, C.BACKGROUND_2, True), (words, 16, C.BACKGROUND_1, False)], MSO_ANCHOR.MIDDLE)

    deck.core_properties.title = "Steel Line"
    deck.core_properties.author = ""
    # python-pptx starts from a template with unused layouts; only ours stays.
    for other in list(deck.slide_layouts):
        if other.name != layout.name:
            deck.slide_layouts.remove(other)
    deck.save(output)
    print(output, len(deck.slides), "slides")


if __name__ == "__main__":
    build(sys.argv[1], sys.argv[2])
