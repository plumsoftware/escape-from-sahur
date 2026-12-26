const fs=require('fs');
module.exports=function load(id,dir,files){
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
