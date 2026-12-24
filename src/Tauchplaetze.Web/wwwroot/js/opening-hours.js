// «Jetzt offen» der Füllstationen ([data-open-days]). Die Seite liegt im Output Cache, darum rechnet der Browser, in Schweizer Zeit.
// Die Tage und Ausnahmen kommen fertig vom Server. Fehlt der heutige Tag darin, bleibt die Zeile verborgen.
(function () {
  const DAY = 24 * 60;

  function swissNow() {
    const parts = {};
    new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Europe/Zurich', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
    }).formatToParts(new Date()).forEach(function (part) { parts[part.type] = part.value; });
    return { date: parts.year + '-' + parts.month + '-' + parts.day, minutes: Number(parts.hour) * 60 + Number(parts.minute) };
  }

  // Minuten ab heute 00:00. Zeiten über Mitternacht hinweg («rund um die Uhr») werden zu einer Spanne.
  function spans(days) {
    const result = [];
    days.forEach(function (day, index) {
      day.windows.forEach(function (window) {
        const from = index * DAY + window[0];
        const to = index * DAY + window[1];
        const last = result[result.length - 1];
        if (last && last.to === from) {
          last.to = to;
        } else {
          result.push({ from: from, to: to });
        }
      });
    });
    return result;
  }

  function time(minutes) {
    const ofDay = minutes % DAY;
    return String(Math.floor(ofDay / 60)).padStart(2, '0') + ':' + String(ofDay % 60).padStart(2, '0');
  }

  function weekday(date) {
    return new Intl.DateTimeFormat(document.documentElement.lang || 'de', { weekday: 'long', timeZone: 'UTC' }).format(new Date(date + 'T00:00:00Z'));
  }

  function describe(element, days, minutes) {
    const text = element.dataset;
    const all = spans(days);
    const current = all.find(function (span) { return span.from <= minutes && minutes < span.to; });
    if (current) {
      return current.to - minutes >= DAY ? text.textOpen : text.textUntil.replace('{0}', time(current.to));
    }

    const next = all.find(function (span) { return span.from > minutes; });
    if (!next) {
      return text.textClosed;
    }

    return next.from < DAY
      ? text.textToday.replace('{0}', time(next.from))
      : text.textDay.replace('{0}', weekday(days[Math.floor(next.from / DAY)].date)).replace('{1}', time(next.from));
  }

  function update() {
    const now = swissNow();
    document.querySelectorAll('[data-open-days]').forEach(function (element) {
      const days = JSON.parse(element.dataset.openDays);
      const today = days.findIndex(function (day) { return day.date === now.date; });
      element.hidden = today < 0;
      if (today < 0) {
        return;
      }

      const open = days[today].windows.some(function (window) { return window[0] <= now.minutes && now.minutes < window[1]; });
      element.dataset.open = String(open);
      element.textContent = describe(element, days.slice(today), now.minutes);
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    update();
    window.setInterval(update, 60000);
    if (window.Blazor) {
      window.Blazor.addEventListener('enhancedload', update);
    }
  });
})();
