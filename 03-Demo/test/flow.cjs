const { chromium } = require('playwright');
const { pathToFileURL } = require('node:url');
const path = require('node:path');
const assert = require('node:assert/strict');
const url = pathToFileURL(path.join(__dirname, process.env.SOURCE ? '../web/index.html' : '../../OYNA.html')).href;
const cases = [
  ['desktop', 1440, 810, false, 'red', 0],
  ['drag', 1100, 800, false, 'green', 1],
  ['portrait', 390, 844, true, 'green', 2],
  ['landscape', 667, 375, true, 'red', 1],
];
async function run(browser, name, width, height, touch, roof, lot) {
  const page = await browser.newPage({ viewport: { width, height }, isMobile: touch, hasTouch: touch });
  page.setDefaultTimeout(14000);
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  const find = sel => page.locator(sel);
  const see = sel => find(sel).waitFor({ state: 'visible' });
  const stage = s => see('#game[data-stage="' + s + '"]');
  const press = sel => touch ? find(sel).tap() : find(sel).click();
  const shot = async label => {
    await page.waitForTimeout(320);
    await page.screenshot({ path: path.join(process.env.TEST_OUT || __dirname, name + '-' + label + '.png') });
  };
  async function center(sel) {
    await see(sel);
    const box = await find(sel).boundingBox();
    return [box.x + box.width / 2, box.y + box.height / 2];
  }
  async function pair(a, b) {
    if (name === 'drag') {
      await page.mouse.move(...await center(a));
      await page.mouse.down();
      await page.mouse.move(...await center(b), { steps: 15 });
      await page.mouse.up();
    } else {
      await press(a);
      await press(b);
    }
    await find(a).waitFor({ state: 'hidden' });
  }
  try {
    await page.goto(url);
    await stage('merge');
    await shot('start');
    const sound = () => find('#sound').evaluate(el => el.outerHTML);
    const initial = await sound();
    await press('#sound');
    assert.notEqual(await sound(), initial, 'Sound toggle should update its icon or attributes');
    await press('#sound');
    assert.equal(await sound(), initial);
    await press('#album');
    await see('#dialog');
    await press('#dialog .close');
    await pair('#p0', '#p1');
    await press('#p1');
    await press('#p2');
    await page.waitForTimeout(400);
    await stage('merge');
    for (const id of ['#p1', '#p2', '#p3']) await see(id);
    await page.reload();
    await stage('merge');
    assert.equal(await find('#p0').isVisible(), false, 'First merge should survive reload');
    await pair('#p2', '#p3');
    await pair('#p1', '#p3');
    await stage('raft');
    await see('#raft');
    await press('#mino');
    await stage('roof');
    await see('#red');
    await see('#green');
    if (name === 'desktop') await shot('roof');
    await press('#' + roof);
    await stage('site');
    for (const id of ['#lot0', '#lot1', '#lot2']) await see(id);
    if (touch) await shot('site');
    await press('#lot' + lot);
    await stage('home');
    await see('#next');
    if (name === 'desktop') await shot('home');
    await press('#next');
    await stage('fetch');
    await shot('river');
    const twig = await center('#twig'); // Floating target may never settle for a locator click.
    if (touch) await page.touchscreen.tap(...twig);
    else await page.mouse.click(...twig);
    await stage('repair');
    await see('#twig');
    await press('#broken');
    await stage('done');
    await see('#memories');
    await shot('win');
    await press('#memories');
    await see('#dialog');
    if (name === 'portrait') await shot('album');
    await press('#dialog .close');
    await page.reload();
    await stage('done');
    await press('#settings');
    await press('#reset');
    await see('#confirm');
    await stage('done');
    await press('#confirm');
    await stage('merge');
    for (let i = 0; i < 4; i++) await see('#p' + i);
    assert.deepEqual(errors, []);
    console.log(name, 'PASS');
  } catch (err) {
    console.error(name, errors, err);
    await shot('failed').catch(() => {});
    process.exitCode = 1;
  } finally { await page.close(); }
}
(async () => {
  const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH, args: ['--no-sandbox'] });
  try { await Promise.all(cases.map(args => run(browser, ...args))); }
  finally { await browser.close(); }
})();
