const fs=require('fs'),dir=require('path').join(process.argv[2],'/');
const files=['old__house__wooden__enterable__rusty','psx_prop_-_old_garage','the_old_barn','lada_2103_73','puddled_ground_-_pbr_seamless'];
files.push('abandoned_house','wodden_fence','wooden_gate','ground_liquid_leaves__twigs_-_pbr_seamless');
files.push('abandoned_brick_building__game_asset');
files.push('old_wooden_table');
files.push('antique_wooden_wardrobe__game-ready');
files.push('rustic_wooden_bedside_table__game-ready','antique_wooden_wardrobe__game-ready (1)');
function load(id){
let b=fs.readFileSync(dir+files[id]+'.glb'),l=b.readUInt32LE(12),j=JSON.parse(b.toString('utf8',20,20+l));
function bytes(i){let v=j.bufferViews[i],o=28+l+(v.byteOffset||0);return b.subarray(o,o+v.byteLength)}
function read(i){let a=j.accessors[i],v=bytes(a.bufferView),n={VEC2:2,VEC3:3,SCALAR:1}[a.type],T={5126:Float32Array,5125:Uint32Array,5123:Uint16Array,5121:Uint8Array}[a.componentType];if(j.bufferViews[a.bufferView].byteStride>n*T.BYTES_PER_ELEMENT)throw Error('stride');return new T(v.buffer,v.byteOffset+(a.byteOffset||0),n*a.count)}
let all=[];
function visit(i,world){let n=j.nodes[i],m=n.matrix;if(n.translation||n.rotation||n.scale)throw Error('trs');
let tr=p=>world(m?[0,1,2].map(k=>p[0]*m[k]+p[1]*m[k+4]+p[2]*m[k+8]+m[k+12]):p);
if(n.mesh!=null&&id!=4&&id!=8)for(let q of j.meshes[n.mesh].primitives){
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
const courtyard=process.argv.includes('--courtyard');
const selected=process.argv.includes('--hall')?[12,13]:
    process.argv.includes('--wardrobe')?[11]:process.argv.includes('--table')?[10]:
    process.argv.includes('--brick')?[9]:courtyard?[5,6,7,8]:[0,1,2,3,4];
for(let id of selected){
 const {all,j,bytes}=load(id),groups=new Map();
 j.materials.forEach((m,k)=>!(id===5&&[1,2].includes(k))&&require('./SwampMaterials.cjs')(id,k,m,j,bytes,source));
 if(process.argv.includes('--materials-only'))continue;
 if(id===4||id===8)continue;
 for(let a of all){
  // Connected components in the supplied OBJ export. Keep the handle on the door.
  if(id===5 && [1,2].includes(a.mat))continue;
  const leaves=new Map();
  if(id===12 || id===13){
    // Both exports face +X. Centre the floor footprint and turn the front to +Z.
    const [[x0,x1],[bottom,top],[z0,z1]]=bounds(a.v);
    const scale=(id===12?.86:2.12)/(top-bottom);
    for(const p of a.v){
      const [x,y,z]=p;
      p[0]=((z0+z1)/2-z)*scale;
      p[1]=(y-bottom)*scale;
      p[2]=(x-(x0+x1)/2)*scale;
    }
  }
  if(id===11){
    // Face local +Z, with the origin on the floor between the feet.
    const bottom=bounds(a.v)[1][0];
    for(const p of a.v){
      const [x,y,z]=p;
      p[0]=-z*.42;
      p[1]=(y-bottom)*.42;
      p[2]=(x-.32)*.42;
    }
  }
  if(id===10){
    // The source origin is inside the tabletop. Place the feet at floor level.
    const [bottom,top]=bounds(a.v)[1], scale=.76/(top-bottom);
    for(const p of a.v){
      p[0]*=scale;
      p[1]=(p[1]-bottom)*scale;
      p[2]*=scale;
    }
  }
  if(id===9){
    const tex=j.materials[a.mat].pbrMetallicRoughness.baseColorTexture;
    const transform=tex?.extensions?.KHR_texture_transform;
    const [su,sv]=transform?.scale??[1,1], [du,dv]=transform?.offset??[0,0];
    // Unrotate the authored open door into its closed pose around the right jamb.
    // Group 3 drives the joint, group 2 keeps the original handle material.
    const leaf=({Object_15:3,Object_17:2,Object_19:2})[a.name];
    const angle=Math.atan2(.80480359,-.22624601);
    a.v.forEach((p,i)=>{
      p[3]=p[3]*su+du;
      p[4]=1-((1-p[4])*sv+dv);
      if(!leaf)return;
      const x=p[0]-.419064,z=p[2]+.03252;
      p[0]=.419064+x*Math.cos(angle)+z*Math.sin(angle);
      p[2]=-.03252-x*Math.sin(angle)+z*Math.cos(angle);
      leaves.set(i,leaf);
    });
  }
  if(id===5||id===7){
    const components=parts(a);
    function tag(ids,leaf){for(const i of ids)for(const k of components[i])leaves.set(k,leaf)}
    if(id===5&&a.mat===0)tag([0,3,36],1);
    if(id===7){
      tag([5,6,7,20],1);
      tag([19,21,22,23],3);
      // The centre latch must not bridge two moving leaves.
      tag([8],-1);
    }
    if(id===5&&a.mat===8)tag([3],9); // Preserve the existing tree group in 5.bytes.
    if(id===5&&a.mat===8)for(const c of components){
      const bottom=bounds(c.map(i=>a.v[i]))[1][0];
      for(const i of c)a.v[i][1]-=bottom+.04;
    }
  }
  for(const p of a.v){
    const [x,y,z]=p;
    if(id===5){p[0]=x*1.4;p[1]=y*1.4;p[2]=z*1.4}
    if(id===6){p[0]=(x+.475)*.8;p[1]=(y-.19)*.74;p[2]=z-1.37}
    if(id===7){p[0]=z*3.85;p[1]=(y+.29)*3.25;p[2]=-x*3.25}
  }
  if(id===2&&a.mat===0)continue;
  if(id===2)a.v.forEach(align);
  if(id===3)a.v.forEach(p=>{p[0]=(p[0]+.06)*2.65;p[1]=(p[1]+.173723)*3.9;p[2]=(p[2]-.039)*3.2});
  const door=new Set();
  if(id===0&&a.mat===2)for(let c of parts(a)){
    const [[x,X],[y,Y],[z,Z]]=bounds(c.map(i=>a.v[i]));
    if(x> -2.44&&X< -1.15&&z>3.78&&Y<2.53)c.forEach(i=>door.add(i));
  }
  for(let i=0;i<a.idx.length;i+=3){
    let tri=[a.idx[i],a.idx[i+2],a.idx[i+1]],leaf=leaves.get(a.idx[i])||0;
    if(leaf<0)continue;
    if(id===11){
      // Shared vertices along the frame require splitting by face, not vertex.
      const [[x,X],[y,Y],[z]]=bounds(tri.map(k=>a.v[k]));
      if(z>.235 && y>.225 && Y<1.918 && x>-.44 && X<.44)
        leaf=x+X<0?1:3;
    }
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
