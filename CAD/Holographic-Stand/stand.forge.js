// 参考图：四立杆、上/下两圈光轴框、单层穿孔亚克力、杆端四脚轮。单位 mm。
// 夹具和脚轮接头为示意，承重与稳定性尚未验证。
const parts=[];
const metal='#b5c0c8', acrylic='#abdce4', clamp='#727c84', rubber='#2c3135';
function add(n,s,c=metal){parts.push({name:n,shape:s.color(c)})}
function disk(r,h){return circle2d(r,48).extrude(h)}
function box(w,d,h){return roundedRect(w,d,1).extrude(h)}
function ring(){return disk(14,10).subtract(disk(8.1,12).translate(0,0,-1))}
function xrod(l,x,y,z){return disk(8,l).rotate([0,1,0],90).translate(x,y,z)}
function yrod(l,x,y,z){return disk(8,l).rotate([1,0,0],-90).translate(x,y,z)}
function xc(x,y,z){let s=y<0?1:-1;return box(30,46,30).translate(x,y+s*10,z-15).subtract(disk(8.15,34).translate(x,y,z-17)).subtract(disk(8.15,34).rotate([0,1,0],90).translate(x-17,y+s*20,z))}
function yc(x,y,z){let s=x<0?1:-1;return box(46,30,30).translate(x+s*10,y,z-15).subtract(disk(8.15,34).translate(x,y,z-17)).subtract(disk(8.15,34).rotate([1,0,0],-90).translate(x+s*20,y-17,z))}
for(const x of [-160,160]) for(const y of [-135,135]){
 // 脚轮杆端 M8 螺孔轮廓仅示意，未建螺纹。
 add('立轴 Ø16×1220（下端M8螺孔示意）',disk(8,1220).subtract(disk(3.4,22)).translate(x,y,80));
 for(const z of [1270,1290]) add('顶板锁紧环 Ø16',ring().translate(x,y,z),clamp);
 add('脚轮连接螺柱 M8 示意',disk(4,20).translate(x,y,80),clamp);
 add('脚轮转向支架示意',box(34,28,30).translate(x,y,50),clamp);
 add('双刹脚轮 Ø50 示意',disk(25,20).rotate([1,0,0],90).translate(x,y+10,25),rubber);
}
// 上下两圈，X 与 Y 轴夹具交错 35 mm，彼此不共点相撞。
for(const z of [160,1215]){
 for(const y of [-135,135]){
  const sy=y<0?1:-1;
  add('X向光轴 Ø16×350',xrod(350,-175,y+sy*20,z));
  for(const x of [-160,160]) add('十字夹 X',xc(x,y,z),clamp);
 }
 for(const x of [-160,160]){
  const sx=x<0?1:-1;
  add('Y向光轴 Ø16×300',yrod(300,x+sx*20,-150,z-35));
  for(const y of [-135,135]) add('十字夹 Y',yc(x,y,z-35),clamp);
 }
}
let panel=roundedRect(380,330,8).extrude(10);
for(const x of [-160,160]) for(const y of [-135,135]) panel=panel.subtract(disk(8.25,12).translate(x,y,-1));
add('单层亚克力台面 380×330×10',panel.translate(0,0,1280),acrylic);
return parts;
