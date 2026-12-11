// Public official-map snapshot -> factual plan data. No guessed store rectangles.
// Usage: node Tools/MarmaraForumReference/compile.mjs <snapshot-directory> <outputs-directory>
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require = createRequire(import.meta.url);
const { default: earcut, deviation } = require('./vendor/earcut.cjs');
const input = process.argv[2], output = process.argv[3];
if (!input || !output) throw Error('Supply snapshot and outputs directories.');
const source = JSON.parse(fs.readFileSync(path.join(input, fs.existsSync(path.join(input,'data.json'))?'data.json':'snapshot.json'), 'utf8'));
for(const level of source.levels)if(!level.map.svg)level.map.svg=fs.readFileSync(path.join(input,`floor-${level.no}.svg`),'utf8');
const sourceUrl = 'https://www.marmaraforum.com.tr/harita/';
const mapUrl = 'https://map-gateway.mallframe.com/tr/malls/s9P1DC7Fa/v2/map';
const decode = s => s.replace(/&#x([0-9a-f]+);/gi, (_,n)=>String.fromCodePoint(parseInt(n,16))).replace(/&#(\d+);/g,(_,n)=>String.fromCodePoint(+n)).replace(/&amp;/g,'&').replace(/&quot;/g,'"').replace(/&nbsp;/g,' ');
const clean = s => decode(s.replace(/<[^>]*>/g,'')).trim();
const basic = s => s.toLowerCase().normalize('NFD').replace(/\p{M}/gu,'').replaceAll('ı','i').replace(/[^\p{L}\p{N}]/gu,'');
// Explicit spelling/name variants only. Do not fuzzy-match different tenants.
const aliases = Object.fromEntries([
  ['1401 Coffee','1401 Cafe'],['Ametist','Ametist İstanbul'],['Ariş Pırlanta','Ariş'],
  ['Armağan','Armağan Oyuncak'],['Bjk Kartal Yuvası','BEŞİKTAŞ JK'],['Carrefour','Carrefoursa'],
  ['D&P Perfumum','D&P'],['Gloria Jeans',"Glorıa Jean's"],['Gurme Burger','Gurme Burger Kasap'],
  ['Kelebek Mobilya','Kelebek'],['Lizay','Lizay Pırlanta'],['Mavi','Mavi Jeans'],
  ['Moc Cafe','Moc Coffee Roastery'],['Opticity','Opticity Optik'],['Paşabahçe','Paşabahçe Mağazaları'],
  ['Tobacco Shop','Tobacco'],['US Polo','U.S. Polo Assn.'],['Zen Pırlanta','Zen Diamond']
].map(([a,b])=>[basic(a),basic(b)]));
const norm = s => aliases[basic(s)]||basic(s);
const directory = fs.existsSync(path.join(input,'directory.json'))?JSON.parse(fs.readFileSync(path.join(input,'directory.json'),'utf8')):[];
if(!directory.length)for (const kind of ['alisveris','yeme-icme']) {
  const html = fs.readFileSync(path.join(input,kind+'-all.html'),'utf8');
  for (const m of html.matchAll(/<li\b[^>]*>([\s\S]*?)<\/li>/g)) {
    const name = m[1].match(/<p class="name">([\s\S]*?)<\/p>/)?.[1];
    const floor = m[1].match(/<p class="floor">([\s\S]*?)<\/p>/)?.[1];
    const url = m[1].match(/<p class="link"><a href="([^"]+)"/)?.[1];
    if (name && url) directory.push({name:clean(name),floor:clean(floor||''),kind,url:'https://www.marmaraforum.com.tr'+url});
  }
}
const canonical = new Map(directory.map(d=>[norm(d.name),d]));
// SVG commands used by this snapshot: M L H V C S Z (absolute/relative).
// Curves are sampled to <= 10 SVG units per segment. Keep independent closed contours.
function contours(d) {
  const tok=d.match(/[MmLlHhVvCcSsZz]|[-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?/g)||[];
  let i=0,cmd='',p=[0,0],start=[0,0],lastControl=null,previous='',ring=[],rings=[];
  const number=()=>{const n=+tok[i++];if(!Number.isFinite(n))throw Error('Invalid SVG number');return n;};
  const put=q=>{if(!ring.length||Math.hypot(q[0]-p[0],q[1]-p[1])>0.001)ring.push(q);p=q;};
  const finish=()=>{if(ring.length>2){if(Math.hypot(...ring[0].map((n,k)=>n-ring.at(-1)[k]))<0.001)ring.pop();rings.push(ring);}ring=[];};
  while(i<tok.length){
    if(/^[a-z]$/i.test(tok[i]))cmd=tok[i++];
    const rel=cmd===cmd.toLowerCase(),c=cmd.toUpperCase(),base=[...p];
    const point=()=>{const q=[number(),number()];return rel?q.map((n,k)=>n+base[k]):q;};
    if(c==='Z'){put(start);finish();p=[...start];lastControl=null;previous=c;cmd='';continue;}
    if(c==='M'){finish();p=point();start=[...p];ring.push([...p]);cmd=rel?'l':'L';}
    else if(c==='L')put(point());
    else if(c==='H')put([number()+(rel?base[0]:0),base[1]]);
    else if(c==='V')put([base[0],number()+(rel?base[1]:0)]);
    else if(c==='C'||c==='S'){
      const a=c==='C'?point():lastControl&&['C','S'].includes(previous)?p.map((n,k)=>2*n-lastControl[k]):[...p];
      const b=point(),end=point();
      const n=Math.max(2,Math.ceil((Math.hypot(a[0]-base[0],a[1]-base[1])+Math.hypot(b[0]-a[0],b[1]-a[1])+Math.hypot(end[0]-b[0],end[1]-b[1]))/10));
      for(let k=1;k<=n;k++){const t=k/n,u=1-t;put(base.map((v,j)=>u*u*u*v+3*u*u*t*a[j]+3*u*t*t*b[j]+t*t*t*end[j]));}
      lastControl=b;
    }else throw Error('Unsupported SVG command '+cmd);
    if(!['C','S'].includes(c))lastControl=null;
    previous=c;
  }
  if(ring.length)finish();
  return rings.map(r=>r.map(p=>p.map(n=>Math.round(n*100)/100)));
}
const area=r=>Math.abs(r.reduce((s,p,i)=>{const q=r[(i+1)%r.length];return s+p[0]*q[1]-q[0]*p[1];},0)/2);
const contains=(r,p)=>{let hit=false;for(let i=0,j=r.length-1;i<r.length;j=i++){const a=r[i],b=r[j];if((a[1]>p[1])!==(b[1]>p[1])&&p[0]<(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0])hit=!hit;}return hit;};
let worstDeviation=0;
function shape(rings) {
  const rs=rings.map(r=>({r,area:area(r)})).filter(r=>r.area>0.001).sort((a,b)=>b.area-a.area);
  for(let i=0;i<rs.length;i++){
    rs[i].parent=-1;
    for(let j=i-1;j>=0;j--)if(contains(rs[j].r,rs[i].r[0])){rs[i].parent=j;break;}
    rs[i].depth=rs[i].parent<0?0:rs[rs[i].parent].depth+1;
  }
  const vertices=[],triangles=[];
  for(let i=0;i<rs.length;i++)if(rs[i].depth%2===0){
    const group=[rs[i].r,...rs.filter(r=>r.parent===i&&r.depth%2===1).map(r=>r.r)], holes=[];let flat=[];
    for(let j=0;j<group.length;j++){if(j)holes.push(flat.length/2);flat.push(...group[j].flat());}
    const t=earcut(flat,holes),dev=deviation(flat,holes,2,t);worstDeviation=Math.max(worstDeviation,dev);
    if(dev>0.0001)throw Error('Triangulation area error '+dev);
    const offset=vertices.length/2;vertices.push(...flat);triangles.push(...t.map(n=>n+offset));
  }
  if(!vertices.length||!triangles.length)throw Error('Empty shape');
  return {vertices,triangles,rings:rings.map(r=>({points:r.flat()}))};
}
const missingGeometry=[],floors=[];
for(const level of source.levels){
  const svg=level.map.svg, floorD=svg.match(/<g id="floorbackup">[\s\S]*?<path\b[^>]*\bd="([^"]+)"/)?.[1];
  if(!floorD)throw Error('No floor '+level.no);
  const storesGroup=svg.match(/<g id="stores">([\s\S]*?)<\/g>/)?.[1]||'';
  const paths=[...storesGroup.matchAll(/<path\b([^>]+)\/?\s*>/g)].map(m=>({id:m[1].match(/\bid="([^"]+)"/)?.[1],d:m[1].match(/\bd="([^"]+)"/)?.[1]})).filter(x=>x.id&&x.d);
  const units=[];
  for(const unit of paths){
    const loc=level.locations.find(l=>l.id===unit.id),match=loc&&canonical.get(norm(loc.title));
    units.push({id:unit.id,name:loc?.title||'',directoryName:match?.name||'',directoryFloor:match?.floor||'',status:!loc?'unassigned':match?'directory-and-map':'map-only',...shape(contours(unit.d))});
  }
  for(const loc of level.locations.filter(l=>l.type==='store'))if(!paths.some(p=>p.id===loc.id))missingGeometry.push({floor:level.no,id:loc.id,name:loc.title});
  const floorContours=contours(floorD),mainOuter=[...floorContours].sort((a,b)=>area(b)-area(a))[0];
  const xs=mainOuter.map(p=>p[0]),ys=mainOuter.map(p=>p[1]);
  const minX=Math.min(...xs),maxX=Math.max(...xs),minY=Math.min(...ys),maxY=Math.max(...ys);
  const mainContours=floorContours.filter(r=>r===mainOuter||contains(mainOuter,r[0]));
  const landmarks=[...svg.matchAll(/<path\b([^>]+)\/?\s*>/g)].map(m=>({id:m[1].match(/\bid="((?:escalator|elevator)[^"]*)"/)?.[1],d:m[1].match(/\bd="([^"]+)"/)?.[1]})).filter(p=>p.id&&p.d).map(p=>{const pts=contours(p.d).flat();return {id:p.id,x:pts.reduce((s,q)=>s+q[0],0)/pts.length,y:pts.reduce((s,q)=>s+q[1],0)/pts.length};});
  // Bounds registration removes graphic offsets and the horizontal stretch in upper-floor diagrams.
  // Metres are an approximate envelope calibration to OSM way 1273541163, not a measured survey.
  floors.push({number:level.no,name:level.name,sourceWidth:level.map.width,sourceHeight:level.map.height,
    minX,minY,maxX,maxY,scaleX:234.83/(maxX-minX),scaleY:158.47/(maxY-minY),
    registration:level.no<0?'partial basement: not registered to main building':'main exterior envelope registration; internal shaft check required',
    plate:shape(floorContours),mainPlate:shape(mainContours),landmarks,units,services:level.locations.filter(l=>l.type==='service').map(l=>({id:l.id,name:l.title}))});
}
const mapStores=source.stores.map(s=>({name:s.name,locations:s.locations.map(l=>l.s),floors:s.floor_numbers.map(f=>+f.s),directoryMatch:canonical.has(norm(s.name))}));
const conflicts=directory.map(d=>{const maps=mapStores.filter(s=>norm(s.name)===norm(d.name));return {...d,mapLocations:maps.flatMap(s=>s.locations),mapFloors:[...new Set(maps.flatMap(s=>s.floors))]};});
const result={sourceUrl,mapUrl,accessed:'2026-12-11',identity:{name:source.mall.name,address:source.mall.address.tr},coordinateNote:'SVG diagram units; not metres. Floor diagrams have different offsets/scales. Do not stack raw coordinates or infer facade dimensions.',envelope:{width:234.83,depth:158.47,source:'https://www.openstreetmap.org/way/1273541163',note:'Approximate north-south/east-west bounding dimensions, not surveyed wall lengths. Main plate registered by exterior envelope. Basement and separate block not calibrated.'},directory:conflicts,mapStores,floors,missingGeometry};
fs.mkdirSync(output,{recursive:true});
fs.writeFileSync('Assets/Resources/MarmaraForumReference/official-plan.json',JSON.stringify(result));
fs.writeFileSync('Docs/Research/MarmaraForum/ResmiPlan/veri.json',JSON.stringify(result,null,2));
fs.writeFileSync(path.join(output,'Marmara-Forum-Dogrulanmis-Plan-Verisi.json'),JSON.stringify(result,null,2));
const csv=['Mağaza;Kat (resmî dizin);Harita birimleri;Harita katları;Kaynak',...conflicts.map(d=>[d.name,d.floor,d.mapLocations.join(', '),d.mapFloors.join(', '),d.url].map(s=>'"'+String(s).replaceAll('"','""')+'"').join(';'))].join('\r\n');
fs.writeFileSync(path.join(output,'Marmara-Forum-Magaza-Envanteri.csv'),'\ufeff'+csv);
fs.writeFileSync('Docs/Research/MarmaraForum/ResmiPlan/magazalar.csv','\ufeff'+csv);
const audit={directoryCount:directory.length,shopping:directory.filter(d=>d.kind==='alisveris').length,dining:directory.filter(d=>d.kind==='yeme-icme').length,mapStoreCount:mapStores.length,mappedStoreCount:mapStores.filter(s=>s.locations.length).length,mapOnly:mapStores.filter(s=>!s.directoryMatch),directoryOnly:conflicts.filter(d=>!d.mapLocations.length),missingGeometry,worstDeviation,floors:floors.map(f=>({floor:f.number,units:f.units.length,assigned:f.units.filter(u=>u.name).length,triangleCount:f.plate.triangles.length/3}))};
fs.writeFileSync('Docs/Research/MarmaraForum/ResmiPlan/denetim.json',JSON.stringify(audit,null,2));
console.log(JSON.stringify({...audit,mapOnly:audit.mapOnly.map(s=>s.name),directoryOnly:audit.directoryOnly.map(s=>s.name)},null,2));
