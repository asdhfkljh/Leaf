// 可移动单层台面，光轴底框与刹车脚轮。示意模型；脚轮、配重和连接件均待工程核验。
const parts=[];
const chrome='#b5c0c8', acrylic='#a8d8e1', clamp='#68747b', rubber='#292e33', ballast='#9a958e';
function add(n,s,c=chrome){parts.push({name:n,shape:s.color(c)})}
function disk(r,h){return circle2d(r,48).extrude(h)}
function box(w,d,h){return roundedRect(w,d,1).extrude(h)}
function ring(){return disk(14,10).subtract(disk(8.1,12).translate(0,0,-1))}
function xrod(l,x,y,z){return disk(8,l).rotate([0,1,0],90).translate(x,y,z)}
function yrod(l,x,y,z){return disk(8,l).rotate([1,0,0],-90).translate(x,y,z)}
for(const x of [-160,160]) for(const y of [-135,135]){
 add('竖直实心轴 Ø16×1150',disk(8,1150).translate(x,y,150));
 for(const z of [1270,1290]) add('顶板锁紧环',ring().translate(x,y,z),clamp);
 // X 轴夹示意：立轴和横轴偏心穿过。
 for(const z of [150,650]) add('立轴横轴十字夹示意',box(32,48,30).translate(x,y+(y<0?10:-10),z-15),clamp);
}
let p=roundedRect(380,330,8).extrude(10);
for(const x of [-160,160]) for(const y of [-135,135]) p=p.subtract(disk(8.25,12).translate(x,y,-1));
add('单层亚克力板 380×330×10',p.translate(0,0,1280),acrylic);
// 底部横向长杆经过立轴夹；两根侧向长杆与其用错层夹连接。
for(const y of [-115,115]) add('底框横轴 Ø16×650',xrod(650,-325,y,150));
for(const x of [-300,300]){
 add('底框侧轴 Ø16×600',yrod(600,x,-300,115));
 for(const y of [-115,115]) add('水平轴交叉连接夹示意',box(36,36,45).translate(x,y,110),clamp);
 for(const y of [-275,275]){
  add('脚轮杆夹示意',box(40,40,35).translate(x,y,98),clamp);
  add('脚轮竖轴示意',disk(6,48).translate(x,y,62),chrome);
  add('刹车脚轮支架示意',box(34,26,30).translate(x,y,35),clamp);
  add('脚轮 Ø50×20 示意',disk(25,20).rotate([1,0,0],90).translate(x,y+10,25),rubber);
 }
}
// 中层加闭合框，连接件尺寸及抗转能力需依实物确认。
for(const y of [-115,115]) add('中层横轴 Ø16×350',xrod(350,-175,y,650));
for(const x of [-140,140]){
 add('中层侧轴 Ø16×300',yrod(300,x,-150,615));
 for(const y of [-135,135]) add('中层侧轴夹示意',box(48,32,30).translate(x+(x<0?-10:10),y,600),clamp);
}
// 配重轮廓示意：需用独立带锁托架固定在底框，不能直接悬放。
add('低位固定配重概念（非钢底板）',box(230,170,90).translate(0,0,150),ballast);
return parts;
