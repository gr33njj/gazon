#!/usr/bin/env python3
"""Рисует вывески, плакаты, ценники ячеек и плитку пола в Assets/Art/Signs.

Запуск: python3 Tools/art/make_signs.py   (нужен pillow). Рисует только то, чего нет: постеры и вывески команда
меняет на свои (Docs/Posters.md). Перерисовать старое: python3 Tools/art/make_signs.py poster_team dock
Стороны — степени двойки, чтобы Unity не пережимала текстуры при импорте.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Art/Signs"
FONTS = ROOT / "Assets/Resources/Fonts"
BLUE, PINK, WHITE, DARK = (0, 91, 255), (255, 59, 141), (255, 255, 255), (28, 32, 44)
ORANGE, PURPLE = (255, 160, 20), (140, 40, 190)


REDRAW = set(sys.argv[1:])


def save(im, path):
    if path.exists() and path.stem not in REDRAW:
        return
    im.save(path, optimize=True)
    print("нарисовано:", path.relative_to(ROOT))


def font(size, title=True):
    return ImageFont.truetype(str(FONTS / ("RussoOne-Regular.ttf" if title else "FiraSans-Bold.ttf")), size)


def text(d, xy, s, size, fill, max_w, title=True):
    """Текст по центру точки xy, ужимается под max_w."""
    while True:
        f = font(size, title)
        box = d.multiline_textbbox((0, 0), s, font=f, align="center", spacing=size * 0.25)
        if box[2] - box[0] <= max_w or size < 10:
            break
        size -= 2
    d.multiline_text(xy, s, font=f, fill=fill, anchor="mm", align="center", spacing=size * 0.25)


def save_sign(out, name, size, bg, s, fs, fg=WHITE, sub=None, border=None):
    w, h = size
    im = Image.new("RGB", size, bg)
    d = ImageDraw.Draw(im)
    if border:
        b = max(6, h // 40)
        d.rectangle((b, b, w - b, h - b), outline=border, width=b)
    text(d, (w / 2, h * (0.42 if sub else 0.5)), s, fs, fg, w * 0.88)
    if sub:
        text(d, (w / 2, h * 0.8), sub, int(fs * 0.36), fg, w * 0.88, title=False)
    save(im, out / f"{name}.png")


EN = {
    "ПРИЁМКА": "RECEIVING",
    "ВОЗВРАТЫ": "RETURNS",
    "СЛУЖЕБНЫЙ ВЫХОД": "STAFF EXIT",
    "ПРИМЕРОЧНАЯ": "FITTING ROOM",
    "ОКНО 1": "WINDOW 1",
    "ОКНО 2": "WINDOW 2",
    "доставим. может быть.": "we'll deliver. maybe.",
    "нам всё равно, кто вы. приходите работать": "we don't care who you are. come and work",
    "ТУАЛЕТ": "TOILET",
    "ОКНО 3": "WINDOW 3",
    "ПЕРЕРЫВ": "ON BREAK",
    "15 минут, с 2019 года": "15 minutes, since 2019",
    "СКЛАД": "STORAGE",
    "бывший холодильный зал": "former cold room",
    "ЗАЛ ОЖИДАНИЯ": "WAITING HALL",
    "бывший зал прощаний": "former farewell hall",
    "КОФЕ 80 РУБ": "COFFEE 80 RUB",
    "помним, любим, наливаем": "remembered, loved, refilled",
    "НЕ ТРОГАТЬ": "DO NOT TOUCH",
    "это бухгалтерия": "it's accounting",
    "ОКРАШЕНО": "WET PAINT",
    "16 КГ": "16 KG",
    "тяжёлое. как жизнь": "heavy. like life",
    "УЛЫБАЙСЯ!": "SMILE!",
    "это в брендбуке, п. 14.8": "brand book, clause 14.8",
    "ШТРАФОВ\nНЕТ?": "NO FINES\nYET?",
    "Штраф.": "That's a fine.",
    "ХРУПКОЕ": "FRAGILE",
    "бросать нежно": "throw gently",
    "МЫ — СЕМЬЯ": "WE'RE FAMILY",
    "поэтому без отпускных": "so no paid leave",
    "РОЗЫСК": "WANTED",
    "чехол Poco X7 Pro Max 48px": "Poco X7 Pro Max 48px case",
    "ПЕРЕХОД": "UNDERPASS",
    "на новый уровень закрыт": "level up is closed",
    "НА СЕБЯ": "PULL",
    "дверь раздвижная. терпите": "it's a sliding door. bear with us",
    "НЕ СТОЯТЬ ПОД ВОРОТАМИ": "DO NOT STAND UNDER THE GATE",
    "ворота дороже вас": "the gate costs more than you",
    "МЕСТО\nДЛЯ СЛЁЗ": "CRYING\nCORNER",
    "не более 2 минут": "2 minutes max",
    "ЗАЙМЫ ДО ЗАРПЛАТЫ": "LOANS TILL PAYDAY",
    "зарплата до займов": "payday till loans",
    "ЕЩЁ ОДИН ПВЗ": "ONE MORE PICKUP POINT",
    "их теперь больше, чем посылок": "there are more of us than parcels",
    "ЛОМБАРД «НАДЕЖДА»": "HOPE PAWNSHOP",
    "принимаем последней": "we take it last",
}


def draw_texts(out, racks, tr):
    """Всё, на чём есть текст: в OUT по-русски, в OUT/en по-английски (подхватывает SceneBuilder.Sign)."""
    out.mkdir(parents=True, exist_ok=True)

    def sign(name, *args, **kwargs):
        save_sign(out, name, *args, **kwargs)

    for i, letter in enumerate(racks):
        sign(f"rack_{i}", (256, 256), BLUE, letter, 200)
        for side, order in (("front", range(1, 9)), ("back", range(8, 0, -1))):  # с изнанки нумерация зеркальна
            strip = Image.new("RGB", (2048, 64), DARK)
            d = ImageDraw.Draw(strip)
            for c, number in enumerate(order):
                d.rounded_rectangle((c * 256 + 58, 3, c * 256 + 198, 61), 8, fill=WHITE)
                text(d, (c * 256 + 128, 32), f"{letter}{number}", 54, BLUE, 130)
            save(strip, out / f"cells_{i}_{side}.png")


    sign("dock", (512, 128), (30, 140, 70), tr("ПРИЁМКА"), 84)
    sign("returns", (512, 128), ORANGE, tr("ВОЗВРАТЫ"), 84, DARK)
    sign("exit", (512, 128), (0, 120, 60), tr("СЛУЖЕБНЫЙ ВЫХОД"), 60)
    sign("fitting", (512, 128), (142, 127, 201), tr("ПРИМЕРОЧНАЯ"), 70)
    sign("window_0", (256, 128), PINK, tr("ОКНО 1"), 60)
    sign("window_1", (256, 128), PINK, tr("ОКНО 2"), 60)
    sign("window_2", (256, 128), PINK, tr("ОКНО 3"), 60)
    sign("window_closed", (512, 256), (240, 235, 225), tr("ПЕРЕРЫВ"), 96, DARK, tr("15 минут, с 2019 года"), DARK)
    sign("storage", (512, 128), (70, 110, 150), tr("СКЛАД"), 70, WHITE, tr("бывший холодильный зал"))
    sign("hall", (512, 128), (92, 58, 48), tr("ЗАЛ ОЖИДАНИЯ"), 64, (240, 214, 150), tr("бывший зал прощаний"))
    sign("coffee", (512, 256), DARK, tr("КОФЕ 80 РУБ"), 72, (240, 214, 150), tr("помним, любим, наливаем"), (240, 214, 150))
    sign("fridge_note", (256, 256), (255, 240, 130), tr("НЕ ТРОГАТЬ"), 44, (190, 40, 30), tr("это бухгалтерия"))
    sign("wet_paint", (256, 128), (255, 214, 60), tr("ОКРАШЕНО"), 44, DARK)
    sign("tag", (128, 128), (236, 226, 200), "№ 7", 48, DARK, border=DARK)
    sign("van", (1024, 512), WHITE, "gazon", 220, BLUE, tr("доставим. может быть."))
    sign("billboard", (1024, 512), PURPLE, "VILBERIS", 170, WHITE, tr("нам всё равно, кто вы. приходите работать"))
    sign("underpass", (1024, 256), BLUE, tr("ПЕРЕХОД"), 110, WHITE, tr("на новый уровень закрыт"))
    sign("shop_loans", (1024, 256), (28, 120, 62), tr("ЗАЙМЫ ДО ЗАРПЛАТЫ"), 92, (255, 226, 90), tr("зарплата до займов"))
    sign("shop_pvz", (1024, 256), (200, 60, 40), tr("ЕЩЁ ОДИН ПВЗ"), 104, WHITE, tr("их теперь больше, чем посылок"))
    sign("shop_pawn", (1024, 256), (50, 46, 60), tr("ЛОМБАРД «НАДЕЖДА»"), 92, (240, 214, 150), tr("принимаем последней"))
    sign("door_pull", (512, 256), WHITE, tr("НА СЕБЯ"), 96, BLUE, tr("дверь раздвижная. терпите"), BLUE)
    sign("gate", (1024, 256), (255, 214, 60), tr("НЕ СТОЯТЬ ПОД ВОРОТАМИ"), 84, DARK, tr("ворота дороже вас"), DARK)
    sign("toilet", (512, 128), (40, 110, 150), tr("ТУАЛЕТ"), 84)
    sign("heavy", (256, 256), DARK, tr("16 КГ"), 84, (255, 214, 60), tr("тяжёлое. как жизнь"), (255, 214, 60))
    sign("poster_smile", (512, 512), (255, 214, 60), tr("УЛЫБАЙСЯ!"), 90, DARK, tr("это в брендбуке, п. 14.8"), DARK)
    sign("poster_fine", (512, 512), WHITE, tr("ШТРАФОВ\nНЕТ?"), 100, (215, 40, 40), tr("Штраф."), (215, 40, 40))
    sign("fragile", (512, 512), (240, 235, 225), tr("ХРУПКОЕ"), 96, (190, 60, 30), tr("бросать нежно"), (190, 60, 30))
    sign("poster_fragile", (512, 512), (240, 235, 225), tr("ХРУПКОЕ"), 96, (190, 60, 30), tr("бросать нежно"), (190, 60, 30))
    sign("poster_team", (512, 512), BLUE, tr("МЫ — СЕМЬЯ"), 80, WHITE, tr("поэтому без отпускных"), WHITE)
    sign("poster_wanted", (512, 512), (232, 214, 170), tr("РОЗЫСК"), 110, DARK, tr("чехол Poco X7 Pro Max 48px"), DARK)
    sign("poster_tears", (512, 512), (200, 225, 245), tr("МЕСТО\nДЛЯ СЛЁЗ"), 96, (40, 80, 140), tr("не более 2 минут"), (40, 80, 140))


def main():
    draw_texts(OUT, "АБВГДЕ", lambda s: s)
    draw_texts(OUT / "en", "ABCDEF", lambda s: EN[s])
    save_sign(OUT, "vilberis", (1024, 128), PURPLE, "VILBERIS", 108)
    save_sign(OUT, "logo", (1024, 256), BLUE, "gazon", 200)
    save_sign(OUT, "toilet_poster", (1024, 1024), (232, 120, 60), "МЕСТО\nДЛЯ ПОСТЕРА", 130, WHITE, "замени toilet_poster.png", WHITE)

    tile = Image.new("RGB", (256, 256), (226, 220, 206))
    d = ImageDraw.Draw(tile)
    d.rectangle((0, 0, 127, 127), fill=(206, 199, 184))
    d.rectangle((128, 128, 255, 255), fill=(206, 199, 184))
    for p in (0, 128):
        d.line((p, 0, p, 255), fill=(188, 181, 166), width=2)
        d.line((0, p, 255, p), fill=(188, 181, 166), width=2)
    save(tile, OUT / "floor.png")

    stripes = Image.new("RGB", (128, 128), (250, 205, 20))
    d = ImageDraw.Draw(stripes)
    for k in range(-128, 256, 64):
        d.polygon([(k, 128), (k + 32, 128), (k + 160, 0), (k + 128, 0)], fill=DARK)
    save(stripes, OUT / "hazard.png")


if __name__ == "__main__":
    main()
