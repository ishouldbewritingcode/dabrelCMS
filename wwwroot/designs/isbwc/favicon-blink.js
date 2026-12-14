// Blinking-cursor favicon: swaps the tab icon every 550 ms.
// Both icons are downloaded once and kept as data: URLs, so the blinking itself
// never goes back to the server.
(function () {
  if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  var link = document.querySelector('link[rel="icon"][type="image/svg+xml"]') || document.querySelector('link[rel="icon"]');
  if (!link) return;

  function load(url) {
    return fetch(url).then(function (r) {
      if (!r.ok) throw new Error(url + ' ' + r.status);
      return r.text();
    }).then(function (svg) {
      return 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(svg);
    });
  }

  Promise.all([
    load('/designs/isbwc/images/favicon-on.svg'),
    load('/designs/isbwc/images/favicon-off.svg')
  ]).then(function (icons) {
    var on = true;
    link.href = icons[0];
    setInterval(function () {
      on = !on;
      link.href = on ? icons[0] : icons[1];
    }, 550);
  }).catch(function () {
    // If either icon can't be loaded, leave the static favicon in place.
  });
})();
