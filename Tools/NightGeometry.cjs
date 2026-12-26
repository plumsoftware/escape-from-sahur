// Coordinates and component numbers refer to the supplied game-ready exports.
exports.prepare=function(id,a,all,parts,bounds,leaves){
  if(id===21){
    // Keep the architecture and porch. The diorama's terrain would cover the yard.
    if([37,39,46,47,51,52].includes(a.mat))return false;
    // The exported door backs, window inserts and handles are in other material
    // groups. Leaving them in the shell creates invisible barriers after opening.
    const inserts={
      3:[35,36,38,39,40,42,43],7:[8,9,21],24:[2,18,19,27,28,30,32],
      25:[30,33,68,73,74,79,88,92,98,99,102],45:[1]
    }[a.mat];
    if(inserts){
      const groups=parts(a);
      for(const i of inserts)for(const k of groups[i])leaves.set(k,-1);
    }
    if(a.mat===26){
      const components=parts(a);
      // Remove pre-opened leaves. Keep the original panel as an instanced door.
      for(const i of [0,2,3,4,5,6,8,9,10,11,13,14,15,16,18,19,22,27,32])
        for(const k of components[i])leaves.set(k,i===8?1:-1);
      const panel=components[8].map(i=>a.v[i]);
      for(const p of panel){
        const [x,y,z]=p;
        p[0]=(x-z)*Math.SQRT1_2;
        p[2]=(x+z)*Math.SQRT1_2;
      }
      const [[x,X],[y,Y],[z,Z]]=bounds(panel);
      for(const p of panel){
        p[0]=(p[0]-x)/(X-x)-.5;
        p[1]=(p[1]-y)/(Y-y);
        p[2]=(p[2]-(z+Z)/2)*.054/(Z-z);
      }
    }
    a.v.forEach((p,i)=>{
      if(leaves.has(i))return;
      p[0]*=6.6;
      p[1]=(p[1]-.354)*5.1;
      p[2]*=6.6;
    });
    return true;
  }
  if(id===27&&all.indexOf(a)>1)return false;
  for(const p of a.v){
    const [x,y,z]=p;
    switch(id){
      case 22:p.splice(0,3,(x-.08)*.85,y*.85,z*.85);break;
      case 23:p.splice(0,3,x*.94,(y+.03)*.94,(z-7)*.94);break;
      case 24:p.splice(0,3,(.85*x-.527*z)*.001,y*.001,(.527*x+.85*z)*.001);break;
      case 25:p.splice(0,3,(.73-z)*.88,(y+.215)*.88,(x-.09)*.88);break;
      case 26:p.splice(0,3,x*1.35,y*1.35,z*1.35);break;
      case 27:p.splice(0,3,x*.26,y*.26,(z+.89)*.26);break;
    }
  }
  return true;
};

exports.houseFace=(tri,mat)=>{
  // Extra layers welded to the shell in the original open-door poses.
  if(mat===45)return false;
  if(mat===7 && tri.every(([x,y,z])=>y>.75&&y<3.36&&(
    x> -2.85&&x< -2.13&&z>-.26&&z<.91&&y<3.13 ||
    x>-.79&&x<-.53&&z> -1.50&&z<-.38 ||
    x>1.91&&x<3.04&&z>-.18&&z<.34)))return false;
  if(mat===7 && tri.every(([x,y,z])=>y>.75&&y<3.02&&(
    x> -6.26&&x< -5.43&&z>2.73&&z<3.56 ||
    x>1.60&&x<1.76&&z>3.67&&z<4.78 ||
    x>1.78&&x<1.85&&z>8.69&&z<9.88)))return false;
  if((mat===2||mat===3) && tri.every(([x,y,z])=>y>3.9&&y<6.18&&(
    x> -5.2&&x< -4.12&&z> -1.88&&z< -1.45 ||
    x>8.37&&x<8.44&&z>.78&&z<1.89)))return false;
  // Built-in kitchen, including the refrigerator and adjoining pantry.
  if(mat===48)return false;
  if(tri.every(([x,y,z])=>x>=1.949&&x<=5.506&&y>=.757&&y<=3.64&&z>=5.255&&z<=8.38)
     && tri.some(p=>p[1]>.8&&p[1]<3.62)){
    const perimeter=tri.every(p=>p[0]<1.952)||tri.every(p=>p[0]>5.503)||
      tri.every(p=>p[2]<5.258)||tri.every(p=>p[2]>8.37);
    if(!perimeter||mat===35||mat===36)return false;
  }
  const wall=tri.every(([x])=>Math.abs(x+4.15)<.01||Math.abs(x-1.786)<.005) ||
    tri.every(([,y,z])=>Math.abs(z-10.78)<.01||Math.abs(z-5.21)<.01);
  if(!wall && tri.some(p=>p[1]>.8&&p[1]<3.6) && tri.every(([x,y,z])=>
    y>=.748&&y<=3.64&&(
      x>=-4.16&&x<=1.79&&z>=9.36&&z<=10.79||
      x>=-4.16&&x<=-1.7&&z>=5.20&&z<=6.9||
      x>=.75&&x<=1.79&&z>=7.15&&z<=8.46)))return false;
  // The arched insert of the south double door is welded to the wall.
  if(mat===7 && tri.every(([x,y,z])=>x>.42&&x<1.54&&z>-.42&&z<-.26&&y>.75&&y<3.36))return false;
  return !tri.some(([x,y,z])=>Math.abs(x)>9.2||z< -7.5||z>11.65||y< -1.84)
    && !tri.every(p=>p[1]<.004);
};

// Extend the original tile UVs under the footprints left open by the export.
exports.kitchenFinish=groups=>{
  const {v,indices}=groups.get(300);
  function patch(x,z,X,Z){
    const start=v.length;
    for(const [a,b] of [[x,z],[x,Z],[X,Z],[X,z]])
      v.push([a,.7580872,b,2.431+(a+4.14681)*.585,13.313+(b-8.55566)*.857]);
    for(const i of [0,1,2,0,2,3])indices.push(start+i);
  }
  patch(-4.14681,9.90451,-2.36049,10.77945);
  patch(-1.12101,9.90451,.66531,10.77945);
  patch(.66531,10.34198,1.78632,10.77945);
  patch(1.95037,7.49845,5.50479,8.37338);
  // Continue the tiled backing a few mm behind the surviving wall faces.
  const wall=groups.get(330);
  function lining(x,z,X,Z){
    const n=wall.v.length,span=Math.hypot(X-x,Z-z);
    wall.v.push([x,.758,z,0,0],[x,1.98,z,0,1.2],[X,1.98,Z,span*.76,1.2],[X,.758,Z,span*.76,0]);
    for(const i of [0,1,2,0,2,3])wall.indices.push(n+i);
  }
  lining(1.944,7.25,1.944,8.38);
  lining(5.511,8.38,5.511,5.25);
  lining(1.944,8.38,5.511,8.38);
};

// Separate the scanned seat from the loose heap to its side, omitting the street.
exports.sofaFace=tri=>{
  const [x,y,z]=tri.reduce((s,p)=>s.map((v,k)=>v+p[k]/3),[0,0,0]);
  if(y<-.018||z<-.64||z>.79||x< -1.24||x>2.31)return -1;
  return x>1.23?1:0;
};

// Remove the two detached ground-level slabs at the west side of the house.
// Preserve reverse winding so walls still render from both rooms.
exports.finishShell=groups=>{
  const seen=new Set();
  for(const [key,part] of groups){
    if(key%10)continue;
    const {v,indices}=part,keep=[];
    for(let i=0;i<indices.length;i+=3){
      const ids=indices.slice(i,i+3),face=ids.map(k=>v[k]);
      if((key===20||key===100)&&face.every(([x,y,z])=>y<.04&&y>-.01&&(
        x>=-8.14&&x<=-5.08&&z>=-3.32&&z<=-2.29||
        x>=-7.79&&x<=-6.92&&z>=-.55&&z<=2.53)))continue;
      const pts=face.map(p=>p.slice(0,3).map(Math.fround).join(','));
      const id=pts.map((_,j)=>pts.slice(j).concat(pts.slice(0,j)).join(';')).sort()[0];
      if(seen.has(id))continue;
      seen.add(id);
      keep.push(...ids);
    }
    part.indices=keep;
  }
  // Separate tile backing from the plaster, keeping the offset behind the tiles.
  const lining=groups.get(330).v;
  for(const p of lining.slice(-12)){
    if(Math.abs(p[0]-1.944)<.0001)p[0]=1.93;
    if(Math.abs(p[0]-5.511)<.0001)p[0]=5.525;
    if(Math.abs(p[2]-8.38)<.0001)p[2]=8.394;
  }
};
