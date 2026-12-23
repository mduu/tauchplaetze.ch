// Karte mit Landeskarte von swisstopo (data-sources.md, swisstopo). Liest Plätze aus data-sites, Gewässer aus data-waters,
// Füllstationen aus data-stations, den eigenen Platz einer Platzseite aus data-here und seine Einstiege aus data-points. Mit data-contours zeichnet sie Tiefenlinien.
// Blazor ersetzt beim Seitenwechsel (enhanced navigation) den Inhalt der Elemente, nicht die Elemente selbst.
// Darum baut jeder Wechsel alle Karten neu auf.
window.tauchplaetzeMap = (function () {
  const layers = {
    map: 'https://wmts.geo.admin.ch/1.0.0/ch.swisstopo.pixelkarte-farbe/default/current/3857/{z}/{x}/{y}.jpeg',
    grey: 'https://wmts.geo.admin.ch/1.0.0/ch.swisstopo.pixelkarte-grau/default/current/3857/{z}/{x}/{y}.jpeg',
    photo: 'https://wmts.geo.admin.ch/1.0.0/ch.swisstopo.swissimage/default/current/3857/{z}/{x}/{y}.jpeg'
  };
  const storageKey = 'tauchplaetze.mapLayer';
  // Namen der Plätze erst ab Zoom 13 dauerhaft, darunter nur Punkte mit Name beim Antippen oder Darüberfahren.
  const siteLabelZoom = 13;
  let maps = [];

  // Auch für Attribute: innerHTML maskiert keine Anführungszeichen.
  function escapeHtml(text) {
    const span = document.createElement('span');
    span.textContent = text;
    return span.innerHTML.replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  }

  // Farben aus den Design Tokens (design-system.md), damit tokens.css die einzige Quelle bleibt.
  function token(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  }

  function bandColor(band) {
    return token({ high: '--color-index-high', mid: '--color-index-mid', low: '--color-index-low' }[band] || '--color-text-subtle');
  }

  // Beschriftung wie ein Tooltip mit Pfeil auf den Punkt. Plätze und Gewässer oben beschriftet, Einstiege und Orte rechts,
  // damit sie den Platz nicht verdecken. priority entscheidet, welche Beschriftung bei Überdeckung bleibt.
  // Mit minZoom ist sie erst ab diesem Zoom dauerhaft, darunter erscheint sie beim Antippen oder Darüberfahren.
  // Ein Klick auf den Punkt öffnet die Seite, wenn die Beschriftung sichtbar ist, sonst zuerst die Beschriftung.
  function labelled(marker, item, html, side, priority, minZoom) {
    const content = item.url ? '<a href="' + escapeHtml(item.url) + '">' + html + '</a>' : html;
    marker.options.labelPriority = priority || 0;
    marker.options.labelMinZoom = minZoom || 0;

    function bind(permanent) {
      marker.unbindTooltip();
      marker.bindTooltip(content, {
        permanent: permanent,
        direction: side ? 'right' : 'top',
        offset: side ? [side, 0] : [0, -8],
        interactive: !!item.url,
        className: 'map-label'
      });
      marker.labelPermanent = permanent;
      if (permanent && marker._map) {
        marker.openTooltip();
      }
    }

    marker.updateLabel = function (zoom) {
      const permanent = zoom >= marker.options.labelMinZoom;
      if (marker.labelPermanent !== permanent) {
        bind(permanent);
      }
    };
    bind(!minZoom);

    return item.url ? marker.on('click', function () {
      const element = marker.getTooltip() && marker.getTooltip().getElement();
      const visible = marker.labelPermanent && element && !element.classList.contains('map-label-covered');
      if (visible) {
        window.location.href = item.url;
      } else {
        marker.openTooltip();
      }
    }) : marker;
  }

  function overlaps(a, b) {
    return a.left < b.right + 2 && b.left < a.right + 2 && a.top < b.bottom + 2 && b.top < a.bottom + 2;
  }

  // Blendet Beschriftungen aus, die eine wichtigere überdecken würden: zuerst der eigene Platz, dann der bessere Index,
  // die Tiefen zuletzt. Läuft nach jeder Bewegung, sobald der Browser gezeichnet hat.
  function declutter(map) {
    const labels = [];
    map.eachLayer(function (layer) {
      const tooltip = layer.getTooltip && layer.getTooltip();
      const element = tooltip && tooltip.getElement && tooltip.getElement();
      if (element && layer.labelPermanent !== false && tooltip.options.permanent && element.classList.contains('map-label')) {
        labels.push({ element: element, priority: layer.options.labelPriority || 0 });
      } else if (layer.options && layer.options.depthLabel && layer.getElement && layer.getElement()) {
        labels.push({ element: layer.getElement().firstChild, priority: -1 });
      }
    });

    labels.forEach(function (label) { label.element.classList.remove('map-label-covered'); });
    labels.sort(function (a, b) { return b.priority - a.priority; });
    const kept = [];
    labels.forEach(function (label) {
      const box = label.element.getBoundingClientRect();
      if (box.width === 0) {
        return;
      }

      if (kept.some(function (other) { return overlaps(box, other); })) {
        label.element.classList.add('map-label-covered');
      } else {
        kept.push(box);
      }
    });
  }

  function watchLabels(map) {
    let pending = false;
    function schedule() {
      if (pending) {
        return;
      }

      pending = true;
      requestAnimationFrame(function () {
        pending = false;
        declutter(map);
      });
    }

    map.on('zoomend', function () {
      const zoom = map.getZoom();
      const markers = [];
      map.eachLayer(function (layer) {
        if (layer.updateLabel) {
          markers.push(layer);
        }
      });
      markers.forEach(function (marker) { marker.updateLabel(zoom); });
    });
    map.on('layeradd', function (event) {
      if (event.layer.updateLabel) {
        event.layer.updateLabel(map.getZoom());
      }
    });
    map.on('zoomend moveend layeradd tooltipclose', schedule);
    map.tauchplaetzeDeclutter = schedule;
  }

  function siteMarker(site) {
    const band = ['high', 'mid', 'low'].includes(site.band) ? site.band : 'none';
    const index = site.index ? ' <span class="map-label-index map-label-' + band + '">' + escapeHtml(site.index) + '</span>' : '';
    const marker = L.circleMarker([site.lat, site.lng], {
      radius: 8,
      color: token('--color-bg'),
      weight: 2,
      fillColor: bandColor(site.band),
      fillOpacity: 1
    });
    return labelled(marker, site, escapeHtml(site.name) + index, 0, site.index ? parseFloat(site.index) : 0, siteLabelZoom);
  }

  function stationMarker(station) {
    const color = { public: '--color-primary', members: '--color-signal' }[station.access] || '--color-text-subtle';
    const marker = L.circleMarker([station.lat, station.lng], {
      radius: 7,
      color: token('--color-bg'),
      weight: 2,
      fillColor: token(color),
      fillOpacity: 1
    });
    return labelled(marker, station, escapeHtml(station.name), 0, 0, siteLabelZoom);
  }

  function waterMarker(water) {
    const marker = L.circleMarker([water.lat, water.lng], {
      radius: 6,
      color: token('--color-bg'),
      weight: 2,
      fillColor: token('--color-primary'),
      fillOpacity: 1
    });
    return labelled(marker, water, escapeHtml(water.name));
  }

  function hereMarker(site) {
    const marker = L.circleMarker([site.lat, site.lng], {
      radius: 10,
      color: token('--color-bg'),
      weight: 3,
      fillColor: token('--color-primary'),
      fillOpacity: 1
    });
    return labelled(marker, site, escapeHtml(site.name), 0, 1000);
  }

  // Orte an Land (Parkplatz, Toilette, Flaggenhalter) als Schild, Einstiege als Punkt.
  const placeSigns = { parking: 'P', toilet: 'WC', flagholder: '<svg viewBox="-1 -1 26 20" width="26" height="20" aria-hidden="true" style="display:block"><path d="M0 0h12v18H0z" style="fill:#fff"/><path d="M12 0h12l-5 9 5 9H12z" style="fill:var(--color-place-parking)"/><path d="M0 0h24l-5 9 5 9H0z" style="fill:none;stroke:var(--color-bg);stroke-width:1.5;stroke-linejoin:round"/></svg>' };

  function entryMarker(point) {
    const name = point.name ? escapeHtml(point.name) + ' ' : '';
    const label = name + '<span class="map-label-kind">' + escapeHtml(point.kind) + '</span>';
    if (placeSigns[point.type]) {
      const icon = L.divIcon({
        className: 'map-place map-place-' + point.type,
        html: '<span>' + placeSigns[point.type] + '</span>',
        iconSize: [24, 24],
        iconAnchor: [12, 12]
      });
      return labelled(L.marker([point.lat, point.lng], { icon: icon, keyboard: false }), point, label, 12, 50);
    }

    const marker = L.circleMarker([point.lat, point.lng], {
      radius: 6,
      color: token('--color-bg'),
      weight: 2,
      fillColor: token('--color-text'),
      fillOpacity: 1
    });
    return labelled(marker, point, label, 8, 50);
  }

  // Standard ist die Landeskarte. Wer auf die graue Karte oder das Luftbild umschaltet, behält die Wahl.
  function storedLayer() {
    try {
      const stored = localStorage.getItem(storageKey);
      return stored === 'photo' || stored === 'grey' ? stored : 'map';
    } catch (e) {
      return 'map';
    }
  }

  function storeLayer(name) {
    try {
      localStorage.setItem(storageKey, name);
    } catch (e) {
      // Ohne Storage gilt beim nächsten Laden wieder die Landeskarte.
    }
  }

  // Das Luftbild deckt nur die Schweiz mit Rand ab, ausserhalb liefert swisstopo weisse Kacheln.
  // Mit dem Luftbild lässt sich darum nur so weit herauszoomen, dass der Ausschnitt in der Abdeckung bleibt.
  const swissBounds = L.latLngBounds([[45.15, 5.0], [48.85, 11.2]]);
  const swissMinZoom = 7;

  // MarkerCluster baut seine Gruppen ab der kleinsten Zoomstufe neu. Steht die Karte darunter, zeigt sie keine Gruppe:
  // Darum zuerst auf die neue Stufe zoomen und erst danach die Grenze setzen.
  function limitZoom(map, photo) {
    const size = map.getSize();
    const inside = photo && size.x > 0 && size.y > 0 ? map.getBoundsZoom(swissBounds, true) : swissMinZoom;
    const min = Math.max(swissMinZoom, inside);
    if (map._loaded && map.getZoom() < min) {
      map.once('zoomend', function () { map.setMinZoom(min); });
      map.setZoom(min);
    } else {
      map.setMinZoom(min);
    }
  }

  function compactAttribution(map) {
    const control = map.attributionControl;
    control.setPrefix(false);
    const container = control.getContainer();
    container.tabIndex = 0;
    container.setAttribute('role', 'button');
    container.setAttribute('aria-expanded', 'false');
    function toggle() {
      container.setAttribute('aria-expanded', String(container.classList.toggle('is-open')));
    }

    container.addEventListener('click', function (event) {
      if (!event.target.closest('a')) {
        toggle();
      }
    });
    container.addEventListener('keydown', function (event) {
      if ((event.key === 'Enter' || event.key === ' ') && !event.target.closest('a')) {
        event.preventDefault();
        toggle();
      }
    });
  }

  // Landeskarte, graue Landeskarte und Luftbild von swisstopo mit Umschalter.
  // Die Beschriftung kommt aus data-layer-map, data-layer-grey und data-layer-photo.
  function addBaseLayers(map, element) {
    const base = {
      map: L.tileLayer(layers.map, { attribution: '© swisstopo', maxZoom: 18 }),
      grey: L.tileLayer(layers.grey, { attribution: '© swisstopo', maxZoom: 18 }),
      photo: L.tileLayer(layers.photo, { attribution: '© swisstopo', maxZoom: 19 })
    };
    const labels = {};
    labels[element.dataset.layerMap || 'Karte'] = base.map;
    labels[element.dataset.layerGrey || 'Karte grau'] = base.grey;
    labels[element.dataset.layerPhoto || 'Luftbild'] = base.photo;

    map.setMinZoom(swissMinZoom);
    map.setMaxBounds(swissBounds);
    map.options.maxBoundsViscosity = 1;
    const initial = storedLayer();
    base[initial].addTo(map);
    map.getContainer().dataset.base = initial;
    limitZoom(map, initial === 'photo');
    // Die Grösse der Karte steht beim ersten Laden oft noch nicht fest. Darum bei jeder Grössenänderung und nach jeder Bewegung neu prüfen.
    map.on('resize moveend', function () {
      limitZoom(map, map.hasLayer(base.photo));
    });
    if (window.ResizeObserver) {
      const observer = new ResizeObserver(function () { map.invalidateSize(); });
      observer.observe(map.getContainer());
      map.on('unload', function () { observer.disconnect(); });
    }
    map.tauchplaetzeLayers = L.control.layers(labels, null, { collapsed: false, position: 'topright' }).addTo(map);
    compactAttribution(map);
    map.on('baselayerchange', function (event) {
      const name = Object.keys(base).find(function (key) { return base[key] === event.layer; }) || 'map';
      storeLayer(name);
      map.getContainer().dataset.base = name;
      limitZoom(map, event.layer === base.photo);
    });
    watchLabels(map);
  }

  // Tiefenlinien aus swissBATHY3D als GeoJSON-Kacheln von 1 km (tools/bathymetry/contours.cs, data-sources.md).
  // Erst ab Zoom 13 geladen, Beschriftung der Tiefe ab Zoom 15, bis Zoom 16 nur jede zweite Linie (10, 20, 30 m).
  // Kacheln bleiben im Cache, solange die Seite offen ist.
  const contourMinZoom = 13;
  const contourLabelZoom = 15;
  const contourAllLabelsZoom = 17;
  const contourTiles = {};
  let contourIndex = null;

  function loadJson(url) {
    if (!contourTiles[url]) {
      contourTiles[url] = fetch(url)
        .then(function (response) { return response.ok ? response.json() : null; })
        .catch(function () { return null; });
    }

    return contourTiles[url];
  }

  function boundsOf(box) {
    return L.latLngBounds([box[1], box[0]], [box[3], box[2]]);
  }

  function middleOf(line) {
    return line[Math.floor(line.length / 2)];
  }

  function addContours(map, element) {
    const lake = element.dataset.contours;
    if (!lake) {
      return null;
    }

    const base = element.dataset.contoursBase || '/bathymetry/';
    const lines = L.layerGroup();
    const labels = L.layerGroup();
    const minorLabels = L.layerGroup();
    const shown = {};
    const color = token('--color-depth-line');

    function style(feature) {
      return { color: color, weight: feature.properties.depth % 10 === 0 ? 1.6 : 0.9, opacity: 0.9, interactive: false };
    }

    function label(depth, point) {
      return L.marker([point[1], point[0]], {
        icon: L.divIcon({ className: 'map-depth-label', html: '<span>' + depth + ' m</span>', iconSize: null }),
        interactive: false,
        keyboard: false,
        depthLabel: true
      });
    }

    function draw(data) {
      lines.addLayer(L.geoJSON(data, { style: style, interactive: false }));
      data.features.forEach(function (feature) {
        feature.geometry.coordinates
          .filter(function (line) { return line.length >= 6; })
          .forEach(function (line) {
            const group = feature.properties.depth % 10 === 0 ? labels : minorLabels;
            group.addLayer(label(feature.properties.depth, middleOf(line)));
          });
      });
    }

    function show(group, visible) {
      if (visible && !map.hasLayer(group)) {
        group.addTo(map);
      } else if (!visible && map.hasLayer(group)) {
        map.removeLayer(group);
      }
    }

    function refresh() {
      show(labels, map.hasLayer(lines) && map.getZoom() >= contourLabelZoom);
      show(minorLabels, map.hasLayer(lines) && map.getZoom() >= contourAllLabelsZoom);

      if (!map.hasLayer(lines) || map.getZoom() < contourMinZoom) {
        return;
      }

      contourIndex = contourIndex || loadJson(base + 'index.json');
      contourIndex.then(function (index) {
        const view = map.getBounds().pad(0.3);
        Object.keys((index && index.lakes) || {}).forEach(function (slug) {
          const entry = index.lakes[slug];
          if ((lake !== 'auto' && lake !== slug) || !view.intersects(boundsOf(entry.bbox))) {
            return;
          }

          Object.keys(entry.tiles).forEach(function (name) {
            const key = slug + '/' + name;
            if (shown[key] || !view.intersects(boundsOf(entry.tiles[name]))) {
              return;
            }

            shown[key] = true;
            loadJson(base + key + '.json').then(function (data) {
              if (data) {
                draw(data);
              }
            });
          });
        });
      });
    }

    const attribution = element.dataset.contoursAttribution || 'swissBATHY3D © swisstopo';
    map.on('overlayadd', function (event) {
      if (event.layer === lines) {
        map.attributionControl.addAttribution(attribution);
        refresh();
      }
    });
    map.on('overlayremove', function (event) {
      if (event.layer === lines) {
        map.attributionControl.removeAttribution(attribution);
        map.removeLayer(labels);
        map.removeLayer(minorLabels);
      }
    });
    map.on('moveend', refresh);

    lines.addTo(map);
    map.attributionControl.addAttribution(attribution);
    if (map.tauchplaetzeLayers) {
      map.tauchplaetzeLayers.addOverlay(lines, element.dataset.layerContours || 'Tiefenlinien');
    }

    map.whenReady(refresh);
    return lines;
  }

  // Ebene «Schifffahrt» (stories/005-tauchen-und-schifffahrt.md): Kreis von 100 m um Landungsstellen, Fahrlinien,
  // Häfen als Fläche mit Kreis von 50 m um die Mitte. Jeder Abstand gilt ab der Mitte des Objekts.
  function addShipping(map, element) {
    const features = JSON.parse(element.dataset.shipping || '[]');
    if (features.length === 0) {
      return null;
    }

    const color = token('--color-notice-closure');
    const group = L.featureGroup();
    features.forEach(function (feature) {
      const parts = feature.parts.map(function (part) { return part.map(function (p) { return [p.lat, p.lng]; }); });
      if (feature.kind === 'LandingStage') {
        L.circle(parts[0][0], { radius: 100, color: color, weight: 1.5, fillColor: color, fillOpacity: 0.12, interactive: false }).addTo(group);
        L.circleMarker(parts[0][0], { radius: 4, color: color, weight: 2, fillColor: color, fillOpacity: 1 })
          .bindTooltip(textLabel(feature.name || ''), { direction: 'top', offset: [0, -6], className: 'map-label' })
          .addTo(group);
      } else if (feature.kind === 'FerryRoute') {
        parts.forEach(function (line) {
          L.polyline(line, { color: color, weight: 2, dashArray: '6 6', opacity: 0.9, interactive: false }).addTo(group);
        });
      } else {
        parts.forEach(function (ring) {
          L.polygon(ring, { color: color, weight: 1, fillColor: color, fillOpacity: 0.18, interactive: false }).addTo(group);
        });
        if (feature.centre) {
          L.circle([feature.centre.lat, feature.centre.lng], { radius: 50, color: color, weight: 1, fill: false, interactive: false }).addTo(group);
        }
      }
    });

    const attribution = element.dataset.shippingAttribution;
    group.addTo(map);
    if (attribution) {
      map.attributionControl.addAttribution(attribution);
      map.on('overlayadd', function (event) { if (event.layer === group) { map.attributionControl.addAttribution(attribution); } });
      map.on('overlayremove', function (event) { if (event.layer === group) { map.attributionControl.removeAttribution(attribution); } });
    }
    if (map.tauchplaetzeLayers) {
      map.tauchplaetzeLayers.addOverlay(group, element.dataset.layerShipping || 'Schifffahrt');
    }

    return group;
  }

  // Namen kommen aus fremden Daten: nur als Text ins DOM, nie als HTML.
  function textLabel(text) {
    const span = document.createElement('span');
    span.textContent = text;
    return span;
  }

  function create(element) {
    const map = L.map(element, { scrollWheelZoom: false });
    addBaseLayers(map, element);
    addContours(map, element);

    const markers = JSON.parse(element.dataset.sites || '[]').map(siteMarker)
      .concat(JSON.parse(element.dataset.waters || '[]').map(waterMarker))
      .concat(JSON.parse(element.dataset.stations || '[]').map(stationMarker))
      .concat(element.dataset.here ? [hereMarker(JSON.parse(element.dataset.here))] : [])
      .concat(JSON.parse(element.dataset.points || '[]').map(entryMarker));
    if (element.dataset.cluster && L.markerClusterGroup) {
      const cluster = L.markerClusterGroup({
        showCoverageOnHover: false,
        maxClusterRadius: 48,
        iconCreateFunction: function (group) {
          return L.divIcon({ className: 'map-cluster', html: '<span>' + group.getChildCount() + '</span>', iconSize: [36, 36] });
        }
      });
      markers.forEach(function (marker) { cluster.addLayer(marker); });
      cluster.addTo(map);
    } else {
      markers.forEach(function (marker) { marker.addTo(map); });
    }

    addShipping(map, element);
    const sketch = window.tauchplaetzeSketch ? window.tauchplaetzeSketch.addTo(map, element, map.tauchplaetzeLayers) : null;
    if (sketch) {
      markers.push(sketch);
    }

    const padding = Number(element.dataset.padding || 48);
    map.tauchplaetzeFit = function () {
      if (markers.length === 1 && markers[0].getLatLng && element.dataset.singleZoom) {
        map.setView(markers[0].getLatLng(), Number(element.dataset.singleZoom));
      } else if (markers.length > 0) {
        map.fitBounds(L.featureGroup(markers).getBounds(), { padding: [padding, padding], maxZoom: Number(element.dataset.maxZoom || 13) });
      } else {
        map.setView([Number(element.dataset.lat || 46.8), Number(element.dataset.lng || 8.2)], Number(element.dataset.zoom || 8));
      }
    };
    map.tauchplaetzeFit();

    return map;
  }

  function initMaps() {
    maps.forEach(function (map) {
      try {
        map.remove();
      } catch (e) {
        console.warn('Karte liess sich nicht entfernen', e);
      }
    });
    maps = Array.from(document.querySelectorAll('[data-map]')).map(create);
  }

  // Umschalter Liste/Karte im Verzeichnis (schmal): Eine Karte, die versteckt war, kennt ihre Grösse erst nach dem Umschalten.
  document.addEventListener('change', function (event) {
    if (event.target.matches && event.target.matches('[data-map-view]')) {
      maps.forEach(function (map) {
        map.invalidateSize();
        map.tauchplaetzeFit();
      });
    }
  });

  document.addEventListener('DOMContentLoaded', function () {
    initMaps();
    if (window.Blazor) {
      window.Blazor.addEventListener('enhancedload', initMaps);
    }
  });

  return { addBaseLayers: addBaseLayers, addContours: addContours };
})();
