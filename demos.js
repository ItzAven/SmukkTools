'use strict';
// The six English chapters follow the time codes of the local demonstration clips.
const captions = {
  island: ["Smukk Island", "#75f0d2", ["Smukk Island", "Hover over the pill to open your controls."], ["Now playing", "Use a compatible media player to pause or skip a track."], ["Pick your tools", "Open Plugin Store and turn on the modules you need."], ["Make it yours", "Choose Reorder, drag a row into place and select Save."], ["Choose a style", "Adjust your accent, corners and size in Appearance."], ["Stay focused", "Start a 25-minute timer and collapse the island."]],
  sight: [
    'Smukk Sight',
    '#b69aff',
    ['Choose a shape', 'Start with the classic cross or try one of ten designs.'],
    ['Try a ring', 'Pick Hollow circle to keep a clear view of your target.'],
    ['Fine-tune it', 'Use Size and Thickness to adjust the line weight and radius.'],
    ['Find contrast', 'Pick a swatch, enter a HEX color or test another background.'],
    ['Save a profile', 'Name your design and save it. Use JSON to move it to another device.'],
    [
      'Show the overlay',
      'In the Windows app, pick a monitor and press Ctrl + Shift + X. Check game rules first.',
    ],
  ],
  brave: [
    'Brave Password Fix',
    '#ffac75',
    [
      'Before you start',
      'Save your work. This Windows script changes a computer-wide policy and force-closes Brave.',
    ],
    ['Review the file', 'Check the source before running the batch file. It requests administrator access.'],
    ['Check the policy', 'Choose 3 to inspect the current password manager policy without changing it.'],
    [
      'Choose a setting',
      'Option 1 enables the policy. Option 2 disables it. Neither option recovers lost passwords.',
    ],
    [
      'Restart Brave',
      'After a change the script closes Brave and tries to reopen it. Start it manually if needed.',
    ],
    ['Verify and exit', 'Use 3 to check the policy again. Choose 4 to leave the menu.'],
  ],
  palette: [
    'Color picker',
    '#ffa5cc',
    ['Pick a color', 'Open the color panel to see a live swatch and its numeric values.'],
    ['Paste a HEX code', 'Enter six hexadecimal digits and press Tab to apply the new color.'],
    ['Change the red', 'The first RGB field sets the red channel from 0 to 255.'],
    ['Mix the green', 'Try a smaller green value. The swatch and HEX code update together.'],
    ['Adjust the blue', 'Reduce blue to turn this pink into a warm orange.'],
    ['Copy the result', 'Select Copy HEX and paste your new color into Smukk Sight.'],
  ],
  keyboard: [
    'Keyboard test',
    '#9ecaff',
    ['Start the test', 'Keep this panel open and use your physical keyboard.'],
    ['Hold a key', 'The key code appears above. The highlighted tile means it is still down.'],
    ['Check movement', 'Try W, A, S and D. Released keys remain in your test list.'],
    ['Combine keys', 'Hold Shift and W together. Both tiles should light up at the same time.'],
    ['Try the arrows', 'Press the arrow keys to see their individual codes. Avoid typing private text.'],
    ['Clear the list', 'Select Clear to start over. Closing the test also removes the key list.'],
  ],
  mouse: [
    'Reaction test',
    '#ffb17a',
    ['Start a round', 'Choose Reaction and click Start. Keep your pointer in the box.'],
    ['Wait for green', 'The delay varies each time. Clicking early cancels this attempt.'],
    ['Click now', 'Click as soon as the box turns green. The timer measures your reaction in milliseconds.'],
    ['Compare times', 'Try again to beat your best time. A lower number means a faster reaction.'],
    ['Test click speed', 'Switch to Click test. The first click starts a five-second round.'],
    ['Read your score', 'Check the total and average clicks per second, then try another round.'],
  ],
  image: [
    'Image converter',
    '#70dfc2',
    ['Choose a file', 'Open a PNG, JPEG or WebP file. Processing happens on your device.'],
    ['Check the preview', 'Inspect your picture and compare its original and estimated output sizes.'],
    ['Resize in pixels', 'Enter a new width. The height adjusts to keep the original proportions.'],
    ['Choose a format', 'JPEG works well for photos. Use PNG or WebP to keep transparency.'],
    ['Set the quality', 'For JPEG and WebP, reduce quality to make the file smaller. Check the preview.'],
    ['Download a copy', 'Select Download to save the converted file. Your original stays untouched.'],
  ],
};
// Small, local MP4s stay seekable even on static hosts that ignore HTTP Range.
// At most six object URLs (about 3 MB total) live until this page is unloaded.
const videoFiles = new Map();
function localMovie(src) {
  if (location.protocol === 'file:') return Promise.resolve(src);
  if (!videoFiles.has(src)) {
    const download = fetch(src)
      .then(async (response) => {
        if (!response.ok) throw Error('Missing demo');
        return URL.createObjectURL(new Blob([await response.arrayBuffer()], { type: 'video/mp4' }));
      })
      .catch(() => {
        videoFiles.delete(src);
        return src;
      });
    videoFiles.set(src, download);
  }
  return videoFiles.get(src);
}
function demoPlayer(src, name, poster) {
  const builtIn = src.startsWith('assets/') && src.endsWith('.mp4') && Object.prototype.hasOwnProperty.call(captions, src.slice(7, -4));
  const video = el('video', { controls: true, playsInline: true, preload: 'none', ariaLabel: name });
  if (poster) video.poster = poster;
  else if (builtIn) video.poster = src.replace('.mp4', '-demo.jpg');
  const player = el('div', { className: 'demo-player' }, video);
  if (!builtIn) {
    video.src = src;
    player.playDemo = () => video.play().catch(() => {});
    return player;
  }
  video.dataset.movie = src;
  video.muted = true;
  const ready = localMovie(src).then((url) => {
    if (!player.isConnected) return;
    video.preload = 'metadata';
    video.src = url;
  });
  let destination;
  function seek() {
    if (destination !== undefined && video.readyState >= 1) {
      video.currentTime = destination;
      destination = undefined;
    }
  }
  video.addEventListener('loadedmetadata', seek);
  player.playDemo = (time) => {
    destination = time;
    ready.then(() => {
      if (!player.isConnected) return;
      seek();
      video.play().catch(() => {});
    });
  };
  const scenes = captions[src.slice(7, -4)].slice(2);
  const title = el('strong'),
    text = el('span'),
    step = el('small');
  const caption = el('div', { className: 'demo-caption', lang: 'en' }, step, title, text);
  const jump = el('div', { className: 'demo-steps', lang: 'en' });
  let current = -1;
  function showChapter(i) {
    if (i === current) return;
    current = i;
    const [heading, body] = scenes[i];
    title.textContent = heading;
    text.textContent = body;
    step.textContent = 'STEP 0' + (i + 1) + ' / 06';
    Array.from(jump.children).forEach((btn, idx) =>
      btn.setAttribute('aria-current', i === idx ? 'step' : 'false')
    );
  }
  scenes.forEach(([heading], i) => {
    const label = '0:' + String(i * 5).padStart(2, '0') + ' · ' + heading;
    jump.append(
      el(
        'button',
        {
          type: 'button',
          title: label,
          ariaLabel: label,
          onclick: () => {
            showChapter(i);
            player.playDemo(i * 5);
          },
        },
        String(i + 1)
      )
    );
  });
  const sync = () => showChapter(Math.min(5, Math.floor(video.currentTime / 5)));
  video.addEventListener('timeupdate', sync);
  video.addEventListener('seeked', sync);
  sync();
  player.append(caption, jump);
  return player;
}
