// SPDX-License-Identifier: Apache-2.0
'use strict';

const embeddedSprites = null;

const pet = document.querySelector('#pet');
const species = document.querySelector('#species');
const motion = document.querySelector('#motion');
const reply = document.querySelector('#reply');
const frameCounts = { idle: 5, walk: 6, sleep: 4, eat: 3, greet: 3 };
const activities = {
  feed: ['eat', 'That was delicious!'],
  play: ['walk', 'That was fun!'],
  talk: ['greet', 'This little corner feels like home.'],
  nap: ['sleep', 'A little rest sounds lovely.']
};

let activity = 'idle';
let frame = 0;
let phase = 0;
let timer;

function redraw() {
  const count = frameCounts[activity];
  const shown = motion.checked ? 0 : frame % count;
  const source = `../assets/pets/${species.value}/${activity}-${shown}.png`;
  pet.src = embeddedSprites?.[source] ?? source;
  pet.alt = species.value === 'cat' ? 'Orange tabby' : 'Golden dog';
  const position = motion.checked ? 0.5 : 1 - Math.abs(phase - 1);
  pet.style.left = `calc((100% - 96px) * ${position})`;
  pet.style.transform = phase > 1 && !motion.checked ? 'scaleX(-1)' : '';
}

function updateAnimation() {
  clearInterval(timer);
  redraw();
  if (motion.checked)
    return;
  timer = setInterval(() => {
    frame++;
    if (activity === 'walk')
      phase = (phase + 0.026) % 2;
    redraw();
  }, activity === 'walk' ? 100 : activity === 'sleep' ? 650 : 420);
}

motion.checked = matchMedia('(prefers-reduced-motion: reduce)').matches;
for (const button of document.querySelectorAll('[data-action]')) {
  button.addEventListener('click', () => {
    [activity, reply.textContent] = activities[button.dataset.action];
    frame = 0;
    updateAnimation();
  });
}

species.addEventListener('change', redraw);
motion.addEventListener('change', updateAnimation);
document.addEventListener('visibilitychange', () => {
  if (document.hidden)
    clearInterval(timer);
  else
    updateAnimation();
});
updateAnimation();
