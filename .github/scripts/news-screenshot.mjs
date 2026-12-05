// Ein Screenshot für news-screenshots.sh: Seite in Handybreite, ganzer Bereich des Selektors oder die sichtbare Seite.
import { createRequire } from 'node:module';

const require = createRequire(`${process.env.NODE_PATH}/`);
const { chromium } = require('playwright');
const { URL: url, SELECTOR: selector, FILE: file } = process.env;

const browser = await chromium.launch();
try {
  const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, colorScheme: 'dark', locale: 'de-CH' });
  await page.goto(url, { waitUntil: 'networkidle', timeout: 90_000 });
  await page.waitForTimeout(2_000);
  if (selector) {
    await page.locator(selector).first().screenshot({ path: file, timeout: 30_000 });
  } else {
    await page.screenshot({ path: file });
  }
} finally {
  await browser.close();
}
