// Render exact SVG charts as PNG for slides. Uses the bundled sharp installation.
const fs = require('fs');
const path = require('path');
const sharp = require(process.env.HMM_SHARP_MODULE || '../.work/primary-runtime/node/node_modules/sharp');
(async () => {
  const folder = path.resolve(process.argv[2]);
  for (const name of fs.readdirSync(folder).filter(n => n.endsWith('.svg'))) {
    await sharp(path.join(folder,name)).png().toFile(path.join(folder,name.replace(/\.svg$/,'.png')));
    process.stdout.write(name + '\n');
  }
})().catch(e => { process.stderr.write(e.stack); process.exitCode=1; });
