// E-Mail und Telefon einer Füllstation erst auf Klick ([data-contact-endpoint]). Die Werte stehen nicht im Quelltext der Seite.
(function () {
  function entry(kind, contact) {
    const value = contact[kind];
    const href = kind === 'email' ? 'mailto:' + value : contact.phoneLink && 'tel:' + contact.phoneLink;
    const element = document.createElement(href ? 'a' : 'span');
    if (href) {
      element.href = href;
    }

    element.textContent = value;
    element.tabIndex = href ? 0 : -1;
    return element;
  }

  document.addEventListener('click', function (event) {
    const button = event.target.closest && event.target.closest('[data-contact-endpoint]');
    if (!button || button.disabled) {
      return;
    }

    const item = button.closest('[data-contact]');
    const error = item.closest('.tile').querySelector('[data-contact-error]');
    button.disabled = true;
    error.hidden = true;
    fetch(button.dataset.contactEndpoint, { method: 'POST' })
      .then(function (response) { return response.ok ? response.json() : Promise.reject(new Error(String(response.status))); })
      .then(function (contact) {
        if (!contact[item.dataset.contact]) {
          throw new Error('gone');
        }

        const shown = entry(item.dataset.contact, contact);
        item.replaceChildren(shown);
        shown.focus();
      })
      .catch(function () {
        button.disabled = false;
        error.hidden = false;
      });
  });
})();
