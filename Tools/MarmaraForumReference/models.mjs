// Source-derived floor blockouts, importable in Unity/Blender. No invented unit rectangles.
import fs from 'node:fs';
import path from 'node:path';
const data=JSON.parse(fs.readFileSync('Docs/Research/MarmaraForum/ResmiPlan/veri.json','utf8'));
const out=process.argv[2];if(!out)throw Error('Supply outputs directory');
const modelPath='Assets/Models/MarmaraForumReference';fs.mkdirSync(modelPath,{recursive:true});
const materials='newmtl plate\nKd 0.88 0.88 0.85\n\nnewmtl matched\nKd 0.34 0.63 0.50\n\nnewmtl uncertain\nKd 0.86 0.58 0.28\n\nnewmtl unassigned\nKd 0.60 0.65 0.69\n';
fs.writeFileSync(path.join(modelPath,'source-plan.mtl'),materials);
fs.mkdirSync(path.join(out,'Marmara-Forum-Plan-Modelleri'),{recursive:true});
fs.writeFileSync(path.join(out,'Marmara-Forum-Plan-Modelleri/source-plan.mtl'),materials);
let count=0;
for(const floor of data.floors.filter(f=>f.number>=0)){
 let lines=['# Marmara Forum official wayfinding plan / floor '+floor.number,
  '# Diagram blockout only. Display slab=0.3m, unit markers=1.2m: these heights are NOT surveyed.',
  '# Approximate OSM envelope calibration, independent floor registration. Do not stack without shaft review.',
  '# Source: '+data.sourceUrl,'# OSM data (c) OpenStreetMap contributors / ODbL 1.0','mtllib source-plan.mtl'];
 let n=0;
 function vertex(x,y,h){lines.push(`v ${((x-floor.minX)*floor.scaleX-data.envelope.width/2).toFixed(5)} ${h.toFixed(3)} ${((floor.minY-y)*floor.scaleY+data.envelope.depth/2).toFixed(5)}`);return ++n;}
 function shape(s,name,material,top,bottom){
  lines.push('o '+name,'g '+name,'usemtl '+material);
  const offset=n;
  for(let i=0;i<s.vertices.length;i+=2)vertex(s.vertices[i],s.vertices[i+1],top);
  for(let i=0;i<s.triangles.length;i+=3){const [a,b,c]=s.triangles.slice(i,i+3);const v=s.vertices;const cross=(v[b*2]-v[a*2])*(v[c*2+1]-v[a*2+1])-(v[b*2+1]-v[a*2+1])*(v[c*2]-v[a*2]);lines.push(`f ${offset+a+1} ${offset+(cross>0?b:c)+1} ${offset+(cross>0?c:b)+1}`);}
  for(const r of s.rings)for(let i=0;i<r.points.length;i+=2){const j=(i+2)%r.points.length;
   const a=vertex(r.points[i],r.points[i+1],top),b=vertex(r.points[j],r.points[j+1],top),c=vertex(r.points[j],r.points[j+1],bottom),d=vertex(r.points[i],r.points[i+1],bottom);
   lines.push(`f ${a} ${b} ${c}`,`f ${a} ${c} ${d}`,`f ${a} ${c} ${b}`,`f ${a} ${d} ${c}`);
  }
 }
 shape(floor.mainPlate,'Main_Floor_'+floor.number,'plate',0,-0.3);
 for(const u of floor.units){if(Math.max(...u.vertices.filter((_,i)=>i%2===0))>floor.maxX+1)continue;
  shape(u,u.id,u.status==='directory-and-map'?'matched':u.status==='map-only'?'uncertain':'unassigned',1.2,0);count++;
 }
 const text=lines.join('\n')+'\n',name='MarmaraForum_Kat'+floor.number+'_KaynakPlan.obj';
 fs.writeFileSync(path.join(modelPath,name),text);fs.writeFileSync(path.join(out,'Marmara-Forum-Plan-Modelleri',name),text);
 console.log(name,n,'vertices');
}
console.log(count,'main-building unit markers exported. Separate block and basement remain in source SVG/reference data.');
