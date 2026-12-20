// "Neste artigo": índice a partir dos h2, com destaque da seção visível.
(function () {
  var indice = document.getElementById('indice');
  var titulos = Array.prototype.slice.call(document.querySelectorAll('article h2[id]'));
  if (!indice || titulos.length < 2) {
    var lateral = document.querySelector('.neste-artigo');
    if (lateral) lateral.hidden = true;
  } else {
    titulos.forEach(function (h) {
      var li = document.createElement('li');
      var a = document.createElement('a');
      a.href = '#' + h.id;
      a.textContent = h.textContent;
      li.appendChild(a);
      indice.appendChild(li);
    });
    var links = indice.querySelectorAll('a');
    var marcar = function () {
      var ativo = 0;
      titulos.forEach(function (h, i) { if (h.getBoundingClientRect().top < 120) ativo = i; });
      links.forEach(function (l, i) { l.classList.toggle('ativo', i === ativo); });
    };
    window.addEventListener('scroll', marcar, { passive: true });
    marcar();
  }

  // Sumário recolhível no celular.
  var botao = document.querySelector('.botao-menu');
  var nav = document.getElementById('navegacao');
  if (botao && nav) {
    botao.addEventListener('click', function () {
      var aberto = nav.classList.toggle('visivel');
      botao.setAttribute('aria-expanded', aberto ? 'true' : 'false');
    });
  }

  // Botão de copiar nos blocos de código.
  document.querySelectorAll('div.highlighter-rouge, pre.highlight').forEach(function (bloco) {
    if (bloco.tagName === 'PRE' && bloco.closest('div.highlighter-rouge')) return;
    var b = document.createElement('button');
    b.type = 'button';
    b.className = 'copiar';
    b.textContent = 'Copiar';
    b.addEventListener('click', function () {
      var codigo = bloco.querySelector('code') || bloco;
      navigator.clipboard.writeText(codigo.innerText).then(function () {
        b.textContent = 'Copiado';
        setTimeout(function () { b.textContent = 'Copiar'; }, 1500);
      });
    });
    bloco.style.position = 'relative';
    bloco.appendChild(b);
  });
})();
