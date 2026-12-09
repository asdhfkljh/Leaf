// 单层穿孔亚克力 + 光轴十字夹框架，单位 mm。概念装配，非已核算施工图。
const parts=[];
const metal='#aeb8be', acrylic='#b7dfe5', clamp='#68747b', rubber='#292d30';
function add(name,s,c=metal){parts.push({name,shape:s.color(c)})}
function disk(r,h){return circle2d(r,48).extrude(h)}
function box(w,d,h){return roundedRect(w,d,1).extrude(h)}
function ring(){return disk(14,10).subtract(disk(8.1,12).translate(0,0,-1))}
function xClamp(x,y,z){
 const s=y<0?1:-1;
 return box(30,46,30).translate(x,y+s*10,z-15)
  .subtract(disk(8.15,34).translate(x,y,z-17))
  .subtract(disk(8.15,34).rotate([0,1,0],90).translate(x-17,y+s*20,z));
}
function yClamp(x,y,z){
 const s=x<0?1:-1;
 return box(46,30,30).translate(x+s*10,y,z-15)
  .subtract(disk(8.15,34).translate(x,y,z-17))
  .subtract(disk(8.15,34).rotate([1,0,0],-90).translate(x+s*20,y-17,z));
}
for(const x of [-195,195]) for(const y of [-170,170]){
 add(`立轴 Ø16×1290 ${x},${y}`,disk(8,1290).translate(x,y,10));
 add(`脚垫 Ø35×10 ${x},${y}`,disk(17.5,10).translate(x,y,0),rubber);
 for(const z of [1270,1290]) add(`顶板锁紧环 ${x},${y} z=${z}`,ring().translate(x,y,z),clamp);
}
// 两组横框；两个方向十字夹上下错开 36，以避免各夹具干涉。
for(const z of [120,650]){
 for(const y of [-170,170]){
  const s=y<0?1:-1;
  add(`X横轴 Ø16×420 y=${y} z=${z}`,disk(8,420).rotate([0,1,0],90).translate(-210,y+s*20,z));
  for(const x of [-195,195]) add(`X十字夹 ${x},${y},${z}`,xClamp(x,y,z),clamp);
 }
 for(const x of [-195,195]){
  const s=x<0?1:-1;
  add(`Y横轴 Ø16×370 x=${x} z=${z-36}`,disk(8,370).rotate([1,0,0],-90).translate(x+s*20,-185,z-36));
  for(const y of [-170,170]) add(`Y十字夹 ${x},${y},${z-36}`,yClamp(x,y,z-36),clamp);
 }
}
let shelf=roundedRect(450,400,8).extrude(10);
for(const x of [-195,195]) for(const y of [-170,170]) shelf=shelf.subtract(disk(8.25,12).translate(x,y,-1));
add('唯一亚克力板 450×400×10',shelf.translate(0,0,1280),acrylic);
return parts;
