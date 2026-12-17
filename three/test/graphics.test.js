import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, statSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { Mesh, MeshStandardMaterial, Scene, SkinnedMesh, Vector3 } from 'three';
import { actor, foeKey } from '../game/actor.js';
import { Foe } from '../game/guardians.js';
import { geometry, rig } from '../src/scene.js';

const path=file=>new URL('../../'+file,import.meta.url);
const json=file=>JSON.parse(readFileSync(path(file)));
const {entries,meshes,maps}=json('three/library/library.json');
const {designs}=json('Assets/Resources/Catalog.json');
const heroes=['mage','warrior','archer'];
const actors=[...heroes,'warden',...Array.from({length:11},(_,i)=>'foe'+i)];
const textures=new Map(maps.map(m=>[m.name,m]));

function buffer(key){
  const bytes=gunzipSync(readFileSync(path('three/library/'+key+'.bin.gz')));
  return bytes.byteOffset===0 ? bytes.buffer : bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength);
}

function checkMesh(g,data){
  const geo=geometry(g,data);
  assert.ok(g.count>0 && g.indices>0 && g.indices%3===0,g.name);
  for(const value of geo.index.array)if(value>=g.count)assert.fail(g.name+' has an invalid index');
  for(const [name,attr] of Object.entries(geo.attributes)){
    const a=attr.array;
    for(let i=0;i<a.length;i++)if(!Number.isFinite(a[i]))assert.fail(g.name+' has an invalid '+name);
  }
  return geo;
}

test('the library covers every room, gate, relic, encounter object and texture',()=>{
  const keys=[...designs.map(d=>'room-'+d.id),'cap','gallery','gate0','gate1','gate2','gate3',
    'Seal','Portal','Healing','Blessing',...Array.from({length:10},(_,i)=>'object'+(11+i))];
  const bundles=new Map();
  for(const key of [...actors,...keys]){
    const body=entries[key];
    assert.ok(body?.parts.length,key);
    for(const p of body.parts){
      if(p.key)assert.ok(textures.has(p.key),key+' texture '+p.key);
      const g=meshes[p.mesh];
      assert.ok(g,key+' geometry');
      if(actors.includes(key))continue;
      assert.ok(p.matrix.length===16 && p.matrix.every(Number.isFinite),key+' transform');
      if(!bundles.has(g.bundle))bundles.set(g.bundle,new Set());
      bundles.get(g.bundle).add(g);
    }
  }
  for(const m of maps){
    assert.ok(m.base && m.size>0,m.name);
    for(const file of [m.base,m.normal,m.metal])if(file)assert.ok(statSync(path(file)).size>0,file);
  }
  // Each shared scenery mesh is checked only once, in its own binary chunk.
  for(const [key,group] of bundles){
    const data=buffer(key);
    for(const g of group)checkMesh(g,data);
  }
});

function checkSkin(geo,bones){
  const indices=geo.attributes.skinIndex.array,weights=geo.attributes.skinWeight.array;
  for(let i=0;i<weights.length;i+=4){
    let sum=0;
    for(let j=i;j<i+4;j++){
      if(indices[j]>=bones || weights[j]<0)assert.fail('Invalid bone influence at vertex '+i/4);
      sum+=weights[j];
    }
    if(Math.abs(sum-1)>1e-5)assert.fail('Unnormalized weights at vertex '+i/4);
  }
}

// Three's CPU skinning reads the same sampled bones as the shader. Compare
// corresponding vertices without moving the root so sliding cannot pass.
function pose(actor,clip,phase){
  actor.sample(clip,phase);
  actor.apply();
  return vertices(actor,clip);
}

function vertices(actor,clip){
  actor.root.updateMatrixWorld(true);
  assert.ok(Number.isFinite(actor.marker.lengthSq()),clip+' socket');
  const points=[];
  for(const mesh of actor.root.children){
    const count=mesh.geometry.attributes.position.count;
    for(let i=0;i<count;i+=Math.max(1,Math.floor(count/400))){
      const p=mesh.getVertexPosition(i,new Vector3());
      if(mesh.isSkinnedMesh)
        assert.ok(mesh.boundingSphere?.containsPoint(p),clip+' needs a ready local sort bound');
      p.applyMatrix4(mesh.matrixWorld);
      assert.ok(p.lengthSq()<64,clip+' invalid or out-of-bounds vertex');
      points.push(p);
    }
  }
  return points;
}

test('hovering guardians keep moving through the stride boundary without a pose jump',()=>{
  for(const model of [0,4,6,8,9]){
    const e=new Foe({x:0,y:0},true);
    e.model=model;
    const key=foeKey(e),data=buffer(key),scene=new Scene();
    const body=actor({
      scene,library:{entries,buffers:new Map([[key,data]])},
      mesh(p){
        const MeshType=p.bones?SkinnedMesh:Mesh;
        return new MeshType(geometry(meshes[p.mesh],data),new MeshStandardMaterial());
      },
      halo:()=>new Mesh()
    },{stasis:0},e);
    function at(travel){
      e.walked=travel*entries[key].stride;
      body.update(1/60);
      return vertices(body,'run');
    }
    for(let frame=1;frame<12;frame++)at(frame/24);
    const mid=at(.5);
    for(const end of [1,2]){
      const before=at(end-.002),after=at(end+.002);
      assert.ok(before.some((p,i)=>p.distanceTo(mid[i])>.08),key+' frozen');
      assert.ok(before.every((p,i)=>p.distanceTo(after[i])<.15),key+' loop seam');
    }
  }
});

for(const key of actors)test(key+' has a complete animated rig',()=>{
  const body=entries[key],data=buffer(key),hero=heroes.includes(key);
  const surface=textures.get(body.parts.find(p=>p.key).key);
  const folder=({mage:'Eclipse',warrior:'CinderVigil',archer:'Sunfall',foe0:'Sentinel',warden:'Warden'})[key];
  const expected=folder?'Characters/'+folder:'Expansion/'+key.slice(3).padStart(2,'0');
  assert.ok(surface.base.includes('/'+expected+'/'),surface.base);
  if(hero)assert.equal(surface.size,8192);
  assert.ok(body.stride>0 && (!hero || body.walkStride>0));
  let channels=0;
  const actor=rig(body,key,data,p=>{
    assert.equal(p.first,channels);
    channels+=p.bones||1;
    const g=meshes[p.mesh];
    assert.equal(g.bundle,key);
    const geo=checkMesh(g,data);
    if(!p.bones)return new Mesh(geo);
    checkSkin(geo,p.bones);
    return new SkinnedMesh(geo);
  });
  assert.equal(channels+1,body.channels,'body plus socket');
  const names=hero?['idle','attack','skill','dash','walk','run']:['idle','warn','release','run'];
  for(const name of names){
    const c=actor.clips[name];
    assert.ok(c && c.length>0 && c.count>1 && c.values.every(Number.isFinite),name);
    const a=pose(actor,name,.12),b=pose(actor,name,.65);
    const delta=b.map((p,i)=>p.sub(a[i]));
    const mean=delta.reduce((sum,d)=>sum.add(d),new Vector3()).divideScalar(delta.length);
    const movement=delta.map(d=>d.distanceTo(mean));
    const gait=name==='run'||name==='walk';
    assert.ok(movement.some(d=>d>(gait ? .05 : .001)),name+' shows no articulation');
    if(key==='foe1' && gait)assert.ok(movement.some((d,i)=>a[i].y<.2 && d>.2),'Lion paws must stride');
  }
});
