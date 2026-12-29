// node Tools/PackSwampLod.cjs <meshoptimizer-0.24.0/meshopt_simplifier.js>
// Keep material boundaries, UV seams and part IDs from the packed source meshes.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const opt=require(path.resolve(process.argv[2]));
const root=path.join(__dirname,'../Assets/EscapeFromSahur/Resources/Swamp');
const ratios={18:.045,25:.18,33:.04,46:.22,47:.2,60:.08,61:.08,62:.065,63:.22,64:.08,72:.35,73:.38};
// Optional IDs allow updating a prop without rewriting the actor and other models.
const selected=new Set(process.argv.slice(3));
for(const id of selected)if(!Object.hasOwn(ratios,id))throw Error('Unknown LOD ID '+id);

// The untextured 14 cm bulb has disconnected interior filaments. Use a closed
// ten-sided silhouette instead of trying to collapse thousands of loose parts.
function bulb(){
  const rings=[[0,.001],[-.008,.032],[-.072,.032],[-.09,.025],[-.116,.038],
    [-.15,.064],[-.18,.07],[-.209,.062],[-.233,.04],[-.244,.001]];
  const points=[],indices=[];
  for(let i=0;i<rings.length;i++)for(let j=0;j<10;j++){
    const [y,r]=rings[i],a=j*Math.PI/5;
    points.push(Math.cos(a)*r,y,Math.sin(a)*r,j/10,i/9);
    if(!i)continue;
    const k=i*10+j,l=i*10+(j+1)%10;
    indices.push(k-10,l-10,k,k,l-10,l);
  }
  for(let i=1;i<9;i++)indices.push(0,i+1,i,90,90+i,91+i);
  return Buffer.concat([Buffer.from(Int32Array.from([0,points.length/5,indices.length]).buffer),
    Buffer.from(Float32Array.from(points).buffer),Buffer.from(Uint16Array.from(indices).buffer)]);
}

function save(file,content){
  fs.writeFileSync(file,content);
  if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta','fileFormatVersion: 2\nguid: '+crypto.randomUUID().replaceAll('-','')+'\n');
}

function actor(){
  const file=name=>path.join(root,'..',name+'.bytes');
  const src=fs.readFileSync(file('Sahur')),arms=fs.readFileSync(file('SahurArms'));
  const count=src.readInt32LE(),length=src.readInt32LE(4);
  if(arms.length!==count || src.length!==8+count*32+length*4)throw Error('Check actor and arm weights');
  const v=new Float32Array(count*8),lock=new Uint8Array(count);
  for(let i=0;i<v.length;i++)v[i]=src.readFloatLE(8+i*4);
  const faces=Uint32Array.from({length},(_,i)=>src.readUInt32LE(8+count*32+i*4));
  // Keep the eye material boundaries and arm cut lines intact for later nights.
  for(let i=0;i<length;i+=3){
    const a=faces[i],b=faces[i+1],c=faces[i+2];
    if(arms[a]!==arms[b] || arms[b]!==arms[c])lock[a]=lock[b]=lock[c]=1;
    for(let j=i;j<i+3;j++){
      const k=faces[j],x=v[8*k],y=v[8*k+1],z=v[8*k+2];
      if(Math.abs(y-.945)<.045 && z>.03 && Math.abs(x-.016)<.11)lock[k]=1;
    }
  }
  const attributes=new Float32Array(count*5);
  for(let i=0;i<count;i++)attributes.set(v.subarray(8*i+3,8*i+8),5*i);
  const [indices]=opt.simplifyWithAttributes(faces,v,8,attributes,5,
    [.012,.012,.012,.08,.08],lock,66000,.012);
  const [remap,n]=opt.compactMesh(indices);
  if(indices.length===0 || indices.some(i=>i>=n))throw Error('Invalid actor mesh');
  const out=Buffer.alloc(8+32*n+indices.length*4),mask=Buffer.alloc(n);
  out.writeInt32LE(n);out.writeInt32LE(indices.length,4);
  for(let i=0;i<count;i++)if(remap[i]<n){
    src.copy(out,8+32*remap[i],8+32*i,8+32*(i+1));
    mask[remap[i]]=arms[i];
  }
  indices.forEach((v,i)=>out.writeUInt32LE(v,8+32*n+4*i));
  save(file('SahurLite'),out);
  save(file('SahurArmsLite'),mask);
  console.log('Sahur',length/3,'->',indices.length/3);
}

async function pack(){
  await opt.ready;
  if(!selected.size)actor();
  for(const [id,ratio] of Object.entries(ratios)){
    if(selected.size && !selected.has(id))continue;
    const source=fs.readFileSync(path.join(root,id+'.bytes')),chunks=[];
    let before=0,after=0;
    for(let offset=0;offset<source.length;){
      const key=source.readInt32LE(offset),count=source.readInt32LE(offset+4),length=source.readInt32LE(offset+8);
      const start=offset+12,end=start+20*count;
      const pos=new Float32Array(count*3),uv=new Float32Array(count*2);
      for(let i=0;i<count;i++){
        for(let j=0;j<3;j++)pos[3*i+j]=source.readFloatLE(start+i*20+j*4);
        for(let j=0;j<2;j++)uv[2*i+j]=source.readFloatLE(start+i*20+12+j*4);
      }
      const faces=Uint32Array.from({length},(_,i)=>source.readUInt16LE(end+i*2));
      const target=Math.min(length,Math.max(180,3*Math.floor(length*ratio/3)));
      const [indices]=opt.simplifyWithAttributes(faces,pos,3,uv,2,[.04,.04],null,target,.025);
      const [remap,n]=opt.compactMesh(indices);
      if(!n || n>65535 || !indices.length || indices.length%3 || indices.some(i=>i>=n))
        throw Error('Invalid mesh '+id+'/'+key);
      const output=Buffer.alloc(12+20*n+2*indices.length);
      output.writeInt32LE(key);output.writeInt32LE(n,4);output.writeInt32LE(indices.length,8);
      for(let i=0;i<remap.length;i++)if(remap[i]<n)
        source.copy(output,12+20*remap[i],start+20*i,start+20*(i+1));
      indices.forEach((v,i)=>output.writeUInt16LE(v,12+20*n+2*i));
      chunks.push(output);
      before+=length/3;after+=indices.length/3;
      offset=end+2*length;
    }
    const file=path.join(root,id+'_lite.bytes');
    if(id==='33'){
      const lamp=bulb();
      chunks.splice(0,chunks.length,lamp);
      after=lamp.readInt32LE(8)/3;
    }
    save(file,Buffer.concat(chunks));
    console.log(id,before,'->',after);
  }
}
pack().catch(e=>{console.error(e);process.exitCode=1;});
