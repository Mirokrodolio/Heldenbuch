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
        `${ul}<li class="einstz sprachzeile"><div><h3>Language <small>Sprache</small></h3><p>The book changes right away.</p></div>${wahl()}</li>`,
    );
  TU.sprache = async neu => {
    if (neu === hier || beschaeftigt) return;
    const l = ungesp(),
      mod = W.baukasten.offen ? W.baukasten.offen() : '';
    if (
      l.length &&
      !(await frage(
        'Not saved yet',
        `You changed ${aufzaehlen(l)} but did not save. If you change the language, the changes are lost.`,
        'Change anyway',
      ))
    )
      return;
    if (
      mod &&
      !(await frage(
        'Your mod is not built yet',
        `You are working on “${mod}”. If you change the language, your entries are lost.`,
        'Change anyway',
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
