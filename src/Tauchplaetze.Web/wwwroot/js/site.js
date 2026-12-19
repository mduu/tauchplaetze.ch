// Aufklappmenüs (details[data-dropdown]) schliessen bei Klick daneben und mit Escape. Ohne JavaScript schliesst ein zweiter Klick.
(function () {
  function closeAll(except) {
    document.querySelectorAll('details[data-dropdown][open]').forEach(function (menu) {
      if (menu !== except) {
        menu.removeAttribute('open');
      }
    });
  }

  document.addEventListener('click', function (event) {
    closeAll(event.target.closest('a') ? null : event.target.closest('details[data-dropdown]'));
  });

  document.addEventListener('keydown', function (event) {
    if (event.key === 'Escape') {
      const open = document.querySelector('details[data-dropdown][open]');
      closeAll(null);
      open?.querySelector('summary')?.focus();
    }
  });
})();

// Erläuterungen als Popover ([popover], geöffnet über popovertarget): neben dem Knopf statt in der Mitte,
// und mit der Maus schon beim Darüberfahren. Touch und Tastatur öffnen per Klick, Escape schliesst.
(function () {
  function place(popover, button) {
    const rect = button.getBoundingClientRect();
    const width = popover.offsetWidth;
    const height = popover.offsetHeight;
    const left = Math.min(Math.max(8, rect.right - width), window.innerWidth - width - 8);
    const below = rect.bottom + 6;
    const top = below + height > window.innerHeight - 8 ? Math.max(8, rect.top - height - 6) : below;
    popover.setAttribute('data-anchored', '');
    popover.style.left = left + 'px';
    popover.style.top = top + 'px';
  }

  document.addEventListener('toggle', function (event) {
    const popover = event.target;
    if (event.newState !== 'open' || !popover.id) {
      return;
    }

    const button = document.querySelector('[popovertarget="' + popover.id + '"]');
    if (button) {
      place(popover, button);
    }
  }, true);

  let hideTimer;
  let lastPointer = '';
  document.addEventListener('pointerdown', function (event) { lastPointer = event.pointerType; }, true);

  // Mit der Maus ist das Popover beim Klick schon offen. Der Klick soll es nicht wieder schliessen.
  document.addEventListener('click', function (event) {
    const button = event.target.closest && event.target.closest('[data-hover-popover]');
    const popover = button && document.getElementById(button.getAttribute('popovertarget'));
    if (lastPointer === 'mouse' && popover && popover.matches(':popover-open')) {
      event.preventDefault();
    }
  }, true);
  document.addEventListener('pointerover', function (event) {
    const button = event.target.closest && event.target.closest('[data-hover-popover]');
    const popover = button && document.getElementById(button.getAttribute('popovertarget'));
    if (event.pointerType !== 'mouse' || !popover) {
      return;
    }

    clearTimeout(hideTimer);
    if (!popover.matches(':popover-open')) {
      popover.showPopover();
    }

    function leave(e) {
      if (popover.contains(e.relatedTarget) || button.contains(e.relatedTarget)) {
        return;
      }

      hideTimer = setTimeout(function () {
        if (popover.matches(':popover-open')) {
          popover.hidePopover();
        }
      }, 200);
    }

    if (!popover.dataset.hoverBound) {
      popover.dataset.hoverBound = 'true';
      button.addEventListener('pointerleave', leave);
      popover.addEventListener('pointerleave', leave);
      popover.addEventListener('pointerenter', function () { clearTimeout(hideTimer); });
    }
  });
})();

// Platzlisten: Filter und Sortierung schicken das Formular gleich ab. Ohne JavaScript bleibt der Knopf «Suchen» oder «Filtern».
// Leere Felder fallen aus der URL, damit geteilte Links kurz bleiben.
(function () {
  document.addEventListener('change', function (event) {
    const form = event.target.closest && event.target.closest('form[data-autosubmit]');
    if (form && event.target.matches('input[type="checkbox"][name], select')) {
      form.requestSubmit();
    }
  });
  document.addEventListener('submit', function (event) {
    if (event.target.matches('form[data-autosubmit]')) {
      event.target.querySelectorAll('[name]').forEach(function (field) {
        if ((field.tagName === 'SELECT' || field.type === 'search') && field.value === '') {
          field.disabled = true;
        }
      });
    }
  });
  window.addEventListener('pageshow', function () {
    document.querySelectorAll('form[data-autosubmit] [name]:disabled').forEach(function (field) {
      field.disabled = false;
    });
  });
})();

// «In meiner Nähe»: Standort aus dem Browser, auf zwei Dezimalen gerundet (rund 1 km), damit die URL keinen genauen Ort verrät.
(function () {
  function show() {
    if (!('geolocation' in navigator)) {
      return;
    }

    document.querySelectorAll('[data-near]').forEach(function (button) {
      button.hidden = false;
      if (button.dataset.bound) {
        return;
      }

      button.dataset.bound = 'true';
      button.addEventListener('click', function () {
        button.disabled = true;
        navigator.geolocation.getCurrentPosition(function (position) {
          const form = button.closest('form');
          const url = new URL(form.action, window.location.origin);
          new FormData(form).forEach(function (value, key) {
            if (key !== 'lat' && key !== 'lng' && key !== 'ort' && key !== 'sort' && value !== '') {
              url.searchParams.append(key, value);
            }
          });
          url.searchParams.set('lat', position.coords.latitude.toFixed(2));
          url.searchParams.set('lng', position.coords.longitude.toFixed(2));
          window.location.assign(url.toString());
        }, function () {
          button.disabled = false;
        }, { maximumAge: 600000, timeout: 10000 });
      });
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    show();
    if (window.Blazor) {
      window.Blazor.addEventListener('enhancedload', show);
    }
  });
})();

// Bearbeiten-Modus (ux.md, «Bearbeiten»): Die Seite ist interaktiv, alle anderen Seiten statisch. Links laden darum die ganze Seite,
// sonst würde der Router von Blazor die statischen Seiten in der Verbindung des Editors darstellen (ohne Karten-Skripte).
(function () {
  window.addEventListener('click', function (event) {
    if (!document.querySelector('[data-edit-mode]') || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey) {
      return;
    }

    const link = event.target.closest && event.target.closest('a[href]');
    if (!link || link.target || link.hasAttribute('download') || link.origin !== window.location.origin || link.getAttribute('href').startsWith('#')) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
    window.location.assign(link.href);
  }, true);
})();

// Warnung beim Verlassen, solange der Bearbeiten-Modus ungespeicherte Änderungen hat (data-edit-dirty).
window.tauchplaetzeEdit = (function () {
  let saved = false;

  window.addEventListener('beforeunload', function (event) {
    if (!saved && document.querySelector('[data-edit-dirty="true"]')) {
      event.preventDefault();
      event.returnValue = '';
    }
  });

  // Zeigt den schwebenden Knopf (data-shown), sobald der Anfang (start) einmal im Bild war, und blendet ihn aus, solange das Ende (end) sichtbar ist.
  function floatAfter(start, bar, end) {
    if (!start || !bar || !('IntersectionObserver' in window)) {
      return;
    }

    const seen = new IntersectionObserver(function (entries) {
      if (entries.some(function (entry) { return entry.isIntersecting || entry.boundingClientRect.top < 0; })) {
        bar.setAttribute('data-shown', '');
        seen.disconnect();
      }
    });
    seen.observe(start);

    if (end) {
      new IntersectionObserver(function (entries) {
        bar.toggleAttribute('data-at-end', entries[entries.length - 1].isIntersecting);
      }).observe(end);
    }
  }

  return { saved: function () { saved = true; }, floatAfter: floatAfter };
})();

// «Meinen Standort verwenden» auf der Startseite: nur auf Klick. Die Koordinate bleibt im Browser,
// gesendet wird nur der Schlüssel des nächsten Orts (data-places: «key,lat,lng;…»).
(function () {
  const item = document.querySelector('[data-locate]');
  if (!item || !navigator.geolocation) {
    return;
  }

  item.hidden = false;
  const places = item.getAttribute('data-places').split(';').map(function (entry) {
    const parts = entry.split(',');
    return { key: parts[0], lat: parseFloat(parts[1]), lng: parseFloat(parts[2]) };
  });

  function nearest(lat, lng) {
    let best = null;
    let bestDistance = Infinity;
    places.forEach(function (place) {
      const dLat = place.lat - lat;
      const dLng = (place.lng - lng) * Math.cos(lat * Math.PI / 180);
      const distance = dLat * dLat + dLng * dLng;
      if (distance < bestDistance) {
        bestDistance = distance;
        best = place;
      }
    });
    return best;
  }

  item.querySelector('button').addEventListener('click', function () {
    const error = item.querySelector('[data-locate-error]');
    error.hidden = true;
    navigator.geolocation.getCurrentPosition(function (position) {
      const place = nearest(position.coords.latitude, position.coords.longitude);
      if (place) {
        window.location.href = item.getAttribute('data-href').replace('{ort}', encodeURIComponent(place.key));
      }
    }, function () {
      error.hidden = false;
    }, { maximumAge: 600000, timeout: 10000 });
  });
})();

// Ein Foto, das nicht lädt (Limit der Auslieferung, infrastructure.md, «Fotos und 3D»): Platzhalter statt des kaputten Bildes.
// «error» und «load» steigen nicht auf, darum in der Capture-Phase. Lädt dasselbe Bild später (Lightbox), verschwindet der Platzhalter.
// Das Titelbild kann scheitern, bevor dieses Skript läuft: Darum prüft der Start die Bilder, die schon fertig sind.
(function () {
  const holders = '.photo, .underwater-hero, .recent-visual, .lightbox-figure';

  function mark(event, unavailable) {
    const image = event.target;
    const holder = image && image.tagName === 'IMG' && image.closest(holders);
    if (holder) {
      holder.classList.toggle('photo-unavailable', unavailable);
    }
  }

  document.addEventListener('error', function (event) { mark(event, true); }, true);
  document.addEventListener('load', function (event) { mark(event, false); }, true);
  document.querySelectorAll('img').forEach(function (image) {
    if (image.complete && image.currentSrc && image.naturalWidth === 0) {
      mark({ target: image }, true);
    }
  });
})();

// Fotos auf der Detailseite (a[data-lightbox]) als Lightbox im Dialog. Ohne JavaScript öffnet der Link das Bild in einem neuen Tab.
// Mit der Maus erhält der Dialog den Fokus (kein Fokusrahmen), mit der Tastatur der Knopf «Schliessen».
(function () {
  let links = [];
  let index = 0;

  function dialog() {
    return document.querySelector('[data-lightbox-dialog]');
  }

  function show(box, i) {
    index = (i + links.length) % links.length;
    const link = links[index];
    const thumb = link.querySelector('img');
    const image = box.querySelector('.lightbox-image');
    image.removeAttribute('srcset');
    image.src = link.href;
    if (thumb.srcset) {
      image.srcset = thumb.srcset;
      image.sizes = '100vw';
    }
    image.alt = thumb.alt;

    const caption = box.querySelector('.lightbox-caption');
    const source = link.closest('figure').querySelector('figcaption');
    caption.replaceChildren.apply(caption, source ? Array.from(source.childNodes, function (node) { return node.cloneNode(true); }) : []);

    const single = links.length < 2;
    box.querySelector('[data-lightbox-previous]').hidden = single;
    box.querySelector('[data-lightbox-next]').hidden = single;
    box.querySelector('.lightbox-count').textContent = single ? '' : (index + 1) + ' / ' + links.length;
  }

  document.addEventListener('click', function (event) {
    if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey) {
      return;
    }

    const link = event.target.closest && event.target.closest('a[data-lightbox]');
    const box = dialog();
    if (link && box) {
      event.preventDefault();
      links = Array.from(document.querySelectorAll('a[data-lightbox]'));
      show(box, links.indexOf(link));
      box.showModal();
      if (event.detail > 0) {
        box.focus();
      }
      return;
    }

    if (!box || !box.open) {
      return;
    }

    if (event.target.closest('[data-lightbox-close]') || event.target === box) {
      box.close();
    } else if (event.target.closest('[data-lightbox-previous]')) {
      show(box, index - 1);
    } else if (event.target.closest('[data-lightbox-next]')) {
      show(box, index + 1);
    }
  });

  document.addEventListener('keydown', function (event) {
    const box = dialog();
    if (!box || !box.open || links.length < 2) {
      return;
    }

    if (event.key === 'ArrowLeft') {
      show(box, index - 1);
    } else if (event.key === 'ArrowRight') {
      show(box, index + 1);
    }
  });
})();

// Knöpfe mit data-busy-on-submit: nach dem Absenden gesperrt und mit Spinner, damit niemand doppelt sendet.
(function () {
  document.addEventListener('submit', function (event) {
    const button = event.target.querySelector('button[data-busy-on-submit]');
    if (!button || event.defaultPrevented) {
      return;
    }

    if (button.classList.contains('busy')) {
      event.preventDefault();
      return;
    }

    button.classList.add('busy');
    button.setAttribute('aria-disabled', 'true');
    button.setAttribute('aria-busy', 'true');
  });

  // Zurück aus dem Browser-Cache: Der Knopf ist wieder frei.
  window.addEventListener('pageshow', function () {
    document.querySelectorAll('button[data-busy-on-submit].busy').forEach(function (button) {
      button.classList.remove('busy');
      button.removeAttribute('aria-disabled');
      button.removeAttribute('aria-busy');
    });
  });
})();

// Zuletzt angesehene Plätze (ux.md, «Platzseite»): Der Browser merkt sich nur die Slugs (localStorage `tp_recent`, höchstens 10).
// Die Kacheln mit den Werten von heute zeichnet der Server (POST, nicht gespeichert).
(function () {
  const key = 'tp_recent';
  const max = 10;

  function read() {
    try {
      const list = JSON.parse(localStorage.getItem(key) || '[]');
      return Array.isArray(list) ? list.map(function (e) { return typeof e === 'string' ? e : e && e.slug; }).filter(function (s) { return typeof s === 'string' && s; }) : [];
    } catch {
      return [];
    }
  }

  function write(list) {
    try {
      localStorage.setItem(key, JSON.stringify(list));
    } catch {
      // Ohne Speicher (privater Modus, voll) gibt es keine Liste.
    }
  }

  function update(section, list) {
    const start = list.scrollLeft > 4;
    const end = list.scrollLeft + list.clientWidth < list.scrollWidth - 4;
    section.querySelector('[data-recent-prev]').hidden = !start;
    section.querySelector('[data-recent-next]').hidden = !end;
    list.toggleAttribute('data-fade-start', start);
    list.toggleAttribute('data-fade-end', end);
  }

  function bind(section, list) {
    if (section.recentBound) {
      return;
    }

    section.recentBound = true;
    function step(direction) {
      const card = list.firstElementChild;
      const width = card ? card.getBoundingClientRect().width + 12 : list.clientWidth;
      list.scrollBy({ left: direction * width, behavior: 'smooth' });
    }

    section.querySelector('[data-recent-prev]').addEventListener('click', function () { step(-1); });
    section.querySelector('[data-recent-next]').addEventListener('click', function () { step(1); });
    list.addEventListener('scroll', function () { update(section, list); }, { passive: true });
    window.addEventListener('resize', function () { update(section, list); });
    section.querySelector('[data-recent-clear]').addEventListener('click', function () {
      try {
        localStorage.removeItem(key);
      } catch {
        // nichts zu löschen
      }
      list.replaceChildren();
      section.hidden = true;
    });
  }

  function init() {
    const section = document.querySelector('[data-recent-sites]');
    if (!section) {
      return;
    }

    const list = section.querySelector('[data-recent-list]');
    bind(section, list);
    const marker = document.querySelector('[data-recent-current]');
    const current = marker ? marker.dataset.recentCurrent : null;
    const others = read().filter(function (s) { return s !== current; });
    if (current) {
      write([current].concat(others).slice(0, max));
    }

    if (others.length === 0) {
      list.replaceChildren();
      section.hidden = true;
      return;
    }

    fetch(section.dataset.endpoint, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(others.slice(0, max - 1)) })
      .then(function (response) { return response.ok ? response.text() : ''; })
      .then(function (html) {
        list.innerHTML = html;
        list.scrollLeft = 0;
        section.hidden = list.children.length === 0;
        update(section, list);
      })
      .catch(function () {
        section.hidden = true;
      });
  }

  document.addEventListener('DOMContentLoaded', function () {
    init();
    if (window.Blazor) {
      window.Blazor.addEventListener('enhancedload', init);
    }
  });
})();
