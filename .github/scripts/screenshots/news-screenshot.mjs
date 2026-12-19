// Ein Screenshot für news-screenshots.sh: Seite in Handybreite, Bereich des Selektors oder die sichtbare Seite.
// Optional zuerst ein Klick (CLICK) und das Warten auf ein Element (READY), etwa für die 3D-Ansicht.
import { chromium } from 'playwright';

const { URL: url, SELECTOR: selector, CLICK: click, READY: ready, FILE: file } = process.env;

// Ein Bot bekommt kein Höhenraster. Dieser Name zählt in der Analyse als Bot, bekommt die 3D-Ansicht aber (BotDetector.Screenshots).
const userAgent = 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1 tauchplaetze-screenshots';

// WebGL ohne Grafikkarte (3D-Ansicht): Chromium braucht dafür SwiftShader ausdrücklich.
const browser = await chromium.launch({ args: ['--enable-unsafe-swiftshader', '--use-angle=swiftshader'] });
try {
  const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, colorScheme: 'dark', locale: 'de-CH', userAgent });
  await page.goto(url, { waitUntil: 'load', timeout: 60_000 });
  if (click) {
    await page.locator(click).first().click({ timeout: 30_000 });
  }

  if (ready) {
    await page.locator(ready).first().waitFor({ state: 'attached', timeout: 60_000 });
    await page.waitForTimeout(3_000);
  }

  const target = selector ? page.locator(selector).first() : page;
  await target.screenshot({ path: file, timeout: 30_000 });
} finally {
  await browser.close();
}
