// node Tools/PackGrass.cjs <directory containing the supplied GLB>
const path=require('path'), {execFileSync}=require('child_process');
const {j,bytes}=require('./ReadSwamp.cjs')(0,path.join(process.argv[2],'/'),['simple_grass_ground_free_low_model']);
const mat=j.materials[0], p=mat.pbrMetallicRoughness;
const color=j.images[j.textures[p.baseColorTexture.index].source].bufferView;
// Keep the source RGB and tangent-space normal. Bake a soft irregular boundary
// into the albedo so the standard URP material can blend into the wet ground.
const decode=`
Add-Type -AssemblyName System.Drawing
$stream=[IO.MemoryStream]::new([Convert]::FromBase64String([Console]::In.ReadToEnd()))
$image=[Drawing.Bitmap]::new($stream)
$bitmap=[Drawing.Bitmap]::new($image.Width,$image.Height,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$g.DrawImageUnscaled($image,0,0)
$g.Dispose()
$rect=[Drawing.Rectangle]::new(0,0,$bitmap.Width,$bitmap.Height)
$data=$bitmap.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,$bitmap.PixelFormat)
$raw=New-Object byte[] ($data.Stride*$bitmap.Height)
[Runtime.InteropServices.Marshal]::Copy($data.Scan0,$raw,0,$raw.Length)
$bitmap.UnlockBits($data)
[Console]::WriteLine([Convert]::ToBase64String($raw))
`;
const encode=`
Add-Type -AssemblyName System.Drawing
$bitmap=[Drawing.Bitmap]::new(1024,1024,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$rect=[Drawing.Rectangle]::new(0,0,1024,1024)
$raw=[Convert]::FromBase64String([Console]::In.ReadToEnd())
$data=$bitmap.LockBits($rect,[Drawing.Imaging.ImageLockMode]::WriteOnly,$bitmap.PixelFormat)
[Runtime.InteropServices.Marshal]::Copy($raw,0,$data.Scan0,$raw.Length)
$bitmap.UnlockBits($data)
$out=[IO.MemoryStream]::new()
$bitmap.Save($out,[Drawing.Imaging.ImageFormat]::Png)
[Console]::Write([Convert]::ToBase64String($out.ToArray()))
`;
const run=(code,input)=>Buffer.from(execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"$ErrorActionPreference='Stop';"+code],
  {input:input.toString('base64'),maxBuffer:24*1024*1024}).toString().trim(),'base64');

const raw=run(decode,bytes(color));
if(raw.length!==1024*1024*4)throw Error('Expected the 1024-square grass texture');
for(let y=0;y<1024;y++)for(let x=0;x<1024;x++){
  const u=x/512-1,v=y/512-1,i=(y*1024+x)*4;
  const edge=.74+.085*Math.sin(10*u+3*v)*Math.cos(8*v)+.048*Math.sin(19*v-14*u)
    +.027*Math.cos(35*u+24*v)+.06*(raw[i+1]/255-.5);
  const a=Math.max(0,Math.min(1,.5+(edge-Math.hypot(u,v))/.30));
  raw[i+3]=Math.round(255*a*a*(3-2*a));
}
const png=run(encode,raw);
mat.alphaMode='BLEND';
p.metallicRoughnessTexture=undefined;
p.roughnessFactor=.87;
require('./SwampMaterials.cjs')(41,0,mat,j,k=>k===color?png:bytes(k));

