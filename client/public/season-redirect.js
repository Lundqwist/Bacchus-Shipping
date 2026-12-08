(function () {
  // index.html is served for every address, so only redirect from the landing page.
  // Without this check, links to /shop, /register and so on bounce back to the season page.
  if (window.location.pathname !== '/') return;

  var month = new Date().getMonth();
  var season;

  if (month === 11 || month <= 1) {
    season = 'winter';
  } else if (month <= 4) {
    season = 'spring';
  } else if (month <= 7) {
    season = 'summer';
  } else {
    season = 'autumn';
  }

  window.location.replace('/seasons/' + season + '.html');
})();
