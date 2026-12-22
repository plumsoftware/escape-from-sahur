const fs=require('fs'),dir=require('path').join(process.argv[2],'/');
const files=['old__house__wooden__enterable__rusty','psx_prop_-_old_garage','the_old_barn','lada_2103_73','puddled_ground_-_pbr_seamless'];
function load(id){
let b=fs.readFileSync(dir+files[id]+'.glb'),l=b.readUInt32LE(12),j=JSON.parse(b.toString('utf8',20,20+l));
function bytes(i){let v=j.bufferViews[i],o=28+l+(v.byteOffset||0);return b.subarray(o,o+v.byteLength)}
function read(i){let a=j.accessors[i],v=bytes(a.bufferView),n={VEC2:2,VEC3:3,SCALAR:1}[a.type],T={5126:Float32Array,5125:Uint32Array,5123:Uint16Array,5121:Uint8Array}[a.componentType];if(j.bufferViews[a.bufferView].byteStride>n*T.BYTES_PER_ELEMENT)throw Error('stride');return new T(v.buffer,v.byteOffset+(a.byteOffset||0),n*a.count)}
let all=[];
function visit(i,world){let n=j.nodes[i],m=n.matrix;if(n.translation||n.rotation||n.scale)throw Error('trs');
let tr=p=>world(m?[0,1,2].map(k=>p[0]*m[k]+p[1]*m[k+4]+p[2]*m[k+8]+m[k+12]):p);
if(n.mesh!=null&&id!=4)for(let q of j.meshes[n.mesh].primitives){
let pos=read(q.attributes.POSITION),uv=q.attributes.TEXCOORD_0==null?[]:read(q.attributes.TEXCOORD_0),idx=read(q.indices);
let v=Array.from({length:pos.length/3},(_,k)=>[...tr(pos.subarray(3*k,3*k+3)),uv[k*2]||0,1-(uv[k*2+1]||0)]);
all.push({v,idx,mat:q.material,name:n.name})}
for(let c of n.children||[])visit(c,tr)}
for(let i of j.scenes[0].nodes)visit(i,([x,y,z])=>[x,y,-z]);
return {all,j,bytes}}
const bounds=v=>[0,1,2].map(i=>{let a=v.map(p=>p[i]);return [Math.min(...a),Math.max(...a)]});
const fmt=v=>bounds(v).map(a=>a.map(x=>+x.toFixed(2)).join(':')).join(' ');
function parts({v,idx}){let t=v.map((_,i)=>i),map=new Map(),root=i=>t[i]==i?i:t[i]=root(t[i]);v.forEach((p,i)=>{let k=p.slice(0,3).map(x=>x.toFixed(4)).join();if(map.has(k))t[i]=map.get(k);else map.set(k,i)});for(let i=0;i<idx.length;i+=3)for(let k=1;k<3;k++)t[root(idx[i+k])]=root(idx[i]);return Object.values(Object.groupBy(v.map((_,i)=>i),root))}
function barn(p){let [x,y,z]=p;p[0]=(.8660254*x-.5*z+1887)*.006;p[1]=y*.006;p[2]=(.5*x+.8660254*z-2985)*.006}
function align(p){barn(p);let [x,y,z]=p;p[0]=.8660254*x-.5*z;p[2]=.5*x+.8660254*z}

const out='Assets/EscapeFromSahur/Resources/Swamp/';
fs.mkdirSync(out,{recursive:true});
const source=require('path').join(process.argv[3],'/');
fs.mkdirSync(source,{recursive:true});
for(let id=0;id<5;id++){
 const {all,j,bytes}=load(id),groups=new Map();
 j.materials.forEach((m,k)=>require('./SwampMaterials.cjs')(id,k,m,j,bytes,source));
 if(process.argv.includes('--materials-only'))continue;
 if(id===4)continue;
 for(let a of all){
  if(id===2&&a.mat===0)continue;
  if(id===2)a.v.forEach(align);
  if(id===3)a.v.forEach(p=>{p[0]=(p[0]+.06)*2.65;p[1]=(p[1]+.173723)*3.9;p[2]=(p[2]-.039)*3.2});
  const door=new Set();
  if(id===0&&a.mat===2)for(let c of parts(a)){
    const [[x,X],[y,Y],[z,Z]]=bounds(c.map(i=>a.v[i]));
    if(x> -2.44&&X< -1.15&&z>3.78&&Y<2.53)c.forEach(i=>door.add(i));
  }
  for(let i=0;i<a.idx.length;i+=3){
    let tri=[a.idx[i],a.idx[i+2],a.idx[i+1]],leaf=0;
    if(door.has(tri[0])||id===2&&a.mat===1)leaf=1;
    if(id===1)leaf=({33:1,249:1,168:2,384:2,21:3,237:3,150:4,366:4})[i]||0;
    const key=a.mat*10+leaf;
    if(!groups.has(key))groups.set(key,{v:[],indices:[],map:new Map()});
    const g=groups.get(key);
    for(let k of tri){
      const p=a.v[k];
      if(!g.map.has(p)){g.map.set(p,g.v.length);g.v.push(p)}
      g.indices.push(g.map.get(p));
    }
  }
 }
 const chunks=[];
 for(let [key,{v,indices}] of groups){
   if(v.length>65535)throw Error('vertex limit');
   chunks.push(Buffer.from(new Int32Array([key,v.length,indices.length]).buffer),
     Buffer.from(new Float32Array(v.flat()).buffer),Buffer.from(new Uint16Array(indices).buffer));
 }
 fs.writeFileSync(out+id+'.bytes',Buffer.concat(chunks));
}
