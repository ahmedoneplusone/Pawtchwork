"""Render SVG strings to PNG with Chromium (2x, then Lanczos down to the target size)."""
import asyncio, io, sys
from PIL import Image
from playwright.async_api import async_playwright


async def _render(jobs, scale=2):
    async with async_playwright() as p:
        b = await p.chromium.launch()
        pg = await b.new_page(viewport={"width": 1024, "height": 1024}, device_scale_factor=scale)
        for svg, out, size in jobs:
            html = ("<html><head><style>html,body{margin:0;padding:0;background:transparent}svg{display:block}</style></head>"
                    f"<body>{svg}</body></html>")
            await pg.set_content(html)
            await pg.wait_for_timeout(50)
            png = await pg.screenshot(omit_background=True, clip={"x": 0, "y": 0, "width": 1024, "height": 1024})
            im = Image.open(io.BytesIO(png)).convert("RGBA")
            if size != im.width:
                im = im.resize((size, size), Image.LANCZOS)
            im.save(out)
        await b.close()


def render(jobs, scale=2):
    """jobs: list of (svg_string_with_viewBox_0_0_1024_1024, out_path, size)."""
    asyncio.run(_render(jobs, scale))


def doc(defs, body):
    return ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024" width="1024" height="1024">'
            f'<defs>{defs}</defs>{body}</svg>')
