// SPDX-License-Identifier: Apache-2.0
'use strict';

const embeddedSprites = null;
const el = id => document.getElementById(id);
const desktop = el('desktop');
const pet = el('desktop-pet');
const draftGuide = el('habitat-guide');
const editor = el('editor');
const habitatForm = el('habitat-form');
const storageKey = 'pawpal.browser.v1';
const styles = ['classicpixel', 'cozystorybook', 'deskdoodle', 'papercutout', 'retrolcd', 'soft3d'];
const lists = {
  Coat: ['Original', 'Silver', 'Cocoa'],
  Furniture: ['None', 'Cushion', 'ToyBasket', 'ScratchingPost', 'DogBed', 'WindowPerch'],
  Room: ['Ramp', 'Shelf', 'Hideout', 'Tunnel', 'Blanket', 'Door', 'FoodBowl', 'WaterBowl', 'CardboardBox', 'Plant'],
  Personality: ['Curious', 'Gentle', 'Playful']
};
const roomTypes = () => [...lists.Furniture.slice(1), ...lists.Room];
const itemLabel = item => item.replace(/([a-z])([A-Z])/g, '$1 $2');
const roomColors = { Original: '', Lavender: '#aa88d2', Mint: '#62a890', Amber: '#bc803f' };
const actions = { Feed: 'Fed', Play: 'Played', Talk: 'Talked', Nap: 'Napped' };
const frames = {
  idle: [780, 400, 140, 540, 700], walk: [105, 105, 105, 105, 105, 105],
  sleep: [900, 650, 400, 650], eat: [220, 220, 220], greet: [230, 230, 250], yawn: [220, 220, 220], nudge: [220, 220, 220], trick: [220, 220, 220]
};
const clean = (value, limit) => typeof value === 'string' && value.length <= limit && !/[\x00-\x1f\x7f-\x9f]/.test(value);
const clamp = (n, min, max) => Math.min(max, Math.max(min, n));
const defaultCare = () => ({ fullness: 85, hydration: 90, fun: 75, energy: 85, updated: Date.now(), adopted: Date.now(), bond: 0, journal: [] });
const preset = corner => ({ x: corner.endsWith('r') ? 45 : 5, y: corner.startsWith('b') ? 45 : 5, w: 50, h: 50 });
const validRegion = r => r && ['x', 'y', 'w', 'h'].every(k => Number.isFinite(r[k]))
  && r.x >= 0 && r.y >= 0 && r.w > 0 && r.h > 0 && r.x + r.w <= 100 && r.y + r.h <= 100;
const defaults = {
  name: '', species: 'cat', coat: 'Original', personality: 'Curious', favorite: 'Play', furniture: 'None',
  greeting: '', artStyle: 'classicpixel', theme: 'Cozy', size: 2, motion: false, topmost: true, pass: false, hidden: false,
  display: 0, regions: [preset('br'), preset('br')]
};

function readState(savedFile) {
  const state = { ...defaults, care: defaultCare() };
  try {
    const saved = savedFile ?? JSON.parse(localStorage.getItem(storageKey));
    if (!saved) return state;
    for (const [k, valid] of Object.entries({
      name: v => clean(v, 24), species: v => ['cat', 'dog'].includes(v), coat: v => lists.Coat.includes(v),
      furniture: v => lists.Furniture.includes(v), personality: v => lists.Personality.includes(v),
      favorite: v => Object.hasOwn(actions, v), greeting: v => clean(v, 100),
      artStyle: v => styles.includes(v), theme: v => ['Cozy', 'Dawn', 'HighContrast'].includes(v), size: v => [1, 2, 3].includes(v),
      display: v => [0, 1].includes(v), regions: v => Array.isArray(v) && v.length === 2 && v.every(validRegion)
    })) {
      if (valid(saved[k])) state[k] = saved[k];
    }
    for (const k of ['motion', 'topmost', 'pass', 'hidden', 'hideTips', 'habitatChosen']) if (typeof saved[k] === 'boolean') state[k] = saved[k];
    state.life = readLife(saved.life);
    const c = saved.care;
    if (c && ['fullness', 'fun', 'energy'].every(k => Number.isFinite(c[k]) && c[k] >= 0 && c[k] <= 100)
      && Number.isFinite(c.updated) && Number.isFinite(c.adopted) && Number.isInteger(c.bond)
      && c.bond >= 0 && c.bond <= 9999 && Array.isArray(c.journal)) {
      state.care = { ...c, hydration: Number.isFinite(c.hydration) && c.hydration >= 0 && c.hydration <= 100 ? c.hydration : 90, journal: c.journal.filter(j => j && Number.isFinite(j.when)
        && Object.values(actions).includes(j.action)).slice(0, 12) };
    }
  } catch { /* Local storage may be unavailable in a private or file browsing context. */ }
  return state;
}

const state = readState();
state.life ??= readLife();
let storageFailed = false;
let guideRequested = false;
let previousHabitat = null;
let previewReaction = null;

function renderGuide() {
  const hasHabitat = state.habitatChosen ?? Boolean(state.name && state.care.bond);
  const step = !state.name ? ['Choose a cat or dog, give them a name, and welcome them home.', 'Choose a pet', 'pet']
    : !hasHabitat ? ['Give your pet a home. Apply a corner preset or draw a custom space.', 'Go to Habitat', 'room']
    : !state.care.bond ? ['Try feeding, playing, talking, or napping and watch your pet respond.', 'Go to My Pet', 'pet']
    : ['Try placing a bed in Habitat or starting a game in Playroom.', 'Go to Playroom', 'playroom'];
  const visible = guideRequested || (!state.hideTips && (!state.name || !hasHabitat || !state.care.bond));
  el('getting-started').hidden = !visible;
  el('guide-toggle').setAttribute('aria-expanded', visible);
  el('guide-text').textContent = step[0];
  const button = el('guide-action');
  button.textContent = step[1];
  button.dataset.destination = step[2];
}
function rememberHabitat() {
  previousHabitat = {
    display: state.display, regions: [...state.regions],
    habitatChosen: state.habitatChosen
  };
  el('undo-habitat').disabled = false;
}
function habitatFeedback(text) {
  el('habitat-feedback').textContent = text;
  message(text);
}
function save() {
  try { localStorage.setItem(storageKey, JSON.stringify(state)); }
  catch {
    if (!storageFailed) message('This browser blocked storage. Changes will last for this visit.');
    storageFailed = true;
  }
}
function message(text) { el('desktop-message').textContent = text; }
function updateCare(now = Date.now()) {
  const c = state.care;
  const minutes = clamp((now - c.updated) / 60000, 0, 720);
  c.updated = now;
  c.fullness = Math.max(0, c.fullness - minutes * .22);
  c.hydration = Math.max(0, c.hydration - minutes * .28);
  c.fun = Math.max(0, c.fun - minutes * (state.personality === 'Playful' ? .31 : .25));
  c.energy = Math.max(0, c.energy - minutes * (state.personality === 'Gentle' ? .16 : .20));
}
function mood() {
  const { fullness, hydration, fun, energy } = state.care;
  if (hydration < 35 && hydration < Math.min(fullness, fun, energy)) return 'Thirsty';
  if (fullness < 35 && fullness <= Math.min(fun, energy)) return 'Hungry';
  if (energy < 35 && energy <= fun) return 'Sleepy';
  return fun < 35 ? 'Bored' : 'Happy';
}
function describe() {
  return { Thirsty: 'I could use a drink.', Hungry: 'I’m hungry. Is it time to eat?', Bored: 'Want to play with me?', Sleepy: 'Can we take a little nap?' }[mood()]
    ?? { Gentle: 'I like spending quiet time with you.', Playful: 'I’m ready for another game!', Curious: 'I wonder what’s in that corner.' }[state.personality];
}
function conversation(now) {
  const today = new Date(now);
  const adoption = new Date(state.care.adopted);
  if (mood() === 'Happy' && state.greeting) return state.greeting;
  if (today.getFullYear() > adoption.getFullYear() && today.getMonth() === adoption.getMonth()
      && today.getDate() === adoption.getDate()) return 'It’s our adoption anniversary. I’m glad we found each other.';
  if (mood() !== 'Happy' || state.care.bond < 5) return describe();
  return {
    Playful: ['Ready for a game? I’ll race you to the corner.', 'This little corner feels like home.', 'I’m glad you stopped by.'],
    Gentle: ['It’s good to see you again.', 'I’m happy to sit here while you work.', 'I’m glad you stopped by.'],
    Curious: ['It’s good to see you again.', 'This little corner feels like home.', 'I know every corner of this place now.']
  }[state.personality][state.care.bond % 3];
}
let lastMood;
function renderCare(reply, changed = false) {
  el('care').hidden = !state.name;
  if (!state.name) return;
  const current = mood();
  if (lastMood !== current && !isQuiet() && !focusEnd && performance.now() >= toyEnd)
    react({ Sleepy: 'yawn', Bored: 'nudge', Hungry: 'eat', Thirsty: 'eat', Happy: 'greet' }[current], 1200);
  el('mood').textContent = current;
  if (lastMood !== current) {
    const cue = {
      Hungry: ['A snack will fill the food meter.', 'Feed now', 'Feed'],
      Bored: ['A little play will raise the fun meter.', 'Play together', 'Play'],
      Sleepy: ['A nap will restore energy.', 'Take a nap', 'Nap'],
      Thirsty: ['Add a water bowl so your pet can drink.', 'Arrange furniture', 'Room'],
      Happy: ['Your pet is happy to keep you company.', '', '']
    }[current];
    el('care-cue').textContent = cue[0];
    const next = el('care-next');
    next.textContent = cue[1];
    next.dataset.command = cue[2];
    next.hidden = !cue[2];
  }
  el('bond').textContent = `Bond · ${state.care.bond}`;
  if (reply || lastMood !== current) el('reply').textContent = reply ?? describe();
  lastMood = current;
  for (const key of ['fullness', 'hydration', 'fun', 'energy']) {
    el(key).value = Math.round(state.care[key]);
    el(key).title = `${el(key).value}%`;
  }
  if (changed) el('journal').replaceChildren(...state.care.journal.slice(0, 5).map(entry => {
    const item = document.createElement('li');
    item.textContent = `${entry.action} · ${new Date(entry.when).toLocaleString()}`;
    return item;
  }));
}
function interact(action) {
  if (!state.name || exited) return;
  const now = Date.now();
  updateCare(now);
  const c = state.care;
  if (action === 'Play' && c.energy < 15) {
    renderCare('I need a nap first.');
    return;
  }
  let reply;
  switch (action) {
    case 'Feed':
      reply = c.fullness >= 95 ? 'I’m all full, thank you!' : 'That was delicious!';
      c.fullness = Math.min(100, c.fullness + 35);
      react('eat', 1800);
      break;
    case 'Play':
      c.fun = Math.min(100, c.fun + 35);
      c.energy -= 10;
      reply = 'That was fun!';
      react('walk', 3100);
      break;
    case 'Talk':
      reply = conversation(now);
      c.fun = Math.min(100, c.fun + 8);
      react('greet', 1800);
      break;
    case 'Nap':
      c.energy = Math.min(100, c.energy + 32);
      reply = 'A little rest sounds lovely.';
      react('sleep', 10000);
      break;
  }
  const bond = Math.min(9999, c.bond + (state.favorite === action ? 2 : 1));
  if (c.bond < 10 && bond >= 10 && !(action === 'Talk' && mood() === 'Happy' && state.greeting)) reply = 'Will you be my best friend?';
  c.bond = bond;
  c.journal = [{ when: now, action: actions[action] }, ...c.journal].slice(0, 12);
  renderCare(reply, true);
  previewReaction = { pose: { Feed: 'eat', Play: 'trick', Talk: 'greet', Nap: 'sleep' }[action], started: performance.now() };
  renderGuide();
  makeSound();
  save();
}

let exited = false;
let focusEnd = 0;
let activity = 'idle';
let activityAt = performance.now();
let activityEnd = activityAt + 2500;
let position = 0;
let direction = 1;
let lastFrame = 0;
let editing = null;
let dragOrigin = null;
let desktopSize = { width: desktop.clientWidth, height: desktop.clientHeight };

function react(next, duration, now = performance.now()) {
  activity = next;
  activityAt = now;
  activityEnd = now + duration;
}
function frameAt(pose, age) {
  const timing = frames[pose];
  let remaining = Math.max(0, age) % timing.reduce((sum, dt) => sum + dt, 0);
  for (const [index, dt] of timing.entries()) {
    if (remaining < dt) return index;
    remaining -= dt;
  }
  return 0;
}
function sprite(image, species, pose, frame, coat, style = state.artStyle) {
  const relative = `${species}/${pose}-${frame}.png`;
  const styled = `../assets/styles/${style}/${relative}`;
  const path = embeddedSprites?.[styled] ? styled : `../assets/pets/${relative}`;
  if (image.dataset.frame !== path) {
    image.src = embeddedSprites?.[path] ?? path;
    image.dataset.frame = path;
  }
  if (image.dataset.coat !== coat) {
    image.style.filter = { Original: '', Silver: 'grayscale(.9) hue-rotate(35deg)', Cocoa: 'brightness(.78) saturate(.8)' }[coat];
    image.dataset.coat = coat;
  }
}
function paint(now) {
  const mode = demoMode();
  const moving = !state.motion && mode !== 'Still' && !isQuiet() && (!focusEnd || activity === "walk");
  const choices = el('species').value;
  const preview = el('pet');
  if (!el('dashboard').hidden && !preview.closest('.page').hidden) {
    preview.alt = choices === 'cat' ? 'Orange tabby' : 'Golden dog';
    const reacting = previewReaction && now - previewReaction.started < 2700;
    const pose = reacting ? previewReaction.pose : 'idle';
    const age = reacting ? now - previewReaction.started : now;
    sprite(preview, choices, pose, state.motion ? 0 : frameAt(pose, age), el('coat').value);
  }
  const show = Boolean(mode !== 'Hide' && state.name && !state.hidden && !editing && !exited && !(isQuiet() && state.life.quietHide));
  pet.hidden = !show;
  const item = el('furniture');
  item.hidden = !show || state.furniture === 'None' || state.life.room.length > 0;
  const region = mode === 'Alternate habitat' ? preset('tl') : state.regions[state.display];
  const { width, height } = desktopSize;
  const space = { x: width * region.x / 100, y: height * region.y / 100, w: width * region.w / 100, h: height * region.h / 100 };
  const furnishingWidth = item.hidden ? 0 : Math.min(44, space.w * .22);
  const size = Math.min([48, 72, 96][state.size - 1], (sharedProfile() ? space.w / 2 : space.w) - furnishingWidth, space.h);
  paintLife(show, space, size, now, moving);
  if (!show || size <= 0) return;
  if (!item.hidden) {
    item.dataset.item = state.furniture;
    styleRoomObject(item, state.furniture);
    Object.assign(item.style, {
      left: `${space.x + space.w - furnishingWidth}px`, top: `${space.y + space.h - furnishingWidth * .5}px`,
      width: `${furnishingWidth}px`, height: `${furnishingWidth * .5}px`
    });
  }
  const roomPose = visitRoom(show, space, size, now, mode !== 'Still');
  pet.hidden = !show || roomPose === 'hide';
  pet.classList.toggle('blanketed', roomVisit?.item.item === 'Blanket' && roomPose === 'sleep' || now < blanketUntil);

  if (!roomPose && moving && now >= nextIdleMoment && activity === 'idle') {
    nextIdleMoment = now + 65000;
    react(state.species === 'cat' ? 'nudge' : 'yawn', 1800, now);
  }
  if (!roomPose && moving && now >= activityEnd) {
    if (activity === 'idle') react(Math.random() < .75 ? 'walk' : 'sleep', 4200, now);
    else react('idle', 2400, now);
  }
  const travel = Math.max(0, (sharedProfile() ? space.w / 2 : space.w) - size - furnishingWidth);
  position = clamp(position, 0, travel);
  if (!roomPose && moving && activity === 'walk') {
    const speed = Math.min(now - lastFrame, 50) * (.02 + state.size * .012);
    const target = focusEnd ? travel : now < toyEnd ? clamp(toyTarget - space.x - size / 2, 0, travel) : null;
    if (target !== null) direction = target < position ? -1 : 1;
    if (target !== null && Math.abs(target - position) <= speed) {
      position = target;
      if (focusEnd) react('sleep', 5000);
      else { react('trick', 1200); toyEnd = now + 250; }
    } else position = clamp(position + direction * speed, 0, travel);
    if (target === null && travel > 0 && (position === travel || position === 0)) {
      const byFurniture = position === travel;
      direction *= -1;
      const next = byFurniture && state.furniture === 'Cushion' ? 'sleep'
        : byFurniture && state.furniture === 'ToyBasket' ? 'greet' : 'idle';
      react(next, next === 'sleep' ? 3500 : 1500, now);
    }
  }
  const pose = roomPose === 'hide' ? 'idle' : now < blanketUntil ? 'sleep' : roomPose || (focusEnd && activity !== 'walk' ? 'sleep' : activity);
  sprite(el('desktop-sprite'), state.species, pose, moving ? frameAt(pose, now - activityAt) : 0, state.coat);
  const transform = `translate(${space.x + position}px,${space.y + space.h - size - roomLift}px) scaleX(${direction})`;
  if (pet.style.transform !== transform) pet.style.transform = transform;
  const pixels = `${size}px`;
  if (pet.style.width !== pixels) { pet.style.width = pixels; pet.style.height = pixels; }
}
function renderSettings() {
  document.documentElement.dataset.theme = state.theme;
  document.documentElement.dataset.petStyle = state.artStyle;
  desktop.dataset.display = state.display;
  pet.hidden = !state.name || state.hidden || exited || Boolean(editing);
  pet.classList.toggle('on-top', state.topmost);
  el('furniture').classList.toggle('on-top', state.topmost);
  pet.classList.toggle('pass-through', state.pass);
  pet.tabIndex = pet.hidden || state.pass ? -1 : 0;
  el('visibility').textContent = state.hidden ? 'Show companion' : 'Hide companion';
  el('visibility').disabled = !state.name;
  el('tray').querySelector('[data-command="hide"]').textContent = el('visibility').textContent;
  el('tray').querySelector('[data-command="hide"]').disabled = !state.name;
  for (const action of Object.keys(actions)) el('tray').querySelector(`[data-command="${action}"]`).disabled = !state.name || exited;
  el('adopt-button').textContent = el('species').value === state.species && state.name ? 'Save companion' : 'Welcome home';
  renderGuide();
  paint(performance.now());
}
function showPage(panel) {
  el('dashboard').hidden = false;
  document.querySelectorAll('[data-page]').forEach(button => button.setAttribute('aria-pressed', button.dataset.page === panel));
  document.querySelectorAll('[data-panel]').forEach(section => { section.hidden = section.dataset.panel !== panel; });
  if (panel === 'room' || panel === 'settings') renderLife();
  if (panel === 'playroom') renderPlayroom();
}
function toggleTray(value) {
  el('tray').hidden = !value;
  el('tray-toggle').setAttribute('aria-expanded', value);
}
function openPawPal() {
  exited = false;
  showPage('pet');
  renderSettings();
}
function toggleVisibility() {
  if (!state.name) return;
  state.hidden = !state.hidden;
  save();
  renderSettings();
}
function toggleFocus() {
  focusEnd = focusEnd ? 0 : performance.now() + 25 * 60000;
  if (focusEnd) react(state.life.focus >= 2 && !state.motion ? "walk" : "sleep", 6000);
  refreshFocus(performance.now());
  message(focusEnd ? '25 minutes of quiet company.' : 'Focus session ended.');
}
function refreshFocus(now) {
  if (focusEnd && now >= focusEnd) {
    focusEnd = 0;
    react('yawn', 1800);
    if (state.name) {
      state.life.focus = Math.min(9999, state.life.focus + 1);
      if ([1, 3].includes(state.life.focus)) remember(state.life.focus === 1 ? 'First focus session' : 'Collar unlocked');
      save();
      renderLife();
    }
    message('Focus session complete. Time for a stretch.');
  }
  const seconds = Math.max(0, Math.ceil((focusEnd - now) / 1000));
  const formatted = focusEnd ? `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}` : '';
  if (el('focus-time').textContent !== formatted) el('focus-time').textContent = formatted;
  const label = focusEnd ? 'End focus' : 'Start 25-minute focus';
  if (el('focus').textContent !== label) el('focus').textContent = label;
}
function writeDraft(region) {
  editing = region;
  for (const k of ['x', 'y', 'w', 'h']) habitatForm.elements[k].value = region[k];
  Object.assign(draftGuide.style, {
    left: `${region.x}%`, top: `${region.y}%`, width: `${region.w}%`, height: `${region.h}%`
  });
}
function startHabitat() {
  if (editing) return;
  habitatForm.hidden = editor.hidden = draftGuide.hidden = false;
  writeDraft(state.regions[state.display]);
  el('display').disabled = true;
  el('undo-habitat').disabled = true;
  renderSettings();
  habitatForm.elements.x.focus();
}
function endHabitat() {
  editing = dragOrigin = null;
  habitatForm.hidden = editor.hidden = draftGuide.hidden = true;
  el('display').disabled = false;
  el('undo-habitat').disabled = !previousHabitat;
  renderSettings();
  if (!el('draw-habitat').closest('[hidden]')) el('draw-habitat').focus();
}
function pointer(event) {
  const bounds = editor.getBoundingClientRect();
  return [clamp(Math.round((event.clientX - bounds.left) / bounds.width * 100), 0, 100),
    clamp(Math.round((event.clientY - bounds.top) / bounds.height * 100), 0, 100)];
}
function hitRegion(x, y, region) {
  const horizontal = x >= region.x - 2 && x <= region.x + region.w + 2;
  const vertical = y >= region.y - 2 && y <= region.y + region.h + 2;
  return {
    inside: horizontal && vertical,
    left: vertical && Math.abs(x - region.x) <= 2,
    right: vertical && Math.abs(x - region.x - region.w) <= 2,
    top: horizontal && Math.abs(y - region.y) <= 2,
    bottom: horizontal && Math.abs(y - region.y - region.h) <= 2
  };
}
editor.addEventListener('pointerdown', event => {
  const [x, y] = pointer(event);
  dragOrigin = { x, y, region: editing, ...hitRegion(x, y, editing) };
  editor.setPointerCapture(event.pointerId);
});
editor.addEventListener('pointermove', event => {
  const [x, y] = pointer(event);
  if (!dragOrigin) {
    const hit = hitRegion(x, y, editing);
    editor.style.cursor = hit.left || hit.right ? 'ew-resize' : hit.top || hit.bottom ? 'ns-resize' : hit.inside ? 'move' : 'crosshair';
    return;
  }
  const { x: a, y: b, region, left, right, top, bottom, inside } = dragOrigin;
  if (!inside) {
    writeDraft({ x: Math.min(x, a), y: Math.min(y, b), w: Math.abs(x - a), h: Math.abs(y - b) });
    return;
  }
  const dx = x - a;
  const dy = y - b;
  if (!left && !right && !top && !bottom) {
    writeDraft({ ...region, x: clamp(region.x + dx, 0, 100 - region.w), y: clamp(region.y + dy, 0, 100 - region.h) });
    return;
  }
  const x1 = left ? clamp(region.x + dx, 0, region.x + region.w - 18) : region.x;
  const y1 = top ? clamp(region.y + dy, 0, region.y + region.h - 18) : region.y;
  const x2 = right ? clamp(region.x + region.w + dx, region.x + 18, 100) : region.x + region.w;
  const y2 = bottom ? clamp(region.y + region.h + dy, region.y + 18, 100) : region.y + region.h;
  writeDraft({ x: x1, y: y1, w: x2 - x1, h: y2 - y1 });
});
for (const event of ['pointerup', 'pointercancel', 'lostpointercapture']) editor.addEventListener(event, () => { dragOrigin = null; });
const formRegion = () => Object.fromEntries(['x', 'y', 'w', 'h'].map(k => [k, habitatForm.elements[k].valueAsNumber]));
habitatForm.addEventListener('input', () => { const region = formRegion(); if (validRegion(region)) writeDraft(region); });
habitatForm.addEventListener('submit', event => {
  event.preventDefault();
  const region = formRegion();
  if (!validRegion(region) || region.w < 18 || region.h < 18) {
    message('Use a habitat at least 18% wide and tall, entirely inside this display.');
    return;
  }
  rememberHabitat();
  state.regions[state.display] = region;
  state.habitatChosen = true;
  position = 0;
  save();
  endHabitat();
  habitatFeedback('Custom habitat saved.');
});
el('cancel-habitat').onclick = endHabitat;
el('draw-habitat').onclick = startHabitat;
el('apply-preset').onclick = () => {
  rememberHabitat();
  state.habitatChosen = true;
  state.regions[state.display] = preset(el('corner').value);
  position = 0;
  if (editing) endHabitat();
  save();
  renderSettings();
  habitatFeedback('Corner preset saved.');
};
el('undo-habitat').onclick = () => {
  if (!previousHabitat || editing) return;
  const { display, regions, habitatChosen, oldRoom, replacedRoom } = previousHabitat;
  Object.assign(state, { display, regions, habitatChosen });
  if (replacedRoom === state.life.room) state.life.room = oldRoom;
  previousHabitat = null;
  el('undo-habitat').disabled = true;
  position = 0;
  roomVisit = null;
  save();
  restoreControls();
  habitatFeedback('Previous habitat restored.');
};
el('guide-toggle').onclick = () => {
  guideRequested = el('getting-started').hidden;
  state.hideTips = !guideRequested;
  save();
  renderGuide();
};
el('guide-action').onclick = () => {
  showPage(el('guide-action').dataset.destination);
  if (!state.name) {
    el('profile').open = true;
    el('species').focus();
  } else {
    document.querySelector('[data-page][aria-pressed=true]').focus();
  }
};
el('care-next').onclick = () => {
  const command = el('care-next').dataset.command;
  if (command === 'Room') {
    showPage('room');
    el('room-editor').open = true;
    el('room-editor').querySelector('select').focus();
  } else {
    interact(command);
    if (el('care-next').hidden) document.querySelector(`[data-action="${command}"]`).focus();
  }
};

el('profile').open = !state.name;
const styleChoice = el('pet-style');
styleChoice.value = state.artStyle;
if (!embeddedSprites) {
  for (const option of styleChoice.options) option.disabled = option.value !== 'classicpixel';
}
styleChoice.onchange = () => {
  state.artStyle = styleChoice.value;
  save();
  renderSettings();
  const status = el('style-message');
  status.textContent = `${styleChoice.selectedOptions[0].textContent} applied to your pet and habitat.`;
  status.hidden = false;
};
for (const button of document.querySelectorAll('[data-preview-pose]')) {
  button.onclick = () => {
    previewReaction = { pose: button.dataset.previewPose, started: performance.now() };
    paint(performance.now());
  };
}
const choices = { species: 'species', name: 'name', coat: 'coat', personality: 'personality', favorite: 'favorite', greeting: 'greeting' };
for (const [key, id] of Object.entries(choices)) el(id).value = state[key];
el('species').addEventListener('change', () => {
  const preferred = el('species').value === state.species ? state : state.life.other?.species === el('species').value ? state.life.other : null;
  for (const [field, value] of Object.entries({ name: '', coat: 'Original', personality: 'Curious', favorite: 'Play', greeting: '' }))
    el(field).value = preferred?.[field] ?? value;
  renderSettings();
});
el('adopt').addEventListener('submit', event => {
  event.preventDefault();
  const adopting = !state.name;
  const species = el('species').value;
  const name = el('name').value.trim() || (species === 'dog' ? 'Biscuit' : 'Marmalade');
  if (!clean(name, 24)) { message('Choose a name without control characters.'); return; }
  updateCare();
  if (!state.name || species !== state.species) {
    const incoming = state.life.other?.species === species ? state.life.other : null;
    const outgoing = companionProfile();
    Object.assign(state.life, incoming?.progress ?? freshProgress());
    state.greeting = incoming?.greeting ?? '';
    el('greeting').value = state.greeting;
    state.life.other = outgoing;
    state.care = incoming?.care ?? defaultCare();
  }
  for (const key of ['coat', 'personality', 'favorite']) state[key] = el(key).value;
  Object.assign(state, { species, name, hidden: false });
  el('name').value = name;
  if (adopting) {
    el('profile').open = false;
    el('profile').querySelector('summary').focus();
  }
  react('idle', 2400);
  renderCare(describe(), true);
  renderLife();
  save();
  renderSettings();
  message(`${name} is home.`);
});
for (const button of document.querySelectorAll('[data-page]')) button.onclick = () => showPage(button.dataset.page);
for (const button of document.querySelectorAll('[data-action]')) button.onclick = () => interact(button.dataset.action);
for (const [key, id] of Object.entries({
  display: 'display', furniture: 'furnishing', size: 'size', theme: 'theme',
  topmost: 'topmost', pass: 'click-through', motion: 'motion'
})) {
  const control = el(id);
  const check = control.type === 'checkbox';
  if (check) control.checked = state[key];
  else control.value = state[key];
  control.addEventListener('change', () => {
    if (key === 'display') rememberHabitat();
    state[key] = check ? control.checked : ['size', 'display'].includes(key) ? Number(control.value) : control.value;
    if (key === 'display') position = 0;
    save();
    renderSettings();
    if (key === 'pass') {
      const text = state.pass
        ? 'Click-through is on. Turn it off here or from the demo tray.'
        : 'Click-through is off. You can click your pet again.';
      lifeMessage(text);
      message(text);
    } else if (key === 'motion') {
      lifeMessage(state.motion ? 'Reduced motion is on.' : 'Reduced motion is off.');
    } else if (key === 'furniture') {
      habitatFeedback('Habitat furniture updated.');
    }
  });
}
el('open-dashboard').onclick = openPawPal;
el('close-dashboard').onclick = () => { el('dashboard').hidden = true; el('open-dashboard').focus(); };
pet.onclick = () => showPage('pet');
pet.oncontextmenu = event => { event.preventDefault(); toggleTray(true); el('tray').querySelector('button').focus(); };
el('visibility').onclick = toggleVisibility;
el('focus').onclick = toggleFocus;
el('tray-toggle').onclick = () => toggleTray(el('tray').hidden);
el('tray').addEventListener('click', event => {
  const command = event.target.closest('button')?.dataset.command;
  if (!command) return;
  toggleTray(false);
  el('tray-toggle').focus();
  if (Object.hasOwn(actions, command)) { interact(command); return; }
  switch (command) {
    case 'dashboard': openPawPal(); break;
    case 'hide': toggleVisibility(); break;
    case 'click':
      el('click-through').checked = !state.pass;
      el('click-through').dispatchEvent(new Event('change'));
      break;
    case 'habitat': startHabitat(); break;
    case 'focus': toggleFocus(); break;
    case 'exit':
      if (editing) endHabitat();
      focusEnd = 0;
      exited = true;
      el('dashboard').hidden = true;
      renderSettings();
      message('PawPal exited. Open it again from the taskbar.');
      break;
  }
});
el('sample-open').onclick = () => { el('sample').hidden = false; el('sample').querySelector('textarea').focus(); };
el('sample-close').onclick = () => { el('sample').hidden = true; el('sample-open').focus(); };
document.addEventListener('keydown', event => {
  if (event.key !== 'Escape') return;
  if (editing) endHabitat();
  else if (!el('tray').hidden) { toggleTray(false); el('tray-toggle').focus(); }
});

el('save-greeting').onclick = () => {
  if (!clean(el('greeting').value, 100)) { el('studio-message').textContent = 'Use a greeting without control characters.'; return; }
  state.greeting = el('greeting').value;
  save();
  el('studio-message').textContent = 'Greeting saved.';
};
el('export').onclick = () => {
  const Greeting = el('greeting').value;
  if (!clean(Greeting, 100)) { el('studio-message').textContent = 'Use a greeting without control characters.'; return; }
  const data = { Format: 1, Coat: el('coat').value, Furniture: state.furniture, Personality: el('personality').value, Greeting };
  const url = URL.createObjectURL(new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = 'pawpal-studio.json';
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
  el('studio-message').textContent = 'Studio pack exported.';
};
el('pack-file').addEventListener('change', async event => {
  const file = event.target.files[0];
  event.target.value = '';
  if (!file) return;
  try {
    if (file.size === 0 || file.size > 8192) throw new Error();
    const data = JSON.parse(await file.text());
    if (!data || data.Format !== 1 || !clean(data.Greeting ?? '', 100)
      || Object.keys(data).some(k => !['Format', 'Greeting', ...Object.keys(lists)].includes(k))) throw new Error();
    const values = Object.fromEntries(Object.entries(lists).map(([field, options]) => {
      const value = Object.hasOwn(data, field) ? data[field] : 0;
      const selected = Number.isInteger(value) ? options[value]
        : options.find(option => typeof value === 'string' && option.toLowerCase() === value.toLowerCase());
      if (!selected) throw new Error();
      return [field, selected];
    }));
    updateCare();
    const greeting = data.Greeting ?? '';
    Object.assign(state, { coat: values.Coat, personality: values.Personality, furniture: values.Furniture, greeting });
    el('coat').value = values.Coat;
    el('personality').value = values.Personality;
    el('furnishing').value = values.Furniture;
    el('greeting').value = greeting;
    save();
    renderSettings();
    el('studio-message').textContent = 'Studio pack imported.';
  } catch {
    el('studio-message').textContent = 'Choose a valid PawPal Studio JSON pack under 8 KiB.';
  }
});

function freshProgress() { return { focus: 0, toys: 0, accessory: 'None', memories: [], playroom: {} }; }
function validProgress(value) {
  const cleanProgress = freshProgress();
  if (!value) return cleanProgress;
  for (const key of ['focus', 'toys']) if (Number.isInteger(value[key])) cleanProgress[key] = clamp(value[key], 0, 9999);
  if (value.accessory === 'Bandana' && cleanProgress.toys >= 3 || value.accessory === 'Collar' && cleanProgress.focus >= 3)
    cleanProgress.accessory = value.accessory;
  if (Array.isArray(value.memories)) cleanProgress.memories = value.memories.filter(item => item && clean(item.text, 120) && Number.isFinite(item.at)).slice(0, 12);
  const playroom = value.playroom ?? {};
  for (const key of ['puzzle', 'hide', 'course', 'trick', 'clicker', 'teamwork', 'groom'])
    if (Number.isInteger(playroom[key])) cleanProgress.playroom[key] = clamp(playroom[key], 0, 9999);
  if (Array.isArray(playroom.treasures)) cleanProgress.playroom.treasures = playroom.treasures.filter(t => clean(t, 24)).slice(0, 8);
  if (validDate(playroom.delivery)) cleanProgress.playroom.delivery = playroom.delivery;
  if (validDate(playroom.letter?.date) && clean(playroom.letter.text, 160))
    cleanProgress.playroom.letter = { date: playroom.letter.date, text: playroom.letter.text };
  if (['Ball', 'Yarn', 'Feather'].includes(playroom.shape)) cleanProgress.playroom.shape = playroom.shape;
  if (['Roll', 'Bounce', 'Flutter'].includes(playroom.toyMotion)) cleanProgress.playroom.toyMotion = playroom.toyMotion;
  if (['Chase', 'Tease', 'Short bursts'].includes(playroom.style)) cleanProgress.playroom.style = playroom.style;
  if (Object.hasOwn(roomColors, playroom.color)) cleanProgress.playroom.color = playroom.color;
  return cleanProgress;
}
function readLife(v) {
  const result = { ...validProgress(v), gentle: false, share: false, quiet: false, quietHide: false, bubble: false, sounds: false,
    start: '22:00', end: '07:00', volume: 35, desktop: {}, other: null, habitats: [], reminders: [], room: [] };
  if (!v) return result;
  for (const key of ['gentle', 'share', 'quiet', 'quietHide', 'bubble', 'sounds']) result[key] = v[key] === true;
  for (const key of ['start', 'end']) if (typeof v[key] === 'string' && /^(?:[01]\d|2[0-3]):[0-5]\d$/.test(v[key])) result[key] = v[key];
  if (Number.isInteger(v.volume)) result.volume = clamp(v.volume, 0, 100);
  const desktop = v.desktop ?? {};
  for (const key of ['shortcuts', 'fullPause', 'batterySaver', 'startInTray']) result.desktop[key] = desktop[key] === true;
  if (['None', 'Hide', 'Still', 'Mute', 'Alternate habitat'].includes(desktop.notes)) result.desktop.notes = desktop.notes;
  if (Array.isArray(v.room)) result.room = readRoom(v.room);
  if (Array.isArray(v.habitats)) result.habitats = v.habitats.filter(h => h && clean(h.name, 24)
    && [0, 1].includes(h.display) && validRegion(h.region)).slice(0, 8).map(h => ({ ...h, room: readRoom(h.room) }));
  if (Array.isArray(v.reminders)) result.reminders = v.reminders.filter(r => r && typeof r.time === 'string'
    && /^(?:[01]\d|2[0-3]):[0-5]\d$/.test(r.time) && ['Feed', 'Play', 'Check in'].includes(r.type)).slice(0, 8);
  const p = v.other;
  if (p && clean(p.name, 24) && p.name && ['dog', 'cat'].includes(p.species)) {
    const checked = readState({ ...p, life: null });
    result.other = { name: checked.name, species: checked.species, coat: checked.coat, personality: checked.personality,
      favorite: checked.favorite, greeting: checked.greeting, care: checked.care, progress: validProgress(p.progress) };
  }
  return result;
}
function percent(value) { return Number.isInteger(value) && value >= 0 && value <= 100; }
function readRoom(values) {
  if (!Array.isArray(values)) return [];
  const occupied = new Set();
  return values.flatMap(r => {
    if (!r || !roomTypes().includes(r.item) || !percent(r.x) || r.depth !== undefined && !percent(r.depth)) return [];
    const depth = r.depth ?? 100;
    const key = r.x + ':' + depth;
    if (occupied.has(key)) return [];
    occupied.add(key);
    return [{ item: r.item, x: r.x, depth, color: Object.hasOwn(roomColors, r.color) ? r.color : 'Original' }];
  }).slice(0, 8);
}
let toyEnd = 0;
let toyTarget = 0;
let pairRestUntil = 0;
let soundContext;
let reminderKey = '';
let pointerStart;
let blanketUntil = 0;
let nextIdleMoment = performance.now() + 45000;
let teamworkUntil = 0;
let visitorUntil = 0;
let nextVisitor = performance.now() + 120000;
let pretendBattery = false;
let pretendFullscreen = false;
function demoMode() {
  const policies = state.life.desktop;
  if (policies.fullPause && (pretendFullscreen || document.fullscreenElement)) return 'Still';
  return el('sample').hidden ? 'None' : policies.notes ?? 'None';
}
let roomLift = 0;
let roomVisit;
let nextVisit = 0;
let roomEditing = false;
let dragRoom;
let roomSpace;
function roomMetrics(space, item) {
  const size = Math.min(42, space.w / 3, space.h);
  return { size, x: space.x + (space.w - size) * item.x / 100, y: space.y + (space.h - size) * item.depth / 100 };
}
function visitRoom(show, space, size, now, active) {
  const room = state.life.room;
  if (!active || !show || size <= 0 || !room.length || roomEditing || focusEnd || isQuiet() || now < toyEnd || now < blanketUntil) {
    roomVisit = null;
    roomLift = 0;
    return null;
  }
  if (roomVisit && !room.includes(roomVisit.item)) roomVisit = null;
  if (!roomVisit && now >= nextVisit) {
    const priority = [['WaterBowl', state.care.hydration], ['FoodBowl', state.care.fullness],
      ['DogBed', state.care.energy], ['Cushion', state.care.energy], ['ToyBasket', state.care.fun]]
      .sort((a, b) => a[1] - b[1]).filter(([, value]) => value < 60);
    const requested = priority.map(([type]) => room.find(item => item.item === type)).find(Boolean);
    const explore = room.filter(item => !['FoodBowl', 'WaterBowl'].includes(item.item));
    const item = requested ?? explore[Math.floor(now / 1000) % explore.length];
    if (item) roomVisit = { item };
    else nextVisit = now + 2500;
  }
  if (!roomVisit) {
    roomLift = Math.max(0, roomLift - 2);
    return null;
  }
  const { item } = roomVisit;
  const object = roomMetrics(space, item);
  const x = clamp(object.x + (object.size - size) / 2 - space.x, 0,
    Math.max(0, (sharedProfile() ? space.w / 2 : space.w) - size));
  const climber = ['Ramp', 'Shelf', 'WindowPerch'].includes(item.item);
  const heightGain = climber ? object.size * .42 : 0;
  const lift = clamp(space.y + space.h - object.y - object.size + heightGain, 0, space.h - size);
  const step = state.motion ? Infinity : Math.min(Math.max(now - lastFrame, 1), 50) * .075;
  if (Math.abs(x - position) > .5) direction = x < position ? -1 : 1;
  position += clamp(x - position, -step, step);
  roomLift = clamp(roomLift + clamp(lift - roomLift, -step, step), 0, space.h - size);
  if (!roomVisit.until && (Math.abs(position - x) > .5 || Math.abs(roomLift - lift) > .5)) return 'walk';
  if (!roomVisit.until) {
    const type = item.item;
    roomVisit.pose = ['DogBed', 'Cushion', 'Blanket'].includes(type) ? 'sleep'
      : ['CardboardBox', 'Hideout', 'Tunnel'].includes(type) ? 'hide'
      : ['FoodBowl', 'WaterBowl'].includes(type) ? 'eat' : 'trick';
    const care = { FoodBowl: 'fullness', WaterBowl: 'hydration', DogBed: 'energy', Cushion: 'energy',
      Blanket: 'energy', ToyBasket: 'fun', ScratchingPost: 'fun' }[type];
    if (care) state.care[care] = Math.min(100, state.care[care] + (roomVisit.pose === 'eat' ? 45 : 12));
    roomVisit.until = now + (roomVisit.pose === 'sleep' ? 4500 : 2400);
    if (type === 'Door' && state.life.habitats.length >= 2) {
      const current = state.life.habitats.findIndex(h => h.room === room);
      const next = state.life.habitats[(current + 1) % state.life.habitats.length];
      useSavedHabitat(next);
      nextVisit = now + 12000;
      return null;
    }
    el('room-activity').textContent = `${state.name} is ${{ sleep: 'resting at', hide: 'hiding in', eat: 'using', trick: 'exploring' }[roomVisit.pose]} the ${itemLabel(type).toLowerCase()}.`;
    if (care) { save(); renderCare(); }
  }
  if (now < roomVisit.until) return roomVisit.pose;
  roomVisit = null;
  nextVisit = now + 5000;
  react('idle', 2400, now);
  return null;
}
function paintRoom(show, space) {
  roomSpace = space;
  const signature = JSON.stringify([show, space, state.life.room, state.topmost, roomEditing, state.artStyle]);
  if (signature === roomSignature) return;
  roomSignature = signature;
  desktop.querySelectorAll('.habitat-object').forEach(item => item.remove());
  if (!show && !roomEditing) return;
  state.life.room.forEach((item, index) => {
    const object = document.createElement('span');
    const label = itemLabel(item.item);
    object.className = 'habitat-object' + (state.topmost ? ' on-top' : '');
    object.dataset.item = item.item;
    object.dataset.index = index;
    object.title = label;
    object.setAttribute('role', 'img');
    object.setAttribute('aria-label', label);
    placeRoomObject(object, item, space);
    desktop.insertBefore(object, pet);
  });
}
function placeRoomObject(object, item, space) {
  const { x, y, size } = roomMetrics(space, item);
  Object.assign(object.style, { left: x + 'px', top: y + 'px', width: size + 'px', height: size + 'px' });
  object.style.setProperty('--object-color', roomColors[item.color]);
  styleRoomObject(object, item.item, item.color);
}
const furnitureFilters = {
  Lavender: 'grayscale(.85) sepia(.35) hue-rotate(225deg) saturate(1.7)',
  Mint: 'grayscale(.85) sepia(.35) hue-rotate(95deg) saturate(1.7)',
  Amber: 'grayscale(.85) sepia(.6) saturate(1.7)'
};
function styleRoomObject(object, item, color = 'Original') {
  const key = `../assets/styles/${state.artStyle}/room/${item.toLowerCase()}.png`;
  const source = embeddedSprites?.[key];
  if (object.dataset.styleAsset !== (source ? key : 'classicpixel')) {
    object.dataset.styleAsset = source ? key : 'classicpixel';
    object.classList.toggle('styled-object', Boolean(source));
    object.style.backgroundImage = source ? `url("${source}")` : '';
  }
  object.style.filter = source ? furnitureFilters[color] || '' : '';
}

let roomSignature = '';
const lifeMessage = text => { el('life-message').textContent = text; };
function companionProfile() {
  if (!state.name) return null;
  const { name, species, coat, personality, favorite, greeting, care, life } = state;
  return { name, species, coat, personality, favorite, greeting, care, progress: validProgress(life) };
}
function sharedProfile() { return state.life.share && state.life.other?.species !== state.species ? state.life.other : null; }
function localTime(now = new Date()) { return `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`; }
function isQuiet() {
  if (!state.life.quiet) return false;
  const time = localTime();
  const {start, end} = state.life;
  return start < end ? time >= start && time < end : time >= start || time < end;
}
function remember(text) { state.life.memories = [{text, at: Date.now()}, ...state.life.memories].slice(0, 12); }
function makeSound() {
  if (!state.life.sounds || !state.life.volume || demoMode() === 'Mute' || isQuiet() || focusEnd || !window.AudioContext) return;
  try {
    soundContext ??= new AudioContext();
    void soundContext.resume().catch(() => {});
    const oscillator = soundContext.createOscillator();
    const gain = soundContext.createGain();
    const start = soundContext.currentTime;
    oscillator.frequency.value = state.species === 'cat' ? 420 : 195;
    gain.gain.setValueAtTime(0, start);
    gain.gain.linearRampToValueAtTime(state.life.volume / 800, start + .035);
    gain.gain.linearRampToValueAtTime(0, start + .16);
    oscillator.connect(gain).connect(soundContext.destination);
    oscillator.onended = () => { oscillator.disconnect(); gain.disconnect(); };
    oscillator.start();
    oscillator.stop(start + .17);
  } catch { /* Audio availability depends on the browser and device. */ }
}
function playWithToy(x) {
  if (!state.name || state.hidden || exited || editing || focusEnd || isQuiet() || performance.now() < toyEnd) return;
  updateCare();
  if (state.care.energy < 15) { renderCare('I need a nap first.'); return; }
  interact('Play');
  state.life.toys = Math.min(9999, state.life.toys + 1);
  if (state.life.toys === 1) remember(state.species === 'dog' ? 'First fetch' : 'First feather chase');
  if (state.life.toys === 3) remember('Bandana unlocked');
  const r = state.regions[state.display];
  const width = desktopSize.width;
  toyTarget = clamp(x ?? width * (r.x + r.w * .4) / 100, width * r.x / 100 + 8,
    width * (r.x + r.w * (sharedProfile() ? .5 : 1)) / 100 - 8);
  const duration = state.life.playroom.style === 'Short bursts' ? 2400 : state.life.playroom.style === 'Tease' ? 5500 : 4500;
  toyEnd = performance.now() + duration;
  pairRestUntil = sharedProfile() ? toyEnd + 3500 : 0;
  react(state.motion ? 'trick' : 'walk', duration);
  save();
  renderLife();
}
function paintLife(show, space, size, now, moving) {
  if (show && moving && now >= nextVisitor) {
    nextVisitor = now + 300000;
    if (!sharedProfile()) {
      visitorUntil = now + 10000;
      message('A neighbor came to visit.');
    }
  }
  const visiting = now < visitorUntil;
  const shared = sharedProfile() || (visiting ? { species: state.species === 'cat' ? 'dog' : 'cat', coat: 'Silver' } : null);
  const second = el('shared-pet');
  second.hidden = !show || !shared;
  if (!second.hidden) {
    const motion = moving && now < toyEnd;
    const pose = focusEnd || (now >= toyEnd && now < pairRestUntil) ? 'sleep' : motion || now < teamworkUntil ? 'nudge' : visiting ? 'greet' : 'idle';
    const width = Math.min(size, space.w / 2);
    const offset = motion ? Math.abs(Math.sin(now / 680)) * Math.max(0, space.w / 2 - width) : 0;
    Object.assign(second.style, { left: `${space.x + space.w / 2 + offset}px`, top: `${space.y + space.h - width}px`,
      width: `${width}px`, height: `${width}px` });
    sprite(second.querySelector('img'), shared.species, pose, moving ? frameAt(pose, now) : 0, shared.coat);
  }
  second.classList.toggle('on-top', state.topmost);
  const toy = el('desktop-toy');
  toy.hidden = !show || now >= toyEnd;
  if (!toy.hidden) {
    const left = clamp(toyTarget, space.x + 8, space.x + space.w - 8);
    Object.assign(toy.style, { left: `${left - 7}px`, top: `${space.y + space.h - 16}px`, width: '14px', height: '14px' });
    toy.dataset.species = state.species;
    const design = state.life.playroom;
    toy.dataset.shape = design.shape ?? '';
    toy.style.backgroundColor = roomColors[design.color] ?? '';
    const rest = design.toyMotion === 'Flutter' ? 12 : design.toyMotion === 'Bounce' ? 8 : 0;
    toy.style.transform = state.motion ? '' : `translateY(${-rest * Math.abs(Math.sin(now / 170))}px)`;
  }
  toy.classList.toggle('on-top', state.topmost);
  pet.dataset.accessory = state.life.accessory;
  paintRoom(show, space);
}
function checkReminder() {
  if (isQuiet() || focusEnd) return;
  const today = new Date();
  const time = localTime(today);
  const key = today.toDateString() + time;
  if (key === reminderKey) return;
  const reminders = state.life.reminders.filter(item => item.time === time);
  if (!reminders.length) return;
  reminderKey = key;
  const text = `${state.name} · ${reminders.map(item => item.type).join(', ')}`;
  message(text);
  if (state.life.bubble && !pet.hidden) {
    const bubble = document.createElement('span');
    bubble.className = 'room-object on-top';
    const bounds = pet.getBoundingClientRect();
    const host = desktop.getBoundingClientRect();
    Object.assign(bubble.style, { left: `${Math.max(0, bounds.left - host.left - 10)}px`, top: `${Math.max(0, bounds.top - host.top - 28)}px` });
    bubble.textContent = reminders.map(item => item.type).join(', ');
    desktop.append(bubble);
    setTimeout(() => bubble.remove(), 3500);
  }
}
function renderLife() {
  const p = state.life;
  el('switch-pet').disabled = !p.other;
  el('switch-pet').textContent = p.other ? `Switch to ${p.other.name}` : 'Switch companion';
  el('play-toy').disabled = !state.name;
  el('accessory').options[1].disabled = p.toys < 3;
  el('accessory').options[2].disabled = p.focus < 3;
  el('accessory').value = p.accessory;
  el('unlocks').textContent = `Bandana ${Math.min(p.toys, 3)}/3 toy plays · Collar ${Math.min(p.focus, 3)}/3 focus sessions`;
  el('scrapbook').replaceChildren(...p.memories.map(item => {
    const row = document.createElement('li');
    row.textContent = `${new Date(item.at).toLocaleDateString()} · ${item.text}`;
    return row;
  }));
  el('saved-habitats').replaceChildren(...p.habitats.map((h, index) => new Option(h.name, index)));
  el('load-room').disabled = p.habitats.length === 0;
  el('reminders').replaceChildren(...p.reminders.map((item, index) => {
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = `Remove ${item.time} ${item.type}`;
    button.onclick = () => { p.reminders.splice(index, 1); save(); renderLife(); };
    return button;
  }));
  for (const [index, row] of [...el('room-items').children].entries()) {
    const item = p.room[index];
    row.querySelector('select').value = item?.item ?? 'None';
    const [x, depth] = row.querySelectorAll('input');
    x.value = item?.x ?? index * 14;
    depth.value = item?.depth ?? 100;
    row.querySelectorAll('select')[1].value = item?.color ?? 'Original';
  }
}
function restoreControls() {
  styleChoice.value = state.artStyle;
  for (const [key, id] of Object.entries(choices)) el(id).value = state[key];
  for (const [key, id] of Object.entries({ display:'display',furniture:'furnishing',size:'size',theme:'theme',topmost:'topmost',pass:'click-through',motion:'motion' })) {
    const field = el(id);
    if (field.type === 'checkbox') field.checked = state[key];
    else field.value = state[key];
  }
  refreshLifeFields();
  renderSettings();
  renderCare(describe(), true);
  renderLife();
}
const lifeFields = { gentle:'gentle',share:'share-pets',quiet:'quiet',quietHide:'quiet-hide',start:'quiet-start',
  end:'quiet-end',bubble:'bubble',sounds:'sounds',volume:'volume' };
function refreshLifeFields() {
  for (const [key, id] of Object.entries(lifeFields)) {
    const field = el(id);
    if (field.type === 'checkbox') field.checked = state.life[key];
    else field.value = state.life[key];
  }
}
function useSavedHabitat(habitat) {
  rememberHabitat();
  state.habitatChosen = true;
  state.display = habitat.display;
  state.regions[state.display] = habitat.region;
  previousHabitat.oldRoom = state.life.room;
  state.life.room = previousHabitat.replacedRoom = habitat.room;
  position = 0;
  roomVisit = null;
  save();
  restoreControls();
}
function setupLife() {
  refreshLifeFields();
  for (const [key, id] of Object.entries(lifeFields)) {
    const field = el(id);
    field.onchange = () => {
      if (field.type === 'time' && !field.value) { refreshLifeFields(); return; }
      state.life[key] = field.type === 'checkbox' ? field.checked : key === 'volume' ? Number(field.value) : field.value;
      save();
      if (key === 'sounds') makeSound();
    };
  }
  for (let index = 0; index < 8; index++) {
    const row = document.createElement('div');
    const field = (name, control) => {
      const label = document.createElement('label');
      label.append(name, control);
      row.append(label);
    };
    const select = document.createElement('select');
    select.replaceChildren(...['None', ...roomTypes()].map(name => new Option(itemLabel(name), name)));
    field(`Object ${index + 1}`, select);
    for (const label of ['Left to right (%)', 'Top to bottom (%)']) {
      const input = document.createElement('input');
      Object.assign(input, { type: 'number', min: '0', max: '100' });
      field(label, input);
    }
    const color = document.createElement('select');
    color.replaceChildren(...Object.keys(roomColors).map(name => new Option(name, name)));
    field('Color', color);
    el('room-items').append(row);
  }
  el('save-layout').onclick = () => {
    const draft = [...el('room-items').children].map(row => {
      const [type, color] = row.querySelectorAll('select');
      const [x, depth] = row.querySelectorAll('input');
      return { item: type.value, x: x.valueAsNumber, depth: depth.valueAsNumber, color: color.value };
    }).filter(r => r.item !== 'None');
    const layout = readRoom(draft);
    if (layout.length !== draft.length) {
      habitatFeedback('Give each object a distinct spot with both coordinates between 0 and 100.'); return;
    }
    state.life.room = layout;
    save(); renderLife(); habitatFeedback('Room layout saved. Watch your pet explore it.');
  };
  el('arrange-room').onclick = () => {
    roomEditing = !roomEditing;
    desktop.classList.toggle('arranging-room', roomEditing);
    el('arrange-room').setAttribute('aria-pressed', roomEditing);
    el('arrange-room').textContent = roomEditing ? 'Finish arranging' : 'Arrange on desktop';
    if (roomEditing) desktop.scrollIntoView({ block: 'nearest' });
  };
  desktop.addEventListener('pointerdown', event => {
    const object = event.target.closest('.habitat-object');
    if (!roomEditing || !object || dragRoom) return;
    event.preventDefault();
    const item = state.life.room[Number(object.dataset.index)];
    dragRoom = { object, item, id: event.pointerId, startX: event.clientX, startY: event.clientY, draft: item };
    desktop.setPointerCapture(event.pointerId);
  });
  desktop.addEventListener('pointermove', event => {
    if (event.pointerId !== dragRoom?.id) return;
    const { object, item, startX, startY } = dragRoom;
    const { size } = roomMetrics(roomSpace, item);
    const x = clamp(Math.round(item.x + (event.clientX - startX) / Math.max(1, roomSpace.w - size) * 100), 0, 100);
    const depth = clamp(Math.round(item.depth + (event.clientY - startY) / Math.max(1, roomSpace.h - size) * 100), 0, 100);
    dragRoom.draft = { ...item, x, depth };
    placeRoomObject(object, dragRoom.draft, roomSpace);
  });
  const finishDrag = event => {
    if (event.pointerId !== dragRoom?.id) return;
    const { item, draft } = dragRoom;
    dragRoom = null;
    if (event.type === 'pointerup' && state.life.room.includes(item)) {
      if (state.life.room.some(other => other !== item && other.x === draft.x && other.depth === draft.depth))
        habitatFeedback('That spot is already occupied.');
      else {
        state.life.room = state.life.room.map(other => other === item ? draft : other);
        save(); renderLife(); habitatFeedback('Object moved.');
      }
    }
    roomSignature = '';
  };
  desktop.addEventListener('pointerup', finishDrag);
  desktop.addEventListener('pointercancel', finishDrag);
  desktop.addEventListener('lostpointercapture', finishDrag);
  el('switch-pet').onclick = () => {
    const other = state.life.other;
    if (!other) return;
    const outgoing = companionProfile();
    const { progress, ...profile } = other;
    Object.assign(state, profile);
    Object.assign(state.life, progress, { other: outgoing });
    if (state.life.gentle) state.care.updated = Date.now();
    save(); restoreControls();
  };
  el('play-toy').onclick = () => {
    const before = state.life.toys;
    playWithToy();
    playroomMessage(state.life.toys !== before ? `${state.name} is chasing the toy.`
      : state.care.energy < 15 ? 'Your pet needs a nap first.'
      : 'Show your pet and wait until the current toy, quiet time, or focus session ends.');
  };
  pet.addEventListener('pointerdown', event => { pointerStart = { x: event.clientX, y: event.clientY }; pet.setPointerCapture(event.pointerId); });
  pet.addEventListener('pointerup', event => {
    if (pointerStart) {
      const x = Math.abs(event.clientX - pointerStart.x);
      const y = Math.abs(event.clientY - pointerStart.y);
      if (y > x && y >= 7) {
        react('greet', 2200);
        message(`${state.name} leans into the stroke.`);
        makeSound();
      } else if (x >= 5) playWithToy(event.clientX - desktop.getBoundingClientRect().left);
    }
    pointerStart = undefined;
  });
  pet.addEventListener('pointercancel', () => { pointerStart = undefined; });
  el('accessory').onchange = () => { state.life.accessory = el('accessory').value; save(); };
  el('save-memory').onclick = () => {
    const note = el('memory').value.trim();
    if (!state.name || !note || !clean(note, 120)) { lifeMessage('Adopt a companion and enter a short memory.'); return; }
    remember(note); el('memory').value = ''; save(); renderLife();
  };
  el('save-room').onclick = () => {
    const name = el('habitat-name').value.trim();
    const others = state.life.habitats.filter(h => h.name.toLowerCase() !== name.toLowerCase());
    if (!clean(name, 24) || !name || others.length >= 8) { habitatFeedback('Enter a habitat name. PawPal can keep up to eight.'); return; }
    state.life.habitats = [...others, { name, room: state.life.room, display: state.display, region: state.regions[state.display] }];
    save(); renderLife(); habitatFeedback('Habitat saved.');
  };
  el('load-room').onclick = () => {
    const habitat = state.life.habitats[Number(el('saved-habitats').value)];
    if (!habitat) return;
    useSavedHabitat(habitat);
    habitatFeedback("Saved habitat loaded.");
  };
  el('save-reminder').onclick = () => {
    const item = { time: el('reminder-time').value, type: el('reminder-type').value };
    if (!item.time || state.life.reminders.length >= 8) { lifeMessage('Choose a time. PawPal can keep up to eight reminders.'); return; }
    if (!state.life.reminders.some(r => r.time === item.time && r.type === item.type)) state.life.reminders.push(item);
    save(); renderLife();
  };
  el('backup').onclick = () => {
    const url = URL.createObjectURL(new Blob([JSON.stringify({ PawPalBrowserBackup: 1, profile: state }, null, 2)], {type:'application/json'}));
    const a = document.createElement('a');
    a.href = url; a.download = 'PawPal-browser-backup.json'; a.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  };
  el('restore').onchange = async event => {
    const file = event.target.files[0];
    event.target.value = '';
    if (!file) return;
    try {
      if (file.size > 65536) throw new Error();
      const backup = JSON.parse(await file.text());
      if (backup?.PawPalBrowserBackup !== 1 || !backup.profile || !clean(backup.profile.name, 24)) throw new Error();
      const restored = readState(backup.profile);
      if (!confirm(`Replace browser companion data with the backup for ${restored.name || 'an empty habitat'}?`)) return;
      Object.assign(state, restored);
      if (state.life.gentle) state.care.updated = Date.now();
      previousHabitat = null;
      el('undo-habitat').disabled = true;
      el('profile').open = !state.name;
      save(); restoreControls(); lifeMessage('Browser backup restored.');
    } catch { lifeMessage('Choose a valid PawPal browser backup.'); }
  };
  renderLife();
}

const playGames = {
  puzzle: ['Treat puzzle', ['Leaf', 'Star', 'Paw']],
  hide: ['Hide and seek', ['Box', 'Bed', 'Tunnel']],
  course: ['Obstacle course', ['Ramp', 'Tunnel', 'Perch']],
  trick: ['Trick training', ['Sit', 'Turn', 'Paw']],
  clicker: ['Clicker training', ['Wait', 'Click', 'Reward']],
  teamwork: ['Teamwork', ['Lure', 'Pass', 'Catch']]
};
function validDate(value) { return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value) && Number.isFinite(Date.parse(value)); }
let game;
let breakTimer;
function todayKey() {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
function playroomMessage(text) { el('playroom-message').textContent = text; }
function progressAction(key) {
  const progress = state.life.playroom;
  progress[key] = Math.min(9999, (progress[key] ?? 0) + 1);
  save();
  renderPlayroom();
}
function renderPlayroom() {
  const progress = state.life.playroom;
  el('play-wins').textContent = Object.keys(playGames).map(key => `${playGames[key][0]} ${progress[key] ?? 0}`).join(' · ');
  el('treasures').textContent = (progress.treasures ?? []).join(' · ') || 'No treasures yet.';
  el('dated-letter').textContent = progress.letter?.date <= todayKey() ? progress.letter.text : progress.letter
    ? `Opens ${progress.letter.date}` : '';
  for (const key of ['shape', 'toyMotion', 'style', 'color']) el('toy-' + key).value = progress[key] ?? el('toy-' + key).options[0].value;
  const day = Date.now() - Number(el('recap-period').value) * 86400000;
  const recents = state.care.journal.filter(entry => entry.when >= day);
  const memories = state.life.memories.filter(entry => entry.at >= day);
  el('recap-summary').textContent = `${recents.length} recent care entries · ${memories.length} saved memories`;
  el('play-start').disabled = !state.name;
  const policies = state.life.desktop;
  for (const key of ['shortcuts', 'fullPause', 'batterySaver', 'startInTray']) el('simulate-' + key).checked = policies[key] === true;
  el('simulate-notes').value = policies.notes ?? 'None';
}
function setupPlayroom() {
  function nextCue() {
    const { key, cues, index } = game;
    const [name, moves] = playGames[key];
    const target = cues[index];
    el('game-clue').textContent = key === 'hide' ? `${name} · look near the ${moves[target].toLowerCase()}.`
      : key === 'clicker' ? `Wait for the cue, then choose ${moves[target].toLowerCase()}.` : `${name} · ${moves[target]}`;
    game.ready = key === 'clicker' ? performance.now() + 700 : 0;
  }
  el('play-start').onclick = () => {
    const key = el('game').value;
    if (key === 'teamwork' && !sharedProfile()) { playroomMessage('Adopt both companions and turn on Share habitat first.'); return; }
    const moves = playGames[key][1];
    const first = Math.floor(Math.random() * moves.length);
    game = { key, cues: [first, (first + 1) % moves.length, (first + 2) % moves.length], index: 0 };
    el('game-moves').replaceChildren(...moves.map((move, index) => {
      const button = document.createElement('button');
      button.type = 'button';
      button.textContent = move;
      button.onclick = () => {
        if (!game || !state.name) return;
        const now = performance.now();
        if (key === 'clicker' && (now < game.ready || now > game.ready + 2400)) {
          playroomMessage('Try the cue again.'); nextCue(); return;
        }
        if (game.cues[game.index] !== index) { react('nudge', 1000); playroomMessage('Try another choice.'); return; }
        if (key === 'teamwork') teamworkUntil = now + 1200;
        react('trick', 1200);
        if (++game.index < game.cues.length) nextCue();
        else {
          progressAction(key);
          game = null;
          el('game-clue').textContent = '';
          el('game-moves').replaceChildren();
          playroomMessage('Round complete.');
        }
      };
      return button;
    }));
    playroomMessage('');
    nextCue();
  };
  el('groom').onclick = () => {
    if (!state.name) return;
    react('greet', 3500); progressAction('groom'); playroomMessage(`${state.name} settles in for a brush.`);
  };
  el('break').onclick = () => {
    if (breakTimer) { clearTimeout(breakTimer); breakTimer = null; react('idle', 2400); playroomMessage('Break ended.'); return; }
    if (!state.name) return;
    react('sleep', 120000); playroomMessage('Two-minute pet break. Press again to end it early.');
    breakTimer = setTimeout(() => { breakTimer = null; playroomMessage('Break finished.'); }, 120000);
  };
  el('letter-save').onclick = () => {
    const date = el('letter-date').value;
    const note = el('letter-text').value.trim();
    if (!state.name || !validDate(date) || !clean(note, 160) || !note) { playroomMessage('Choose a date and enter a short letter for your companion.'); return; }
    state.life.playroom.letter = { date, text: note };
    save(); renderPlayroom(); playroomMessage('Letter saved.');
  };
  for (const key of ['shape', 'toyMotion', 'style', 'color'])
    el('toy-' + key).onchange = event => { state.life.playroom[key] = event.target.value; save(); };
  el('keyboard-toy').onclick = () => {
    const region = state.regions[state.display];
    playWithToy(desktopSize.width * (region.x + region.w * Number(el('toy-distance').value) / 100) / 100);
  };
  el('recap-period').onchange = renderPlayroom;
  el('blanket').onclick = () => {
    if (!state.name || !state.life.room.some(item => ['Blanket', 'DogBed'].includes(item.item))) {
      playroomMessage('Place a blanket or bed in the habitat first.'); return;
    }
    blanketUntil = performance.now() + 12000;
    react('sleep', 12000);
    playroomMessage(`${state.name} is tucked under the blanket.`);
  };
  el('sticker').onclick = () => {
    if (state.name) void exportSticker().catch(() => playroomMessage('The sticker could not be saved.'));
  };
  for (const key of ['shortcuts', 'fullPause', 'batterySaver', 'startInTray', 'notes'])
    el('simulate-' + key).onchange = event => {
      const field = event.target;
      state.life.desktop[key] = field.type === 'checkbox' ? field.checked : field.value;
      save();
    };
  el('pretend-battery').onchange = event => { pretendBattery = event.target.checked; };
  el('pretend-full').onchange = event => { pretendFullscreen = event.target.checked; };
  document.addEventListener('keydown', event => {
    if (!state.life.desktop.shortcuts || !event.altKey || !event.shiftKey || event.repeat) return;
    if (event.code === 'KeyP') toggleVisibility();
    else if (event.code === 'KeyO') showPage('pet');
    else if (event.code === 'KeyI') { state.pass = !state.pass; save(); restoreControls(); }
    else return;
    event.preventDefault();
  });
  el('photo').onclick = async () => {
    if (!state.name) return;
    const image = new Image();
    sprite(image, state.species, 'idle', 0, state.coat);
    try { await image.decode(); }
    catch { playroomMessage('The portrait could not be saved.'); return; }
    const canvas = document.createElement('canvas');
    canvas.width = 384;
    canvas.height = 384;
    const context = canvas.getContext('2d');
    context.fillStyle = '#281e39';
    context.fillRect(0, 0, 384, 384);
    context.imageSmoothingEnabled = false;
    context.filter = image.style.filter || 'none';
    context.drawImage(image, 0, 0, 384, 384);
    canvas.toBlob(blob => { if (blob) downloadFile(blob, 'PawPal-portrait.png'); });
  };
  el('blueprint-export').onclick = () => {
    const room = new Blob([JSON.stringify({ PawPalBrowserRoom: 1, items: state.life.room }, null, 2)], { type:'application/json' });
    downloadFile(room, 'PawPal-room.json');
  };
  el('blueprint-import').onchange = async event => {
    const file = event.target.files[0];
    event.target.value = '';
    if (!file) return;
    try {
      if (file.size > 8192) throw new Error();
      const blueprint = JSON.parse(await file.text());
      if (blueprint?.PawPalBrowserRoom !== 1 || !Array.isArray(blueprint.items)) throw new Error();
      const items = readRoom(blueprint.items);
      if (items.length !== blueprint.items.length) throw new Error();
      if (!confirm('Replace the current furniture layout with this blueprint?')) return;
      state.life.room = items;
      save(); renderLife(); playroomMessage('Blueprint placed.');
    } catch { playroomMessage('Choose a valid PawPal browser room blueprint.'); }
  };
}
async function exportSticker() {
  const size = 48;
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = size;
  const ctx = canvas.getContext('2d', { willReadFrequently: true });
  ctx.imageSmoothingEnabled = false;
  const { species, coat, artStyle } = state;
  const palette = [[0, 0, 0]];
  const lookup = new Map();
  const petFrames = [];
  for (let frame = 0; frame < 3; frame++) {
    const image = new Image();
    sprite(image, species, 'greet', frame, coat, artStyle);
    await image.decode();
    ctx.clearRect(0, 0, size, size);
    ctx.filter = image.style.filter || 'none';
    ctx.drawImage(image, 0, 0, size, size);
    const pixels = ctx.getImageData(0, 0, size, size).data;
    const framePixels = [];
    for (let i = 0; i < pixels.length; i += 4) {
      if (pixels[i + 3] < 128) { framePixels.push(0); continue; }
      const rgb = [pixels[i], pixels[i + 1], pixels[i + 2]];
      if (artStyle !== 'classicpixel')
        for (let channel = 0; channel < rgb.length; channel++) rgb[channel] = Math.round(rgb[channel] / 51) * 51;
      const key = rgb.join(',');
      if (!lookup.has(key)) {
        if (palette.length === 256) throw new Error('Too many sticker colors');
        lookup.set(key, palette.length);
        palette.push(rgb);
      }
      framePixels.push(lookup.get(key));
    }
    petFrames.push(framePixels);
  }
  const bytes = [...'GIF89a'].map(c => c.charCodeAt(0));
  const short = n => bytes.push(n & 255, n >> 8);
  short(size); short(size);
  bytes.push(247, 0, 0);
  for (let i = 0; i < 256; i++) bytes.push(...(palette[i] ?? [0, 0, 0]));
  bytes.push(33, 255, 11, ...[...'NETSCAPE2.0'].map(c => c.charCodeAt(0)), 3, 1, 0, 0, 0);
  for (const frame of petFrames) {
    bytes.push(33, 249, 4, 9, 22, 0, 0, 0, 44);
    short(0); short(0); short(size); short(size);
    bytes.push(0, 8);
    const blocks = [];
    let pending = 0;
    let bits = 0;
    const put = code => {
      pending |= code << bits;
      bits += 9;
      while (bits >= 8) { blocks.push(pending & 255); pending >>= 8; bits -= 8; }
    };
    // Clear the LZW table before each group so literal pixels stay nine bits wide.
    for (let i = 0; i < frame.length; i++) {
      if (i % 240 === 0) put(256);
      put(frame[i]);
    }
    put(257);
    if (bits) blocks.push(pending & 255);
    for (let i = 0; i < blocks.length; i += 255) {
      const block = blocks.slice(i, i + 255);
      bytes.push(block.length, ...block);
    }
    bytes.push(0);
  }
  bytes.push(59);
  downloadFile(new Blob([new Uint8Array(bytes)], { type:'image/gif' }), 'PawPal-sticker.gif');
}
function downloadFile(blob, filename) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
function advancePlayroom() {
  if (!state.name || state.hidden || exited || isQuiet() || focusEnd) return;
  const progress = state.life.playroom;
  const day = todayKey();
  if (progress.delivery === day) return;
  const items = ['Smooth pebble', 'Paper star', 'Fluffy feather', 'Lucky leaf', 'Tiny acorn', 'Blue ribbon', 'Heart button', 'Sea glass'];
  const item = items[Math.floor(Date.parse(day) / 86400000) % items.length];
  progress.treasures = [...new Set([...(progress.treasures ?? []), item])].slice(-8);
  progress.delivery = day;
  save(); renderPlayroom();
  playroomMessage(`${state.name} brought a ${item.toLowerCase()}.`);
}

new ResizeObserver(([entry]) => {
  desktopSize = entry.contentRect;
  paint(performance.now());
}).observe(desktop);
if (state.life.gentle) state.care.updated = Date.now();
updateCare();
setupLife();
setupPlayroom();
renderSettings();
renderCare(undefined, true);
if (state.name) message(`${state.name} is home.`);
if (state.life.desktop.startInTray) el('dashboard').hidden = true;
let frameRequest;
function animate(now) {
  if (now - lastFrame >= (pretendBattery && state.life.desktop.batterySaver ? 145 : 30)) {
    paint(now);
    lastFrame = now;
  }
  frameRequest = requestAnimationFrame(animate);
}
document.addEventListener('visibilitychange', () => {
  if (document.hidden) {
    cancelAnimationFrame(frameRequest);
    if (state.name) save();
  } else {
    lastFrame = performance.now();
    refreshFocus(lastFrame);
    frameRequest = requestAnimationFrame(animate);
  }
});
frameRequest = requestAnimationFrame(animate);
setInterval(() => refreshFocus(performance.now()), 250);
setInterval(() => { if (!exited && state.name) { updateCare(); renderCare(); checkReminder(); advancePlayroom(); } }, 15000);
