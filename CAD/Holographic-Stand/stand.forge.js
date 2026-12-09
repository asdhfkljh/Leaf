// 加固版单层置物架概念设计，单位 mm；必须依说明固定底板并核验连接件。
const parts=[];
const steel='#67717a', rodcolor='#b4bfc8', acrylic='#a8d8e1', black='#2b3135', cable='#56616a';
function add(n,s,c=rodcolor){parts.push({name:n,shape:s.color(c)})}
function disk(r,h){return circle2d(r,48).extrude(h)}
function box(w,d,h){return roundedRect(w,d,1).extrude(h)}
function ring(ro,ri,h){return disk(ro,h).subtract(disk(ri,h+2).translate(0,0,-1))}
function segment(a,b,r){
 const [dx,dy,dz]=b.map((v,i)=>v-a[i]); const L=Math.hypot(dx,dy,dz);
 const theta=Math.acos(dz/L)*180/Math.PI, phi=Math.atan2(dy,dx)*180/Math.PI;
 return disk(r,L).rotate([0,1,0],theta).rotate([0,0,1],phi).translate(...a);
}
// 钢底板，预留 4 个 M10 地脚锚固孔，以及 16 个 M6 法兰螺栓孔。
let base=roundedRect(600,550,8).extrude(8);
for(const x of [-275,275]) for(const y of [-250,250]) base=base.subtract(disk(5.5,10).translate(x,y,-1));
for(const x of [-160,160]) for(const y of [-135,135]) for(const dx of [-17,17]) for(const dy of [-17,17])
 base=base.subtract(disk(3.4,10).translate(x+dx,y+dy,-1));
add('钢配重底板 600×550×8',base.translate(0,0,20),steel);
for(const x of [-250,250]) for(const y of [-225,225]) add('防滑脚垫 Ø50×20',disk(25,20).translate(x,y,0),black);
for(const x of [-160,160]) for(const y of [-135,135]){
 add('实心立轴 Ø16×1272',disk(8,1272).translate(x,y,28));
 let flange=box(50,50,12).subtract(disk(8.15,14).translate(0,0,-1));
 for(const dx of [-17,17]) for(const dy of [-17,17]) flange=flange.subtract(disk(3.4,14).translate(dx,dy,-1));
 add('底部夹持法兰示意 50×50×12',flange.translate(x,y,28),steel);
 for(const z of [1270,1290]) add('顶板锁紧环',ring(14,8.1,10).translate(x,y,z),steel);
 // 拉索支耳示意，具体安装点及张紧器需选型。
 for(const z of [200,1050]) add('拉索支耳夹示意',ring(18,8.1,20).translate(x,y,z-10),steel);
}
// 上部唯一台面：孔中心距两侧均30。
let p=roundedRect(380,330,8).extrude(10);
for(const x of [-160,160]) for(const y of [-135,135]) p=p.subtract(disk(8.25,12).translate(x,y,-1));
add('亚克力台面 380×330×10',p.translate(0,0,1280),acrylic);
// 后侧与左右两侧交叉张紧拉索；略微错开以便示意区分。
for(const t of [-1,1]){
 add('后部交叉拉索示意',segment([-160,135+t*5,t<0?200:1050],[160,135+t*5,t<0?1050:200],1.5),cable);
 for(const x of [-160,160]) add('侧面交叉拉索示意',segment([x+t*5,-135,t<0?200:1050],[x+t*5,135,t<0?1050:200],1.5),cable);
}
return parts;
