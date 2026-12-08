(function () {
  var year = document.getElementById('year');
  if (year) year.textContent = new Date().getFullYear();

  var langButtons = document.querySelectorAll('.lang button');
  function setLang(lang) {
    langButtons.forEach(function (button) {
      button.setAttribute('aria-pressed', button.dataset.lang === lang);
    });
    document.documentElement.lang = lang;
    document.querySelectorAll('[data-' + lang + ']').forEach(function (element) {
      element.textContent = element.dataset[lang];
    });
  }
  langButtons.forEach(function (button) {
    button.addEventListener('click', function () {
      setLang(button.dataset.lang);
    });
  });

  var canvas = document.getElementById('snow');
  if (!canvas) return;

  var ctx = canvas.getContext('2d');
  if (!ctx) return;
  var reduceMotion = window.matchMedia &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  var flakes = [];
  var width = 0;
  var height = 0;

  function newFlake(fromTop) {
    return {
      x: Math.random() * width,
      y: fromTop ? -8 : Math.random() * height,
      r: 0.8 + Math.random() * 2.2,
      s: 0.35 + Math.random() * 0.85,
      sway: 0.3 + Math.random() * 0.9,
      phase: Math.random() * Math.PI * 2,
      opacity: 0.55 + Math.random() * 0.45,
    };
  }

  function buildFlakes() {
    var count = Math.round((width * height) / 6500);
    if (reduceMotion) count = Math.round(count / 3);
    flakes = [];
    for (var i = 0; i < count; i += 1) flakes.push(newFlake(false));
  }

  function resize() {
    var pixelRatio = Math.min(window.devicePixelRatio || 1, 2);
    width = canvas.clientWidth;
    height = canvas.clientHeight;
    canvas.width = Math.round(width * pixelRatio);
    canvas.height = Math.round(height * pixelRatio);
    ctx.setTransform(pixelRatio, 0, 0, pixelRatio, 0, 0);
    buildFlakes();
  }

  var lastFrame = performance.now();
  function frame(now) {
    var delta = Math.min((now - lastFrame) / 16.67, 3);
    lastFrame = now;
    ctx.clearRect(0, 0, width, height);
    ctx.fillStyle = '#ffffff';

    for (var i = 0; i < flakes.length; i += 1) {
      var flake = flakes[i];
      flake.y += flake.s * delta * (0.6 + flake.r / 2);
      flake.phase += 0.02 * delta * flake.sway;
      flake.x += Math.sin(flake.phase) * 0.35 * delta + 0.06 * delta;
      if (flake.y > height + 6 || flake.x > width + 10) {
        flakes[i] = newFlake(true);
        continue;
      }
      ctx.globalAlpha = flake.opacity;
      ctx.beginPath();
      ctx.arc(flake.x, flake.y, flake.r, 0, 6.2832);
      ctx.fill();
    }

    ctx.globalAlpha = 1;
    requestAnimationFrame(frame);
  }

  window.addEventListener('resize', resize);
  resize();
  requestAnimationFrame(frame);
})();
