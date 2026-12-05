// Renders every SVG in this folder to a 256x256 transparent PNG in Assets/HoverRacer/Resources/ItemIcons.
// Usage (needs Node + Playwright): node Tools/Icons/ItemIcons/render.js
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
(async () => {
  const src = __dirname, out = path.join(__dirname, '../../../Assets/HoverRacer/Resources/ItemIcons');
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 256, height: 256 } });
  for (const f of fs.readdirSync(src).filter(f => f.endsWith('.svg'))) {
    const svg = fs.readFileSync(path.join(src, f), 'utf8');
    await page.setContent(`<html><body style="margin:0;background:transparent">${svg}</body></html>`);
    await page.locator('svg').screenshot({ path: path.join(out, f.replace('.svg', '.png')), omitBackground: true });
    console.log('rendered', f);
  }
  await browser.close();
})();
