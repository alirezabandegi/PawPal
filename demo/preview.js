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
const lists = {
  Coat: ['Original', 'Silver', 'Cocoa'],
  Furniture: ['None', 'Cushion', 'ToyBasket', 'ScratchingPost', 'DogBed', 'WindowPerch'],
  Personality: ['Curious', 'Gentle', 'Playful']
};
const actions = { Feed: 'Fed', Play: 'Played', Talk: 'Talked', Nap: 'Napped' };
const frames = {
  idle: [780, 400, 140, 540, 700], walk: [105, 105, 105, 105, 105, 105],
  sleep: [900, 650, 400, 650], eat: [220, 220, 220], greet: [230, 230, 250], yawn: [220, 220, 220], nudge: [220, 220, 220], trick: [220, 220, 220]
};
const clean = (value, limit) => typeof value === 'string' && value.length <= limit && !/[\x00-\x1f\x7f-\x9f]/.test(value);
const clamp = (n, min, max) => Math.min(max, Math.max(min, n));
const defaultCare = () => ({ fullness: 85, fun: 75, energy: 85, updated: Date.now(), adopted: Date.now(), bond: 0, journal: [] });
const preset = corner => ({ x: corner.endsWith('r') ? 45 : 5, y: corner.startsWith('b') ? 45 : 5, w: 50, h: 50 });
const validRegion = r => r && ['x', 'y', 'w', 'h'].every(k => Number.isFinite(r[k]))
  && r.x >= 0 && r.y >= 0 && r.w > 0 && r.h > 0 && r.x + r.w <= 100 && r.y + r.h <= 100;
const defaults = {
  name: '', species: 'cat', coat: 'Original', personality: 'Curious', favorite: 'Play', furniture: 'None',
  greeting: '', theme: 'Cozy', size: 2, motion: false, topmost: true, pass: false, hidden: false,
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
      theme: v => ['Cozy', 'Dawn', 'HighContrast'].includes(v), size: v => [1, 2, 3].includes(v),
      display: v => [0, 1].includes(v), regions: v => Array.isArray(v) && v.length === 2 && v.every(validRegion)
    })) {
      if (valid(saved[k])) state[k] = saved[k];
    }
    for (const k of ['motion', 'topmost', 'pass', 'hidden']) if (typeof saved[k] === 'boolean') state[k] = saved[k];
    state.life = readLife(saved.life);
    const c = saved.care;
    if (c && ['fullness', 'fun', 'energy'].every(k => Number.isFinite(c[k]) && c[k] >= 0 && c[k] <= 100)
      && Number.isFinite(c.updated) && Number.isFinite(c.adopted) && Number.isInteger(c.bond)
      && c.bond >= 0 && c.bond <= 9999 && Array.isArray(c.journal)) {
      state.care = { ...c, journal: c.journal.filter(j => j && Number.isFinite(j.when)
        && Object.values(actions).includes(j.action)).slice(0, 12) };
    }
  } catch { /* Local storage may be unavailable in a private or file browsing context. */ }
  return state;
}

const state = readState();
state.life ??= readLife();
let storageFailed = false;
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
  c.fun = Math.max(0, c.fun - minutes * (state.personality === 'Playful' ? .31 : .25));
  c.energy = Math.max(0, c.energy - minutes * (state.personality === 'Gentle' ? .16 : .20));
}
function mood() {
  const { fullness, fun, energy } = state.care;
  if (fullness < 35 && fullness <= Math.min(fun, energy)) return 'Hungry';
  if (energy < 35 && energy <= fun) return 'Sleepy';
  return fun < 35 ? 'Bored' : 'Happy';
}
function describe() {
  return { Hungry: 'I’m hungry. Is it time to eat?', Bored: 'Want to play with me?', Sleepy: 'Can we take a little nap?' }[mood()]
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
    react({ Sleepy: 'yawn', Bored: 'nudge', Hungry: 'eat', Happy: 'greet' }[current], 1200);
  el('mood').textContent = current;
  el('bond').textContent = `Bond · ${state.care.bond}`;
  if (reply || lastMood !== current) el('reply').textContent = reply ?? describe();
  lastMood = current;
  for (const key of ['fullness', 'fun', 'energy']) {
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
function sprite(image, species, pose, frame, coat) {
  const path = `../assets/pets/${species}/${pose}-${frame}.png`;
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
  const moving = !state.motion && !isQuiet() && (!focusEnd || activity === "walk");
  const choices = el('species').value;
  const preview = el('pet');
  if (!el('dashboard').hidden && !preview.closest('.page').hidden) {
    preview.alt = choices === 'cat' ? 'Orange tabby' : 'Golden dog';
    sprite(preview, choices, 'idle', state.motion ? 0 : frameAt('idle', now), el('coat').value);
  }
  const show = Boolean(state.name && !state.hidden && !editing && !exited && !(isQuiet() && state.life.quietHide));
  pet.hidden = !show;
  const item = el('furniture');
  item.hidden = !show || state.furniture === 'None' || state.life.room.length > 0;
  const region = state.regions[state.display];
  const { width, height } = desktopSize;
  const space = { x: width * region.x / 100, y: height * region.y / 100, w: width * region.w / 100, h: height * region.h / 100 };
  const furnishingWidth = item.hidden ? 0 : Math.min(44, space.w * .22);
  const size = Math.min([48, 72, 96][state.size - 1], (sharedProfile() ? space.w / 2 : space.w) - furnishingWidth, space.h);
  paintLife(show, space, size, now, moving);
  if (!show || size <= 0) return;
  if (!item.hidden) {
    item.dataset.item = state.furniture;
    Object.assign(item.style, {
      left: `${space.x + space.w - furnishingWidth}px`, top: `${space.y + space.h - furnishingWidth * .5}px`,
      width: `${furnishingWidth}px`, height: `${furnishingWidth * .5}px`
    });
  }
  if (moving && now >= activityEnd) {
    if (activity === 'idle') react(Math.random() < .75 ? 'walk' : 'sleep', 4200, now);
    else react('idle', 2400, now);
  }
  const travel = Math.max(0, (sharedProfile() ? space.w / 2 : space.w) - size - furnishingWidth);
  position = clamp(position, 0, travel);
  if (moving && activity === 'walk') {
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
  const pose = focusEnd && activity !== 'walk' ? 'sleep' : activity;
  sprite(el('desktop-sprite'), state.species, pose, moving ? frameAt(pose, now - activityAt) : 0, state.coat);
  const transform = `translate(${space.x + position}px,${space.y + space.h - size}px) scaleX(${direction})`;
  if (pet.style.transform !== transform) pet.style.transform = transform;
  const pixels = `${size}px`;
  if (pet.style.width !== pixels) { pet.style.width = pixels; pet.style.height = pixels; }
}
function renderSettings() {
  document.documentElement.dataset.theme = state.theme;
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
  paint(performance.now());
}
function showPage(panel) {
  el('dashboard').hidden = false;
  document.querySelectorAll('[data-page]').forEach(button => button.setAttribute('aria-pressed', button.dataset.page === panel));
  document.querySelectorAll('[data-panel]').forEach(section => { section.hidden = section.dataset.panel !== panel; });
  if (panel === 'life') renderLife();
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
  renderSettings();
  habitatForm.elements.x.focus();
}
function endHabitat() {
  editing = dragOrigin = null;
  habitatForm.hidden = editor.hidden = draftGuide.hidden = true;
  el('display').disabled = false;
  renderSettings();
  el('draw-habitat').focus();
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
  state.regions[state.display] = region;
  position = 0;
  save();
  endHabitat();
  message('Custom habitat saved.');
});
el('cancel-habitat').onclick = endHabitat;
el('draw-habitat').onclick = startHabitat;
el('apply-preset').onclick = () => {
  state.regions[state.display] = preset(el('corner').value);
  position = 0;
  if (editing) endHabitat();
  save();
  renderSettings();
  message('Corner preset saved.');
};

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
    state[key] = check ? control.checked : ['size', 'display'].includes(key) ? Number(control.value) : control.value;
    if (key === 'display') position = 0;
    save();
    renderSettings();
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

function freshProgress() { return { focus: 0, toys: 0, accessory: 'None', memories: [] }; }
function validProgress(value) {
  const cleanProgress = freshProgress();
  if (!value) return cleanProgress;
  for (const key of ['focus', 'toys']) if (Number.isInteger(value[key])) cleanProgress[key] = clamp(value[key], 0, 9999);
  if (value.accessory === 'Bandana' && cleanProgress.toys >= 3 || value.accessory === 'Collar' && cleanProgress.focus >= 3)
    cleanProgress.accessory = value.accessory;
  if (Array.isArray(value.memories)) cleanProgress.memories = value.memories.filter(item => item && clean(item.text, 120) && Number.isFinite(item.at)).slice(0, 12);
  return cleanProgress;
}
function readLife(v) {
  const result = { ...validProgress(v), gentle: false, share: false, quiet: false, quietHide: false, bubble: false, sounds: false,
    start: '22:00', end: '07:00', volume: 35, other: null, habitats: [], reminders: [], room: [] };
  if (!v) return result;
  for (const key of ['gentle', 'share', 'quiet', 'quietHide', 'bubble', 'sounds']) result[key] = v[key] === true;
  for (const key of ['start', 'end']) if (typeof v[key] === 'string' && /^(?:[01]\d|2[0-3]):[0-5]\d$/.test(v[key])) result[key] = v[key];
  if (Number.isInteger(v.volume)) result.volume = clamp(v.volume, 0, 100);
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
function readRoom(values) {
  if (!Array.isArray(values)) return [];
  return values.filter(r => r && lists.Furniture.slice(1).includes(r.item) && Number.isInteger(r.x) && r.x >= 0 && r.x <= 100).slice(0, 3);
}
let toyEnd = 0;
let toyTarget = 0;
let pairRestUntil = 0;
let soundContext;
let reminderKey = '';
let pointerStart;
let lastLifeFrame = 0;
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
  if (!state.life.sounds || !state.life.volume || isQuiet() || focusEnd || !window.AudioContext) return;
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
  toyEnd = performance.now() + 4500;
  pairRestUntil = sharedProfile() ? toyEnd + 3500 : 0;
  react(state.motion ? 'trick' : 'walk', 4500);
  save();
  renderLife();
}
function paintLife(show, space, size, now, moving) {
  const shared = sharedProfile();
  const second = el('shared-pet');
  second.hidden = !show || !shared;
  if (!second.hidden) {
    const motion = moving && now < toyEnd;
    const pose = focusEnd || (now >= toyEnd && now < pairRestUntil) ? 'sleep' : motion ? 'nudge' : 'idle';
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
  }
  toy.classList.toggle('on-top', state.topmost);
  pet.dataset.accessory = state.life.accessory;
  const signature = JSON.stringify([show, space, state.life.room, state.topmost]);
  if (signature !== roomSignature) {
    roomSignature = signature;
    desktop.querySelectorAll('.room-object').forEach(item => item.remove());
    if (show) for (const item of state.life.room) {
      const object = document.createElement('span');
      object.className = state.topmost ? 'room-object on-top' : 'room-object';
      object.textContent = item.item.replace(/([a-z])([A-Z])/g, '$1 $2');
      const width = Math.min(92, space.w / 3);
      Object.assign(object.style, { width: `${width}px`, left: `${space.x + (space.w - width) * item.x / 100}px`, top: `${space.y + space.h - 25}px` });
      desktop.insertBefore(object, pet);
    }
  }
  if (show && moving && now >= toyEnd && now - lastLifeFrame > 7000) {
    const close = state.life.room.find(item => Math.abs(item.x / 100 * space.w - position) < 18);
    if (close) {
      lastLifeFrame = now;
      react(['DogBed','Cushion'].includes(close.item) ? 'sleep' : close.item === 'ToyBasket' ? 'nudge' : 'trick', 1600);
    }
  }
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
  for (const [index, select] of [...el('room-items').querySelectorAll('select')].entries()) {
    select.value = p.room[index]?.item ?? 'None';
    select.parentElement.nextElementSibling.querySelector('input').value = p.room[index]?.x ?? index * 50;
  }
}
function restoreControls() {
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
  for (let index = 0; index < 3; index++) {
    const label = document.createElement('label');
    label.textContent = `Object ${index + 1}`;
    const select = document.createElement('select');
    select.replaceChildren(...lists.Furniture.map(name => new Option(name.replace(/([a-z])([A-Z])/g, '$1 $2'), name)));
    label.append(select);
    const location = document.createElement('label');
    location.textContent = 'Position (%)';
    const x = document.createElement('input');
    Object.assign(x, { type: 'number', min: '0', max: '100' });
    location.append(x);
    el('room-items').append(label, location);
  }
  el('save-layout').onclick = () => {
    const draft = [...el('room-items').querySelectorAll('select')].map(select =>
      ({ item: select.value, x: select.parentElement.nextElementSibling.querySelector('input').valueAsNumber })).filter(r => r.item !== 'None');
    if (readRoom(draft).length !== draft.length || new Set(draft.map(r => r.x)).size !== draft.length) {
      lifeMessage('Give each object a different position between 0 and 100.'); return;
    }
    state.life.room = draft;
    save(); lifeMessage('Room layout saved.');
  };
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
  el('play-toy').onclick = () => playWithToy();
  pet.addEventListener('pointerdown', event => { pointerStart = event.clientX; pet.setPointerCapture(event.pointerId); });
  pet.addEventListener('pointerup', event => {
    if (pointerStart !== undefined && Math.abs(event.clientX - pointerStart) >= 5)
      playWithToy(event.clientX - desktop.getBoundingClientRect().left);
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
    if (!clean(name, 24) || !name || others.length >= 8) { lifeMessage('Enter a habitat name. PawPal can keep up to eight.'); return; }
    state.life.habitats = [...others, { name, room: state.life.room, display: state.display, region: state.regions[state.display] }];
    save(); renderLife(); lifeMessage('Habitat saved.');
  };
  el('load-room').onclick = () => {
    const habitat = state.life.habitats[Number(el('saved-habitats').value)];
    if (!habitat) return;
    state.display = habitat.display; state.regions[state.display] = habitat.region; state.life.room = habitat.room;
    position = 0; save(); restoreControls();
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
      if (file.size > 32768) throw new Error();
      const backup = JSON.parse(await file.text());
      if (backup?.PawPalBrowserBackup !== 1 || !backup.profile || !clean(backup.profile.name, 24)) throw new Error();
      const restored = readState(backup.profile);
      if (!confirm(`Replace browser companion data with the backup for ${restored.name || 'an empty habitat'}?`)) return;
      Object.assign(state, restored);
      if (state.life.gentle) state.care.updated = Date.now();
      save(); restoreControls(); lifeMessage('Browser backup restored.');
    } catch { lifeMessage('Choose a valid PawPal browser backup.'); }
  };
  renderLife();
}

new ResizeObserver(([entry]) => {
  desktopSize = entry.contentRect;
  paint(performance.now());
}).observe(desktop);
if (state.life.gentle) state.care.updated = Date.now();
updateCare();
setupLife();
renderSettings();
renderCare(undefined, true);
if (state.name) message(`${state.name} is home.`);
let frameRequest;
function animate(now) {
  if (now - lastFrame >= 30) {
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
setInterval(() => { if (!exited && state.name) { updateCare(); renderCare(); checkReminder(); } }, 15000);
