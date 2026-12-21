// Adds "A product of ICT Baden" as a real link to the right end of the Stonehenge header bar.
// The navbar is rendered by Vue and may be re-rendered, so the link is (re)inserted whenever it is missing.
(function () {
    function insert() {
        var nav = document.getElementById('st-nav');
        if (!nav || nav.querySelector('.mx-product-of')) return;
        var a = document.createElement('a');
        a.className = 'mx-product-of';
        a.href = 'https://ict-baden.de';
        a.target = '_blank';
        a.rel = 'noopener';
        a.title = 'ICT Baden GmbH';
        a.appendChild(document.createTextNode('A product of'));
        var img = document.createElement('img');
        img.src = 'images/ict-baden-logo.svg';
        img.alt = 'ICT Baden';
        a.appendChild(img);
        nav.appendChild(a);
    }
    function start() {
        insert();
        new MutationObserver(insert).observe(document.body, { childList: true, subtree: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();
