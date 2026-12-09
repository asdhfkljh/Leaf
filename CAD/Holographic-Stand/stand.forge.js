// 穿板式光轴展示架概念模型；所有尺寸 mm，Z 为高度。
// 锁紧环及脚垫仅为尺寸示意，孔公差和结构须按实物与负载确认。
const parts=[];
const chrome='#aeb8be', acrylic='#b7dfe5', collar='#68747b', rubber='#292d30';
function add(name,s,c){parts.push({name,shape:s.color(c)})}
function disk(r,h){return circle2d(r,64).extrude(h)}
function panel(){
 let p=roundedRect(450,400,8).extrude(10);
 for(const x of [-195,195]) for(const y of [-170,170]) p=p.subtract(disk(8.25,12).translate(x,y,-1));
 return p;
}
function ring(){return disk(14,10).subtract(disk(8.1,12).translate(0,0,-1))}
for(const x of [-195,195]) for(const y of [-170,170]){
 add(`实心光轴 Ø16 × 1290 (${x},${y})`,disk(8,1290).translate(x,y,10),chrome);
 add(`脚垫 Ø35 × 10 (${x},${y})`,disk(17.5,10).translate(x,y,0),rubber);
 for(const z of [40,60,630,650,1270,1290])
  add(`锁紧环 Ø16 (${x},${y}) z=${z}`,ring().translate(x,y,z),collar);
}
for(const z of [50,640,1280]) add(`亚克力板 450 × 400 × 10 z=${z}`,panel().translate(0,0,z),acrylic);
return parts;
