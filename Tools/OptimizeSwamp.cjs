// Run from the repository root after repacking models. Keep original image files.
const fs=require('node:fs');
const crypto=require('node:crypto');
const root='Assets/EscapeFromSahur/';
const tex=root+'SwampTextures/',mats=root+'Resources/Swamp/Materials/';
const read=file=>fs.readFileSync(file,'utf8');

function limit(id,role){
  if(id===71)return 256; // The six tiled gazebo maps are already 256 square.
  if(id===72 || id===73)return role==='Color'?512:256;
  // Keep the house, terrain and full-size characters detailed at close range.
  const large=[8,9,21,29,36,37,41,46].includes(id);
  const small=[30,31,32,33,39,40,45,47,50,51,52,53,55,56,60,61,66,68].includes(id);
  if(role==='Color')return large?1024:small?256:512;
  return large?512:small?128:256;
}

function android(meta,size){
  const settings=[
    '  - serializedVersion: 3','    buildTarget: Android','    maxTextureSize: '+size,
    '    resizeAlgorithm: 0','    textureFormat: -1','    textureCompression: 1',
    '    compressionQuality: 100','    crunchedCompression: 0','    allowsAlphaSplitting: 0',
    '    overridden: 1','    androidETC2FallbackOverride: 0',
    '    forceMaximumCompressionQuality_BC6H_BC7: 0'
  ].join('\n');
  if(!meta.includes('  platformSettings:'))throw Error('Missing platform settings');
  const nl=meta.includes('\r\n')?'\r\n':'\n';
  // Keep the default entry first and preserve any settings for other targets.
  const block=/  platformSettings:(?: \[\])?((?:\r?\n  - serializedVersion: \d+(?:\r?\n    [^\r\n]*)*)*)/;
  return meta.replace(block,(_,entries)=>{
    const platforms=entries.split(/\r?\n(?=  - serializedVersion:)/).filter(Boolean);
    const index=platforms.findIndex(s=>s.includes('buildTarget: Android'));
    if(index>=0)platforms[index]=platforms[index].replace(/maxTextureSize: \d+/,'maxTextureSize: '+size)
      .replace(/overridden: 0/,'overridden: 1');
    else platforms.push(settings.replaceAll('\n',nl));
    if(!platforms.some(s=>s.includes('buildTarget: DefaultTexturePlatform'))){
      const max=meta.match(/^  maxTextureSize: (\d+)/m)[1];
      platforms.unshift(settings.replace('Android','DefaultTexturePlatform')
        .replace(/maxTextureSize: \d+/,'maxTextureSize: '+max)
        .replace('overridden: 1','overridden: 0').replaceAll('\n',nl));
    }
    platforms.sort((a,b)=>Number(b.includes('DefaultTexturePlatform'))-Number(a.includes('DefaultTexturePlatform')));
    return '  platformSettings:'+nl+platforms.join(nl);
  });
}

function optimize(){
  const seen=new Map(),alias=new Map();
  let count=0;
  for(const name of fs.readdirSync(tex).sort()){
    const match=name.match(/^(\d+)_\d+_(\w+)\.(png|jpg)$/);
    if(!match)continue;
    const id=Number(match[1]),role=match[2];
    if([13,22,27].includes(id)||id===35&&!name.startsWith('35_2_'))continue;
    const file=tex+name+'.meta',old=read(file),meta=android(old,limit(id,role));
    if(meta!==old)fs.writeFileSync(file,meta);
    const guid=meta.match(/^guid: (\w+)/m)[1];
    // Sharing is safe only when pixels AND import settings match.
    const hash=crypto.createHash('sha256').update(fs.readFileSync(tex+name))
      .update(meta.replace(guid,'')).digest('hex');
    if(seen.has(hash))alias.set(guid,seen.get(hash));
    else seen.set(hash,guid);
    count++;
  }
  for(const name of fs.readdirSync(mats).filter(n=>n.endsWith('.mat'))){
    const old=read(mats+name);
    const updated=old.replace(/fileID: 2800000, guid: (\w+)/g,
      (line,guid)=>alias.has(guid)?line.replace(guid,alias.get(guid)):line);
    if(updated!==old)fs.writeFileSync(mats+name,updated);
  }
  for(const role of ['diffuse','normal']){
    const file=root+'Resources/shotgun1/shotgun1_'+role+'.png.meta';
    const old=read(file),meta=android(old,role==='diffuse'?1024:512);
    if(meta!==old)fs.writeFileSync(file,meta);
  }
  console.log(count+' texture settings, '+alias.size+' shared textures');
}
module.exports=optimize;
if(require.main===module)optimize();
