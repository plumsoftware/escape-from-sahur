// node Tools/PackEscape.cjs <directory containing the user GLBs>
const fs=require('fs'),path=require('path'),read=require('./ReadSwamp.cjs');
const names=["bolt_cutters","low_poly_hummer","rusty_steel_door_lock","electric_door_key_-_5mb","electric_meter_with_fuse_boxes","electronic_fuse","electronic_car_key","old_chest","old_iron_safe","pulse_taser_project_breakdown","6_3d_number_-_6_six","number_7_3d_number_-_7_seven","labubu_-_farmer","c02db1caf1e84770bbadfd6c5c98ff08","labubu","bird_cage","lock","metal_locker"];
names.push("battery","bear_trap","metal_shelf_-_5mb","psx_abandoned_house");
names.push("table_small_table_an_old_little_table","old_alarm_clock");
const flags=process.argv.slice(3);
if(!process.argv[2] || process.argv[2].startsWith('--') || flags.length>1 ||
   (flags.length && !['--alarm','--table','--gazebo','--shelf','--trap','--chest','--locks','--room','--extras'].includes(flags[0])))
  throw Error('Expected a GLB directory and at most one known model flag (Docs/UPDATE_GUIDE.md)');
const prop=flags[0]==='--table'?72:flags[0]==='--alarm'?73:null;
const simplifier=process.env.MESHOPT_SIMPLIFIER;
if(prop && (!simplifier || !fs.existsSync(simplifier)))
  throw Error('Set MESHOPT_SIMPLIFIER to meshoptimizer 0.24.0 meshopt_simplifier.js (Docs/UPDATE_GUIDE.md)');
for(const [i,name] of names.entries()){
  if(process.argv.includes("--alarm") ? i!==23 :
     process.argv.includes("--table") ? i!==22 :
     process.argv.includes("--gazebo") ? i!==21 :
     process.argv.includes("--shelf") ? i!==20 :
     process.argv.includes("--trap") ? i!==19 :
     process.argv.includes("--chest") ? i!==7 && i!==18 :
     process.argv.includes("--locks") ? i<16 || i>17 :
     process.argv.includes("--room") ? i<10 || i>=16 :
     i>=10 || (process.argv.includes("--extras") && i<7))continue;
  const id=50+i,{all,j,bytes}=read(0,path.join(process.argv[2],'/'),[name]);
  const chunks=[],points=all.flatMap(a=>a.v);
  const mid=[0,1,2].map(d=>{
    const coords=points.map(v=>v[d]);
    return (coords.reduce((a,b)=>Math.max(a,b))+coords.reduce((a,b)=>Math.min(a,b)))/2;
  });
  const scale=[.89,.032,.24,.31,.215,.016,2.1,.008,.214,1.58,.44,.44,.29,.55,.92,.008,.019,1,.041,.70,1,1.2,.01,1][i];
  // Keep the house origin for the porch, doorway and floor colliders.
  if(i===21)mid.fill(0);
  if(i===20 || i===22 || i===23)mid[1]=Math.min(...points.map(v=>v[1]));
  if(i===19){
    // Keep the base on the ground and the two jaw joints on their original axes.
    mid[1]=Math.min(...points.map(v=>v[1]));
    if(all.length!==3 || !['Base','Jaw_1','Jaw_2'].every(n=>all.some(a=>a.name.startsWith(n+'_'))))
      throw Error('Expected the bear trap base and both jaws');
  }
  j.materials.forEach((m,k)=>{
    const p=m.pbrMetallicRoughness??={};
    p.metallicRoughnessTexture=undefined;
    p.roughnessFactor=.68;
    if(i===20)m.normalTexture=undefined;
    require('./SwampMaterials.cjs')(id,k,m,j,bytes);
  });
  for(const a of all){
    if(a.v.length>65535)throw Error(name);
    const vertices=a.v.map(([X,Y,Z,u,v])=>{
      let [x,y,z]=[X,Y,Z].map((n,k)=>(n-mid[k])*scale);
      // Bend the seated farmer at the hips, curl the lying figure and reach for the bars.
      if(i===12){
        const hip=Math.max(0,-y-.155);
        z-=hip*.88+Math.max(0,y)*.31;
        y+=hip*.73;
      }
      if(i===13){
        const bend=Math.max(0,Math.abs(y)-.065);
        z-=bend*.64;
        y*=.82;
      }
      if(i===14){
        const reach=Math.max(0,Math.abs(x)-.096)*Math.max(0,1-Math.abs(y+.02)*7);
        z-=reach*1.56;
        x-=Math.sign(x)*reach*.62;
        y+=reach*.55;
      }
      if(i===16)[x,z]=[z,-x];
      if(i===17){y=Y;z=Z;}
      if(i===7)[x,z]=[z,-x];
      if(i===18)[x,y,z]=[y,x,-z];
      if(i===1)[y,z]=[z,-y];
      if(i===5)[x,y]=[-y,x];
      return [x,y,z,u,v];
    });
    if(i===19){
      const leaf=a.name.startsWith('Jaw_1_')?1:a.name.startsWith('Jaw_2_')?2:0;
      append(leaf,vertices,a.idx);
      continue;
    }
    if(i===7){
      for(const part of splitChest({v:vertices,idx:a.idx}))
        append(part.leaf,part.v,part.idx);
      continue;
    }
    // The exported locker has a single mesh. Put front faces and handle on the moving door.
    const groups=new Map();
    for(let n=0;n<a.idx.length;n+=3){
      const tri=Array.from(a.idx.slice(n,n+3));
      const key=i===17 && tri.every(index=>a.v[index][2]<-.249)?1:0;
      if(!groups.has(key))groups.set(key,[]);
      groups.get(key).push(...tri);
    }
    for(const [leaf,indices] of groups)append(leaf,vertices,indices);
    function append(leaf,points,indices){
      if(points.length>65535)throw Error(name);
      const faces=Uint16Array.from(indices);
      for(let n=0;n<faces.length;n+=3)[faces[n+1],faces[n+2]]=[faces[n+2],faces[n+1]];
      chunks.push(Buffer.from(new Int32Array([10*a.mat+leaf,points.length,faces.length]).buffer),
        Buffer.from(new Float32Array(points.flat()).buffer),Buffer.from(faces.buffer));
    }
  }
  const file='Assets/EscapeFromSahur/Resources/Swamp/'+id+'.bytes';
  fs.writeFileSync(file,Buffer.concat(chunks));
  if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta','fileFormatVersion: 2\nguid: '+require('crypto').randomUUID().replaceAll('-','')+'\n');
}
require('./OptimizeSwamp.cjs')();
if(prop)require('node:child_process').execFileSync(process.execPath,
  [path.join(__dirname,'PackSwampLod.cjs'),simplifier,String(prop)],{stdio:'inherit'});

// The wooden shell crosses the rear hinges. Clip in game space, preserving UVs.
function splitChest(mesh){
  const seam=.145;
  return [0,1].map(leaf=>{
    const v=[],idx=[],points=new Map();
    function vertex(key,p){
      if(!points.has(key)){points.set(key,v.length);v.push(p);}
      return points.get(key);
    }
    for(let n=0;n<mesh.idx.length;n+=3){
      const polygon=[];
      for(let j=0;j<3;j++){
        const i=mesh.idx[n+j],k=mesh.idx[n+(j+1)%3];
        const a=mesh.v[i],b=mesh.v[k];
        if(leaf?a[1]>=seam:a[1]<=seam)polygon.push(vertex(i,a));
        if((a[1]-seam)*(b[1]-seam)<0){
          const t=(seam-a[1])/(b[1]-a[1]);
          polygon.push(vertex(Math.min(i,k)+'/'+Math.max(i,k),a.map((x,d)=>x+(b[d]-x)*t)));
        }
      }
      for(let j=2;j<polygon.length;j++)idx.push(polygon[0],polygon[j-1],polygon[j]);
    }
    return {v,idx,leaf};
  }).filter(part=>part.idx.length);
}
