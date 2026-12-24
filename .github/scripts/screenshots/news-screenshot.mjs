// Ein Screenshot für news-screenshots.sh: Seite in Handybreite, Bereich des Selektors oder die sichtbare Seite.
// Optional zuerst ein Klick (CLICK) und das Warten auf ein Element (READY), etwa für die 3D-Ansicht.
// Die Bedienung der 3D-Ansicht fehlt im Bild, die Quellenangabe rückt in den Ausschnitt. WIDTH: Breite der Seite, sonst Handybreite.
// CENTER: nur die Mitte des Bereichs im Seitenverhältnis des Posts (3:2). Sonst zeigt der Post den oberen Rand.
import { chromium } from 'playwright';

const { URL: url, SELECTOR: selector, CLICK: click, READY: ready, CENTER: center, WIDTH: width, FILE: file } = process.env;

// Ein Bot bekommt kein Höhenraster. Dieser Name zählt in der Analyse als Bot, bekommt die 3D-Ansicht aber (BotDetector.Screenshots).
const userAgent = 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1 tauchplaetze-screenshots';

// WebGL ohne Grafikkarte (3D-Ansicht): Chromium braucht dafür SwiftShader ausdrücklich.
const style = '.site-3d-controls, .site-3d-hint, .lake-compass { visibility: hidden !important; }';

const browser = await chromium.launch({ args: ['--enable-unsafe-swiftshader', '--use-angle=swiftshader'] });
try {
  const page = await browser.newPage({ viewport: { width: Number(width) || 390, height: 844 }, deviceScaleFactor: 2, colorScheme: 'dark', locale: 'de-CH', userAgent });
  await page.goto(url, { waitUntil: 'load', timeout: 60_000 });
  if (click) {
    await page.locator(click).first().click({ timeout: 30_000 });
  }

  if (ready) {
    await page.locator(ready).first().waitFor({ state: 'attached', timeout: 60_000 });
    await page.waitForTimeout(3_000);
  }

  if (center && selector) {
    const area = page.locator(selector).first();
    await area.scrollIntoViewIfNeeded();
    const box = await area.evaluate((element) => {
      const { left, top, width, height } = element.getBoundingClientRect();
      return { x: left + window.scrollX, y: top + window.scrollY, width, height };
    });
    const height = Math.min(box.height, (box.width * 2) / 3);
    const cut = (box.height - height) / 2;
    const source = `${style} .site-3d-legend { bottom: ${cut + 14}px !important; }`;
    await page.screenshot({ path: file, fullPage: true, clip: { x: box.x, y: box.y + cut, width: box.width, height }, style: source, timeout: 30_000 });
  } else {
    const target = selector ? page.locator(selector).first() : page;
    await target.screenshot({ path: file, style, timeout: 30_000 });
  }
} finally {
  await browser.close();
}
