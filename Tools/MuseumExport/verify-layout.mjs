import assert from 'node:assert/strict';
import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

const manifest = JSON.parse(await readFile(new URL('../../Assets/MuseumGenerated/museum.json', import.meta.url), 'utf8'));
const { yard, colliders, rooms, items, talk } = manifest;
const step = .2;
const clearance = .315;
const precision = value => Math.round(value*10000)/10000;
const key = (x,z) => x + ',' + z;
const position = (ix,iz) => [precision(ix*step),precision(iz*step)];
const occupied = (x,z,doorOpen) => colliders.some(box =>
  (box.mode === 0 || box.mode === (doorOpen ? 2 : 1)) &&
  x > box.minX-clearance && x < box.maxX+clearance && z > box.minZ-clearance && z < box.maxZ+clearance
);
const free = [new Map(),new Map()];
function canStand(x,z,doorOpen) {
  const cache = free[Number(doorOpen)];
  const id = key(precision(x),precision(z));
  if (!cache.has(id)) cache.set(id,!occupied(x,z,doorOpen));
  return cache.get(id);
}

function walkable(start,doorOpen) {
  const origin = start.map(value => Math.round(value/step));
  const visited = new Map([[key(...origin),null]]);
  const queue = [origin];
  for (let index = 0; index < queue.length; index++) {
    const [ix,iz] = queue[index];
    for (const [dx,dz] of [[1,0],[-1,0],[0,1],[0,-1]]) {
      const next = [ix+dx,iz+dz];
      const id = key(...next);
      if (visited.has(id)) continue;
      const [x,z] = position(...next);
      if (x < yard.minX+.5 || x > yard.maxX-.5 || z < yard.minZ+.5 || z > yard.maxZ-.5) continue;
      if (!canStand(x,z,doorOpen) || !canStand(x-dx*step/2,z-dz*step/2,doorOpen)) continue;
      visited.set(id,key(ix,iz));
      queue.push(next);
    }
  }
  return {queue,visited};
}
const roomContains = (room,x,z) => x >= room.x[0] && x <= room.x[1] && z >= room.z[0] && z <= room.z[1];
function route(graph, predicate, preferred) {
  let best = Infinity;
  let endpoint;
  for (const node of graph.queue) {
    const [x,z] = position(...node);
    if (!predicate(x,z)) continue;
    const distance = Math.hypot(x-preferred[0],z-preferred[1]);
    if (distance < best) { best=distance; endpoint=key(...node); }
  }
  assert(endpoint,'No route for '+preferred);
  const points = [];
  while (endpoint != null) {
    points.push(position(...endpoint.split(',').map(Number)));
    endpoint=graph.visited.get(endpoint);
  }
  return points.reverse();
}

assert.equal(rooms.length,8);
assert.equal(items.filter(item=>!item.sekunder).length,17);
assert.equal(items.filter(item=>item.sekunder).length,18);
assert.deepEqual(items.filter(item=>item.kuis).map(item=>item.id).sort(),['salawaku','sasando','sasirangan']);
const before = walkable([0,20],false);
assert(!before.queue.some(node=>rooms.some(room=>roomContains(room,...position(...node)))),'Entrance can be bypassed before purchase');
const first = route(before,(x,z)=>Math.hypot(x-talk[0],z-talk[2])<1.7,[talk[0],talk[2]]);
let graph = walkable(first.at(-1),true);
const visit = [{type:'ticket',id:'loket',points:first}];
for (const room of rooms) {
  const points = route(graph,(x,z)=>roomContains(room,x,z),[(room.x[0]+room.x[1])/2,(room.z[0]+room.z[1])/2]);
  visit.push({type:'room',id:room.info.id,points});
  graph = walkable(points.at(-1),true);
}
for (const item of items) {
  const [fx,fy,fz] = item.focus;
  const [dx,,dz] = item.direction;
  const targetRoom = rooms.find(room=>room.info.id===item.ruang);
  const points = route(graph,(x,z)=>Math.hypot(x-fx,1.6-fy,z-fz)<3.35 &&
    (x-fx)*dx+(z-fz)*dz>.2 && (!targetRoom || roomContains(targetRoom,x,z)),
    [fx+dx*1.6,fz+dz*1.6]);
  visit.push({type:item.sekunder?'painting':'exhibit',id:item.id,points});
  graph = walkable(points.at(-1),true);
}
visit.push({type:'secret',id:'prasasti',points:route(graph,(x,z)=>Math.hypot(x-4.2,z+10.4)<1.5,[4.2,-10.4])});
const output = new URL('../../Library/MuseumComparisons/',import.meta.url);
await mkdir(output,{recursive:true});
await writeFile(new URL('visit-route.json',output),JSON.stringify({visit}));
console.log('Verified closed entrance and continuous routes to 8 rooms, 35 exhibits, the ticket booth, and the secret stone.');

