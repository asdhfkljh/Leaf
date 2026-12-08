// DJI Mic Mini TX, Infinity Black. Millimetres. Front +Z, microphone +Y.
// Nominal assembled envelope from https://www.dji.com/mic-mini/specs
// Photo-derived exterior only. No detachable magnet, windscreen or internals.
const parts = [];
const black='#242529', seam='#101115', shell='#343539', metal='#68696d', ink='#babbbd';
function add(name,shape,c=black){parts.push({name,shape:shape.color(c)})}
function pad(w,h,r,t){return roundedRect(w,h,r).extrude(t)}
function disc(r,t){return circle2d(r,48).extrude(t)}
// Superellipse sections retain the slight crown along each side.
function section(w,h,n=4.7){
  return polygon(Array.from({length:96},(_,i)=>{
    const a=i*Math.PI/48, x=Math.cos(a), y=Math.sin(a);
    const k=Math.pow(Math.abs(x)**n+Math.abs(y)**n,-1/n);
    return [w*x*k/2,h*y*k/2];
  }))
}
function skin(rows){return loft(rows.map(([z,w,h])=>section(w,h)),rows.map(r=>r[0]))}
add('Rear cover',skin([[4.62,22,22],[4.74,23.7,24],[5.04,24.9,25.3],[5.48,25.45,25.82],[5.72,25.5,25.86]]))
add('Case joint',pad(24.95,25.3,5.4,.15).translate(0,0,5.72),seam)
const body=skin([[5.85,25.48,25.8],[6.2,25.68,26],[7.6,25.75,26.05746],[10.2,25.74,26.04],[12.3,25.52,25.84],[13.45,25.1,25.45],[14.12,24.4,24.8],[14.65,23.15,23.55],[15,21.45,21.9],[15.23,18.5,19],[15.38,13.8,14.1]])
const bevel=polygon([[-22,10.8],[0,16.5],[0,21],[-22,21]]).extrude(50).translate(0,0,-25).rotate([1,0,0],90).rotate([0,0,1],-30)
add('Faceted enclosure',body.subtract(bevel).subtract(top(pad(9.21,3.46,1.7,1),12.56)),shell)
// Slanted DJI lettering, paths in the plane of the face.
function mark(name,pts){
  add(name,polygon(pts.map(([x,y])=>[x+.27*y+3.45,y])).extrude(.91).translate(0,0,15.05),ink)
}
mark('d',[[-5.2,-1.52],[-5.65,-1.36],[-5.82,-.98],[-5.82,.95],[-5.65,1.36],[-5.26,1.54],[-2.02,1.54],[-2.02,.77],[-3.49,.77],[-3.71,.56],[-3.71,-.54],[-3.5,-.75],[-1.68,-.75],[-1.68,2.87],[-.03,2.87],[-.03,-.85],[-.22,-1.31],[-.68,-1.52]])
mark('j',[[.33,1.54],[2.06,1.54],[2.06,-1.74],[1.9,-2.29],[1.46,-2.74],[.86,-2.93],[-2.05,-2.93],[-2.05,-1.93],[-.32,-1.93],[.12,-1.75],[.33,-1.34]])
mark('i',[[2.42,1.54],[4.11,1.54],[4.11,-1.52],[2.42,-1.52]])
// Side details. Local X is depth on the left side.
function side(s,y,z,depth,sign=-1){return s.rotate([0,1,0],90*sign).translate(sign*depth,y,z)}
for(const sign of [-1,1]){
  add('LED bezel '+sign,side(pad(3.65,1.62,.8,1.52),10.25,9,10.26,sign),seam)
  add('Status light '+sign,side(pad(3.22,1.21,.6,.26),10.25,9,11.71,sign),sign<0?'#42dc70':'#d0d3d4')
}
for(const [name,y,h] of [['Link',3.55,7.3],['Power',-5.45,5.15]]){
  add(name+' recess',side(pad(3.5,h,1.74,.735),y,9.1,12.59),seam)
  add(name,side(pad(2.94,h-.66,1.46,.35),y,9.1,13.30),'#48494c')
}
function symbol(name,s,y,z){add(name,side(s,y,z,13.64),ink)}
symbol('Power ring',disc(1.04,.035).subtract(disc(.78,.08)).subtract(pad(.78,1,.1,.09).translate(0,.97,0)),-5.5,9.1)
symbol('Power stroke',pad(.27,1.08,.13,.035),-4.85,9.1)
for(const i of [-1,1])symbol('Chain '+i,pad(1.52,2.83,.75,.035).subtract(pad(.94,2.25,.46,.08)),3.55+i*.95,9.1+i*.26)
// Top acoustic grille
function top(s,y){return s.rotate([1,0,0],-90).translate(0,y,9.35)}
add('Microphone rim',top(pad(9.2,3.45,1.7,.38),12.55),black)
add('Acoustic mesh',top(pad(8.65,2.98,1.48,.09),12.92),metal)
const holes=[]
for(let j=-2;j<=2;j++)for(let i=-8;i<=8;i++){
  const x=i*.47+(j%2)*.235
  if(Math.hypot(Math.max(0,Math.abs(x)-2.82),j*.44)<1.29)
    holes.push(circle2d(.168,12).extrude(.025).translate(x,j*.44,0))
}
add('Mesh perforations',top(union(...holes),13.005),seam)
// Spring clip and pivot
add('Clip blade',skin([[0,11.1,24.7],[.18,12.3,25.65],[.52,12.6,25.95],[1.11,12.55,25.87],[1.42,11.85,25.35]]).rotate([1,0,0],-3).translate(0,0,12.35*Math.sin(Math.PI/60)),metal)
add('Pivot saddle',pad(10.1,5.1,1.3,2.75).translate(0,3.47,2),black)
for(const [name,r,w,c] of [['Barrel',1.55,12.6,metal],['Bush',.93,12.74,seam],['Pin',.48,12.82,'#96979a']])
  add(name,disc(r,w).rotate([0,1,0],90).translate(-w/2,3.47,2.51),c)
add('Grip foot',pad(8.6,1.85,.8,2.85).translate(0,-7.6,1.85))
return parts
