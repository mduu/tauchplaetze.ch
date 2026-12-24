// Gemeinsamer Teil der 3D-Ansichten von Platz (site3d.js) und See (lake3d.js): three.js laden, Kamera und Steuerung,
// Wechsel zwischen Karte und 3D.
window.Viewer3d = (function () {
  'use strict';

  const reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  let libraries = null;

  function loadScript(src) {
    return new Promise(function (resolve, reject) {
      const existing = document.querySelector('script[data-src="' + src + '"]');
      if (existing) {
        if (existing.dataset.loaded) { resolve(); } else { existing.addEventListener('load', resolve); existing.addEventListener('error', reject); }
        return;
      }
      const script = document.createElement('script');
      script.src = src;
      script.dataset.src = src;
      script.onload = function () { script.dataset.loaded = 'true'; resolve(); };
      script.onerror = reject;
      document.head.appendChild(script);
    });
  }

  function loadLibraries(stage) {
    if (!libraries) {
      libraries = loadScript(stage.dataset.three).then(function () { return loadScript(stage.dataset.orbit); }).catch(function (error) {
        libraries = null;
        document.querySelectorAll('script[data-src]:not([data-loaded])').forEach(function (script) { script.remove(); });
        throw error;
      });
    }
    return libraries;
  }

  let webGl = null;

  function webGlAvailable() {
    if (webGl === null) {
      webGl = hasWebGl();
    }
    return webGl;
  }

  function hasWebGl() {
    try {
      const canvas = document.createElement('canvas');
      return !!(window.WebGLRenderingContext && (canvas.getContext('webgl2') || canvas.getContext('webgl')));
    } catch (e) {
      return false;
    }
  }

  // LV95 aus WGS84, Näherungsformeln von swisstopo (rund 1 m genau).
  function toLv95(lat, lng) {
    const phi = (lat * 3600 - 169028.66) / 10000;
    const lambda = (lng * 3600 - 26782.5) / 10000;
    return {
      e: 2600072.37 + 211455.93 * lambda - 10938.51 * lambda * phi - 0.36 * lambda * phi * phi - 44.54 * lambda * lambda * lambda,
      n: 1200147.07 + 308807.95 * phi + 3745.25 * lambda * lambda + 76.63 * phi * phi - 194.56 * lambda * lambda * phi + 119.79 * phi * phi * phi
    };
  }

  function escapeHtml(text) {
    return String(text).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; });
  }

  /**
   * Zeichenfläche mit Kamera und Steuerung. `options`: near, far, minDistance, maxDistance, `viewOf(name, camera)` mit pos und target,
   * dazu optional `render(dt, now)` vor jedem Bild, `resized(höhe)` und `disposed()`.
   */
  function createRig(stage, created, options) {
    const THREE = window.THREE;
    const viewer = stage.querySelector('[data-3d-viewer]');
    const canvas = viewer.querySelector('canvas');
    const labelsEl = viewer.querySelector('[data-3d-labels]');
    const hint = viewer.querySelector('[data-3d-hint]');
    const btnSpin = viewer.querySelector('[data-3d-spin]');

    const renderer = new THREE.WebGLRenderer({ canvas: canvas, antialias: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(40, 1, options.near, options.far);
    const controls = new THREE.OrbitControls(camera, canvas);
    controls.enableDamping = true; controls.dampingFactor = 0.08;
    controls.minDistance = options.minDistance; controls.maxDistance = options.maxDistance;
    controls.minPolarAngle = 0; controls.maxPolarAngle = Math.PI;
    controls.enablePan = true; controls.screenSpacePanning = true;
    controls.rotateSpeed = 0.9; controls.autoRotateSpeed = 0.6;
    controls.listenToKeyEvents(canvas);
    controls.touches = { ONE: THREE.TOUCH.ROTATE, TWO: THREE.TOUCH.DOLLY_PAN };
    canvas.tabIndex = 0;
    canvas.addEventListener('wheel', zoomOnlyWithModifier, { capture: true });
    created.renderer = renderer; created.controls = controls; created.wheel = zoomOnlyWithModifier;

    let fly = null;
    function setView(name, instant) {
      const v = options.viewOf(name, camera);
      viewer.querySelectorAll('[data-view]').forEach(function (b) { b.setAttribute('aria-pressed', String(b.dataset.view === name)); });
      if (instant || reduceMotion) { camera.position.copy(v.pos); controls.target.copy(v.target); controls.update(); return; }
      fly = { from: camera.position.clone(), fromT: controls.target.clone(), to: v.pos, toT: v.target, t: 0 };
    }

    let nudgeTimer = 0;
    function zoomOnlyWithModifier(event) {
      if (!event.ctrlKey && !event.metaKey) {
        event.stopImmediatePropagation();
        nudgeHint();
      }
    }
    function nudgeHint() {
      hint.classList.remove('gone');
      hint.classList.add('nudge');
      clearTimeout(nudgeTimer);
      nudgeTimer = setTimeout(function () { hint.classList.remove('nudge'); }, 1600);
    }

    function resize() {
      const w = canvas.clientWidth, h = canvas.clientHeight;
      if (!w || !h) { return; }
      renderer.setSize(w, h, false);
      camera.aspect = w / h; camera.updateProjectionMatrix();
      if (options.resized) { options.resized(h); }
    }

    let resizeObserver, intersection;
    let visible = true, last = 0, stopped = false, running = false;

    /** Startet die Ansicht, sobald die Szene steht. */
    function start(view) {
      viewer.querySelectorAll('[data-view]').forEach(function (b) { b.onclick = function () { setView(b.dataset.view); }; });
      btnSpin.onclick = function () { controls.autoRotate = !controls.autoRotate; btnSpin.setAttribute('aria-pressed', String(controls.autoRotate)); };
      canvas.onpointerdown = function () { hint.classList.add('gone'); canvas.onpointerdown = null; };
      resizeObserver = new ResizeObserver(resize);
      resizeObserver.observe(canvas);
      resize();
      setView(view, true);
      intersection = new IntersectionObserver(function (items) { visible = items[0].isIntersecting; });
      created.observers = [resizeObserver, intersection];
      intersection.observe(viewer);
      resume();
    }

    function frame(now) {
      if (stopped) { return; }
      if (!document.body.contains(canvas)) {
        dispose();
        return;
      }
      if (stage.dataset.mode !== '3d') {
        running = false;
        return;
      }
      requestAnimationFrame(frame);
      const dt = Math.max(0, Math.min(0.05, (now - last) / 1000)); last = now;
      if (!visible || document.hidden) { return; }
      if (fly) {
        fly.t = Math.min(1, fly.t + dt / 1.4);
        const e = fly.t < 0.5 ? 4 * fly.t * fly.t * fly.t : 1 - Math.pow(-2 * fly.t + 2, 3) / 2;
        camera.position.lerpVectors(fly.from, fly.to, e); controls.target.lerpVectors(fly.fromT, fly.toT, e);
        if (fly.t >= 1) { fly = null; }
      }
      controls.update();
      if (options.render) { options.render(dt, now); }
      renderer.render(scene, camera);
    }

    function resume() {
      if (running || stopped) { return; }
      running = true;
      last = performance.now();
      requestAnimationFrame(frame);
    }

    function dispose(releaseContext) {
      stopped = true;
      resizeObserver.disconnect();
      intersection.disconnect();
      controls.dispose();
      scene.traverse(function (object) {
        if (object.geometry) { object.geometry.dispose(); }
        [].concat(object.material || []).forEach(function (material) {
          Object.keys(material).forEach(function (key) { if (material[key] && material[key].isTexture) { material[key].dispose(); } });
          material.dispose();
        });
      });
      if (options.disposed) { options.disposed(); }
      renderer.dispose();
      if (releaseContext) { renderer.forceContextLoss(); }
      labelsEl.replaceChildren();
      viewer.querySelectorAll('[data-view]').forEach(function (b) { b.onclick = null; });
      btnSpin.onclick = null; canvas.onpointerdown = null; canvas.removeEventListener('wheel', zoomOnlyWithModifier, { capture: true });
      clearTimeout(nudgeTimer);
    }

    return { scene: scene, camera: camera, controls: controls, start: start, view: { dispose: dispose, resume: resume } };
  }

  const views = new Set();

  /**
   * Verbindet Sticker und Knopf «Karte» aller Elemente mit `selector`. Beim ersten Klick auf den Sticker laufen `load(stage)` und
   * `build(stage, geladen, created)`; `build` liefert die `view` des Rigs. Enhanced Navigation gleicht Etiketten und Anzeigen ans HTML
   * des Servers an: darum jedes Mal neu aufbauen. Entfernte Elemente geben ihren WebGL-Kontext sofort frei.
   */
  function register(selector, load, build) {
    async function open(stage, state) {
      const status = stage.querySelector('[data-3d-status]');
      stage.dataset.mode = '3d';
      if (state.built) {
        state.resume();
        return;
      }
      state.built = true;
      const created = {};
      status.textContent = JSON.parse(stage.dataset.texts).loading;
      status.hidden = false;
      try {
        const results = await Promise.all([loadLibraries(stage), load(stage)]);
        if (stage.__viewer3d !== state || !stage.isConnected) {
          return;
        }
        const view = build(stage, results[1], created);
        state.dispose = view.dispose;
        state.resume = view.resume;
        status.hidden = true;
      } catch (e) {
        discard(stage, created);
        state.built = false;
        status.textContent = JSON.parse(stage.dataset.texts).failed;
        console.error('3D view failed', e);
      }
    }

    function discard(stage, created) {
      (created.observers || []).forEach(function (observer) { observer.disconnect(); });
      if (created.controls) { created.controls.dispose(); }
      if (created.wheel) { stage.querySelector('canvas').removeEventListener('wheel', created.wheel, { capture: true }); }
      if (created.renderer) { created.renderer.dispose(); }
      stage.querySelector('[data-3d-labels]').replaceChildren();
    }

    function init() {
      views.forEach(function (state) {
        if (!state.stage.isConnected) {
          state.dispose(true);
          views.delete(state);
        }
      });
      document.querySelectorAll(selector).forEach(function (stage) {
        if (stage.__viewer3d) {
          stage.__viewer3d.dispose();
          views.delete(stage.__viewer3d);
        }
        const state = { stage: stage, built: false, dispose: function () {}, resume: function () {} };
        stage.__viewer3d = state;
        views.add(state);
        stage.dataset.mode = 'map';
        if (!webGlAvailable()) {
          return;
        }
        const sticker = stage.querySelector('[data-3d-open]');
        const back = stage.querySelector('[data-3d-close]');
        sticker.hidden = false;
        sticker.onclick = function () { open(stage, state); };
        back.onclick = function () { stage.dataset.mode = 'map'; sticker.focus(); };
      });
    }

    document.addEventListener('DOMContentLoaded', function () {
      init();
      if (window.Blazor) {
        window.Blazor.addEventListener('enhancedload', init);
      }
    });
  }

  return { reduceMotion: reduceMotion, toLv95: toLv95, escapeHtml: escapeHtml, createRig: createRig, register: register };
})();
