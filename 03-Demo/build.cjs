
// Run with Node.js. No dependencies are needed to bundle this demo.
const fs = require('node:fs');
const path = require('node:path');
const root = path.join(__dirname, 'web');
const read = file => fs.readFileSync(path.join(root, file),'utf8');
const data = (file,type) => 'data:'+type+';base64,'+fs.readFileSync(path.join(root,'assets',file)).toString('base64');
const images = {};
for (const file of fs.readdirSync(path.join(root,'assets'))) {
  if (file.endsWith('.webp')) images[file.slice(0,-5)] = data(file,'image/webp');
}
const style = read('style.css').replace('assets/nunito.woff', data('nunito.woff','font/woff'))
  .replace(/assets\/(\w+)\.webp/g,(_,key)=>images[key]);
const code = `window.MINO_ASSETS = ${JSON.stringify(images)};\n`+read('sound.js')+'\n'+read('game.js');
const out = read('index.html')
  .replace('assets/mino.webp',images.mino).replace('assets/wordmark.webp',images.wordmark)
  .replace('<link rel="stylesheet" href="style.css">',()=>`<style>/* ${read('assets/Nunito-OFL.txt')} */\n${style}</style>`)
  .replace('<script src="sound.js"></script>','')
  .replace('<script src="game.js"></script>',()=>`<script>${code}</script>`);
fs.writeFileSync(path.join(__dirname,'../OYNA.html'),out);

