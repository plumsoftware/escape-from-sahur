// Classify connected pieces below the shoulders, including duplicated UV seams.
// Run after PrepareSahur.cjs if the original mesh is repacked.
const fs=require('node:fs');
const dir='Assets/EscapeFromSahur/Resources/';
const data=fs.readFileSync(dir+'Sahur.bytes');
const count=data.readUInt32LE(0),indices=data.readUInt32LE(4);
const points=Array.from({length:count},(_,i)=>[0,4,8].map(d=>data.readFloatLE(8+32*i+d)));
const parent=points.map((_,i)=>i),same=new Map();
function root(i){
  while(i!==parent[i]){parent[i]=parent[parent[i]];i=parent[i]}
  return i;
}
points.forEach((v,i)=>{
  const key=v.map(x=>x.toFixed(4)).join();
  if(same.has(key))parent[i]=same.get(key);
  else same.set(key,i);
});
for(let i=0;i<indices;i+=3){
  const tri=[i,i+1,i+2].map(n=>data.readUInt32LE(8+32*count+n*4));
  if(tri.some(k=>points[k][1]>=.55))continue;
  for(const k of tri)parent[root(k)]=root(tri[0]);
}
const mask=Buffer.alloc(count);
for(const component of Object.values(Object.groupBy(parent.map((_,i)=>i),root))){
  if(component.length<100)continue;
  const side=component.every(i=>points[i][0]<-.09)?1:component.every(i=>points[i][0]>.09)?3:0;
  for(const i of component)mask[i]=side;
}
if(!mask.includes(1)||!mask.includes(3))throw Error('Check the shoulder cut for this mesh');
fs.writeFileSync(dir+'SahurArms.bytes',mask);
