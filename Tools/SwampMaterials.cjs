const fs=require('node:fs');
const {randomUUID}=require('node:crypto');
const root='Assets/EscapeFromSahur/';
const textures=root+'SwampTextures/',materials=root+'Resources/Swamp/Materials/';
const template=fs.readFileSync(root+'Generated/Patina.mat','utf8').replace(/\r/g,'');
const texMeta=fs.readFileSync(root+'Resources/SahurWood.png.meta','utf8').replace(/\r/g,'');
for(const folder of [textures,materials]){
    fs.mkdirSync(folder,{recursive:true});
    meta(folder.slice(0,-1),'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n');
}
function meta(path,settings){
    const file=path+'.meta';
    const guid=fs.existsSync(file)?fs.readFileSync(file,'utf8').match(/^guid: (\w+)/m)[1]:randomUUID().replaceAll('-','');
    fs.writeFileSync(file,'fileFormatVersion: 2\nguid: '+guid+'\n'+settings);
    return guid;
}
function texture(name,data,role){
    const path=textures+name+(data[0]===255?'.jpg':'.png');
    fs.writeFileSync(path,data);
    const settings=texMeta.slice(texMeta.indexOf('TextureImporter:'))
        .replace('sRGBTexture: 1','sRGBTexture: '+Number(role==='color'||role==='spec'))
        .replace('textureType: 0','textureType: '+(role==='normal'?1:0))
        .replace(/wrap([UVW]): 1/g,'wrap$1: 0').replace('mipBias: -0.45','mipBias: 0');
    return meta(path,settings);
}
function material(id,k,m,j,bytes,stage){
    const key=id+'_'+k,sg=m.extensions?.KHR_materials_pbrSpecularGlossiness,p=m.pbrMetallicRoughness;
    const base=sg?.diffuseTexture??p?.baseColorTexture;
    if(!base&&!p)return;
    const image=t=>bytes(j.images[j.textures[t.index].source].bufferView);
    let yaml=template.replace('m_Name: Patina','m_Name: Swamp_'+key)
        .replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1');
    const words=[];
    function assign(slot,guid){
        yaml=yaml.replace(new RegExp('(- _'+slot+':\\n +m_Texture: )[^\\n]*'),'$1{fileID: 2800000, guid: '+guid+', type: 3}');
    }
    function scalar(slot,value){
        yaml=yaml.replace(new RegExp('(- _'+slot+': )[^\\n]*'),(_,prefix)=>prefix+value);
    }
    if(base){
        const color=texture(key+'_Color',image(base),'color');
        assign('BaseMap',color);assign('MainTex',color);
    }else{
        const [r,g,b,a]=p.baseColorFactor??[1,1,1,1];
        yaml=yaml.replace(/m_Texture: \{fileID: 2800000,.*\}/g,'m_Texture: {fileID: 0}')
            .replace(/- _BaseColor: .*/,'- _BaseColor: {r: '+r+', g: '+g+', b: '+b+', a: '+a+'}');
    }
    if(id===4||id===8)yaml=yaml.replace('m_Scale: {x: 1, y: 1}','m_Scale: {x: 12, y: 12}');
    // House walls include separate front and back faces with distinct materials.
    scalar('Cull',id===21&&k!==26?2:0);
    scalar('Smoothness',sg?.glossinessFactor??(p.metallicRoughnessTexture?1:1-(p.roughnessFactor??1)));
    if(id===8 || id===9 || id===21 || (id===20&&k===1)){
        scalar('Smoothness',.09);
        scalar('SpecularHighlights',0);
        scalar('EnvironmentReflections',0);
        words.push('_SPECULARHIGHLIGHTS_OFF','_ENVIRONMENTREFLECTIONS_OFF');
    }
    if(m.normalTexture && m.normalTexture.index!==base?.index){
        assign('BumpMap',texture(key+'_Normal',image(m.normalTexture),'normal'));
        words.push('_NORMALMAP');
    }
    if(sg){
        scalar('WorkflowMode',0);
        words.push('_SPECULAR_SETUP');
        const [r,g,b]=sg.specularFactor;
        yaml=yaml.replace(/- _SpecColor: .*/,'- _SpecColor: {r: '+r+', g: '+g+', b: '+b+', a: 1}');
        if(sg.specularGlossinessTexture){
            assign('SpecGlossMap',texture(key+'_SpecGloss',image(sg.specularGlossinessTexture),'spec'));
            words.push('_METALLICSPECGLOSSMAP');
        }
    }
    // Brick/concrete use a second UV set for their masks. Do not sample those
    // with the tiled albedo coordinates, or the inside becomes almost black.
    if(p?.metallicRoughnessTexture && id!==9 && id!==8 && !(id===20&&k===1)){
        // GLB R=AO G=roughness B=metal. URP R=metal G=AO A=smoothness.
        const file=key+'_Mask.png';
        fs.writeFileSync(stage+'/'+file,image(p.metallicRoughnessTexture));
        const guid=meta(textures+file,texMeta.slice(texMeta.indexOf('TextureImporter:'))
            .replace('sRGBTexture: 1','sRGBTexture: 0').replace(/wrap([UVW]): 1/g,'wrap$1: 0')
            .replace('mipBias: -0.45','mipBias: 0'));
        assign('MetallicGlossMap',guid);assign('OcclusionMap',guid);
        words.push('_METALLICSPECGLOSSMAP','_OCCLUSIONMAP');
        fs.writeFileSync(stage+'/'+key+'.factor',String(p.metallicFactor??1));
    }else if(m.occlusionTexture && id!==9 && id!==8 && !(id===20&&k===1)){
        assign('OcclusionMap',texture(key+'_AO',image(m.occlusionTexture),'linear'));
        words.push('_OCCLUSIONMAP');
    }
    if(m.alphaMode==='MASK'){
        scalar('AlphaClip',1);scalar('Cutoff',m.alphaCutoff??.5);
        words.push('_ALPHATEST_ON');
        yaml=yaml.replace('RenderType: Opaque','RenderType: TransparentCutout')
            .replace('m_CustomRenderQueue: -1','m_CustomRenderQueue: 2450');
    }
    if(m.alphaMode==='BLEND'){
        scalar('Surface',1);scalar('ZWrite',0);scalar('SrcBlend',5);scalar('DstBlend',10);
        scalar('DstBlendAlpha',10);scalar('BlendModePreserveSpecular',0);
        words.push('_SURFACE_TYPE_TRANSPARENT');
        yaml=yaml.replace('RenderType: Opaque','RenderType: Transparent').replace('m_CustomRenderQueue: -1','m_CustomRenderQueue: 3000')
            .replace('  - MOTIONVECTORS','  - MOTIONVECTORS\n  - ShadowCaster\n  - DepthOnly');
    }
    if(words.length)yaml=yaml.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - '+words.sort().join('\n  - '));
    const file=materials+key+'.mat';
    fs.writeFileSync(file,yaml);
    meta(file,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n');
}
module.exports=material;
