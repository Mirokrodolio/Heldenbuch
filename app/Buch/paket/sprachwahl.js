'use strict';
{
  const hier = document.documentElement.lang,
    wahl = () =>
      `<span class="sprachwahl">${wort('sprache:de', 'Deutsch', hier === 'de')}${wort('sprache:en', 'English', hier === 'en')}</span>`;
  const start = R.spielen,
    einst = R.einst;
  R.spielen = () => start().replace('<div class="startfeld">', m => `${m}<div class="sprachecke">${wahl()}</div>`);
  R.einst = () =>
    einst().replace(
      /(<ul[^>]*id="einstliste"[^>]*>)/,
      (m, ul) =>
        `${ul}<li class="einstz sprachzeile"><div><h3>Sprache <small>Language</small></h3><p>Das Buch wechselt sofort.</p></div>${wahl()}</li>`,
    );
  TU.sprache = async neu => {
    if (neu === hier || beschaeftigt) return;
    const l = ungesp(),
      mod = W.baukasten.offen ? W.baukasten.offen() : '';
    if (
      l.length &&
      !(await frage(
        'Noch nicht gespeichert',
        `Du hast ${aufzaehlen(l)} geändert, aber nicht gespeichert. Wechselst du die Sprache, gehen die Änderungen verloren.`,
        'Trotzdem wechseln',
      ))
    )
      return;
    if (
      mod &&
      !(await frage(
        'Dein Mod ist noch nicht gebaut',
        `Du bastelst gerade an „${mod}“. Wechselst du die Sprache, gehen die Eingaben verloren.`,
        'Trotzdem wechseln',
      ))
    )
      return;
    await arbeite('', async () => {
      const seite = await ruf('sprache', { wert: neu });
      sessionStorage.sprachwechsel = JSON.stringify({ k: Z.k, weise: Z.weise, geholt: Z.geholt });
      await FORM.zu();
      location.replace(seite + location.search);
      await new Promise(() => {});
    });
  };
  const vor = sessionStorage.sprachwechsel;
  if (vor) {
    delete sessionStorage.sprachwechsel;
    const x = JSON.parse(vor);
    if (x.k === 'einst') Z.k = 'einst';
    Z.weise = x.weise || 'jetzt';
    Z.geholt = x.geholt;
  }
}
