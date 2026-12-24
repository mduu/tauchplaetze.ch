// «Jetzt offen» der Füllstationen ([data-open-days]). Die Seite liegt im Output Cache, darum rechnet der Browser, in Schweizer Zeit.
// Die Tage und Ausnahmen kommen fertig vom Server. Reichen sie in einem lange offenen Tab nicht mehr, bleibt die Zeile verborgen.
// Tests: src/Tauchplaetze.Web.Tests/js/opening-hours.test.mjs
(function () {
  const DAY = 24 * 60;
  const WEEK = 7;

  function swissTime(instant) {
    const parts = {};
    new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Europe/Zurich', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
    }).formatToParts(instant).forEach(function (part) { parts[part.type] = part.value; });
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

  function closing(minutes) {
    return minutes % DAY === 0 ? '24:00' : time(minutes);
  }

  // In einer Woche ist derselbe Wochentag wie heute: Dann steht das Datum dabei.
  function dayName(date, index, language) {
    const name = new Intl.DateTimeFormat(language, { weekday: 'long', timeZone: 'UTC' }).format(new Date(date + 'T00:00:00Z'));
    return index < WEEK ? name : name + ', ' + date.slice(8) + '.' + date.slice(5, 7) + '.';
  }

  // Zustand und Text zur Zeit `now`, oder null, wenn die Tage dafür nicht reichen.
  function openState(allDays, now, text, language) {
    const today = allDays.findIndex(function (day) { return day.date === now.date; });
    if (today < 0) {
      return null;
    }

    const days = allDays.slice(today);
    const all = spans(days);
    const current = all.find(function (span) { return span.from <= now.minutes && now.minutes < span.to; });
    if (current) {
      const endIsFar = current.to - now.minutes >= DAY || (today > 0 && current.to === days.length * DAY);
      return { open: true, text: endIsFar ? text.textOpen : text.textUntil.replace('{0}', closing(current.to)) };
    }

    const next = all.find(function (span) { return span.from > now.minutes; });
    if (!next) {
      return today > 0 ? null : { open: false, text: text.textClosed };
    }

    const index = Math.floor(next.from / DAY);
    return {
      open: false,
      text: index === 0
        ? text.textToday.replace('{0}', time(next.from))
        : text.textDay.replace('{0}', dayName(days[index].date, index, language)).replace('{1}', time(next.from)),
    };
  }

  function update() {
    const now = swissTime(new Date());
    document.querySelectorAll('[data-open-days]').forEach(function (element) {
      const state = openState(JSON.parse(element.dataset.openDays), now, element.dataset, document.documentElement.lang || 'de');
      element.hidden = state === null;
      if (state) {
        element.dataset.open = String(state.open);
        element.textContent = state.text;
      }
    });
  }

  if (typeof module !== 'undefined') {
    module.exports = { openState: openState, swissTime: swissTime };
    return;
  }

  document.addEventListener('DOMContentLoaded', function () {
    update();
    window.setInterval(update, 60000);
    if (window.Blazor) {
      window.Blazor.addEventListener('enhancedload', update);
    }
  });
})();
