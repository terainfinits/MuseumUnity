import * as THREE from 'three';
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js';
import { ROOMS, FRONT_Z, WALL_THICKNESS } from './scene/layout.js';
import { createBuilding } from './scene/building.js';
import { createFacade } from './scene/facade.js';
import { createAula } from './scene/aula.js';
import { createCourtyard } from './scene/courtyard.js';
import { createGarden } from './scene/garden.js';
import { createOutdoor, YARD } from './scene/outdoor.js';
import { createTicketBooth } from './scene/ticketBooth.js';
import { createEntranceDoor } from './scene/entranceDoor.js';
import { createSecretStone } from './scene/secretStone.js';
import { createExhibits } from './scene/exhibits.js';
import { loadModels } from './scene/models.js';
import { loadPaintingTextures } from './scene/paintings.js';
import { createRipples } from './scene/vfx/ripples.js';
import { createFireflies } from './scene/vfx/fireflies.js';
import { mergeStatic } from './scene/optimize.js';
import { createLightPool } from './scene/lightPool.js';
import { ARTIFACTS } from './data/artifacts.js';
import { MUSIC_CREDIT, TRACKS } from './data/music.js';
import { LABELS, MapQuiz, MAX_SCORE } from './ui/mapQuiz.js';

const send = async (file, data) => {
  const response = await fetch('/result/' + file, { method:'POST', body:data });
  if (!response.ok) throw Error(await response.text());
};
const png = canvas => new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
const exporter = new GLTFExporter();
const names = (group, prefix) => group.children.forEach((child,index) => {
  child.name = child.name || prefix + '-' + index;
});
const view = (name, eye, target) => ({name,eye,target,fov:70,aspect:16/9});
const views = [
  view('fasad',[0,1.6,20],[0,1.6,7]),
  view('lobi',[0,1.6,6.2],[0,1.35,2.6]),
  view('taman',[0.4,1.6,-10.8],[-4.5,0.65,-7.4]),
  view('aula',[0,1.6,-13.8],[0,2,-19.5]),
  view('galeri',[-8.35,1.6,-4.8],[-10,1.45,-7])
];
async function glb(name, root) {
  const clone = root.clone(true);
  const remove = [];
  clone.traverse(obj => {
    if (obj.isLight || obj.userData.exportOmit || obj.material?.visible === false) remove.push(obj);
  });
  remove.forEach(obj => obj.removeFromParent());
  const materials = new Map();
  clone.traverse(obj => {
    if (!obj.isMesh) return;
    const convert = material => {
      if (!materials.has(material)) {
        const copy = material.clone();
        if (copy.emissiveMap && copy.emissiveIntensity === 0) copy.emissiveIntensity = 1;
        materials.set(material, copy);
      }
      return materials.get(material);
    };
    obj.material = Array.isArray(obj.material) ? obj.material.map(convert) : convert(obj.material);
  });
  await send(name + '.glb', await exporter.parseAsync(clone, {binary:true,maxTextureSize:2048}));
}
async function run() {
  let seed = 314159;
  Math.random = () => ((seed = seed * 16807 % 2147483647) / 2147483647);
  await document.fonts.ready;

  const scene = new THREE.Scene();
  const building = createBuilding();
  const aula = createAula();
  const courtyard = createCourtyard();
  const facade = createFacade();
  const booth = createTicketBooth();
  const door = createEntranceDoor();
  const [models,textures] = await Promise.all([loadModels(ARTIFACTS),loadPaintingTextures(ARTIFACTS)]);
  const exhibits = createExhibits(ARTIFACTS,{models,textures});
  const outdoor = createOutdoor(scene);
  const garden = createGarden();
  const fireflies = createFireflies();
  const ripples = createRipples(courtyard.water);
  const stone = createSecretStone();
  const modules = {building,aula,courtyard,facade,booth,door,exhibits,outdoor,garden,stone};
  for (const {group} of Object.values(modules)) scene.add(group);
  scene.add(fireflies.group,ripples.group);
  const worker = booth.group.children.find(obj => obj.isGroup);
  if (worker) worker.name = 'museum-clerk';
  door.group.children.filter(obj => obj.isGroup).forEach((obj,index) => obj.name = 'museum-hinge-' + index);
  courtyard.group.children.find(obj => obj.material === courtyard.water.material).name = 'museum-water';
  courtyard.group.children.find(obj => obj.name === 'museum-water').userData.dynamic = true;
  exhibits.items.forEach(item => {
    item.model.name = 'item-' + item.data.id;
    item.model.parent.name = 'display-' + item.data.id;
    item.model.traverse(obj => { if (obj.material?.visible === false) obj.userData.exportOmit = true; });
  });
  const test = new THREE.Group();
  test.name = 'uji-lobi';
  const lobby = new THREE.Box3(new THREE.Vector3(-7.2,-0.1,-0.2),new THREE.Vector3(7.2,5.1,7.2));
  for (const obj of building.group.children) {
    if (!obj.isMesh) continue;
    const size = new THREE.Box3().setFromObject(obj).getSize(new THREE.Vector3());
    const center = new THREE.Box3().setFromObject(obj).getCenter(new THREE.Vector3());
    if (obj.name === 'lantai Lobby' || (lobby.containsPoint(center) && size.y > 0.1 && size.x <= 14.01 && size.z <= 7.2)) test.add(obj.clone());
  }
  test.add(exhibits.items.find(item => item.data.id === 'pinisi').model.parent.clone(true));
  await glb('import-test',test);

  const points = [];
  scene.updateMatrixWorld(true);
  scene.traverse(obj => {
    if (obj.isPointLight) points.push({position:obj.getWorldPosition(new THREE.Vector3()).toArray(),color:obj.color.getHex(),intensity:obj.intensity,range:obj.distance});
  });
  const sky = scene.background.image;
  await send('sky.png',await png(sky));
  const quiz = new MapQuiz();
  quiz._drawLabels = () => {};
  quiz.open(ARTIFACTS.find(item => item.kuis), () => {});
  await send('quiz-map.png',await png(quiz.ctx.canvas));
  quiz.close();
  for (const id of ['building','aula','courtyard','facade','garden']) mergeStatic(modules[id].group);
  for (const [id,module] of Object.entries(modules)) {
    names(module.group,id);
    await glb(id,module.group);
  }
  const items = exhibits.items.map(({data,model,focus,radius,viewDir,view: inspect}) => {
    const bounds = new THREE.Box3().setFromObject(model);
    return { ...data, focus:focus.toArray(), radius, direction:viewDir.toArray(), inspect,
      hitSize:bounds.getSize(new THREE.Vector3()).toArray() };
  });
  const water = courtyard.water;
  const manifest = { views, yard:YARD, rooms:ROOMS.filter(room=>room.info), floors:ROOMS.filter(room=>room.floor), items,
    pointLights:points, tracks:TRACKS, musicCredit:MUSIC_CREDIT,
    mapLabels:LABELS.map(([name,latitude,longitude,minZoom,city=false])=>({name,latitude,longitude,minZoom,city})),
    maxScore:MAX_SCORE, talk:[-4.5,0,FRONT_Z+WALL_THICKNESS+1.7],
    water:[...water.center,water.y,...water.size], colliders:Object.entries(modules).flatMap(([module,entry]) =>
      (entry.colliders??[]).map((box,index)=>({...box, mode:module==='door'?(index===0?1:2):0}))) };
  await send('museum.json',JSON.stringify(manifest));

  const renderer = new THREE.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});
  renderer.setSize(1600,900);
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.15;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  for (const [id,{group}] of Object.entries(modules)) {
    if (id === 'outdoor') continue;
    group.traverse(obj => { if (obj.isMesh) obj.castShadow = obj.receiveShadow = true; });
  }
  const camera = new THREE.PerspectiveCamera(70,16/9,0.1,300);
  const pool = createLightPool(scene,{size:8});
  for (const shot of views) {
    camera.position.fromArray(shot.eye);
    camera.lookAt(new THREE.Vector3().fromArray(shot.target));
    pool.update(camera.position);
    renderer.render(scene,camera);
    await send('web-' + shot.name + '.png',await png(renderer.domElement));
  }
  await send('done.txt','ok');
}
run().catch(error => send('error.txt',error.stack ?? String(error)));

