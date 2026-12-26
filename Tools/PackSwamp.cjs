const fs=require('fs'),dir=require('path').join(process.argv[2],'/');
const night=require('./NightGeometry.cjs');
const files=['old__house__wooden__enterable__rusty','psx_prop_-_old_garage','the_old_barn','lada_2103_73','puddled_ground_-_pbr_seamless'];
files.push('abandoned_house','wodden_fence','wooden_gate','ground_liquid_leaves__twigs_-_pbr_seamless');
files.push('abandoned_brick_building__game_asset');
files.push('old_wooden_table');
files.push('antique_wooden_wardrobe__game-ready');
files.push('rustic_wooden_bedside_table__game-ready','antique_wooden_wardrobe__game-ready (1)');
files.push('abandoned_furniture','low_poly_kitchen_furniture_-_game_ready',
  'low_poly_old_rusty_fridge_-_game_ready','old_wooden_toilet_house_2','pictures');
files.push('low-poly_psx_style_park_benches_vol.1','abandoned_well_-_game_ready_asset');
files.push('abandoned_house_game_ready','cabinet_of_dread__blood-stained_horror_asset',
  'old_abandoned_hospital_bed','abandoned_sofa','abandoned_sofa_at_herzl_st._tel_aviv_2016',
  'vase_01','flower_pot_vase_-_31mb');
files[29]='old_kitchen_set';
files[30]='hidden_town_in_3d_-_pewter_plate';
files[31]='hidden_town_in_3d_-_metal_ladle';
files[32]='poop';
files.push('light_bulp','corn_old','old_work_bench');
function load(id){
let b=fs.readFileSync(dir+files[id]+'.glb'),l=b.readUInt32LE(12),j=JSON.parse(b.toString('utf8',20,20+l));
function bytes(i){let v=j.bufferViews[i],o=28+l+(v.byteOffset||0);return b.subarray(o,o+v.byteLength)}
function read(i){let a=j.accessors[i],v=bytes(a.bufferView),n={VEC2:2,VEC3:3,SCALAR:1}[a.type],T={5126:Float32Array,5125:Uint32Array,5123:Uint16Array,5121:Uint8Array}[a.componentType];if(j.bufferViews[a.bufferView].byteStride>n*T.BYTES_PER_ELEMENT)throw Error('stride');return new T(v.buffer,v.byteOffset+(a.byteOffset||0),n*a.count)}
let all=[];
function visit(i,world){let n=j.nodes[i],m=n.matrix;if(n.rotation||n.scale)throw Error('trs');
if(n.translation)m=[1,0,0,0,0,1,0,0,0,0,1,0,...n.translation,1];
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
const selected=process.argv.includes('--night')?[8,9,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35]:
    process.argv.includes('--yard')?[19,20]:
    process.argv.includes('--kitchen')?[14,15,16,17,18]:
    process.argv.includes('--hall')?[12,13]:
    process.argv.includes('--wardrobe')?[11]:process.argv.includes('--table')?[10]:
    process.argv.includes('--brick')?[9]:courtyard?[5,6,7,8]:[0,1,2,3,4];
for(let id of selected){
 const {all,j,bytes}=load(id===28?5:id),groups=new Map();
 j.materials.forEach((m,k)=>{
   if(id===28)return; // Reuse the original 5_8 tree material.
   if(id===5&&[1,2].includes(k) || id===18&&![0,4].includes(k))return;
   if(id===19&&![1,2,4].includes(k))return;
   if(id===21&&[37,39,46,47,51,52].includes(k))return;
   require('./SwampMaterials.cjs')(id,k,m,j,bytes,source);
 });
 if(process.argv.includes('--materials-only'))continue;
 if(id===4||id===8)continue;
 for(let a of all){
  // Connected components in the supplied OBJ export. Keep the handle on the door.
  if(id===5 && [1,2].includes(a.mat))continue;
  const leaves=new Map();
  if(id===33){
    // Keep both source primitives below the 16-bit vertex limit. Socket at ceiling.
    for(const [i,p] of a.v.entries()){
      p[0]=(261.395-p[0])*.000245;
      p[1]=(.76-p[1])*.000245;
      p[2]*=.000245;
      leaves.set(i,a.name==='Object_3'?1:0);
    }
  }
  if(id===29){
    const groups=parts(a);
    const drawers=[[54,55,56,57],[59,58,91,92],[75,74,76,77],[94,93,95,96],
      [87,86,88,89],[67,66,68,69],[50,51,52,53],[83,82,84,85],[107,106,104,105]];
    const boxes=groups.map(g=>bounds(g.map(k=>a.v[k])));
    groups.forEach((g,n)=>{
      const [[x,X],,[z]]=boxes[n],d=drawers.findIndex(set=>set.includes(n));
      const shift=d<0?0:-1.16-boxes[drawers[d][0]][2][0];
      for(const k of g){
        const p=a.v[k];
        leaves.set(k,d>=0?d+1:x< -9.49||X>.81||z< -2?-1:0);
        p[0]=(p[0]+4.345)*.51;p[1]=(p[1]+2.07)*.54;p[2]=(p[2]+shift)*.51;
      }
    });
  }
  for(const p of a.v){
    if(id===30){p[0]*=14;p[1]=(p[1]+.000181)*14;p[2]*=14}
    if(id===31){p[0]*=7;p[1]*=7;p[2]=(p[2]-.015)*7}
    if(id===32){p[0]*=.13;p[1]=(p[1]+.909)*.096;p[2]*=.13}
  }
  if(id===28){
    if(a.mat!==8)continue;
    parts(a).forEach((indices,index)=>{
      const [[x,X],[y],[z,Z]]=bounds(indices.map(i=>a.v[i]));
      for(const i of indices){
        const p=a.v[i];
        p[0]=(p[0]-(X+x)/2)*1.4;
        p[1]=(p[1]-y-.04)*1.4;
        p[2]=(p[2]-(Z+z)/2)*1.4;
        leaves.set(i,index);
      }
    });
  }
  if(id>=21 && id<=27 && !night.prepare(id,a,all,parts,bounds,leaves))continue;
  if(id===19){
    // Keep only the weathered, intact versions, including their metal legs.
    const index=all.indexOf(a);
    if(![8,9,20,21].includes(index))continue;
    const first=index<10;
    a.v.forEach((p,i)=>{
      p[0]+=first?1.52:4.89;
      p[2]-=first?2.87:2.775;
      leaves.set(i,first?1:2);
    });
  }
  if(id===20){
    for(const p of a.v){
      p[1]+=1.487;
      if(a.mat===1){
        // Ease the original slope into the flat yard and bury only its outer rim.
        const t=Math.max(0,Math.min(1,(Math.hypot(p[0],p[2])-2.25)/.95));
        p[1]=p[1]*(1-t*t*(3-2*t))-.006*t;
      }
    }
  }
  if(id===14){
    // Two separate cupboards. Exclude the detached debris below the damaged one.
    if(a.mat===1)a.v.forEach((p,i)=>{if(p[1]<1)leaves.set(i,-1)});
    for(const p of a.v){
      const [x,y,z]=p;
      if(a.mat===0) p.splice(0,3,(6-z)*.19,(y-6.19)*.19,x*.19);
      else p.splice(0,3,(-8.37-z)*.16,(y-7)*.16,(x+.4)*.16);
    }
  }
  if(id===15){
    // Instance one closed drawer and lower panel on both sides of the island.
    const leaf=({Object_4:0,Object_6:1,Object_20:2})[a.name];
    if(leaf===undefined)continue;
    a.v.forEach((p,i)=>{
      const [x,y,z]=p;
      p.splice(0,3,(z+(leaf===2?1.647:0))*.36,y*.36,-x*.36);
      leaves.set(i,leaf);
    });
  }
  if(id===16)a.v.forEach((p,i)=>{
    p[0]*=.113;p[1]=(p[1]+.71)*.113;p[2]*=.113;
    leaves.set(i,a.name==='Object_4'?0:a.name==='Object_6'?1:4);
  });
  if(id===17)a.v.forEach((p,i)=>{
    p[0]=(p[0]-2.681)*1.8;
    p[1]=(p[1]+.6835)*1.8;
    // Leave standing room in front of the seat.
    p[2]=a.name==='Object_6'?(p[2]+16.12)*1.4-1.08:(p[2]+15.65)*2.3;
    if(a.name==='Object_8')leaves.set(i,1);
    if(a.name==='Object_10')leaves.set(i,2);
  });
  if(id===18){
    if(![0,4].includes(a.mat))continue;
    const [[x,X],[y,Y],[z,Z]]=bounds(a.v),scale=(a.mat===0?.97:1.16)/(X-x);
    for(const p of a.v)p.splice(0,3,(p[0]-(x+X)/2)*scale,(p[1]-(y+Y)/2)*scale,(p[2]-(z+Z)/2)*scale);
  }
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
      // Widen the workshop by 56 cm without stretching the door or hardware.
      if(!leaf && Math.abs(p[0])>.48)
        p[0]+=Math.sign(p[0])*Math.min(.28,(Math.abs(p[0])-.48)*.33);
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
    if(id===9 && (a.mat===2||a.mat===3)){
      // The ceiling and floor slab in this export are wound away from the room.
      const [p,q,r]=tri.map(k=>a.v[k]);
      const normalY=(q[2]-p[2])*(r[0]-p[0])-(q[0]-p[0])*(r[2]-p[2]);
      if(a.mat===2?normalY>0:Math.min(p[1],q[1],r[1])>.005&&normalY<0)tri.reverse();
    }
    if(id===21 && !leaf && !night.houseFace(tri.map(k=>a.v[k]),a.mat))continue;
    if(id===25){
      leaf=night.sofaFace(tri.map(k=>a.v[k]));
      if(leaf<0)continue;
    }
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
 if(id===21)night.kitchenFinish(groups);
 const chunks=[];
 for(let [key,{v,indices}] of groups){
   if(v.length>65535)throw Error('vertex limit');
   chunks.push(Buffer.from(new Int32Array([key,v.length,indices.length]).buffer),
     Buffer.from(new Float32Array(v.flat()).buffer),Buffer.from(new Uint16Array(indices).buffer));
 }
 fs.writeFileSync(out+id+'.bytes',Buffer.concat(chunks));
}
