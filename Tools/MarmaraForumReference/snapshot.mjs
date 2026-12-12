// Read-only public research snapshot. No login, tracking or private account data.
import fs from 'node:fs';
import path from 'node:path';
const out=process.argv[2]; if(!out)throw Error('Supply scratch directory');
fs.mkdirSync(out,{recursive:true});
async function read(url){const r=await fetch(url);if(!r.ok)throw Error(r.status+' '+url);return r.text();}
const map=await read('https://map-gateway.mallframe.com/tr/malls/s9P1DC7Fa/v2/map');
const line=map.split('\n').find(l=>l.trim().startsWith('const data = '));
if(!line)throw Error('Official map schema changed');
const full=JSON.parse(line.trim().slice('const data = '.length).replace(/;$/,''));
// Keep only fields used by compiler. Exclude employee emails/phones/descriptions.
const data={mall:{name:full.mall.name,address:full.mall.address},
 stores:full.stores.map(s=>({name:s.name,locations:s.locations,floor_numbers:s.floor_numbers})),
 levels:full.levels.map(l=>({no:l.no,name:l.name,map:l.map,locations:l.locations.map(p=>({id:p.id,type:p.type,title:p.title}))}))};
fs.writeFileSync(path.join(out,'data.json'),JSON.stringify(data));
for(const kind of ['alisveris','yeme-icme']){
 let all=await read('https://www.marmaraforum.com.tr/'+kind+'/');
 for(let page=2;page<=30;page++){
  const html=await read('https://www.marmaraforum.com.tr/Alisveris/_Magazalar?page='+page+'&MagazaAdi=&KatId=undefined&KatNo=undefined&HangiSayfa='+kind);
  all+='\n'+html;if(html.includes('ToplamKayitSon')||html.trim().length<50)break;
  if(page===30)throw Error('Pagination did not terminate');
 }
 fs.writeFileSync(path.join(out,kind+'-all.html'),all);
}
console.log('Public snapshot saved to',out);
