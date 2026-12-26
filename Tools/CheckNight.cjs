// Static asset checks from the repository root. No Unity process or C# build.
const fs=require('node:fs'),assert=require('node:assert/strict');
const root='Assets/EscapeFromSahur/',resources=root+'Resources/',swamp=resources+'Swamp/';
const read=file=>fs.readFileSync(file,'utf8');
const textures=new Set();
const texDir=root+'SwampTextures/';
for(const name of fs.readdirSync(texDir).filter(x=>x.endsWith('.meta'))){
  if(fs.existsSync(texDir+name.slice(0,-5)))textures.add(read(texDir+name).match(/^guid: ([a-f0-9]+)/m)[1]);
}
const materials=new Set(['8_0']);
function load(id){
  const b=fs.readFileSync(swamp+id+'.bytes'),meshes=[];
  assert(fs.existsSync(swamp+id+'.bytes.meta'));
  for(let i=0;i<b.length;){
    const key=b.readInt32LE(i),count=b.readInt32LE(i+4),size=b.readInt32LE(i+8);
    i+=12;
    assert(count>0 && count<=65535 && size>0 && size%3===0);
    materials.add((id===28?5:id)+'_'+Math.floor(key/10));
    const vertices=Array.from({length:count},(_,n)=>[0,4,8,12,16].map(offset=>b.readFloatLE(i+20*n+offset)));
    assert(vertices.every(p=>p.every(Number.isFinite)));
    i+=count*20;
    const faces=[];
    for(let n=0;n<size;n+=3){
      const tri=[0,2,4].map(d=>vertices[b.readUInt16LE(i+d)]);
      assert(tri.every(Boolean));
      faces.push(tri);
      i+=6;
    }
    meshes.push({key,faces});
  }
  return meshes;
}
const meshes=new Map();
for(const name of fs.readdirSync(swamp).filter(x=>/^\d+\.bytes$/.test(x))){
  const id=parseInt(name);
  meshes.set(id,load(id));
}
for(const name of materials){
  const path=swamp+'Materials/'+name+'.mat';
  assert(fs.existsSync(path+'.meta'),name);
  for(const [,guid] of read(path).matchAll(/fileID: 2800000, guid: (\w+)/g))
    assert(textures.has(guid),name+' missing texture '+guid);
}
console.log(meshes.size,'models,',materials.size,'materials with resolved texture references');
const house=meshes.get(21);
assert(house.some(m=>m.key===261));
const shell=house.filter(m=>m.key!==261&&m.key!==250).flatMap(m=>m.faces);
function vertical(x,z){
  const heights=[];
  for(const [a,b,c] of shell){
    const det=(b[0]-a[0])*(c[2]-a[2])-(b[2]-a[2])*(c[0]-a[0]);
    if(Math.abs(det)<1e-10)continue;
    const p=((x-a[0])*(c[2]-a[2])-(z-a[2])*(c[0]-a[0]))/det;
    const q=((z-a[2])*(b[0]-a[0])-(x-a[0])*(b[2]-a[2]))/det;
    if(p>=0&&q>=0&&p+q<=1)heights.push(a[1]*(1-p-q)+b[1]*p+c[1]*q);
  }
  return heights;
}
const source=read(root+'Game/SwampHouse.cs');
for(const [,name,x,floor,z] of source.matchAll(/(BedroomStart|HallStart)=>cottage\+new Vector3\(([-.\d]+)f,(Up|Down)\+[^,]+,([-.\d]+)f\)/g)){
  const y=floor==='Up'?3.915:.76;
  for(const dx of [-.26,0,.26])for(const dz of [-.26,0,.26]){
    const heights=vertical(+x+dx,+z+dz);
    assert(heights.some(h=>Math.abs(h-y)<.02),name+' missing floor');
    assert(!heights.some(h=>h>y+.05&&h<y+1.94),name+' no headroom');
  }
  console.log(name,'floor and clearance OK');
}
let previous=.76,maxStep=0;
for(let i=0;i<=70;i++){
  const x=-3.68+Math.max(0,i-21)*.095,z=Math.min(4.38,2.38+.095*i);
  const height=Math.max(...vertical(x,z).filter(h=>h<4.05&&h<previous+.33));
  assert(height>=previous-.02,'stair edge at '+[x,z]);
  maxStep=Math.max(maxStep,height-previous);
  previous=height;
}
assert(previous>3.9 && maxStep<.32);
console.log('Maximum stair rise',maxStep.toFixed(3),'m');

// Intersect the actual exported shell with five planes through each hinge.
// Test samples in the sector swept by its inset physical panel.
let panels=0;
for(const [,sx,floor,sz,yaw,width,right] of source.matchAll(/Panel\((-?[.\d]+)f,(Down|Up),(-?[.\d]+)f,(-?\d+),([.\d]+)f(,true)?/g)){
  const x=+sx,y=floor==='Down'?.76:3.915,z=+sz,w=+width-.07;
  const angle=+yaw*Math.PI/180,dx=Math.cos(angle),dz=-Math.sin(angle),sign=right?-1:1;
  assert(w>.58);
  for(const tri of shell){
    if(tri.every(p=>p[1]<y+.06)||tri.every(p=>p[1]>y+2.17))continue;
    for(const h of [.09,.55,1,1.66,2.1]){
      const points=[];
      for(let k=0;k<3;k++){
        const p=tri[k],q=tri[(k+1)%3];
        if((p[1]>y+h)===(q[1]>y+h))continue;
        const t=(y+h-p[1])/(q[1]-p[1]),X=p[0]+(q[0]-p[0])*t-x,Z=p[2]+(q[2]-p[2])*t-z;
        points.push([(X*dx+Z*dz)*sign+w/2,-dz*X+dx*Z]);
      }
      if(points.length!==2)continue;
      for(let i=0;i<=16;i++){
        const [u,v]=points[0].map((p,k)=>p+(points[1][k]-p)*i/16);
        assert(!(v>-.035&&u>-.032+.03*v&&Math.hypot(u,v)<w-.022),'door sector obstruction '+[x,y,z]);
      }
    }
  }
  panels++;
}
assert.equal(panels,15);
console.log(panels,'sampled door sweeps clear of static house geometry');
const drawers=meshes.get(29).filter(m=>m.key%10);
assert.deepEqual(drawers.map(m=>m.key%10).sort(),[1,2,3,4,5,6,7,8,9]);
for(const drawer of drawers){
  const front=Math.min(...drawer.faces.flat().map(p=>p[2]));
  assert(front<-.61 && front>-.64,'misaligned drawer '+drawer.key);
}
for(const id of [30,31,32])assert(meshes.get(id).length);
// Both entrances, the walk to the worktop and the old cabinet footprints.
let samples=0;
function clear(x,z){
  const heights=vertical(x,z);
  assert(heights.some(y=>Math.abs(y-.758)<.01),'missing tile '+[x,z]);
  assert(!heights.some(y=>y>.82 && y<2.55),'obstruction '+[x,z]);
  samples++;
}
for(let z=4.96;z<9.5;z+=.15)for(const x of [.28,.58,.88])clear(x,z);
for(let x=-3.48;x<4.4;x+=.15)for(const z of [6.1,6.39,6.68])clear(x,z);
for(let x=-3.8;x<1.6;x+=.25)for(const z of [9.18,10.12,10.61])clear(x,z);
for(let x=2.1;x<5.4;x+=.25)clear(x,7.99);
console.log(samples,'kitchen shell samples, nine drawer fronts and props OK');
const mask=fs.readFileSync(resources+'SahurArms.bytes');
assert.equal(mask.length,fs.readFileSync(resources+'Sahur.bytes').readUInt32LE(0));
assert(mask.includes(1)&&mask.includes(3));
for(const [id,duration] of [['NightPiano',45],['NightReeds',45],['NightCapture',2],['Flies',6]]){
  assert(fs.existsSync(resources+id+'.wav.meta'));
  const audio=fs.readFileSync(resources+id+'.wav');
  assert.equal(audio.toString('ascii',0,4),'RIFF');
  assert.equal(audio.length-44,duration*audio.readUInt32LE(28));
}
console.log('Arm mask and four WAV lengths OK');
