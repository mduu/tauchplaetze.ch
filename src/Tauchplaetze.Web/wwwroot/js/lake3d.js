// 3D-Modell eines ganzen Sees auf der Gewässerseite: grobes Raster aus swissBATHY3D (tools/bathymetry/lakes.cs), steile Ufer
// hell, Tauchplätze als Links, Zu- und Abflüsse als Pfeile. Der See ist auf eine Länge von 1000 Einheiten verkleinert.
(function () {
  'use strict';

  const { toLv95, escapeHtml } = window.Viewer3d;
  const NO_DATA = -32768;
  const DEEP = 255;
  const LENGTH = 1000;
  const DEPTHS = [0, 10, 40, 100, 250];
  const STEEP = 25;
  const WALL = 50;

  async function load(stage) {
    const response = await fetch(stage.dataset.model);
    if (!response.ok) {
      throw new Error('lake ' + response.status);
    }
    const buffer = await response.arrayBuffer();
    const count = parseInt(stage.dataset.columns, 10) * parseInt(stage.dataset.rows, 10);
    if (buffer.byteLength !== count * 3) {
      throw new Error('lake size ' + buffer.byteLength);
    }
    return { heights: new Int16Array(buffer, 0, count), steepness: new Uint8Array(buffer, count * 2, count) };
  }

  function build(stage, lake, created) {
    const THREE = window.THREE;
    const text = JSON.parse(stage.dataset.texts);
    const viewer = stage.querySelector('[data-3d-viewer]');
    const canvas = viewer.querySelector('canvas');
    const labelsEl = viewer.querySelector('[data-3d-labels]');
    const compass = viewer.querySelector('[data-3d-compass] g');
    const { heights, steepness } = lake;
    const columns = parseInt(stage.dataset.columns, 10), rows = parseInt(stage.dataset.rows, 10), cell = parseFloat(stage.dataset.cell);
    const origin = { e: parseFloat(stage.dataset.e), n: parseFloat(stage.dataset.n) };

    const metres = Math.max(columns, rows) * cell;
    const scale = LENGTH / metres;
    const deepest = heights.reduce(function (best, h, i) { return h !== NO_DATA && h < heights[best] ? i : best; }, heights.findIndex(function (h) { return h !== NO_DATA; }));
    const maxDepth = -heights[deepest] / 10;
    const exaggeration = Math.min(5, Math.max(2, Math.round(0.03 * metres / maxDepth)));
    const contourStep = maxDepth > 160 ? 50 : maxDepth > 60 ? 20 : 10;

    const xAt = function (column) { return (column - (columns - 1) / 2) * cell * scale; };
    const zAt = function (row) { return -(row - (rows - 1) / 2) * cell * scale; };
    const yAt = function (index) { return heights[index] / 10 * scale * exaggeration; };
    function atSurface(lat, lng) {
      const p = toLv95(lat, lng);
      return new THREE.Vector3(xAt((p.e - origin.e) / cell), 0, zAt((p.n - origin.n) / cell));
    }

    const shore = shorePoints();
    const axis = longAxis();
    const rig = window.Viewer3d.createRig(stage, created, { near: 1, far: 12000, minDistance: 40, maxDistance: 5000, viewOf: viewOf, render: render });
    const { scene, camera, controls } = rig;

    addLake();
    const pins = addSites();
    const labels = addRivers();
    addDeepest();
    stage.querySelector('[data-3d-exaggeration]').textContent = text.exaggerated.replace('{0}', exaggeration) + '.';

    rig.start('oblique');
    return rig.view;

    function shorePoints() {
      const points = [];
      for (let i = 0; i < heights.length; i++) {
        if (heights[i] === 0) { points.push(new THREE.Vector3(xAt(i % columns), 0, zAt(Math.floor(i / columns)))); }
      }
      return points;
    }

    /** Richtung der längsten Ausdehnung in der Ebene, als Winkel. */
    function longAxis() {
      let mx = 0, mz = 0;
      shore.forEach(function (p) { mx += p.x / shore.length; mz += p.z / shore.length; });
      let xx = 0, zz = 0, xz = 0;
      shore.forEach(function (p) { xx += (p.x - mx) * (p.x - mx); zz += (p.z - mz) * (p.z - mz); xz += (p.x - mx) * (p.z - mz); });
      return Math.atan2(2 * xz, xx - zz) / 2;
    }

    function addLake() {
      const color = colors();
      const position = [], paint = [], index = [];
      const vertex = new Int32Array(heights.length).fill(-1);
      for (let i = 0; i < heights.length; i++) {
        if (heights[i] === NO_DATA) { continue; }
        vertex[i] = position.length / 3;
        position.push(xAt(i % columns), yAt(i), zAt(Math.floor(i / columns)));
        const c = color(i);
        paint.push(c.r, c.g, c.b);
      }
      smoothShore(position, vertex);
      for (let row = 0; row < rows - 1; row++) {
        for (let column = 0; column < columns - 1; column++) {
          const i = row * columns + column;
          const a = vertex[i], b = vertex[i + 1], c = vertex[i + columns], d = vertex[i + columns + 1];
          if (a >= 0 && b >= 0 && c >= 0) { index.push(a, b, c); }
          if (b >= 0 && c >= 0 && d >= 0) { index.push(b, d, c); }
        }
      }
      const ground = new THREE.BufferGeometry();
      ground.setAttribute('position', new THREE.Float32BufferAttribute(position, 3));
      ground.setAttribute('paint', new THREE.Float32BufferAttribute(paint, 3));
      ground.setIndex(index);
      ground.computeVertexNormals();
      scene.add(new THREE.Mesh(ground, new THREE.ShaderMaterial({
        side: THREE.DoubleSide,
        uniforms: { uStep: { value: contourStep * scale * exaggeration } },
        vertexShader: 'attribute vec3 paint; varying vec3 vPaint; varying vec3 vNormal; varying float vDepth; void main() { vPaint = paint; vNormal = normal; vDepth = -position.y; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }',
        fragmentShader: [
          'uniform float uStep; varying vec3 vPaint; varying vec3 vNormal; varying float vDepth;',
          'void main() {',
          '  float light = clamp(dot(normalize(vNormal), normalize(vec3(-0.45, 0.8, 0.4))), 0.0, 1.0);',
          '  vec3 col = vPaint * (0.5 + 0.65 * light);',
          '  float f = vDepth / uStep;',
          '  float line = 1.0 - smoothstep(0.0, max(fwidth(f), 1e-5) * 1.3, abs(fract(f + 0.5) - 0.5));',
          '  if (f > 0.5) { col = mix(col, vec3(0.62, 0.92, 1.0), line * 0.28); }',
          '  gl_FragColor = vec4(col, 1.0);',
          '}'
        ].join('\n'),
        extensions: { derivatives: true }
      })));

      const flat = position.map(function (value, i) { return i % 3 === 1 ? 0 : value; });
      const water = new THREE.BufferGeometry();
      water.setAttribute('position', new THREE.Float32BufferAttribute(flat, 3));
      water.setIndex(index);
      scene.add(new THREE.Mesh(water, new THREE.MeshBasicMaterial({ color: token('--color-primary'), transparent: true, opacity: 0.07, depthWrite: false, side: THREE.DoubleSide })));
    }

    /** Das Ufer folgt sonst den Kanten des Rasters. Jeder Randpunkt rückt darum zur Mitte seiner Nachbarn am Rand. */
    function smoothShore(position, vertex) {
      const rim = [];
      for (let i = 0; i < heights.length; i++) { if (heights[i] === 0) { rim.push(i); } }
      const around = [-1, 1, -columns, columns, -columns - 1, -columns + 1, columns - 1, columns + 1];
      const links = rim.map(function (i) { return around.map(function (d) { return i + d; }).filter(function (n) { return heights[n] === 0; }).map(function (n) { return vertex[n] * 3; }); });
      for (let pass = 0; pass < 3; pass++) {
        const moved = rim.map(function (i, k) {
          const own = vertex[i] * 3, count = links[k].length;
          if (count < 2) { return null; }
          const x = links[k].reduce(function (sum, n) { return sum + position[n]; }, 0) / count;
          const z = links[k].reduce(function (sum, n) { return sum + position[n + 2]; }, 0) / count;
          return [(position[own] + x) / 2, (position[own + 2] + z) / 2];
        });
        rim.forEach(function (i, k) { if (moved[k]) { position[vertex[i] * 3] = moved[k][0]; position[vertex[i] * 3 + 2] = moved[k][1]; } });
      }
    }

    /** Grundfarbe nach Tiefe, für alle Seen gleich. Steiles Ufer bis 40 m wird ab 25° heller, ab 50° ist es ganz hell. */
    function colors() {
      const stops = DEPTHS.map(function (depth) { return token('--color-lake-depth-' + depth); });
      const wall = token('--color-lake-wall');
      const color = new THREE.Color();
      return function (i) {
        const depth = Math.min(DEPTHS[DEPTHS.length - 1], -heights[i] / 10);
        const next = Math.max(1, DEPTHS.findIndex(function (d) { return d >= depth; }));
        color.copy(stops[next - 1]).lerp(stops[next], (depth - DEPTHS[next - 1]) / (DEPTHS[next] - DEPTHS[next - 1]));
        const steep = steepness[i] === DEEP ? 0 : Math.min(1, Math.max(0, (steepness[i] - STEEP) / (WALL - STEEP)));
        return color.lerp(wall, steep * 0.85);
      };
    }

    function token(name) {
      return new THREE.Color(getComputedStyle(viewer).getPropertyValue(name).trim());
    }

    function insideModel(p) {
      return shore.some(function (s) { return Math.hypot(s.x - p.x, s.z - p.z) < 1500 * scale; });
    }

    function addSites() {
      return JSON.parse(stage.querySelector('[data-map]').dataset.sites || '[]')
        .map(function (site) { return { site: site, world: atSurface(site.lat, site.lng) }; })
        .filter(function (item) { return insideModel(item.world); })
        .map(function (item) {
          const el = document.createElement('a');
          el.className = 'pin';
          el.href = item.site.url;
          el.draggable = false;
          el.innerHTML = '<span>' + escapeHtml(item.site.name) + (item.site.index ? '<i>' + escapeHtml(item.site.index) + '</i>' : '') + '</span>';
          el.addEventListener('click', nameFirst);
          labelsEl.appendChild(el);
          return { world: item.world, el: el, index: parseFloat(item.site.index) || 0, width: 0 };
        })
        .sort(function (a, b) { return b.index - a.index; });
    }

    /** Auf Touch zeigt der erste Tipp auf einen Punkt ohne Namen den Namen, der zweite öffnet den Platz. */
    function nameFirst(event) {
      const pin = event.currentTarget;
      if (window.matchMedia('(hover: none)').matches && !pin.classList.contains('named') && !pin.classList.contains('chosen')) {
        event.preventDefault();
        event.stopPropagation();
        labelsEl.querySelectorAll('.chosen').forEach(function (other) { other.classList.remove('chosen'); });
        pin.classList.add('chosen');
      }
    }

    function addRivers() {
      const shape = new THREE.Shape();
      [[-26, -5], [2, -5], [2, -14], [26, 0], [2, 14], [2, 5], [-26, 5]].forEach(function (p, i) { if (i === 0) { shape.moveTo(p[0], p[1]); } else { shape.lineTo(p[0], p[1]); } });
      const arrow = new THREE.ShapeGeometry(shape);
      arrow.rotateX(-Math.PI / 2);
      const material = new THREE.MeshBasicMaterial({ color: token('--color-primary-hover'), side: THREE.DoubleSide });
      return JSON.parse(stage.dataset.rivers).map(function (river) {
        const mouth = atSurface(river.lat, river.lng);
        const inwards = towardsWater(mouth);
        const outside = mouth.clone().addScaledVector(inwards, -30);
        const mesh = new THREE.Mesh(arrow, material);
        mesh.position.copy(outside).setY(2);
        mesh.rotation.y = Math.atan2(-inwards.z, inwards.x) + (river.inflow ? 0 : Math.PI);
        scene.add(mesh);
        const label = addLabel(outside.clone().addScaledVector(inwards, -28), escapeHtml(river.name), 'river');
        label.beside = outside;
        return label;
      });
    }

    /** Richtung vom Ufer ins Wasser: zum Schwerpunkt des Wassers in der Nähe. */
    function towardsWater(mouth) {
      const direction = new THREE.Vector3();
      const radius = Math.ceil(40 / (cell * scale));
      const column = Math.round(mouth.x / (cell * scale) + (columns - 1) / 2), row = Math.round(-mouth.z / (cell * scale) + (rows - 1) / 2);
      for (let r = Math.max(0, row - radius); r <= Math.min(rows - 1, row + radius); r++) {
        for (let c = Math.max(0, column - radius); c <= Math.min(columns - 1, column + radius); c++) {
          const h = heights[r * columns + c];
          if (h !== NO_DATA && h < 0) { direction.x += xAt(c) - mouth.x; direction.z += zAt(r) - mouth.z; }
        }
      }
      return direction.lengthSq() > 0 ? direction.normalize() : new THREE.Vector3(1, 0, 0);
    }

    function addLabel(world, html, cls) {
      const el = document.createElement('div');
      el.className = 'lbl ' + cls;
      el.innerHTML = html;
      labelsEl.appendChild(el);
      return { world: world, el: el, width: 0 };
    }

    function addDeepest() {
      const world = new THREE.Vector3(xAt(deepest % columns), yAt(deepest), zAt(Math.floor(deepest / columns)));
      labels.push(addLabel(world, '<span aria-hidden="true">▼</span>' + (stage.dataset.maxDepth || Math.round(maxDepth)) + ' m', 'deepest'));
    }

    function viewOf(name) {
      if (name === 'top') {
        return fit(new THREE.Vector3(0, 1, 0.001));
      }
      const across = [axis + Math.PI / 2, axis - Math.PI / 2, axis, axis + Math.PI]
        .map(function (angle) { return new THREE.Vector3(Math.cos(angle), 0, Math.sin(angle)); })
        .filter(function (d) { return d.z > -0.05; })
        .map(function (d) { return fit(d.setY(0.8).normalize()); });
      return across.reduce(function (best, v) { return v.distance < best.distance * 0.98 ? v : best; });
    }

    /** Der kleinste Abstand in dieser Richtung, bei dem das ganze Ufer mit Rand für die Etiketten im Bild liegt. */
    function fit(direction) {
      const probe = camera.clone();
      const box = new THREE.Box3().setFromPoints(shore);
      const target = box.getCenter(new THREE.Vector3());
      const sample = shore.filter(function (_, i) { return i % 7 === 0; });
      const margin = canvas.clientWidth < 640 ? { x: 0.72, y: 0.72 } : { x: 0.82, y: 0.74 };
      let near = 100, far = 6000;
      for (let step = 0; step < 14; step++) {
        const distance = (near + far) / 2;
        probe.position.copy(target).addScaledVector(direction, distance);
        probe.lookAt(target);
        probe.updateMatrixWorld();
        const inside = sample.every(function (p) {
          const v = p.clone().project(probe);
          return v.z < 1 && Math.abs(v.x) < margin.x && Math.abs(v.y) < margin.y;
        });
        if (inside) { far = distance; } else { near = distance; }
      }
      return { pos: target.clone().addScaledVector(direction, far), target: target, distance: far };
    }

    function render() {
      compass.style.transform = 'rotate(' + controls.getAzimuthalAngle() + 'rad)';
      placeLabels();
    }

    /** Rückt den Namen in der Richtung des Pfeils vom See weg, damit er den Pfeil nicht verdeckt. */
    function moveBeyondArrow(label, p) {
      const middle = label.beside.clone().project(camera);
      const dx = p.x - (middle.x + 1) / 2 * canvas.clientWidth, dy = p.y - (1 - middle.y) / 2 * canvas.clientHeight;
      const length = Math.hypot(dx, dy) || 1;
      p.x += dx / length * (label.width / 2 + 4);
      p.y += dy / length * 14 + 12;
      p.x = Math.min(canvas.clientWidth - label.width / 2 - 6, Math.max(label.width / 2 + 6, p.x));
      label.el.style.left = p.x + 'px';
      label.el.style.top = p.y + 'px';
    }

    /** Rückt eine Angabe etwas nach unten, wenn ein Platz auf ihr liegt. Reicht das nicht, fehlt sie: Weiter weg wäre der Ort falsch. */
    function moveOffPins(label, p, spots) {
      const top = p.y;
      const covered = function () { return spots.some(function (s) { return Math.abs(s.x - p.x) < label.width / 2 + 8 && s.y > p.y - 32 && s.y < p.y + 8; }); };
      while (covered() && p.y < top + 30) { p.y += 6; }
      p.inView = p.inView && !covered();
      label.el.style.top = p.y + 'px';
    }

    function placeLabels() {
      const w = canvas.clientWidth, h = canvas.clientHeight;
      const placed = [];
      function place(item) {
        const v = item.world.clone().project(camera);
        const x = (v.x + 1) / 2 * w, y = (1 - v.y) / 2 * h;
        item.el.style.left = x + 'px';
        item.el.style.top = y + 'px';
        return { x: x, y: y, inView: v.z < 1 && x > 0 && x < w && y > 0 && y < h };
      }
      function free(box) {
        if (placed.some(function (b) { return box.left < b.right && box.right > b.left && box.top < b.bottom && box.bottom > b.top; })) {
          return false;
        }
        placed.push(box);
        return true;
      }
      const spots = pins.map(function (pin) {
        const p = place(pin);
        pin.el.style.visibility = p.inView ? 'visible' : 'hidden';
        return p;
      });
      labels.forEach(function (label) {
        label.width = label.width || label.el.offsetWidth;
        const p = place(label);
        if (label.beside) {
          moveBeyondArrow(label, p);
        } else {
          moveOffPins(label, p, spots);
        }
        label.el.style.opacity = p.inView && free({ left: p.x - label.width / 2, right: p.x + label.width / 2, top: p.y - 24, bottom: p.y }) ? '1' : '0';
      });
      pins.forEach(function (pin, i) {
        const p = spots[i];
        pin.width = pin.width || pin.el.firstElementChild.offsetWidth;
        const box = { left: p.x - pin.width / 2 - 2, right: p.x + pin.width / 2 + 2, top: p.y - 36, bottom: p.y - 9 };
        const overPin = spots.some(function (s, j) { return j !== i && s.x > box.left && s.x < box.right && s.y > box.top - 6 && s.y < box.bottom + 6; });
        pin.el.classList.toggle('named', p.inView && box.left > 0 && box.right < w && !overPin && free(box));
      });
    }
  }

  window.Viewer3d.register('[data-lake-3d]', load, build);
})();
