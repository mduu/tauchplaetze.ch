// Passkeys (WebAuthn): Formulare mit data-passkey="get" (anmelden) oder "create" (anlegen).
// Holt die Aufgabe vom Server, fragt den Browser und schickt die Antwort mit dem Formular ab.
(function () {
  function isSupported() {
    return !!window.PublicKeyCredential
      && !!PublicKeyCredential.parseCreationOptionsFromJSON
      && !!PublicKeyCredential.parseRequestOptionsFromJSON;
  }

  async function loadOptions(form) {
    const token = form.querySelector('[name="__RequestVerificationToken"]').value;
    const response = await fetch(form.dataset.options, {
      method: 'POST',
      body: new URLSearchParams({ __RequestVerificationToken: token }),
    });
    if (!response.ok || response.redirected) {
      throw new Error('No passkey options: ' + response.status);
    }
    return response.json();
  }

  async function askBrowser(kind, options) {
    return kind === 'create'
      ? navigator.credentials.create({ publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options) })
      : navigator.credentials.get({ publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options) });
  }

  function showError(form, text) {
    const error = form.querySelector('[data-passkey-error]');
    error.textContent = text;
    error.hidden = false;
  }

  async function run(form) {
    const button = form.querySelector('button[type="submit"]');
    form.querySelector('[data-passkey-error]').hidden = true;
    if (!isSupported()) {
      showError(form, form.dataset.unsupported);
      return;
    }

    button.disabled = true;
    try {
      const credential = await askBrowser(form.dataset.passkey, await loadOptions(form));
      form.querySelector('[name="Credential"]').value = JSON.stringify(credential);
      form.submit();
    } catch (error) {
      console.warn('Passkey failed', error);
      showError(form, error.name === 'InvalidStateError' ? form.dataset.known : form.dataset.failed);
      button.disabled = false;
    }
  }

  document.addEventListener('submit', function (event) {
    const form = event.target.closest('form[data-passkey]');
    if (form) {
      event.preventDefault();
      run(form);
    }
  });
})();
