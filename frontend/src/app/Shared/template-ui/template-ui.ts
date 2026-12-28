// @ts-nocheck
// Photo viewer, camera and photo editor, taken from the design template (template/src/app/Shared/ui.js).
// Keep the logic in step with the template; do not restyle it here.

const TEMPLATES = {
  "st-viewer": "<dialog class=\"st-sheet\" id=\"viewer\" aria-labelledby=\"viewer-cap\"><div class=\"sheet-head\"><p class=\"cap\" id=\"viewer-cap\"></p><button type=\"button\" class=\"sheet-x\" data-close aria-label=\"Close\">×</button></div><div class=\"stage\"><img class=\"photo-big\" alt=\"\" draggable=\"false\"><p class=\"note\"></p></div><div class=\"viewer-bar\"><div class=\"viewer-zoom\"><button type=\"button\" class=\"vw-btn\" id=\"vw-zout\" aria-label=\"Zoom out\">−</button><button type=\"button\" class=\"vw-btn viewer-zlbl\" id=\"vw-zlbl\" title=\"Reset zoom\">100%</button><button type=\"button\" class=\"vw-btn\" id=\"vw-zin\" aria-label=\"Zoom in\">+</button></div></div><div class=\"pager\"><button type=\"button\" class=\"vw-btn\" data-go=\"-1\" aria-label=\"Previous photo\">‹</button><button type=\"button\" class=\"vw-btn\" data-go=\"1\" aria-label=\"Next photo\">›</button></div></dialog>",
  "st-pic-actions": "<dialog class=\"st-sheet pic-actions\" aria-labelledby=\"pic-act-title\"><div class=\"sheet-head\"><h2 id=\"pic-act-title\"></h2><button type=\"button\" class=\"sheet-x\" data-close aria-label=\"Close\">×</button></div><div class=\"sheet-body\"><button type=\"button\" class=\"st-btn\" id=\"act-upload\">Upload photo</button><button type=\"button\" class=\"st-btn\" id=\"act-camera\">Take photo with camera</button><button type=\"button\" class=\"st-btn\" id=\"act-edit\">Edit current photo</button><button type=\"button\" class=\"st-btn warn\" id=\"act-del\">Remove photo</button></div><div class=\"st-acts sheet-foot\"><button type=\"button\" class=\"st-btn wide\" data-close>Cancel</button></div></dialog>",
  "st-pic-camera": "<dialog class=\"st-sheet pic-camera\" aria-labelledby=\"pic-cam-title\"><div class=\"sheet-head\"><h2 id=\"pic-cam-title\"></h2><button type=\"button\" class=\"sheet-x\" data-close aria-label=\"Close\">×</button></div><div class=\"sheet-body\"><div class=\"pic-cam-wrap\"><video autoplay playsinline muted></video><p class=\"pic-cam-err\" hidden></p></div><p class=\"pic-hint\"></p></div><div class=\"st-acts sheet-foot\"><button type=\"button\" class=\"st-btn main wide\" id=\"cam-snap\" disabled>Capture</button><button type=\"button\" class=\"st-btn\" id=\"cam-flip\" hidden>Flip camera</button><button type=\"button\" class=\"st-btn\" data-close>Cancel</button></div></dialog>",
  "st-pic-editor": "<dialog class=\"st-sheet pic-editor\" aria-labelledby=\"pic-ed-title\"><div class=\"sheet-head\"><h2 id=\"pic-ed-title\"></h2><button type=\"button\" class=\"sheet-x\" data-close aria-label=\"Close\">×</button></div><div class=\"sheet-body\"><div class=\"pic-stage\" tabindex=\"0\" aria-label=\"Photo crop area. Drag or use arrow keys to position.\"><canvas></canvas></div><div class=\"pic-zoom\"><button type=\"button\" class=\"st-btn\" id=\"pic-zout\" aria-label=\"Zoom out\">−</button><input type=\"range\" id=\"pic-z\" min=\"1\" max=\"3\" step=\"0.01\" value=\"1\" aria-label=\"Zoom\"><button type=\"button\" class=\"st-btn\" id=\"pic-zin\" aria-label=\"Zoom in\">+</button></div><div class=\"pic-tools\"><button type=\"button\" class=\"st-btn\" id=\"pic-rotl\" aria-label=\"Rotate left 90 degrees\">↺ 90°</button><button type=\"button\" class=\"st-btn\" id=\"pic-rotr\" aria-label=\"Rotate right 90 degrees\">↻ 90°</button><button type=\"button\" class=\"st-btn\" id=\"pic-flip\" aria-pressed=\"false\">Flip</button><button type=\"button\" class=\"st-btn\" id=\"pic-reset\">Reset</button><button type=\"button\" class=\"st-btn\" id=\"pic-change\">Change photo</button></div><p class=\"pic-hint\"></p></div><div class=\"st-acts sheet-foot\"><button type=\"button\" class=\"st-btn main wide\" id=\"pic-confirm\">Confirm</button><button type=\"button\" class=\"st-btn\" data-close>Cancel</button></div></dialog>",
  "st-pic-remove-default": "<p>This photo will be removed.</p>"
};

function t(id) {
  const holder = document.createElement('template');
  holder.innerHTML = TEMPLATES[id];
  return holder.content.firstElementChild;
}

let toast = (message, tone) => {};
export function setToast(fn) {
  toast = fn;
}

  function setBusyContent(btn, text) {
    const spin = document.createElement('i');
    spin.className = 'spin';
    spin.setAttribute('aria-hidden', 'true');
    btn.replaceChildren(spin, document.createTextNode(text));
  }
  function openSheet(dialog) {
    dialog.showModal();
    dialog.querySelectorAll('[data-close]').forEach(b => b.onclick = ev => { ev.stopPropagation(); dialog.close(); });
    // Click on the backdrop acts as Cancel. The press must start there too, so a text-selection drag does not close.
    const outside = ev => {
      if (ev.target !== dialog) return false;
      const r = dialog.getBoundingClientRect();
      return ev.clientX < r.left || ev.clientX > r.right || ev.clientY < r.top || ev.clientY > r.bottom;
    };
    let pressed = false;
    dialog.onpointerdown = ev => { pressed = outside(ev); }; // no return: false would cancel focus
    // A typed draft survives a stray tap outside; Cancel still discards it.
    const edited = () => [...dialog.querySelectorAll('input, textarea')].some(f => f.value !== f.defaultValue);
    dialog.onclick = ev => { if (pressed && outside(ev) && !edited()) dialog.querySelector('[data-close]')?.click(); };
    // A destructive sheet opens on Cancel, so a double tap cannot delete.
    if (dialog.classList.contains('danger')) (dialog.querySelector('.sheet-foot [data-close]') || dialog.querySelector('[data-close]'))?.focus();
    return dialog;
  }
  function viewPhotos(items, start = 0) {
    const d = t('st-viewer');
    const many = items.length > 1, opener = document.activeElement;
    d.querySelector('.pager').hidden = !many;
    const stage = d.querySelector('.stage'), big = d.querySelector('img'), cap = d.querySelector('.cap'), note = d.querySelector('.note');
    const zLbl = d.querySelector('#vw-zlbl'), zOut = d.querySelector('#vw-zout'), zIn = d.querySelector('#vw-zin');
    let at = 0, zoom = 1, panX = 0, panY = 0;
    const MIN_Z = 1, MAX_Z = 4;

    const applyTransform = () => {
      const maxX = Math.max(0, (big.clientWidth * zoom - stage.clientWidth) / 2);
      const maxY = Math.max(0, (big.clientHeight * zoom - stage.clientHeight) / 2);
      panX = Math.min(maxX, Math.max(-maxX, panX));
      panY = Math.min(maxY, Math.max(-maxY, panY));
      big.style.transform = `translate3d(${panX}px, ${panY}px, 0) scale(${zoom})`;
      stage.classList.toggle('zoomed', zoom > 1);
      zLbl.textContent = `${Math.round(zoom * 100)}%`;
      zOut.disabled = zoom <= MIN_Z;
      zIn.disabled = zoom >= MAX_Z;
      zLbl.setAttribute('aria-label', `Zoom ${zLbl.textContent}, reset`);
    };
    // x and y: screen point that stays still while zooming; the centre when omitted.
    const setZoom = (next, x, y) => {
      const prev = zoom;
      zoom = Math.min(MAX_Z, Math.max(MIN_Z, next));
      if (x !== undefined) {
        const r = stage.getBoundingClientRect(), cx = x - r.left - r.width / 2, cy = y - r.top - r.height / 2;
        panX = cx - (cx - panX) * zoom / prev;
        panY = cy - (cy - panY) * zoom / prev;
      }
      if (zoom === 1) { panX = 0; panY = 0; }
      applyTransform();
    };

    big.onload = () => { note.hidden = true; applyTransform(); };
    big.onerror = () => { note.hidden = false; note.textContent = 'Photo could not load. Check your signal and try again.'; };
    const show = i => {
      at = (i + items.length) % items.length;
      zoom = 1; panX = 0; panY = 0;
      note.hidden = false; note.textContent = 'Loading photo…';
      big.src = items[at].url;
      cap.textContent = items[at].caption + (many ? ` · ${at + 1} of ${items.length}` : '');
      big.alt = items[at].caption;
      applyTransform();
      if (many) new Image().src = items[(at + 1) % items.length].url;
    };

    zOut.onclick = () => setZoom(zoom - 0.5);
    zIn.onclick = () => setZoom(zoom + 0.5);
    zLbl.onclick = () => setZoom(1);
    d.addEventListener('click', ev => { const b = ev.target.closest('[data-go]'); if (b) show(at + Number(b.dataset.go)); });
    d.onkeydown = ev => {
      if (items.length > 1 && ev.key === 'ArrowLeft') show(at - 1);
      else if (items.length > 1 && ev.key === 'ArrowRight') show(at + 1);
      else if (ev.key === '+' || ev.key === '=') setZoom(zoom + 0.5);
      else if (ev.key === '-') setZoom(zoom - 0.5);
      else if (ev.key === '0') setZoom(1);
    };

    const pointers = new Map();
    let swipeX = 0, swipeY = 0, lastPinch = 0, moved = false, mouse = false;
    const pinchDist = () => { const [a, b] = [...pointers.values()]; return Math.hypot(b.x - a.x, b.y - a.y); };
    stage.addEventListener('pointerdown', ev => {
      if (ev.button !== 0) return;
      mouse = ev.pointerType === 'mouse';
      stage.setPointerCapture(ev.pointerId);
      pointers.set(ev.pointerId, { x: ev.clientX, y: ev.clientY });
      stage.classList.add('dragging');
      if (pointers.size === 1) { moved = false; swipeX = ev.clientX; swipeY = ev.clientY; }
      if (pointers.size === 2) lastPinch = pinchDist();
    });
    stage.addEventListener('pointermove', ev => {
      const prev = pointers.get(ev.pointerId);
      if (!prev) return;
      if (Math.hypot(ev.clientX - swipeX, ev.clientY - swipeY) > 4) moved = true;
      if (pointers.size === 1 && zoom > 1) {
        const dx = ev.clientX - prev.x, dy = ev.clientY - prev.y;
        panX += dx; panY += dy;
        pointers.set(ev.pointerId, { x: ev.clientX, y: ev.clientY });
        applyTransform();
      } else if (pointers.size === 2) {
        moved = true;
        pointers.set(ev.pointerId, { x: ev.clientX, y: ev.clientY });
        const dist = pinchDist();
        if (lastPinch > 0) setZoom(zoom * (dist / lastPinch));
        lastPinch = dist;
      }
    });
    const endPtr = ev => {
      if (!pointers.has(ev.pointerId)) return;
      if (mouse && !moved && ev.type === 'pointerup') setZoom(zoom > 1 ? 1 : 2, ev.clientX, ev.clientY);
      else if (pointers.size === 1 && zoom === 1 && moved && items.length > 1) {
        const dx = ev.clientX - swipeX;
        if (Math.abs(dx) > 40) show(at + (dx < 0 ? 1 : -1));
      }
      pointers.delete(ev.pointerId);
      if (pointers.size < 2) lastPinch = 0;
      if (pointers.size === 0) stage.classList.remove('dragging');
    };
    stage.addEventListener('pointerup', endPtr);
    stage.addEventListener('pointercancel', endPtr);
    stage.addEventListener('dblclick', ev => { if (!mouse) setZoom(zoom > 1 ? 1 : 2, ev.clientX, ev.clientY); });
    stage.addEventListener('wheel', ev => { ev.preventDefault(); setZoom(zoom - ev.deltaY * 0.002, ev.clientX, ev.clientY); }, { passive: false });

    d.addEventListener('close', () => { d.remove(); if (opener?.isConnected) opener.focus(); });
    document.body.append(d);
    show(start);
    openSheet(d);
  }
  async function resizeImage(file, max = 1600) {
    const bmp = await createImageBitmap(file);
    const scale = Math.min(1, max / Math.max(bmp.width, bmp.height));
    const c = document.createElement('canvas');
    c.width = Math.round(bmp.width * scale); c.height = Math.round(bmp.height * scale);
    c.getContext('2d').drawImage(bmp, 0, 0, c.width, c.height);
    const blob = await new Promise(r => c.toBlob(r, 'image/jpeg', 0.8));
    return new File([blob], file.name.replace(/\.\w+$/, '') + '.jpg', { type: 'image/jpeg' });
  }
  function createPhotoPicker({
    input,
    currentUrl = '',
    cameraOnly = false,
    shape = 'circle',
    aspect = 1,
    getAspect,
    outWidth = 512,
    outHeight = 512,
    title = 'Photo',
    editTitle = 'Adjust photo',
    cameraTitle = 'Take photo',
    removeTitle = 'Remove photo?',
    removeBody = '#st-pic-remove-default',
    removeLabel = 'Remove photo',
    fileName = 'photo.jpg',
    onSave,
    onMulti,
    onDelete
  }) {
    let activeEditor = null;

    function openActions() {
      activeEditor?.close();
      const opener = document.activeElement;
      const d = t('st-pic-actions');
      d.querySelector('#pic-act-title').textContent = title;
      const upload = d.querySelector('#act-upload');
      const edit = d.querySelector('#act-edit');
      const del = d.querySelector('#act-del');
      upload.hidden = cameraOnly;
      edit.hidden = !currentUrl;
      del.hidden = !(currentUrl && onDelete);
      del.textContent = removeLabel;
      document.body.append(d);
      upload.addEventListener('click', () => { d.close(); input?.click(); });
      d.querySelector('#act-camera').onclick = () => { d.close(); openCamera(); };
      edit.addEventListener('click', async () => {
        d.close();
        try { openEditor(await (await fetch(currentUrl)).blob()); }
        catch { toast('Could not load current photo for editing.', 'error'); }
      });
      del.addEventListener('click', () => {
        d.close();
        confirmDelete();
      });
      d.addEventListener('close', () => { d.remove(); if (opener?.isConnected) opener.focus(); });
      openSheet(d);
    }

    function confirmDelete() {
      if (!onDelete) return;
      sheet(removeTitle, removeBody, removeLabel, onDelete, 'danger');
    }

    function openCamera() {
      activeEditor?.close();
      const opener = document.activeElement;
      const d = t('st-pic-camera');
      d.querySelector('#pic-cam-title').textContent = cameraTitle;
      const wrap = d.querySelector('.pic-cam-wrap');
      if (shape === 'rect') wrap.classList.add('rect');
      d.querySelector('.pic-hint').textContent = shape === 'rect' ? 'Frame the shot inside the box.' : 'Center your face inside the circle.';
      document.body.append(d);

      const video = d.querySelector('video');
      const errEl = d.querySelector('.pic-cam-err');
      const snapBtn = d.querySelector('#cam-snap');
      const flipBtn = d.querySelector('#cam-flip');
      let stream = null, facing = shape === 'rect' ? 'environment' : 'user';

      const stopStream = () => { stream?.getTracks().forEach(t => t.stop()); stream = null; };
      const startStream = async () => {
        stopStream();
        if (!navigator.mediaDevices?.getUserMedia) {
          errEl.hidden = false;
          errEl.textContent = cameraOnly
            ? 'Camera is not supported in this browser. Enable camera access to take a photo.'
            : 'Camera is not supported in this browser. Use Upload photo instead.';
          return;
        }
        try {
          stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: facing }, audio: false });
          video.srcObject = stream;
          video.style.transform = facing === 'user' ? 'scaleX(-1)' : 'none';
          errEl.hidden = true;
          snapBtn.disabled = false;
          const devs = await navigator.mediaDevices.enumerateDevices().catch(() => []);
          flipBtn.hidden = devs.filter(x => x.kind === 'videoinput').length < 2;
        } catch {
          errEl.hidden = false;
          errEl.textContent = cameraOnly
            ? 'Camera access was denied or unavailable. Enable camera access to take a photo.'
            : 'Camera access was denied or unavailable. Use Upload photo instead.';
          snapBtn.disabled = true;
        }
      };

      flipBtn.onclick = () => { facing = facing === 'user' ? 'environment' : 'user'; startStream(); };
      snapBtn.onclick = () => {
        if (!video.videoWidth || !video.videoHeight) return;
        const c = document.createElement('canvas');
        c.width = video.videoWidth; c.height = video.videoHeight;
        const ctx = c.getContext('2d');
        if (facing === 'user') { ctx.translate(c.width, 0); ctx.scale(-1, 1); }
        ctx.drawImage(video, 0, 0);
        stopStream();
        d.close();
        openEditor(c);
      };
      d.addEventListener('close', () => { stopStream(); d.remove(); if (opener?.isConnected) opener.focus(); });
      openSheet(d);
      startStream();
    }

    async function openEditor(source) {
      let bmp;
      try { bmp = await createImageBitmap(source); }
      catch { toast('Could not open that image. Choose a JPG, PNG or WebP file.', 'error'); return; }

      const curAspect = typeof getAspect === 'function' ? getAspect() : aspect;
      const curOutH = shape === 'rect' ? Math.max(1, Math.round(outWidth / curAspect)) : outHeight;
      activeEditor?.close();
      const opener = document.activeElement;
      const d = t('st-pic-editor');
      activeEditor = d;
      if (shape === 'rect' && curAspect >= 2.2) d.classList.add('wide-rect');
      d.querySelector('#pic-ed-title').textContent = editTitle;
      d.querySelector('.pic-hint').textContent = shape === 'rect' ? 'Drag to move, zoom or rotate to fit the frame.' : 'Drag to move, zoom or rotate to fit the circle.';
      document.body.append(d);

      const stage = d.querySelector('.pic-stage');
      const canvas = d.querySelector('canvas');
      const ctx = canvas.getContext('2d');
      const range = d.querySelector('#pic-z');
      const flipBtn = d.querySelector('#pic-flip');
      const confirmBtn = d.querySelector('#pic-confirm');
      const MIN_ZOOM = 1, MAX_ZOOM = 3;
      let zoom = 1, offsetX = 0, offsetY = 0, rot = 0, flipX = false, isDragging = false, gridTimer = 0;

      const metrics = () => {
        const w = stage.clientWidth || 296;
        const h = stage.clientHeight || w;
        let cropW, cropH;
        if (shape === 'rect') {
          cropW = w * 0.9;
          cropH = cropW / curAspect;
          if (cropH > h * 0.86) { cropH = h * 0.86; cropW = cropH * curAspect; }
        } else {
          cropW = cropH = Math.min(w, h) * 0.84;
        }
        const effW = rot % 180 === 0 ? bmp.width : bmp.height;
        const effH = rot % 180 === 0 ? bmp.height : bmp.width;
        const baseScale = Math.max(cropW / effW, cropH / effH);
        return { w, h, cropW, cropH, cropR: cropW / 2, effW, effH, baseScale };
      };
      const clampOffsets = () => {
        const { cropW, cropH, effW, effH, baseScale } = metrics();
        const maxX = Math.max(0, (effW * baseScale * zoom - cropW) / 2);
        const maxY = Math.max(0, (effH * baseScale * zoom - cropH) / 2);
        offsetX = Math.min(maxX, Math.max(-maxX, offsetX));
        offsetY = Math.min(maxY, Math.max(-maxY, offsetY));
      };
      const cropPath = (c, cx, cy, cropW, cropH, cropR, ccw = false) => {
        if (shape === 'rect') {
          const x = cx - cropW / 2, y = cy - cropH / 2;
          if (ccw) c.rect(x + cropW, y, -cropW, cropH);
          else c.rect(x, y, cropW, cropH);
        } else {
          c.arc(cx, cy, cropR, 0, Math.PI * 2, ccw);
        }
      };
      const draw = () => {
        const { w, h, cropW, cropH, cropR, baseScale } = metrics();
        const dpr = window.devicePixelRatio || 1;
        if (canvas.width !== Math.round(w * dpr) || canvas.height !== Math.round(h * dpr)) {
          canvas.width = Math.round(w * dpr);
          canvas.height = Math.round(h * dpr);
        }
        clampOffsets();
        const cx = w / 2, cy = h / 2;

        ctx.save();
        ctx.scale(dpr, dpr);
        ctx.clearRect(0, 0, w, h);

        ctx.save();
        ctx.translate(cx + offsetX, cy + offsetY);
        ctx.rotate((rot * Math.PI) / 180);
        ctx.scale((flipX ? -1 : 1) * baseScale * zoom, baseScale * zoom);
        ctx.drawImage(bmp, -bmp.width / 2, -bmp.height / 2);
        ctx.restore();

        if (isDragging) {
          ctx.save();
          ctx.beginPath();
          cropPath(ctx, cx, cy, cropW, cropH, cropR, false);
          ctx.clip();
          ctx.strokeStyle = 'rgba(255, 255, 255, 0.38)';
          ctx.lineWidth = 1;
          const left = cx - cropW / 2, top = cy - cropH / 2;
          for (const k of [1, 2]) {
            ctx.beginPath(); ctx.moveTo(left + (cropW / 3) * k, top); ctx.lineTo(left + (cropW / 3) * k, top + cropH); ctx.stroke();
            ctx.beginPath(); ctx.moveTo(left, top + (cropH / 3) * k); ctx.lineTo(left + cropW, top + (cropH / 3) * k); ctx.stroke();
          }
          ctx.restore();
        }

        ctx.beginPath();
        ctx.rect(0, 0, w, h);
        cropPath(ctx, cx, cy, cropW, cropH, cropR, true);
        ctx.fillStyle = 'rgba(19, 41, 75, 0.58)';
        ctx.fill('evenodd');

        ctx.beginPath();
        cropPath(ctx, cx, cy, cropW, cropH, cropR, false);
        ctx.lineWidth = 2.5;
        ctx.strokeStyle = '#ffffff';
        ctx.stroke();
        ctx.restore();
      };
      const setZoom = next => {
        zoom = Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, next));
        range.value = zoom.toFixed(2);
        draw();
      };

      const pointers = new Map();
      let lastPinchDist = 0;
      const pinchDist = () => {
        const [a, b] = [...pointers.values()];
        return Math.hypot(b.x - a.x, b.y - a.y);
      };
      stage.addEventListener('pointerdown', ev => {
        stage.setPointerCapture(ev.pointerId);
        pointers.set(ev.pointerId, { x: ev.clientX, y: ev.clientY });
        isDragging = true;
        if (pointers.size === 2) lastPinchDist = pinchDist();
        draw();
      });
      stage.addEventListener('pointermove', ev => {
        const prev = pointers.get(ev.pointerId);
        if (!prev) return;
        if (pointers.size === 1) {
          offsetX += ev.clientX - prev.x;
          offsetY += ev.clientY - prev.y;
          pointers.set(ev.pointerId, { x: ev.clientX, y: ev.clientY });
          draw();
        } else if (pointers.size === 2) {
          pointers.set(ev.pointerId, { x: ev.clientX, y: ev.clientY });
          const dist = pinchDist();
          if (lastPinchDist > 0) setZoom(zoom * (dist / lastPinchDist));
          lastPinchDist = dist;
        }
      });
      const endPointer = ev => {
        pointers.delete(ev.pointerId);
        if (pointers.size < 2) lastPinchDist = 0;
        if (pointers.size === 0) { isDragging = false; draw(); }
      };
      stage.addEventListener('pointerup', endPointer);
      stage.addEventListener('pointercancel', endPointer);
      stage.addEventListener('wheel', ev => { ev.preventDefault(); setZoom(zoom - ev.deltaY * 0.0015); }, { passive: false });
      stage.addEventListener('keydown', ev => {
        const step = 10;
        let moved = true;
        if (ev.key === 'ArrowLeft') offsetX -= step;
        else if (ev.key === 'ArrowRight') offsetX += step;
        else if (ev.key === 'ArrowUp') offsetY -= step;
        else if (ev.key === 'ArrowDown') offsetY += step;
        else moved = false;
        if (!moved) return;
        ev.preventDefault();
        isDragging = true;
        clearTimeout(gridTimer);
        gridTimer = setTimeout(() => { isDragging = false; draw(); }, 500);
        draw();
      });

      range.addEventListener('input', () => setZoom(Number(range.value)));
      d.querySelector('#pic-zout').onclick = () => setZoom(zoom - 0.15);
      d.querySelector('#pic-zin').onclick = () => setZoom(zoom + 0.15);
      d.querySelector('#pic-rotl').onclick = () => { rot = (rot + 270) % 360; draw(); };
      d.querySelector('#pic-rotr').onclick = () => { rot = (rot + 90) % 360; draw(); };
      flipBtn.onclick = () => { flipX = !flipX; flipBtn.setAttribute('aria-pressed', String(flipX)); draw(); };
      d.querySelector('#pic-reset').onclick = () => {
        zoom = 1; offsetX = 0; offsetY = 0; rot = 0; flipX = false;
        range.value = '1'; flipBtn.setAttribute('aria-pressed', 'false');
        draw();
      };
      d.querySelector('#pic-change').onclick = () => { d.close(); openActions(); };

      confirmBtn.onclick = async () => {
        if (confirmBtn.disabled) return;
        confirmBtn.disabled = true;
        confirmBtn.setAttribute('aria-busy', 'true');
        setBusyContent(confirmBtn, 'Saving...');
        try {
          const { cropW, baseScale } = metrics();
          const ratio = outWidth / cropW;
          const outCanvas = document.createElement('canvas');
          outCanvas.width = outWidth; outCanvas.height = curOutH;
          const octx = outCanvas.getContext('2d');
          octx.translate(outWidth / 2 + offsetX * ratio, curOutH / 2 + offsetY * ratio);
          octx.rotate((rot * Math.PI) / 180);
          octx.scale((flipX ? -1 : 1) * baseScale * zoom * ratio, baseScale * zoom * ratio);
          octx.drawImage(bmp, -bmp.width / 2, -bmp.height / 2);
          const blob = await new Promise(r => outCanvas.toBlob(r, 'image/jpeg', 0.88));
          const cropped = new File([blob], fileName, { type: 'image/jpeg' });
          await onSave(cropped);
          d.close();
        } catch (err) {
          confirmBtn.disabled = false;
          confirmBtn.removeAttribute('aria-busy');
          confirmBtn.textContent = 'Confirm';
          toast(err?.detail || err?.title || 'Could not save photo', 'error');
        }
      };

      d.addEventListener('close', () => {
        clearTimeout(gridTimer);
        if (activeEditor === d) activeEditor = null;
        bmp.close?.();
        d.remove();
        if (opener?.isConnected) opener.focus();
      });
      openSheet(d);
      draw();
    }

    if (input) {
      input.onchange = ev => {
        const list = [...ev.target.files];
        ev.target.value = '';
        if (!list.length) return;
        if (list.length > 1 && onMulti) onMulti(list);
        else openEditor(list[0]);
      };
    }

    return { openActions, openEditor, openCamera, confirmDelete, setCurrentUrl: url => { currentUrl = url || ''; } };
  }

export { openSheet, viewPhotos, createPhotoPicker };
