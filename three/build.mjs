import {build} from 'esbuild';
import {readFileSync,writeFileSync,mkdirSync,existsSync,copyFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {dirname,join} from 'node:path';
process.chdir(dirname(fileURLToPath(import.meta.url)));
const dev=process.argv.includes('--dev');
const out='../Builds/Three';
mkdirSync(out,{recursive:true});
if(!existsSync('.cache/pack.json'))throw new Error('Missing court assets. Follow the Unity export steps in three/README.md.');
const bundle=await build({absWorkingDir:process.cwd(),entryPoints:['src/main.js'],bundle:true,write:false,minify:!dev,format:'iife',target:'es2022',legalComments:'inline'});
const read=file=>readFileSync(file,'utf8');
const fonts='../Assets/Resources/Fonts/';
const embed=name=>'data:font/ttf;base64,'+readFileSync(fonts+name+'.ttf').toString('base64');
const styles=read('src/style.css').replace('SANS_URL',embed('FiraSans-Medium')).replace('SERIF_URL',embed('LiberationSerif-Regular'));
const script=bundle.outputFiles[0].text.replaceAll('</script','<\\/script');
let page=read('src/index.html').replace('/*CSS*/',()=>styles);
if(dev){
  writeFileSync(join(out,'app.js'),script);
  copyFileSync('.cache/pack.json',join(out,'pack.json'));
  page=page.replace('<!--SCRIPTS-->','<script src="app.js"></script>');
}else{
  const licenses=['node_modules/three/LICENSE',fonts+'Liberation-LICENSE.txt',fonts+'Fira-LICENSE.txt'].map(read).join('\n');
  page=page.replace('<!--SCRIPTS-->',()=>'<script type="application/json" id="pack">'+read('.cache/pack.json')+'</script>\n<script>'+script+'</script>\n<!--'+licenses.replaceAll('--','–')+'-->');
}
const target=join(out,dev?'dev.html':'index.html');
writeFileSync(target,page);
console.log('Built',target,Math.round(Buffer.byteLength(page)/104857.6)/10,'MiB');
