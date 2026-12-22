// Repack BGRA pixels from System.Drawing without premultiplying the smoothness channel.
const fs=require('node:fs');
const path=process.argv[2],factor=Number(process.argv[3]);
const pixels=fs.readFileSync(path);
for(let i=0;i<pixels.length;i+=4){
    const metal=pixels[i],rough=pixels[i+1],ao=pixels[i+2];
    pixels[i]=0;pixels[i+1]=ao;pixels[i+2]=Math.round(metal*factor);pixels[i+3]=255-rough;
}
fs.writeFileSync(path,pixels);
