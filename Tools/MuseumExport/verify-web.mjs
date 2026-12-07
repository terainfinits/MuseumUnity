const check = (condition, label) => { if (!condition) throw Error('Web visit: '+label); };
const report = async (name, data) => {
  const response = await fetch('/result/'+name,{method:'POST',body:data});
  if (!response.ok) throw Error(await response.text());
};

export async function verifyWeb(context) {
  try {
    const { renderer, camera, controls, clock, progress, dialog, talkToCashier,
      inspect, quiz, completion, secret, secretStone, openSecret, roomTracker, onRoomEntered,
      exhibits, startInspect, pauseMenu } = context;
    const { visit } = await (await fetch('/visit-route.json')).json();
    renderer.setAnimationLoop(null);
    const draw = renderer.render.bind(renderer);
    renderer.render = () => {};
    clock.getDelta = () => .1;
    check(!progress.hasTicket && Math.abs(camera.position.z-20)<.001, 'spawn '+camera.position.toArray());
    check(controls._collides(0,7.1), 'closed entrance');
    const tick = frames => { for (let frame=0; frame<frames; frame++) context.loop(); };
    const press = label => {
      const button = [...document.querySelectorAll('button')].find(node=>node.textContent.trim()===label && node.getClientRects().length);
      check(button, 'button '+label);
      button.click();
    };
    let completed = false;
    let inspected = 0;
    let paintings = 0;
    let quizzes = 0;
    for (const stop of visit) {
      for (const [x,z] of stop.points) {
        const dx = x-camera.position.x, dz = z-camera.position.z;
        const distance = Math.hypot(dx,dz);
        if (distance > .00001) {
          controls.yaw = 0;
          controls.keys.clear();
          if (Math.abs(dx) > Math.abs(dz)) controls.keys.add(dx>0?'KeyD':'KeyA');
          else controls.keys.add(dz<0?'KeyW':'KeyS');
          const steps = Math.ceil(distance/.03);
          for (let i=0;i<steps;i++) controls.update(distance/(3*steps));
          controls.keys.clear();
        }
        check(Math.hypot(camera.position.x-x,camera.position.z-z)<.005, 'walk to '+stop.id+' @ '+x+','+z);
        const entered = roomTracker.update(.067,camera.position);
        if (entered) onRoomEntered(entered);
      }
      switch (stop.type) {
        case 'ticket':
          talkToCashier();
          for(let i=0;i<6;i++) dialog.next();
          press('Nanti dulu');
          check(!progress.hasTicket && controls._collides(0,7.1),'decline ticket');
          talkToCashier();
          for(let i=0;i<6;i++) dialog.next();
          press('Beli tiket');
          check(!controls._collides(0,7.1) && !progress.hasTicket,'door opens before ticket recorded');
          dialog.close();
          check(progress.hasTicket,'ticket progress');
          break;
        case 'room':
          tick(6);
          check(progress.visited.has(stop.id),'room dwell '+stop.id);
          break;
        case 'exhibit':
        case 'painting': {
          const item = exhibits.items.find(entry=>entry.data.id===stop.id);
          startInspect(item);
          tick(9);
          if (item.data.kuis) {
            tick(34);
            check(progress.inspected.size===inspected,'quiz pauses inspection');
            quiz.close(); inspect.exit(); tick(9);
            startInspect(item); tick(9);
            check(quiz.isOpen,'cancelled quiz reopens');
            quiz.guess = item.data.koordinat;
            quiz._onButton();
            check(progress.quizzesDone.size===quizzes,'pending score');
            quiz._onButton();
            check(progress.quizzesDone.size===++quizzes && progress.quizScores.get(stop.id)===5000,'score 5,000');
          }
          if (item.data.sekunder) check(progress.secondarySeen.size===++paintings,'painting counted immediately');
          else {
            tick(20);
            check(progress.inspected.size===inspected,'inspection under three seconds');
            tick(12);
            check(progress.inspected.size===++inspected,'inspection recorded');
          }
          inspect.exit(); tick(28);
          if (inspected===17 && !completed) {
            check(completion.isOpen && !paintings && !secretStone.active,'completion before paintings');
            completion.close();
            completed = true;
          }
          break;
        }
        case 'secret':
          check(secretStone.active && secretStone.isPlayerNear(camera.position),'secret active and in range');
          openSecret();
          check(secret.isOpen,'secret viewer');
          secret.close();
          break;
      }
    }
    pauseMenu.open();
    check(pauseMenu.isOpen,'pause opens');
    pauseMenu.close();
    check(progress.visited.size===8 && inspected===17 && paintings===18 && quizzes===3 && completed,'visit totals');
    renderer.render = draw;
    await report('web-visit.txt','PASS: original web main.js, normal collision movement and interaction methods, 8 rooms, 17 exhibits, 3 quizzes, 18 paintings and secret.');
    await report('done.txt','ok');
  } catch (error) {
    await report('error.txt',error.stack ?? String(error));
  }
}

