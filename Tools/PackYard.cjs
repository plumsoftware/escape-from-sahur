// node Tools/PackYard.cjs <GLB directory>
const fs=require('fs'),path=require('path'),read=require('./ReadSwamp.cjs');
const files=["bush","real_bush","game_ready__free_car_tires","old_rusted_metal_barrel","ballerina_cappuccina","iron_chain","old_wooden_table (3)","cake","low_poly_old_rusty_fridge_-_game_ready"];
for(const [i,name] of files.entries()){
  const id=i===8?16:42+i;
  const {all,j,bytes}=read(0,path.join(process.argv[2],'/'),[name]);
  const chunks=[],used=new Set();
  for(const [k,a] of all.entries()){
    if(i===7&&k!==1)continue; // whole cake only
    if(!used.has(a.mat)){
      const m=j.materials[a.mat],p=m.pbrMetallicRoughness;
      if(i===1){m.alphaMode='MASK';m.alphaCutoff=.42}
      p.metallicRoughnessTexture=undefined;
      p.roughnessFactor=.81;
      require('./SwampMaterials.cjs')(id,a.mat,m,j,bytes);
      used.add(a.mat);
    }
    const bounds=[0,1,2].map(d=>{const values=a.v.map(v=>v[d]);return [Math.min(...values),Math.max(...values)]});
    const [[l,r],[bottom,top],[back,front]]=bounds;
    const points=[],indices=[],seen=new Map();
    function index(n){
      let [x,y,z,u,v]=a.v[n];
      // Quantize the untextured branches and metal links, keeping link UV seams.
      let key=n;
      if(i===5||i===0&&k===0){
        const step=i===5?13:2;
        key=[x,y,z].map(c=>Math.round(c/step)).join(',');
        if(i===5)key+=','+Math.floor(u*3)+','+Math.floor(v*3);
      }
      if(seen.has(key))return seen.get(key);
      if([1,3,6,7].includes(i)){
        x-=(l+r)/2;y-=bottom;z-=(back+front)/2;
      }
      if(i===5)y+=1804.08;
      if(i===8)y+=.71;
      const scale=[.009,.014,1,.29,1,1/3034.16,.245,1.22,.113][i];
      const result=points.length;
      points.push(x*scale,y*scale,z*scale,u,v);
      seen.set(key,result/5);
      return result/5;
    }
    for(let n=0;n<a.idx.length;n+=3){
      // Keep pairs of leaf triangles together on the dense shrub.
      if(i===0&&k>0&&Math.floor(n/6)%7!==0)continue;
      const [x,y,z]=[n,n+2,n+1].map(t=>index(a.idx[t]));
      if(x!==y&&y!==z&&z!==x)indices.push(x,y,z);
    }
    if(points.length/5>65535||!indices.length)throw Error(name);
    const leaf=i===8?[0,1,4][k]:i===1||i===2?k:0;
    chunks.push(Buffer.from(new Int32Array([10*a.mat+leaf,points.length/5,indices.length]).buffer),
      Buffer.from(new Float32Array(points).buffer),Buffer.from(new Uint16Array(indices).buffer));
  }
  const file='Assets/EscapeFromSahur/Resources/Swamp/'+id+'.bytes';
  fs.writeFileSync(file,Buffer.concat(chunks));
  if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta','fileFormatVersion: 2\nguid: '+require('crypto').randomUUID().replaceAll('-','')+'\n');
}
