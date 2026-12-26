const fs=require('fs'),path=require('path'),read=require('./ReadSwamp.cjs');
const files=['abandoned_garage_block_rusty_ruined_game-ready','abandoned_car','garage_table_old_2','scrap_metal'];
const out='Assets/EscapeFromSahur/Resources/Swamp/';
for(let id=0;id<files.length;id++){
  const {all,j,bytes}=read(id,path.join(process.argv[2],'/'),files);
  const groups=new Map();
  j.materials.forEach((m,k)=>{
    // Use the original albedo and normal, with matte weathered surfaces.
    const p=m.pbrMetallicRoughness;
    if(p){p.metallicRoughnessTexture=undefined;p.roughnessFactor=.79}
    require('./SwampMaterials.cjs')(36+id,k,m,j,bytes);
  });
  for(const [index,a] of all.entries()){
    for(let i=0;i<a.idx.length;i+=3){
      const tri=[a.idx[i],a.idx[i+2],a.idx[i+1]].map(k=>a.v[k]);
      let leaf=0;
      if(id===0&&a.mat===1){
        // Reuse the intact fourth pair. Keep the lintel and sill on the frame.
        if(tri.some(p=>p[2]<3.89))continue;
        const z=tri.map(p=>p[2]);
        leaf=Math.max(...z)-Math.min(...z)>2?0:Math.min(...z)+Math.max(...z)>11.68?1:3;
      }
      if(id===1&&index>=2&&index<=4)leaf=index-1;
      if(id===2)leaf=index;
      const key=a.mat*10+leaf;
      if(!groups.has(key))groups.set(key,{v:[],indices:[],map:new Map()});
      const g=groups.get(key);
      for(const point of tri){
        if(!g.map.has(point)){
          let [x,y,z,u,v]=point;
          if(id===0&&a.mat===1)[x,z]=[5.84-z,x-3.26];
          if(id===1)[x,y,z]=[x*.0043,(y+24)*.0043,(z-95)*.0043];
          if(id===2)[x,y,z]=[z,(y+.58)*.84,-x];
          if(id===3)[x,y,z]=[(x-.085)*.38,(y+.23)*.38,(z+2.22)*.38];
          g.map.set(point,g.v.length);
          g.v.push([x,y,z,u,v]);
        }
        g.indices.push(g.map.get(point));
      }
    }
  }
  const chunks=[];
  for(const [key,{v,indices}] of groups)chunks.push(Buffer.from(new Int32Array([key,v.length,indices.length]).buffer),
    Buffer.from(new Float32Array(v.flat()).buffer),Buffer.from(new Uint16Array(indices).buffer));
  const file=out+(36+id)+'.bytes';
  fs.writeFileSync(file,Buffer.concat(chunks));
  if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta','fileFormatVersion: 2\nguid: '+require('crypto').randomUUID().replaceAll('-','')+'\n');
}
