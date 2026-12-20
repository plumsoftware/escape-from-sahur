// Original additive and filtered-noise score. Run from the project root using Node.
import fs from 'node:fs';
import {createHash} from 'node:crypto';
const base='Assets/EscapeFromSahur/Sound', rate=48000, tau=2*Math.PI;
const guid=p=>createHash('sha256').update('tide-v1/'+p).digest('hex').slice(0,32);
function folder(path){
  fs.mkdirSync(path,{recursive:true});
  if(!fs.existsSync(path+'.meta')) fs.writeFileSync(path+'.meta','fileFormatVersion: 2\nguid: '+guid(path)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n');
}
folder(base);
let state=131;
function noise(){state=(Math.imul(state,1664525)+1013904223)>>>0;return state/2147483648-1;}
const sine=(hz,t)=>Math.sin(tau*hz*t);
function render(name,index,loop){
  const music=name.startsWith('Music.'), ambient=name.startsWith('Amb.');
  const metal=/metal|alarm|can_|phone|wrench|bell|bolt|coil|cell|chain|grate|pipe|dial/.test(name);
  const glass=/glass/.test(name), strike=/strike/.test(name), step=/step|sprint/.test(name);
  const breath=/breath|wind|rain|water|whisper|indoor|dash/.test(name);
  const door=/door|wardrobe|drawer|timber|pump/.test(name);
  const electronic=/UI|switch|radio|power|lamp|code|boat/.test(name);
  const seconds=music?(loop?8:4):loop?3:step?.34:strike?1.95:/ring|capture|thunder|arrive/.test(name)?1.5:door?.72:glass?.65:electronic?.23:.43;
  const length=Math.floor(rate*seconds), channels=music?2:1, samples=new Float32Array(length*channels);
  const minor=[1,1.05946,1.1892,1.33484,1.4983,1.5874,1.7818,2];
  const root=55*minor[guid(name).charCodeAt(1)%8];
  const pitch=(.94+.032*index+noise()*.025)*root;
  const chase=/chase|defeat/.test(name), near=/near/.test(name);
  const pulse=chase?.25:near?.5:1;
  let low=0,mid=0,slow=0,peak=.001;
  for(let i=0;i<length;i++){
    const t=i/rate, u=i/length, white=noise();
    low+=.032*(white-low); mid+=.27*(white-mid); slow+=.005*(white-slow);
    const transient=Math.exp(-100*t), decay=Math.exp(-5*u);
    const grain=(mid-low)*.44;
    for(let c=0;c<channels;c++){
      let v=0;
      if(music){
        const beat=Math.floor(t/pulse), phase=t%pulse;
        const chord=[0,4,2,1,7,5,4,1][(beat+c*2)%8];
        const f=pitch*minor[chord]*(chase?1:2);
        v=.34*sine(pitch/2,t)+.17*sine(pitch*(1+c*.006),t)+.09*sine(pitch*1.4983,t);
        v+=Math.min(1,phase*80)*Math.exp(-phase*4)*(sine(f,phase)*.24+sine(f*2.013,phase)*.09);
        v+=slow*.45+(chase?.3:near?.14:.03)*sine(45+70*Math.exp(-phase*24),phase)*Math.exp(-phase*13);
        v*=.72+.24*sine(.375,t+c*.45);
      }else if(strike){
        for(const [ratio,a,s] of [[1,.6,2],[2.013,.32,2.4],[2.74,.22,4],[4.12,.13,6],[6.71,.12,9]])
          v+=a*sine(164*ratio,t)*Math.exp(-s*t);
        v+=mid*transient;
      }else if(breath){
        v=(/rain|water/.test(name)?grain*.65+low:slow*3+low*.28)*(.6+.25*sine(/sprint/.test(name)?2:1,t)+.1*sine(3,t));
        if(/water/.test(name)) v+=.07*sine(670+90*(t%.5),t%.5)*Math.exp(-20*(t%.5));
      }else if(step){
        v=(sine(pitch*(1.7-.85*u),t)*.48+low*1.4)*decay+grain*Math.exp(-52*t);
        v+=(metal?.24*sine(pitch*6.2,t):.25*mid)*Math.exp(-42*Math.abs(t-.09));
        if(/rug/.test(name)) v*=.5;
      }else if(glass || metal){
        const z=/alarm|phone/.test(name)?t%.2:t;
        const f=glass?pitch*13:pitch*5;
        v=(sine(f,z)+.47*sine(f*1.477,z)+.31*sine(f*2.51,z))*.36*Math.exp(-z*(glass?7:12));
        v+=(white*.28+low)*Math.exp(-z*75);
        if(/chain|grate/.test(name)) v+=grain*(.6+.5*sine(19,t));
      }else if(door){
        v=low*decay+grain*transient+.19*sine(pitch*2.5+16*sine(5,t),t)*Math.sin(Math.PI*u);
        v+=.5*sine(79,t)*Math.exp(-90*Math.abs(t-.55));
      }else if(electronic){
        v=(.48*sine(pitch*(/fail|error/.test(name)?3:7),t)+.22*sine(pitch*10.5,t))*decay+mid*transient;
      }else{
        v=(slow*7+.32*sine(pitch*(1.4-.7*u),t)+grain*.5)*decay;
        if(loop) v=(.18*sine(pitch,t)+low)*(.48+.42*sine(2,t));
      }
      v*=Math.min(1,t/(loop?.12:.002),(seconds-t)/(loop?.12:.035));
      samples[i*channels+c]=v; peak=Math.max(peak,Math.abs(v));
    }
  }
  const wav=Buffer.alloc(44+samples.length*2);
  wav.write('RIFF'); wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);
  wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);wav.writeUInt16LE(channels,22);
  wav.writeUInt32LE(rate,24);wav.writeUInt32LE(rate*channels*2,28);wav.writeUInt16LE(channels*2,32);
  wav.writeUInt16LE(16,34);wav.write('data',36);wav.writeUInt32LE(wav.length-44,40);
  for(let i=0;i<samples.length;i++) wav.writeInt16LE(Math.round(samples[i]*24400/peak),44+i*2);
  return wav;
}
for(const row of fs.readFileSync('EscapeFromSahur/data/cues.csv','utf8').trim().split(/\r?\n/).slice(1)){
  const [name,count,,repeat]=row.split(',');
  const dir=base+'/'+name.split('.')[0];
  folder(dir);
  for(let i=0;i<Number(count);i++){
    const path=dir+'/'+name+'_'+i+'.wav';
    const wav=render(name,i,repeat==='1');
    if(!fs.existsSync(path)) fs.writeFileSync(path,wav,{flag:'wx'});
    if(!fs.existsSync(path+'.meta')) fs.writeFileSync(path+'.meta','fileFormatVersion: 2\nguid: '+guid(path)+'\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: '+(name.startsWith('Music.')?1:0)+'\n    sampleRateSetting: 0\n    sampleRateOverride: 48000\n    compressionFormat: 1\n    quality: 0.48\n    conversionMode: 0\n    preloadAudioData: 1\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 1\n');
  }
}
