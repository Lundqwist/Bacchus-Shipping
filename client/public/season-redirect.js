(function () {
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
