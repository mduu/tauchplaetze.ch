// Ein Screenshot für news-screenshots.sh: Seite in Handybreite, Bereich des Selektors oder die sichtbare Seite.
import { chromium } from 'playwright';

const { URL: url, SELECTOR: selector, FILE: file } = process.env;

const browser = await chromium.launch();
try {
  const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, colorScheme: 'dark', locale: 'de-CH' });
  await page.goto(url, { waitUntil: 'load', timeout: 60_000 });
  const target = selector ? page.locator(selector).first() : page;
  await target.screenshot({ path: file, timeout: 30_000 });
} finally {
  await browser.close();
}
