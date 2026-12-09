// Holographic display stand, millimetres. Z is vertical; ground is Z=0.
// Concept only: verify load, bracing, anchoring and hardware before fabrication.
const parts=[];
const steel='#aeb7bf', acrylic='#b9e5ec', dark='#343b40', brace='#7f8991';
function add(name,shape,color=steel){parts.push({name,shape:shape.color(color)})}
function rod(length,r=10){return circle2d(r,48).extrude(length)}
function box(w,d,h){return roundedRect(w,d,1).extrude(h)}
// Four solid diameter-20 mm vertical steel shafts, from foot to tabletop underside.
for(const x of [-180,180]) for(const y of [-155,155]){
 add(`Vertical shaft ${x} ${y}`,rod(1280).translate(x,y,10));
 add(`Foot pad ${x} ${y}`,rod(10,22).translate(x,y,0),dark);
 // Conceptual split collars; actual clamping hardware must match shaft and mounts.
 for(const z of [70,600,1255]) add(`Shaft collar ${x} ${y} ${z}`,rod(20,17).subtract(rod(22,10.1).translate(0,0,-1)).translate(x,y,z),dark);
}
// Longitudinal crossbars and side crossbars, at foot and upper rail levels.
for(const z of [80,610,1265]){
 for(const y of [-155,155]) add(`Crossbar X ${y} ${z}`,rod(360,8).rotate([0,1,0],90).translate(-180,y,z));
 for(const x of [-180,180]) add(`Crossbar Y ${x} ${z}`,rod(310,8).rotate([1,0,0],-90).translate(x,-155,z));
}
// Rear diagonal X-braces: straight bars between collar levels.
const dx=360,dz=530,L=Math.sqrt(dx*dx+dz*dz),a=Math.atan2(dx,dz)*180/Math.PI;
add('Rear diagonal left to right',rod(L,5).rotate([0,1,0],a).translate(-180,155,80),brace);
add('Rear diagonal right to left',rod(L,5).rotate([0,1,0],-a).translate(180,167,80),brace);
// 10 mm clear acrylic panel: 400 x 350 mm; top face at 1300 mm.
add('Acrylic shelf 400 x 350 x 10',box(400,350,10).translate(0,0,1290),acrylic);
return parts;
