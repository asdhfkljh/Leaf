// 光轴十字夹组装置物架，单位 mm，Z 向上。
// 示意：连接件外形与孔距按假设绘制，采购前必须核对实物图纸与承载。
const parts=[];
const chrome='#b2bcc4', clamp='#737e87', acrylic='#b9e5ec', foot='#303a40';
function add(name,s,c=chrome){parts.push({name,shape:s.color(c)})}
function rod(l,r=6){return circle2d(r,48).extrude(l)}
function block(w,d,h){return roundedRect(w,d,1).extrude(h)}
// 立杆轴线 360 × 310；四根 φ12 实心光轴，每根 1280。
for(const x of [-180,180]) for(const y of [-155,155]){
 add(`立杆 ${x} ${y}`,rod(1280).translate(x,y,10));
 add(`底脚 ${x} ${y}`,rod(10,19).translate(x,y,0),foot);
}
// 双孔十字夹示意：竖孔与水平孔平行错层，中心距18。
// 每个夹具均独立显示，竖杆穿过竖孔、横杆穿过另一孔。
function xClamp(x,y,z){
 const sy=y<0?1:-1, cy=y+sy*9;
 const solid=block(30,42,28).translate(x,cy,z-14);
 const vertical=rod(32,6.15).translate(x,y,z-16);
 const horizontal=rod(34,6.15).rotate([0,1,0],90).translate(x-17,y+sy*18,z);
 return solid.subtract(vertical).subtract(horizontal);
}
function yClamp(x,y,z){
 const sx=x<0?1:-1, cx=x+sx*9;
 const solid=block(42,30,28).translate(cx,y,z-14);
 const vertical=rod(32,6.15).translate(x,y,z-16);
 const horizontal=rod(34,6.15).rotate([1,0,0],-90).translate(x+sx*18,y-17,z);
 return solid.subtract(vertical).subtract(horizontal);
}
// 三层框架，两个方向的夹具上下错开 35 mm，避免同一立杆上的夹具重叠。
for(const z of [110,620,1260]){
 for(const y of [-155,155]){
  const sy=y<0?1:-1;
  add(`横向光轴 ${y} ${z}`,rod(390).rotate([0,1,0],90).translate(-195,y+sy*18,z));
  for(const x of [-180,180]) add(`十字夹 X ${x} ${y} ${z}`,xClamp(x,y,z),clamp);
 }
 for(const x of [-180,180]){
  const sx=x<0?1:-1;
  add(`纵向光轴 ${x} ${z}`,rod(340).rotate([1,0,0],-90).translate(x+sx*18,-170,z-35));
  for(const y of [-155,155]) add(`十字夹 Y ${x} ${y} ${z}`,yClamp(x,y,z-35),clamp);
 }
}
// 台面垫块为固定方案示意，实际应选适配圆杆的夹托并固定面板。
for(const x of [-120,120]) for(const y of [-137,137])
 add(`台面支托 ${x} ${y}`,block(25,25,24).translate(x,y,1266),clamp);
add('透明亚克力台面 400 x 350 x 10',block(400,350,10).translate(0,0,1290),acrylic);
return parts;
