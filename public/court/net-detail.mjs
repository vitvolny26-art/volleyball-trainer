// Visual hardware uses the same canonical metre coordinates and net heights
// as geometry.mjs. No collider, scoring or player coordinates are modified.
export const NET_MATERIALS=Object.freeze({
 steel:{color:'#737f88',metalness:.78,roughness:.32},polished:{color:'#b8c4cc',metalness:.88,roughness:.24},
 darkMetal:{color:'#293641',metalness:.68,roughness:.42},rubber:{color:'#252e36',roughness:.91},
 pad:{color:'#176785',roughness:.72,fabric:true},padShade:{color:'#11465d',roughness:.8,fabric:true},
 strap:{color:'#223b4a',roughness:.94,fabric:true},tape:{color:'#eeeae0',roughness:.85,fabric:true},
 navy:{color:'#244d7b',roughness:.84,fabric:true},stitch:{color:'#9dabb3',roughness:.92},
 cord:{color:'#343b3f',roughness:.94},knot:{color:'#454c4f',roughness:.91},
 cable:{color:'#bdc6ca',metalness:.65,roughness:.38},red:{color:'#d83b32',roughness:.55},
 white:{color:'#f6f1e7',roughness:.55}
});
const rod=(a,b,r,material,kind)=>({a,b,r,material,kind});
const cylinder=(x,y,z,r,h,material,kind)=>rod([x,y-h/2,z],[x,y+h/2,z],r,material,kind);
const box=(x,y,z,w,h,l,material,kind)=>({x,y,z,w,h,l,material,kind});
export function netDetails(d,c){
 const n=d.net,rods=[],boxes=[],knots=[];
 const cordR=.002;
 // Cylindrical woven cord, 10cm pitch. Knots are actual separate joins.
 const columns=Math.round((n.maxX-n.minX)/c.mesh),rows=Math.round(c.netDepth/c.mesh);
 for(let i=0;i<=columns;i++){
  const x=n.minX+i*c.mesh;
  rods.push(rod([x,n.bottom,0],[x,n.top,0],cordR,'cord','mesh-v'));
  for(let j=0;j<=rows;j++)knots.push({x,y:n.bottom+j*c.mesh,z:0,r:.0032,material:'knot'});
 }
 for(let j=0;j<=rows;j++){
  const y=n.bottom+j*c.mesh;
  rods.push(rod([n.minX,y,0],[n.maxX,y,0],cordR,'cord','mesh-h'));
 }
 // Off-white synthetic canvas top tape, dark blue edging and reinforced bottom.
 // Edges are kept below the legal top plane.
 for(const [y,mat] of [[n.top-c.tape/2,'tape'],[n.bottom+c.tape/2,'navy']]){
  boxes.push(box(0,y,0,c.netLength,c.tape,.018,mat,'tape'));
  for(const sign of [-1,1])for(const edge of [-1,1]){
   const yy=y+edge*(c.tape/2-.007);
   boxes.push(box(0,yy,sign*.010,c.netLength,.009,.002,mat==='tape'?'navy':'tape','binding'));
   // Short stitches on both faces rather than another broad painted line.
   for(let i=0;i<columns;i+=2){
    const x=n.minX+(i+.5)*c.mesh;
    rods.push(rod([x-.022,yy-edge*.013,sign*.012],[x+.022,yy-edge*.013,sign*.012],.0008,'stitch','stitch'));
   }
  }
 }
 for(const sign of [-1,1]){
  const x=sign*(c.width/2-c.line/2);
  boxes.push(box(x,n.bottom+c.netDepth/2,0,c.line,c.netDepth,.020,'tape','sideline-tape'));
  boxes.push(box(sign*(c.netLength/2-.014),n.bottom+c.netDepth/2,0,.028,c.netDepth,.020,'navy','side-binding'));
 }
 for(const p of d.posts){
  const side=Math.sign(p.x),x=p.x,h=p.height,outer=x+side*.075;
  rods.push(cylinder(x,h/2,0,.056,h,'steel','post'),cylinder(x,h-.018,0,.061,.036,'rubber','cap'));
  rods.push(cylinder(x,.055,0,.079,.11,'darkMetal','base-collar'));
  // Safety cover is a round foam jacket, with padded end bands, fixing straps
  // and sewn vertical seams visible from either court side.
  rods.push(cylinder(x,.88,0,.145,1.70,'pad','pad'));
  rods.push(cylinder(x,.045,0,.151,.08,'padShade','pad-edge'),cylinder(x,1.715,0,.151,.060,'padShade','pad-edge'));
  for(const y of [.30,1.39]){
   rods.push(cylinder(x,y,0,.149,.052,'strap','pad-strap'));
   for(const z of [-.152,.152])boxes.push(box(x,y,z,.075,.036,.012,'darkMetal','strap-buckle'));
  }
  for(const a of [Math.PI*.25,Math.PI*.75,Math.PI*1.25,Math.PI*1.75]){
   const sx=x+.145*Math.cos(a),sz=.145*Math.sin(a);
   rods.push(rod([sx,.105,sz],[sx,1.68,sz],.002,'padShade','pad-seam'));
  }
  for(const y of [n.top,n.bottom]){
   // Tension cable terminates at a shackle and runs through an adjuster.
   const edge=side*c.netLength/2;
   rods.push(rod([edge,y,0],[x-side*.057,y,0],.0045,'cable','tension'));
   const ax=x-side*.19;
   rods.push(rod([ax-side*.075,y,0],[ax+side*.075,y,0],.018,'polished','turnbuckle'));
   rods.push(cylinder(x,y,0,.069,.045,'polished','adjust-collar'));
   boxes.push(box(outer,y,0,.04,.075,.085,'darkMetal','shackle'));
  }
  // Visible adjustment winch outside the court, crank grip and mounting screws.
  const wy=Math.max(1.85,n.top-.31),wz=-.08;
  boxes.push(box(outer,wy,wz,.09,.19,.11,'darkMetal','winch-body'));
  rods.push(rod([outer,wy,wz-.065],[outer,wy,wz+.065],.045,'steel','winch-drum'));
  rods.push(rod([outer,wy,wz-.075],[outer+side*.115,wy+.05,wz-.075],.009,'polished','winch-crank'));
  rods.push(rod([outer+side*.115,wy+.05,wz-.075],[outer+side*.115,wy+.05,wz-.153],.018,'rubber','crank-grip'));
  for(const yy of [wy-.069,wy+.069])rods.push(rod([outer,yy,wz-.065],[outer,yy,wz-.077],.011,'polished','fastener'));
 }
 for(const a of d.antennas){
  rods.push(rod([a.x,a.bottom,.013],[a.x,n.top,.013],c.antennaDiameter/2,'white','antenna'));
  for(let i=0;i<8;i++)rods.push(rod([a.x,n.top+i*.1,.013],[a.x,n.top+(i+1)*.1,.013],c.antennaDiameter/2,i%2?'white':'red','antenna-stripe'));
 }
 return {rods,boxes,knots};
}
// Small deterministic woven texture with fine warp/weft relief. Not a decal
// of a flat net: materials sit on the physical cloth, padding and threads.
export function fabricPixels(size=64){
 const out=new Uint8Array(size*size*4);
 for(let y=0;y<size;y++)for(let x=0;x<size;x++){
  const warp=Math.sin(x*Math.PI/2),weft=Math.sin(y*Math.PI/2),woven=(warp+weft)*5+((x+y)%2?2:-2);
  const i=4*(y*size+x),v=Math.max(0,Math.min(255,229+woven));
  out[i]=out[i+1]=out[i+2]=v;out[i+3]=255;
 }
 return out;
}
